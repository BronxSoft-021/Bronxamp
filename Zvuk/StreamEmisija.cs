using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.InteropServices;
using System.Text;
using Bronxamp.Podaci;
using Bronxamp.Prikaz;
using ManagedBass;
using ManagedBass.Enc;
using ManagedBass.Mix;

namespace Bronxamp.Zvuk;

public enum StreamStanje { Iskljucen, Povezuje, NaEtru, Greska }

/// <summary>
/// Sends the mixer output to an Icecast or SHOUTcast server as MP3 and reports the state.
/// The encoder (lame.exe) reads the mixer; BASSenc pushes that to the server and updates the song title.
/// The connection is watched: when it drops, the state says so and the program gets back on by itself.
/// </summary>
public sealed class StreamEmisija : IDisposable
{
    /// <summary>Waiting between attempts to get back on the server, in seconds; the last one repeats.</summary>
    private static readonly int[] Pauze = [2, 5, 10, 15];

    private readonly ZvukPlejer _zvuk;
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(6) };
    private const int CastPut = 2;

    // ManagedBass exposes only the original Boolean public-listing argument.
    [DllImport("bassenc", EntryPoint = "BASS_Encode_CastInit", ExactSpelling = true, CharSet = CharSet.Ansi)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CastInit(int handle, string server, string password, string content, string name,
        string? url, string? genre, string? description, string? headers, int bitrate, int flags);
    private readonly EncodeNotifyProcedure _obavestenje;   // a field: BASS must not lose the delegate
    private readonly Timer _nadzornik;
    private readonly Timer _tisina;
    private readonly object _katanac = new();
    private readonly SemaphoreSlim _slanjeNaslova = new(1);

    private int _enkoder;
    private string _naziv = "";
    private string? _poslednjiNaslov;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<EncodeNotifyStatus, int> _obavestenja = new();
    private (string Host, int Port, string Mount, string Korisnik, string Lozinka, int Kbps) _parametri;
    private ProtokolEmitovanja _protokol;
    private int? _streamId;
    private int _izlazHz;   // 0 = the mixer's (sound card's) rate
    private DateTime _sledeciPokusaj = DateTime.MinValue;
    private int _korak;
    private volatile bool _puklo;
    private long _prekidOdUtcTicks;

    /// <summary>Local time when the user turned the cast on; midnight counts from here, not from a reconnect.</summary>
    private DateTime _ukljucenoU;

    public StreamStanje Stanje { get; private set; } = StreamStanje.Iskljucen;
    public string? Poruka { get; private set; }
    public DateTimeOffset? PrekidOd
    {
        get
        {
            long ticks = Interlocked.Read(ref _prekidOdUtcTicks);
            return ticks == 0 ? null : new DateTimeOffset(ticks, TimeSpan.Zero);
        }
    }

    /// <summary>„127.0.0.1:8000/test.mp3“ — where it goes; the status line shows it.</summary>
    public string Adresa { get; private set; } = "";

    /// <summary>True while the user wants to be on the server, including while reconnecting.</summary>
    public bool Zeljeno { get; private set; }

    public bool JeUkljucen => _enkoder != 0;

    /// <summary>Raised on whatever thread the change happened on; the UI marshals it.</summary>
    public event Action? Promenjeno;

    public StreamEmisija(ZvukPlejer zvuk)
    {
        _zvuk = zvuk;
        _obavestenje = Obavestenje;
        _nadzornik = new Timer(Nadzor, null, Timeout.Infinite, Timeout.Infinite);
        _tisina = new Timer(_ => PosaljiTisinu(), null, Timeout.Infinite, Timeout.Infinite);
    }

    /// <summary>The longest pause a connection is kept through. Longer ones leave the listeners to the Auto DJ.</summary>
    public const int NajduzaPauza = 60;

    private const int KorakTisineMs = 100;
    private volatile bool _cuvajUPauzi;
    private long _pocetakTisine;   // Stopwatch ticks; 0 while music plays
    private long _poslatoTisine;   // frames written since then

    /// <summary>
    /// The day is waiting for its next item, which starts soon: the connection stays open and the server gets
    /// silence meanwhile. Without this every short wait for a fixed time threw the listeners off the stream.
    /// </summary>
    public bool CuvajUPauzi { set => _cuvajUPauzi = value; }

    /// <summary>True while the pause is short enough to keep the connection. Called while holding the lock.</summary>
    private bool PremoscavaPauzu => _cuvajUPauzi
        && (_pocetakTisine == 0 || Stopwatch.GetElapsedTime(_pocetakTisine).TotalSeconds <= NajduzaPauza + 5);

    /// <summary>Feeds the encoder real-time silence while the mixer gives it nothing.</summary>
    private void PosaljiTisinu()
    {
        // Connecting can hold the lock for seconds; nothing has to be sent then.
        if (!Monitor.TryEnter(_katanac)) return;
        try
        {
            if (_enkoder == 0 || _puklo || _zvuk.Stanje == ZvukStanje.Svira)
            {
                _pocetakTisine = 0;
                return;
            }
            if (_pocetakTisine == 0)
            {
                if (!_cuvajUPauzi) return;
                _pocetakTisine = Stopwatch.GetTimestamp();
                _poslatoTisine = 0;
                Dnevnik.Upisi("Emitovanje: pauza do sledeće stavke, veza ostaje otvorena");
            }
            if (!PremoscavaPauzu) return;

            long treba = (long)(Stopwatch.GetElapsedTime(_pocetakTisine).TotalSeconds * _zvuk.Frekvencija) - _poslatoTisine;
            while (treba > 0)
            {
                int okvira = (int)Math.Min(treba, NulaOkvira);
                if (!BassEnc.EncodeWrite(_enkoder, Nule, okvira * 2 * sizeof(float))) return;
                _poslatoTisine += okvira;
                treba -= okvira;
            }
        }
        finally
        {
            Monitor.Exit(_katanac);
        }
    }

    private const int NulaOkvira = 4096;
    private static readonly float[] Nule = new float[NulaOkvira * 2];

    /// <summary>True while the user wants to be on the server but nothing plays, so the stream is not opened.</summary>
    public bool CekaZvuk { get; private set; }

    /// <summary>Shown while waiting for playback; the server would drop a silent source after a few seconds.</summary>
    public const string PorukaCeka = "Čeka da nešto svira.";

    /// <summary>What the status row and the tooltip say after midnight turned the cast off.</summary>
    public const string PorukaPonoc = "Prekinuto u ponoć: dan je gotov, a na serveru nastavlja njegov Auto DJ.";
    public const string PorukaKrajPrograma = "Program je završen. Na serveru nastavlja Auto DJ.";

    /// <summary>True when midnight stopped the cast; it stays so until the user turns it on again.</summary>
    public bool Ponoc { get; private set; }

    private long _krajNocnogPrograma;

    public void PostaviKrajNocnogPrograma(DateTime? kraj) =>
        Interlocked.Exchange(ref _krajNocnogPrograma, kraj?.Ticks ?? 0);

    public void ZavrsiNocniProgram()
    {
        lock (_katanac)
        {
            if (Interlocked.Read(ref _krajNocnogPrograma) != 0)
                PostaviKrajNocnogPrograma(Zeljeno ? Sada() : null);
        }
    }

    /// <summary>Clock for the midnight check; tests move it forward instead of waiting for the night.</summary>
    public Func<DateTime> Sada { get; set; } = () => DateTime.Now;

    /// <summary>
    /// Midnight has passed since the cast was turned on, so the day is over: the source goes off and the
    /// server's Auto DJ takes the mount (specification, „Dva računara“ and faza 3).
    /// </summary>
    public static bool ProslaPonoc(DateTime ukljuceno, DateTime sada) =>
        ukljuceno != default && sada.Date > ukljuceno.Date;

    /// <summary>
    /// How lame is started: raw input at the mixer's own rate, so the stream is not slowed down. When <paramref name="izlazHz"/>
    /// is another rate, lame resamples to it (--resample takes kHz, written with a dot whatever the Windows language is).
    /// </summary>
    public static string LameArgumenti(string putanja, int frekvencija, int kbps, int izlazHz = 0)
    {
        var preuzorkuj = izlazHz > 0 && izlazHz != frekvencija
            ? " --resample " + (izlazHz / 1000.0).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)
            : "";
        return $"\"{putanja}\" -r -s {frekvencija}{preuzorkuj} -b {kbps} -";
    }

    public Errors TestirajVezu(string host, int port, string mount, string korisnik, string lozinka, int kbps, string naziv,
        int izlazHz = 0, ProtokolEmitovanja protokol = ProtokolEmitovanja.Icecast, int? streamId = null)
    {
        int frekvencija = _zvuk.Frekvencija > 0 ? _zvuk.Frekvencija : 44100;
        int kanal = BassMix.CreateMixerStream(frekvencija, 2, BassFlags.Decode | BassFlags.Float);
        if (kanal == 0) return Bass.LastError;

        try
        {
            int enkoder = PokreniEnkoder(kanal, frekvencija, kbps, izlazHz);
            if (enkoder == 0) return Bass.LastError;
            try
            {
                return OtvoriVezu(enkoder, AdresaServera(host, port, mount, protokol, streamId),
                    KorisnikZaVezu(korisnik, protokol, streamId), lozinka, naziv, kbps, protokol)
                    ? Errors.OK : Bass.LastError;
            }
            finally
            {
                BassEnc.EncodeStop(enkoder);
            }
        }
        finally
        {
            Bass.StreamFree(kanal);
        }
    }

    public static string AdresaServera(string host, int port, string mount, ProtokolEmitovanja protokol, int? streamId)
    {
        string adresa = $"{HostZaVezu(host)}:{port}";
        return protokol != ProtokolEmitovanja.Shoutcast
            ? adresa + "/" + mount.TrimStart('/')
            : streamId is { } id ? $"{adresa},{id.ToString(System.Globalization.CultureInfo.InvariantCulture)}" : adresa;
    }

    private static string HostZaVezu(string host) => host.Contains(':') ? $"[{host.Trim('[', ']')}]" : host.Trim('[', ']');

    private static string KorisnikZaVezu(string korisnik, ProtokolEmitovanja protokol, int? streamId) =>
        protokol == ProtokolEmitovanja.Shoutcast && streamId == null ? "" : korisnik;

    private static int PokreniEnkoder(int kanal, int frekvencija, int kbps, int izlazHz = 0) =>
        BassEnc.EncodeStart(kanal, LameArgumenti(Path.Combine(AppContext.BaseDirectory, "lame.exe"), frekvencija, kbps, izlazHz),
            EncodeFlags.NoHeader | EncodeFlags.ConvertFloatTo16BitInt, null, IntPtr.Zero);

    private static bool OtvoriVezu(int enkoder, string server, string korisnik, string lozinka, string naziv, int kbps, ProtokolEmitovanja protokol)
    {
        BassEnc.CastTimeout = 8000;
        var loz = string.IsNullOrEmpty(korisnik) ? lozinka : $"{korisnik}:{lozinka}";
        return protokol == ProtokolEmitovanja.IcecastPut
            ? CastInit(enkoder, server, loz, BassEnc.MimeMp3, naziv, null, null, null, null, kbps, CastPut)
            : BassEnc.CastInit(enkoder, server, loz, BassEnc.MimeMp3, naziv, null, null, null, null, kbps, false);
    }

    /// <summary>Turns sending on and keeps it on: a dropped connection is repaired without the user.</summary>
    /// <param name="uPozadini">The connection is opened by the watch thread, not by the caller: a slow server must
    /// not hold up the window. The result then only says the request was taken.</param>
    public bool Povezi(string host, int port, string mount, string korisnik, string lozinka, int kbps, string naziv,
        int izlazHz = 0, ProtokolEmitovanja protokol = ProtokolEmitovanja.Icecast, int? streamId = null, bool uPozadini = false)
    {
        lock (_katanac)
        {
            PrekiniEnkoder();
            _izlazHz = izlazHz;
            _protokol = protokol;
            _streamId = streamId;
            _parametri = (host, port, mount, korisnik, lozinka, kbps);
            _naziv = naziv;
            Zeljeno = true;
            _ukljucenoU = Sada();
            Ponoc = false;
            _korak = 0;
            _sledeciPokusaj = DateTime.MinValue;   // a pause left from an earlier failure does not hold up a new turn-on
            _puklo = false;
            Interlocked.Exchange(ref _prekidOdUtcTicks, 0);
            _nadzornik.Change(2000, 2000);
            // Nothing plays: opening the stream now would only make Icecast time it out after ~15 s.
            if (_zvuk.Stanje != ZvukStanje.Svira)
            {
                CekaZvuk = true;
                Postavi(StreamStanje.Povezuje, PorukaCeka);
                return true;
            }
            CekaZvuk = false;
            if (uPozadini)
            {
                Postavi(StreamStanje.Povezuje, null);
                _nadzornik.Change(0, 2000);
                return true;
            }
            return Pokreni();
        }
    }

    /// <summary>The song on air, shown to listeners. Ignored when not connected.</summary>
    public void NaslovPesme(string? izvodjac, string? naslov)
    {
        lock (_katanac)
        {
            if (_enkoder == 0 || Stanje != StreamStanje.NaEtru) return;
            var tekst = string.Join(" - ", new[] { izvodjac, naslov }.Where(s => !string.IsNullOrWhiteSpace(s)));
            // The view model refreshes the status often; sending the same title again is a needless
            // request to the server's /admin/metadata on every refresh.
            if (tekst.Length == 0 || tekst == _poslednjiNaslov) return;

            bool prviNaVezi = _poslednjiNaslov == null;
            int enkoder = _enkoder;
            _poslednjiNaslov = tekst;
            // CastSetTitle can wait several seconds. Do not hold up the player that is cueing the next track.
            _ = Task.Run(() => PosaljiNaslov(tekst, enkoder));

            // Zeno ignores the first title of a new connection (the mount goes live ~15 s after connecting), so it is sent again.
            if (prviNaVezi) _ = PonoviNaslov(tekst, enkoder);
        }
    }

    /// <summary>
    /// Sends the same title again 20 and 45 s after connecting, as long as it is still the song on air and the same
    /// connection stands. Zeno drops a title that arrives in the same second as the connection (test of 11. 12. 2026:
    /// the title sent at connect never showed, the one sent at the next song did, after ~15 s).
    /// </summary>
    private async Task PonoviNaslov(string tekst, int enkoder)
    {
        foreach (int pauza in new[] { 20, 25 })
        {
            await Task.Delay(TimeSpan.FromSeconds(pauza)).ConfigureAwait(false);
            if (!await PosaljiNaslov(tekst, enkoder).ConfigureAwait(false)) return;
        }
    }

    private async Task<bool> PosaljiNaslov(string tekst, int enkoder)
    {
        await _slanjeNaslova.WaitAsync().ConfigureAwait(false);
        try
        {
            string host, mount, korisnik, lozinka;
            int port;
            ProtokolEmitovanja protokol;
            lock (_katanac)
            {
                if (_enkoder != enkoder || Stanje != StreamStanje.NaEtru || _poslednjiNaslov != tekst) return false;
                (host, port, mount, korisnik, lozinka, _) = _parametri;
                protokol = _protokol;
            }
            bool poslao = BassEnc.CastSetTitle(enkoder, tekst, null);
            var greska = Bass.LastError;
            string ishod = $"BASSenc {greska}";
            Dnevnik.Upisi($"Emitovanje: naslov „{tekst}“ — BASSenc {(poslao ? "poslao" : "NIJE poslao")} ({greska})");
            if (!poslao && protokol != ProtokolEmitovanja.Shoutcast)
            {
                var odgovor = await PosaljiNaslovSam(tekst, enkoder, host, port, mount, korisnik, lozinka).ConfigureAwait(false);
                if (odgovor is not { } proba) return false;
                poslao = proba.Uspeo;
                ishod += $" / {proba.Ishod}";
            }
            DnevnikRada.Upisi(poslao ? VrstaZapisaRada.Detalj : VrstaZapisaRada.Greska,
                Rec.T(poslao ? "Naslov „{0}“ je poslat serveru ({1})." : "Slanje naslova „{0}“ nije uspelo ({1}).", tekst, ishod));
            return true;
        }
        finally
        {
            _slanjeNaslova.Release();
        }
    }

    /// <summary>Fallback title update over HTTP; the status code goes to the log.</summary>
    private async Task<(bool Uspeo, string Ishod)?> PosaljiNaslovSam(
        string tekst, int enkoder, string host, int port, string mount, string korisnik, string lozinka)
    {
        var osnovni = string.IsNullOrEmpty(korisnik) ? lozinka : $"{korisnik}:{lozinka}";
        string ishod = Rec.T("Adresa izvora nije podešena.");
        foreach (var m in Mountovi(mount))
        {
            lock (_katanac)
                if (_enkoder != enkoder || Stanje != StreamStanje.NaEtru || _poslednjiNaslov != tekst) return null;
            try
            {
                var url = $"http://{HostZaVezu(host)}:{port}/admin/metadata?mode=updinfo"
                          + $"&song={Uri.EscapeDataString(tekst)}&mount={Uri.EscapeDataString("/" + m)}";
                using var zahtev = new HttpRequestMessage(HttpMethod.Get, url);
                zahtev.Headers.Authorization = new AuthenticationHeaderValue(
                    "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(osnovni)));
                using var odgovor = await Http.SendAsync(zahtev).ConfigureAwait(false);
                ishod = $"HTTP {(int)odgovor.StatusCode}";
                Dnevnik.Upisi($"Emitovanje: naslov za /{m}: {ishod}");
                if (odgovor.IsSuccessStatusCode) return (true, ishod);
            }
            catch (Exception ex)
            {
                ishod = ex is OperationCanceledException ? Rec.T("Istek vremena") : ex.GetType().Name;
                Dnevnik.Upisi($"Emitovanje: naslov za /{m}: {ex.Message}");
            }
        }
        return (false, ishod);
    }

    /// <summary>The mount as given, and without a trailing „/source“ (Zeno uses it only for the source login).</summary>
    private static IEnumerable<string> Mountovi(string mount)
    {
        var m = mount.Trim('/');
        if (m.Length > 0) yield return m;
        const string sufiks = "/source";
        if (m.EndsWith(sufiks, StringComparison.OrdinalIgnoreCase))
        {
            var bez = m[..^sufiks.Length];
            if (bez.Length > 0) yield return bez;
        }
    }

    /// <summary>Turns sending off; the watch stops with it.</summary>
    public void Prekini()
    {
        lock (_katanac)
        {
            Zeljeno = false;
            CekaZvuk = false;
            _ukljucenoU = default;
            Ponoc = false;
            _nadzornik.Change(Timeout.Infinite, Timeout.Infinite);
            PrekiniEnkoder();
            Interlocked.Exchange(ref _prekidOdUtcTicks, 0);
            Postavi(StreamStanje.Iskljucen, null);
        }
    }

    /// <summary>
    /// Midnight: sending stops by itself and the server's Auto DJ takes over, without the user's click.
    /// It stays off until it is turned on again (the next day starts with „Pokreni dan“).
    /// </summary>
    private void IskljuciNaKrajuPrograma(bool nocniProgram)
    {
        string poruka = nocniProgram ? PorukaKrajPrograma : PorukaPonoc;
        PrekiniEnkoder();
        Zeljeno = false;
        CekaZvuk = false;
        _ukljucenoU = default;
        Ponoc = true;
        if (nocniProgram) PostaviKrajNocnogPrograma(null);
        Interlocked.Exchange(ref _prekidOdUtcTicks, 0);
        _nadzornik.Change(Timeout.Infinite, Timeout.Infinite);
        if (Adresa.Length > 0)
            Dnevnik.Upisi($"Emitovanje {Adresa}: {poruka}");
        Postavi(StreamStanje.Iskljucen, poruka);
    }

    /// <summary>Starts the encoder and the cast. Called while holding the lock.</summary>
    private bool Pokreni()
    {
        CekaZvuk = false;
        Postavi(StreamStanje.Povezuje, null);
        if (_zvuk.Mikser == 0) return Otkazi("Plejer nije pokrenut.");

        var (host, port, mount, korisnik, lozinka, kbps) = _parametri;
        Adresa = AdresaServera(host, port, mount, _protokol, _streamId);

        // The mixer runs at the sound card's rate (48 kHz on most Windows machines). Telling lame a fixed
        // 44100 made the stream ~9 % slow and deep (user, 7. 11. 2026: „pesma usporena“).
        int frekvencija = _zvuk.Frekvencija > 0 ? _zvuk.Frekvencija : 44100;
        _enkoder = PokreniEnkoder(_zvuk.Mikser, frekvencija, kbps, _izlazHz);
        if (_enkoder == 0) return Otkazi($"Enkoder: {Bass.LastError}");

        BassEnc.EncodeSetNotify(_enkoder, _obavestenje, IntPtr.Zero);

        if (!OtvoriVezu(_enkoder, Adresa, KorisnikZaVezu(korisnik, _protokol, _streamId), lozinka, _naziv, kbps, _protokol))
        {
            var greska = Bass.LastError;
            PrekiniEnkoder();
            return Otkazi($"Veza: {greska}");
        }

        _korak = 0;
        _puklo = false;
        _poslednjiNaslov = null;   // a fresh connection must send the title again, or the server shows none
        var izlaz = _izlazHz > 0 && _izlazHz != frekvencija ? $", izlaz {_izlazHz} Hz" : "";
        Dnevnik.Upisi($"Emitovanje: povezan na {Adresa}, mikser {frekvencija} Hz, {kbps} kbps{izlaz}");
        if (PrekidOd is { } pocetak)
        {
            var trajanje = DateTimeOffset.UtcNow - pocetak;
            var stavka = _zvuk.Tekuca?.Putanja;
            Dnevnik.Upisi($"Emitovanje: veza obnovljena posle {trajanje:g}. Stavka: {stavka ?? "—"}");
            Interlocked.Exchange(ref _prekidOdUtcTicks, 0);
        }
        _pocetakTisine = 0;
        _tisina.Change(KorakTisineMs, KorakTisineMs);
        Postavi(StreamStanje.NaEtru, null);
        return true;
    }

    /// <summary>Says why it did not work and plans the next attempt (the user may still want to be on).</summary>
    private bool Otkazi(string poruka)
    {
        _puklo = false;
        _korak = Math.Min(_korak + 1, Pauze.Length);
        _sledeciPokusaj = DateTime.UtcNow.AddSeconds(Pauze[_korak - 1]);
        if (Adresa.Length > 0) Dnevnik.Upisi($"Emitovanje {Adresa}: {poruka}");
        Postavi(StreamStanje.Greska, poruka);
        return false;
    }

    /// <summary>Every two seconds: is the encoder and the connection still alive, and should we try again.</summary>
    private void Nadzor(object? stanje)
    {
        lock (_katanac)
        {
            // Midnight: the day is over, so the cast turns itself off and the server's Auto DJ takes the mount.
            // The last songs of the day may run a little past midnight, so a song that is playing is not cut.
            long nocniKraj = Interlocked.Read(ref _krajNocnogPrograma);
            var sada = Sada();
            if (Zeljeno && (nocniKraj == 0 ? ProslaPonoc(_ukljucenoU, sada) : sada.Ticks >= nocniKraj)
                && _zvuk.Stanje != ZvukStanje.Svira)
            {
                IskljuciNaKrajuPrograma(nocniKraj != 0);
                return;
            }

            if (_enkoder != 0)
            {
                // Nothing plays any more (queue ran out or pause): close the cast at once instead of sending
                // silence to the server, and wait for music like before the first song. Not a failure.
                // A short wait inside the day is the exception: PosaljiTisinu keeps the connection alive.
                if (_zvuk.Stanje != ZvukStanje.Svira && !PremoscavaPauzu)
                {
                    PrekiniEnkoder();
                    CekaZvuk = true;
                    Postavi(StreamStanje.Povezuje, PorukaCeka);
                    return;
                }

                bool ziv;
                try { ziv = BassEnc.EncodeIsActive(_enkoder) != PlaybackState.Stopped; }
                catch { ziv = false; }
                if (ziv && !_puklo) return;

                bool svira = _zvuk.Stanje == ZvukStanje.Svira;
                Dnevnik.Upisi($"Emitovanje: prekidam enkoder (aktivan={ziv}, puklo={_puklo}, svira={svira}, BASS={Bass.LastError})");
                PrekiniEnkoder();

                // The music stopped (end of the queue or pause): the cast closed with the mixer. That is not
                // a failure, so it waits like it does before the first song instead of going red.
                if (!svira)
                {
                    CekaZvuk = true;
                    Postavi(StreamStanje.Povezuje, PorukaCeka);
                    return;
                }

                Interlocked.Exchange(ref _prekidOdUtcTicks, DateTime.UtcNow.Ticks);
                Otkazi(_puklo ? "Veza sa serverom je pukla." : "Enkoder je stao.");
                return;
            }

            if (!Zeljeno || DateTime.UtcNow < _sledeciPokusaj) return;

            // Nothing plays: do not open the stream, Icecast would time out a source that sends no audio.
            if (_zvuk.Stanje != ZvukStanje.Svira)
            {
                CekaZvuk = true;
                if (Stanje != StreamStanje.Povezuje || Poruka != PorukaCeka)
                    Postavi(StreamStanje.Povezuje, PorukaCeka);
                return;
            }

            CekaZvuk = false;
            Pokreni();
        }
    }

    private void Obavestenje(int handle, EncodeNotifyStatus status, IntPtr korisnik)
    {
        // Written down (a few times per status) so the reason for a drop can be seen in greske.log.
        int puta = _obavestenja.AddOrUpdate(status, 1, (_, n) => n + 1);
        if (puta <= 3) Dnevnik.Upisi($"Emitovanje {Adresa}: obaveštenje {status}");

        // Only slow sending or a few dropped bytes: the connection itself is still there.
        if (status is EncodeNotifyStatus.CastTimeout or EncodeNotifyStatus.QueueFull) return;
        _puklo = true;   // the watch does the stopping and the reconnecting, outside the BASS thread
    }

    private void PrekiniEnkoder()
    {
        if (_enkoder == 0) return;
        _tisina.Change(Timeout.Infinite, Timeout.Infinite);
        BassEnc.EncodeStop(_enkoder);
        _enkoder = 0;
    }

    private void Postavi(StreamStanje stanje, string? poruka)
    {
        if (Stanje != stanje || Poruka != poruka)
        {
            var (vrsta, opis) = stanje switch
            {
                StreamStanje.NaEtru => (VrstaZapisaRada.Dogadjaj, "Povezan na server"),
                StreamStanje.Greska => (VrstaZapisaRada.Greska, poruka ?? "Greška"),
                StreamStanje.Povezuje when CekaZvuk => (VrstaZapisaRada.Dogadjaj, "Čeka muziku"),
                StreamStanje.Povezuje => (VrstaZapisaRada.Detalj, "Povezivanje…"),
                _ => (VrstaZapisaRada.Dogadjaj, poruka ?? "Nije povezan"),
            };
            DnevnikRada.Upisi(vrsta, Rec.T(opis));
        }
        Stanje = stanje;
        Poruka = poruka;
        Promenjeno?.Invoke();
    }

    public void Dispose()
    {
        lock (_katanac)
        {
            Zeljeno = false;
            _nadzornik.Change(Timeout.Infinite, Timeout.Infinite);
            PrekiniEnkoder();
        }
        _nadzornik.Dispose();
        _tisina.Dispose();
    }
}

