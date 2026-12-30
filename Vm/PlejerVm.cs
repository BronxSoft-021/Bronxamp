using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Threading;
using Bronxamp.Podaci;
using Bronxamp.Prikaz;
using Bronxamp.Zvuk;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Bronxamp.Vm;

public sealed record SlediStavka(Pesma Pesma, string Naslov, string Trajanje, bool Tekuca, int Unapred);

/// <summary>Everything about what is playing: queue, position, "up next" and the end-of-show clock.</summary>
public sealed partial class PlejerVm : ObservableObject, IDisposable
{
    public const string ImePrograma = "BronxSoft Bronxamp";

    private static readonly string PocetniPodnaslov = Rec.T("Izaberi album ili emisiju");
    private const int NajviseUSledi = 300;
    private const int NajviseGresakaZaredom = 10;
    private const double SekundiZaPustanje = 30;

    private static readonly Color BojaBezOmota = Color.FromRgb(0x2A, 0x26, 0x2E);

    private readonly ZvukPlejer _zvuk;
    private readonly Preslusavanje _preslusavanje = new();
    private readonly Baza _baza;
    private readonly Katalog? _katalog;
    private readonly Omoti _omoti;
    private readonly Podesavanja _podesavanja;
    private readonly Dispatcher _ui;
    private readonly DispatcherTimer _sat;
    private readonly StreamEmisija _stream;
    private ObradaZvuka _obrada;

    private bool _zabelezeno;
    private int _gresakaZaredom;
    private int _brojac;

    public Red Red { get; } = new();

    public ObservableCollection<SlediStavka> Sledi { get; } = [];

    [ObservableProperty] private Pesma? _tekuca;
    [ObservableProperty] private string _naslov = ImePrograma;
    [ObservableProperty] private string _podnaslov = PocetniPodnaslov;
    [ObservableProperty] private string _izvodjac = "";
    [ObservableProperty] private ImageSource? _omot;
    [ObservableProperty] private Brush? _prelivOmota;
    [ObservableProperty] private Color _bojaTrake = BojaBezOmota;
    [ObservableProperty] private string _vremeTekst = "00:00";
    [ObservableProperty] private string _preostaloTekst = "00:00";
    [ObservableProperty] private string _satTekst = "00:00:00";
    [ObservableProperty] private string _datumTekst = "";
    [ObservableProperty] private string _naEtruPesma = Rec.T("Ništa ne svira");
    [ObservableProperty] private string _naEtruIzvodjac = "";
    [ObservableProperty] private string _naEtruOpis = Rec.T("U etru");
    [ObservableProperty] private string _statusStavke = "";
    [ObservableProperty] private string _statusKraj = "";
    [ObservableProperty] private string? _karticaSledi;
    [ObservableProperty] private string _karticaSlediVreme = "";
    [ObservableProperty] private double _odnos;
    [ObservableProperty] private bool _svira;
    [ObservableProperty] private bool _mesanje;
    [ObservableProperty] private Ponavljanje _ponavljanje;
    [ObservableProperty] private double _jacina;

    [ObservableProperty] private string _slediNaslov = Rec.T("SLEDI");
    [ObservableProperty] private bool _imaRed;
    [ObservableProperty] private string _josOpis = "";
    [ObservableProperty] private string _josTrajanje = "";
    [ObservableProperty] private bool _krajVidljiv;
    [ObservableProperty] private string _krajSat = "00:00:00";
    [ObservableProperty] private string _krajOpis = "";

    [ObservableProperty] private string? _preslusaNaslov;
    [ObservableProperty] private string _preslusaVreme = "";
    [ObservableProperty] private double _preslusaPozicija;
    [ObservableProperty] private double _preslusaTrajanje = 1;
    [ObservableProperty] private bool _preslusaPauza;
    /// <summary>The slider is held: the clock must not move it from under the mouse.</summary>
    public bool PreslusaVuce { get; set; }

    private void OsveziPreslusavanje()
    {
        PreslusaPauza = _preslusavanje.Pauziran;
        PreslusaVreme = $"{Vreme.Kratko(_preslusavanje.Pozicija)} / {Vreme.Kratko(_preslusavanje.Trajanje)}";
        PreslusaTrajanje = Math.Max(1, _preslusavanje.Trajanje);
        if (!PreslusaVuce) PreslusaPozicija = _preslusavanje.Pozicija;
    }

    public void PauzirajPreslusavanje()
    {
        _preslusavanje.PauzaIliNastavi();
        OsveziPreslusavanje();
    }

    public void PremotajPreslusavanje(double sekunde)
    {
        if (!_preslusavanje.Svira) return;
        // What has not arrived from the internet yet cannot always be jumped to.
        if (!_preslusavanje.Premotaj(sekunde)) Poruka?.Invoke(Rec.T("Taj deo još nije stigao sa interneta. Probaj malo kasnije."));
        OsveziPreslusavanje();
    }

    public void PomeriPreslusavanje(double sekunde) => PremotajPreslusavanje(_preslusavanje.Pozicija + sekunde);

    /// <summary>The audible song or the playing state changed. For the Windows integration.</summary>
    public event Action? Promenjeno;
    public event Action<Pesma>? Zabelezeno;
    public event Action<string>? Poruka;

    /// <summary>
    /// Play was pressed with nothing in the queue: plays what is on screen instead. False when there is nothing to play.
    /// </summary>
    public Func<bool>? PustiSaEkrana { get; set; }

    static PlejerVm()
    {
        SivaEmitovanja.Freeze();
        ZelenaEmitovanja.Freeze();
        ZutaEmitovanja.Freeze();
        CrvenaEmitovanja.Freeze();
        PovrsinaEmitovanja.Freeze();
        IvicaMira.Freeze();
    }

    public PlejerVm(Baza baza, Omoti omoti, Podesavanja podesavanja, Dispatcher ui, bool bezZvuka, Katalog? katalog = null)
    {
        _baza = baza;
        _omoti = omoti;
        _podesavanja = podesavanja;
        _ui = ui;
        _katalog = katalog;

        _obrada = ObradaZvuka.Iz(podesavanja);
        _zvuk = new ZvukPlejer { PojacanjeZaStavku = PojacanjeZaStavku };
        if (!_zvuk.Pokreni(bezZvuka ? 0 : -1))
            Poruka?.Invoke("Zvučna kartica nije dostupna.");
        _zvuk.PodesiEkvilajzer(_obrada.Glavni);
        _zvuk.PodesiLimiter(_obrada.Limiter);
        if (!bezZvuka && !string.IsNullOrEmpty(podesavanja.Izlaz))
            PostaviIzlaz(podesavanja.Izlaz);

        _zvuk.PesmaPocela += s => _ui.BeginInvoke(() => NaPesmaPocela(s));
        _zvuk.RedZavrsen += () => _ui.BeginInvoke(NaRedZavrsen);
        _zvuk.NijeOtvoreno += (s, g) => _ui.BeginInvoke(() => NaNijeOtvoreno(s));

        _stream = new StreamEmisija(_zvuk);
        _stream.Promenjeno += () => _ui.BeginInvoke(OsveziEmitovanje);
        PokreniStudio(bezZvuka);

        _jacina = podesavanja.Jacina;
        _zvuk.Jacina = podesavanja.Jacina;
        _mesanje = podesavanja.Mesanje;
        _ponavljanje = podesavanja.Ponavljanje;
        Red.Mesanje = _mesanje;
        Red.Ponavljanje = _ponavljanje;

        Prikaz.Spektar.Izvor = _zvuk.Spektar;
        Prikaz.Spektar.Frekvencija = () => _zvuk.Frekvencija;
        Prikaz.NivoMetar.Izvor = _zvuk.Nivo;

        _sat = new DispatcherTimer(DispatcherPriority.Background, ui) { Interval = TimeSpan.FromMilliseconds(200) };
        _sat.Tick += (_, _) => Otkucaj();
        _sat.Start();
    }

    public ZvukPlejer Zvuk => _zvuk;

    public bool Stoji => _zvuk.Stanje == ZvukStanje.Stoji;
    public bool UcitavaSe => _zvuk.UcitavaSe;
    public double Pozicija => _zvuk.Pozicija;

    /// <summary>A day is on air: its order is fixed, so shuffle and repeat stay out of it, and its plan says what overlaps.</summary>
    public bool Zakljucan { get; private set; }

    /// <summary>The overlap the plan of the day has between two of its items.</summary>
    public Func<Pesma, Pesma, double>? PrelazDana { get; set; }

    public async Task PustiDan(IReadOnlyList<Pesma> pesme, string naziv, double pomak)
    {
        Zakljucan = true;
        Red.Mesanje = false;
        Red.Ponavljanje = Ponavljanje.Ne;
        Red.Postavi(pesme, 0, naziv);
        await PustiTekucu();
        if (pomak > 1) _zvuk.Premotaj(pomak);
    }

    public void Otkljucaj()
    {
        Zakljucan = false;
        Red.Mesanje = Mesanje;
        Red.Ponavljanje = Ponavljanje;
    }

    /// <summary>A crossfade would blur the album's own track transitions, so albums go gapless by default.</summary>
    private double PrelazIzmedju(Pesma? pesma, Pesma? sledeca) =>
        pesma == null || sledeca == null ? 0
        : Zakljucan ? PrelazDana?.Invoke(pesma, sledeca) ?? 0
        : (Red.JeAlbum && !_podesavanja.PrelazUAlbumima) ? 0 : _podesavanja.Prelaz;

    // ---- playback ----

    public async Task PustiTekucu()
    {
        var pesma = Red.Tekuca;
        if (pesma == null)
        {
            _zvuk.Zaustavi();
            OsveziStanje();
            return;
        }

        OznaciTekucu(pesma);
        if (await _zvuk.PustiAsync(Stavka(pesma)))
        {
            _gresakaZaredom = 0;
            PripremiSledecu();
            if (_zvuk.Stanje == ZvukStanje.Svira) PrijaviPocetakPesme(pesma);
        }
        OsveziStanje();
        OsveziSledi();
    }

    /// <summary>The queue changed, so the song waiting in the mixer may no longer be the right one.</summary>
    public void PripremiSledecu()
    {
        if (_zvuk.Stanje == ZvukStanje.Stoji) return;
        var sledeca = Red.Sledeca;
        _zvuk.PostaviSledecu(sledeca == null ? null : Stavka(sledeca),
            Red.Ponavljanje == Ponavljanje.Jedna ? 0 : PrelazIzmedju(Red.Tekuca, sledeca));
        OsveziSledi();
    }

    /// <summary>
    /// A song as the player wants it: with the gain that brings it to the target loudness. The gain changes
    /// only the volume, never the length, so the plan of the day stays on its clock.
    /// </summary>
    private static ZvukStavka Stavka(Pesma pesma) => new(pesma.Putanja, pesma);

    private double PojacanjeZaStavku(ZvukStavka stavka)
    {
        var obrada = Volatile.Read(ref _obrada);
        if (stavka.Oznaka is not Pesma pesma) return stavka.PojacanjeDb;
        // Jingles and songs of a day are not library songs; what was measured for them is found by path.
        var (jacina, vrh) = pesma.JacinaDb == null && _katalog != null ? _katalog.Glasnoca(pesma.Putanja) : (pesma.JacinaDb, pesma.VrhDb);
        return Glasnoca.PojacanjeDb(jacina, vrh, obrada.Normalizuj, obrada.CiljLufs, obrada.PragDb);
    }

    /// <summary>"+1.8 dB": what normalization does to this file; empty when it is off or the file is not measured.</summary>
    public string OpisPojacanja(string putanja)
    {
        var obrada = Volatile.Read(ref _obrada);
        if (!obrada.Normalizuj || _katalog == null) return "";
        var (jacina, vrh) = _katalog.Glasnoca(putanja);
        return jacina == null ? "" : $"{Glasnoca.PojacanjeDb(jacina, vrh, true, obrada.CiljLufs, obrada.PragDb):+0.0;-0.0;0.0}";
    }

    private void OznaciTekucu(Pesma pesma)
    {
        Tekuca = pesma;
        Naslov = pesma.Naslov;
        Izvodjac = pesma.Izvodjac;
        var godina = pesma.Godina > 0 ? pesma.Godina : pesma.Album.Godina;
        Podnaslov = godina > 0 ? $"{pesma.Izvodjac} · {pesma.Album.Naziv} · {godina}" : $"{pesma.Izvodjac} · {pesma.Album.Naziv}";
        // Two separate lines in the top bar: the artist must stay visible even when the title is long.
        NaEtruIzvodjac = pesma.Izvodjac;
        NaEtruPesma = pesma.Naslov;
        NaEtruOpis = Rec.T("U etru · {0}", pesma.Album.Naziv);
        VremeTekst = "00:00";
        Odnos = 0;
        _zabelezeno = false;

        var album = pesma.Album;
        PrelivOmota = AlbumKartica.PrelivZa(album.Naziv + album.Izvodjac);
        PostaviOmot(_omoti.IzKesa(album.Id));
        if (Omot == null)
            _omoti.Zatrazi(album, () => _ui.BeginInvoke(() =>
            {
                if (Tekuca?.Album == album) PostaviOmot(_omoti.IzKesa(album.Id));
            }));
        Promenjeno?.Invoke();
    }

    private void PostaviOmot(ImageSource? slika)
    {
        Omot = slika;
        var boja = Omoti.DominantnaBoja(slika);
        boja ??= (PrelivOmota as LinearGradientBrush)?.GradientStops[0].Color;
        BojaTrake = boja == null ? BojaBezOmota : Prigusi(boja.Value);
        if (slika != null) Promenjeno?.Invoke();
    }

    /// <summary>Tames the cover color so white text stays readable on the bar.</summary>
    private static Color Prigusi(Color c)
    {
        double najjaca = Math.Max(c.R, Math.Max(c.G, c.B));
        double faktor = najjaca > 0 ? Math.Min(1, 112 / najjaca) : 1;
        return Color.FromRgb((byte)(c.R * faktor), (byte)(c.G * faktor), (byte)(c.B * faktor));
    }

    private void NaPesmaPocela(ZvukStavka stavka)
    {
        if (stavka.Oznaka is not Pesma pesma) return;
        if (Red.Sledeca == pesma) Red.Napred();
        OznaciTekucu(pesma);
        _gresakaZaredom = 0;
        PripremiSledecu();
        OsveziStanje();
        PrijaviPocetakPesme(pesma);
    }

    private void PrijaviPocetakPesme(Pesma pesma)
    {
        if (!Zakljucan)
            DnevnikRada.Upisi(VrstaZapisaRada.Detalj, Rec.T("Pušteno: {0}", pesma.Izvodjac.Length > 0 ? $"{pesma.Izvodjac} - {pesma.Naslov}" : pesma.Naslov));
        _stream.NaslovPesme(pesma.Izvodjac, pesma.Naslov);
    }

    private void NaRedZavrsen()
    {
        VremeTekst = "00:00";
        PreostaloTekst = "00:00";
        KarticaSledi = null;
        Odnos = 0;
        OsveziStanje();
        OsveziSledi();
    }

    private void NaNijeOtvoreno(ZvukStavka stavka)
    {
        if (stavka.Oznaka is not Pesma pesma) return;
        Poruka?.Invoke(Rec.T("Ne mogu da otvorim „{0}“. Fajl možda više ne postoji.", pesma.Naslov));

        if (++_gresakaZaredom >= NajviseGresakaZaredom)
        {
            _zvuk.Zaustavi();
            OsveziStanje();
            return;
        }

        if (Red.Tekuca == pesma && Red.Tekuca != null && _zvuk.Tekuca?.Oznaka != pesma)
        {
            if (Red.RucnoNapred()) _ = PustiTekucu();
        }
        else
        {
            Red.Izbaci(pesma);
            PripremiSledecu();
        }
    }

    private void OsveziStanje()
    {
        Svira = _zvuk.Stanje == ZvukStanje.Svira;
        Promenjeno?.Invoke();
    }

    public ZvukStanje StanjeZvuka => _zvuk.Stanje;
    /// <summary>A new object for every song that starts, also for the same file played twice.</summary>
    public object? StavkaNaEtru => _zvuk.Tekuca;
    public double PozicijaSekundi => _zvuk.Pozicija;
    public double TrajanjeSekundi => _zvuk.Trajanje;
    public bool ImaTekucu => Red.Tekuca != null;
    /// <summary>Broadcasting is on, but there is nothing to send: nothing is playing.</summary>
    public bool CekaMuziku => _stream.Zeljeno && _stream.CekaZvuk;
    /// <summary>For the phones: off, connecting, connected or lost.</summary>
    public string StanjeStrima => !_stream.Zeljeno ? "off" : _stream.Stanje switch
    {
        StreamStanje.NaEtru => "connected",
        StreamStanje.Greska => "lost",
        _ => "connecting",
    };

    [RelayCommand]
    public void PustiPauza()
    {
        // A song is still opening: pause now, or take the waiting pause back. Never start it a second time.
        if (_zvuk.UcitavaSe)
        {
            if (_zvuk.PauzaNaCekanju) _zvuk.Nastavi();
            else _zvuk.Pauza();
            OsveziStanje();
            return;
        }

        switch (_zvuk.Stanje)
        {
            case ZvukStanje.Svira:
                _zvuk.Pauza();
                break;
            case ZvukStanje.Pauza:
                _zvuk.Nastavi();
                if (_zvuk.Stanje == ZvukStanje.Svira && _zvuk.Tekuca?.Oznaka is Pesma pesma)
                    _stream.NaslovPesme(pesma.Izvodjac, pesma.Naslov);
                break;
            default:
                // Right after start the queue is empty: Play then takes the list on screen, as Winamp and RadioBOSS do.
                if (Red.Tekuca == null && PustiSaEkrana?.Invoke() == true) return;
                _ = PustiTekucu();
                return;
        }
        OsveziStanje();
    }

    [RelayCommand]
    private void Pusti()
    {
        if (_zvuk.Stanje != ZvukStanje.Svira) PustiPauza();
    }

    [RelayCommand]
    private void Pauziraj()
    {
        if (_zvuk.Stanje == ZvukStanje.Svira) PustiPauza();
    }


    public void Stop()
    {
        _zvuk.Zaustavi();
        Odnos = 0;
        PreostaloTekst = "00:00";
        OsveziStanje();
        OsveziSledi();
    }

    [RelayCommand]
    public void Sledeca()
    {
        if (Red.RucnoNapred()) _ = PustiTekucu();
    }

    [RelayCommand]
    public void Prethodna()
    {
        // As on a CD player: first press goes back to the start of the song.
        if (_zvuk.Pozicija > 3 || !Red.Nazad())
        {
            _zvuk.Premotaj(0);
            return;
        }
        _ = PustiTekucu();
    }

    [RelayCommand]
    private void PromeniMesanje()
    {
        if (Zakljucan)
        {
            Poruka?.Invoke("Dok traje dan redosled je stalan.");
            return;
        }

        Mesanje = !Mesanje;
        Red.Mesanje = Mesanje;
        _podesavanja.Mesanje = Mesanje;
        PripremiSledecu();
    }

    [RelayCommand]
    private void PromeniPonavljanje()
    {
        if (Zakljucan)
        {
            Poruka?.Invoke("Dok traje dan redosled je stalan.");
            return;
        }

        Ponavljanje = Ponavljanje switch
        {
            Ponavljanje.Ne => Ponavljanje.Sve,
            Ponavljanje.Sve => Ponavljanje.Jedna,
            _ => Ponavljanje.Ne,
        };
        Red.Ponavljanje = Ponavljanje;
        _podesavanja.Ponavljanje = Ponavljanje;
        PripremiSledecu();
    }

    partial void OnJacinaChanged(double value)
    {
        _zvuk.Jacina = (float)value;
        _podesavanja.Jacina = (float)value;
    }

    public void PremotajNa(double odnos)
    {
        if (_zvuk.Stanje == ZvukStanje.Stoji) return;
        _zvuk.Premotaj(odnos * _zvuk.Trajanje);
    }

    public void SkociNa(int unapred)
    {
        if (unapred < 0) return;
        if (Red.SkociNa(unapred)) _ = PustiTekucu();
    }

    // ---- editing the queue ----

    public void UkloniIzReda(IReadOnlyCollection<SlediStavka> stavke)
    {
        // From the back, so the positions of the remaining ones stay valid.
        foreach (var s in stavke.Where(s => !s.Tekuca).OrderByDescending(s => s.Unapred))
            Red.UkloniUnapred(s.Unapred);

        if (!stavke.Any(s => s.Tekuca))
        {
            PripremiSledecu();
            OsveziSledi();
            return;
        }

        bool imaSledeca = Red.UkloniTekucu();
        if (Red.Ukupno == 0)
        {
            IsprazniRed();
        }
        else if (imaSledeca)
        {
            _ = PustiTekucu();
        }
        else
        {
            _zvuk.Zaustavi();
            OznaciTekucu(Red.Tekuca!);
            OsveziStanje();
            OsveziSledi();
        }
    }

    public void UkloniAlbumIzReda(Album album) => UkloniIzRedaAko(p => p.AlbumId == album.Id);

    public void UkloniPesmeIzReda(IReadOnlySet<long> pesme) => UkloniIzRedaAko(p => pesme.Contains(p.Id));

    private void UkloniIzRedaAko(Func<Pesma, bool> uslov)
    {
        var stavke = Red.Preostale
            .Select((p, i) => (Pesma: p, Unapred: i))
            .Where(x => uslov(x.Pesma))
            .Select(x => new SlediStavka(x.Pesma, "", "", false, x.Unapred))
            .ToList();
        if (Red.Tekuca is { } tekuca && uslov(tekuca))
            stavke.Add(new SlediStavka(tekuca, "", "", true, -1));
        UkloniIzReda(stavke);
    }

    public void IsprazniRed()
    {
        Red.Isprazni();
        _zvuk.Zaustavi();

        Tekuca = null;
        NaEtruPesma = Rec.T("Ništa ne svira");
        NaEtruIzvodjac = "";
        NaEtruOpis = Rec.T("U etru");
        Naslov = ImePrograma;
        Podnaslov = PocetniPodnaslov;
        Izvodjac = "";
        Omot = null;
        PrelivOmota = null;
        BojaTrake = BojaBezOmota;
        VremeTekst = "00:00";
        Odnos = 0;
        OsveziStanje();
        OsveziSledi();
    }

    // ---- clock ----

    private void Otkucaj()
    {
        OsveziStudio();
        if (_preslusavanje.Svira)
            OsveziPreslusavanje();
        else if (PreslusaNaslov != null && !_preslusavanje.Povezuje)
            PreslusaNaslov = null;

        if (_zvuk.Stanje != ZvukStanje.Stoji)
        {
            double pozicija = _zvuk.Pozicija, trajanje = _zvuk.Trajanje;
            VremeTekst = Vreme.Kratko(pozicija);
            if (trajanje > 0)
            {
                PreostaloTekst = Vreme.Kratko(Math.Max(0, trajanje - pozicija));
                Odnos = pozicija / trajanje;
            }
            ZabeleziAkoTreba(pozicija, trajanje);
        }

        var sada = DateTime.Now;
        SatTekst = sada.ToString("HH:mm:ss");
        DatumTekst = sada.ToString("dd.MM.yyyy.");
        if (++_brojac % 5 == 0)
        {
            OsveziKraj();
            OsveziKarticuSledi();
            if (_cuvarVeze.Proveri(sada, _stream.Zeljeno, _stream.Stanje == StreamStanje.NaEtru, _stream.CekaZvuk) is { } promena)
                VezaPromenjena?.Invoke(promena);
        }
    }

    /// <summary>What the Next card says when nothing is playing, like what a waiting day starts with.</summary>
    public (string Naslov, string Vreme)? ZamenaSledi { get; set; }

    /// <summary>While a day plays, the bottom bar speaks about the segment and the schedule, not about the queue.</summary>
    public Func<(string Segment, string Sledece)?>? StatusPrograma { get; set; }

    private readonly CuvarVeze _cuvarVeze = new();

    /// <summary>The broadcast has been down for a while, or it is back. For a word outside the window.</summary>
    public event Action<PromenaVeze>? VezaPromenjena;

    private void OsveziKarticuSledi()
    {
        if (Red.Sledeca is not { } sledeca || _zvuk.Stanje == ZvukStanje.Stoji)
        {
            KarticaSledi = ZamenaSledi?.Naslov ?? Rec.T("Ništa");
            KarticaSlediVreme = ZamenaSledi?.Vreme ?? Rec.T("Sledi");
            return;
        }

        double ostalo = Math.Max(0, _zvuk.Trajanje - _zvuk.Pozicija) - Math.Min(PrelazIzmedju(Red.Tekuca, sledeca), _zvuk.Trajanje / 2);
        KarticaSledi = sledeca.Izvodjac.Length > 0 ? $"{sledeca.Izvodjac} - {sledeca.Naslov}" : sledeca.Naslov;
        KarticaSlediVreme = Rec.T("Sledi u {0}", DateTime.Now.AddSeconds(Math.Max(0, ostalo)).ToString("HH:mm:ss"));
    }

    private void ZabeleziAkoTreba(double pozicija, double trajanje)
    {
        if (_zabelezeno || Tekuca == null || trajanje <= 0) return;
        if (pozicija < Math.Min(SekundiZaPustanje, trajanje / 2)) return;

        _zabelezeno = true;
        var pesma = Tekuca;

        if (pesma.Id <= 0) pesma = _katalog?.NadjiPesmu(pesma.Putanja) ?? pesma;
        var sada = DateTime.Now;
        try
        {
            _baza.ZabeleziPustanje(pesma, Red.Emisija?.Id, sada);
            pesma.Album.PoslednjePustanje = sada;
            pesma.PoslednjePustanje = sada;
            pesma.Pustano++;
            Zabelezeno?.Invoke(pesma);
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Beleženje puštanja", ex);
        }
    }

    public void OsveziSledi()
    {
        var naziv = Red.Naziv;
        SlediNaslov = string.IsNullOrEmpty(naziv)
            ? Rec.T("SLEDI")
            : Red.Emisija != null
                ? Rec.T("SLEDI · {0} {1:dd.MM.}", Rec.T(naziv).ToUpperInvariant(), DateTime.Now)
                : Rec.T("SLEDI · {0}", Rec.T(naziv).ToUpperInvariant());

        var preostale = Red.Preostale.ToList();
        var nove = new List<SlediStavka>();
        if (Red.Tekuca is { } tekuca)
            nove.Add(new SlediStavka(tekuca, tekuca.Naslov, tekuca.TrajanjeTekst, true, -1));
        for (int i = 0; i < preostale.Count && nove.Count < NajviseUSledi; i++)
            nove.Add(new SlediStavka(preostale[i], preostale[i].Naslov, preostale[i].TrajanjeTekst, false, i));

        if (!nove.SequenceEqual(Sledi))
        {
            Sledi.Clear();
            foreach (var s in nove) Sledi.Add(s);
        }

        ImaRed = Red.Ukupno > 0;
        int prikazano = nove.Count(s => !s.Tekuca);
        int skriveno = preostale.Count - prikazano;
        JosOpis = skriveno > 0 ? Rec.T("... još {0}", skriveno) : "";
        JosTrajanje = skriveno > 0 ? Vreme.Kratko(preostale.Skip(prikazano).Sum(p => p.Trajanje)) : "";
        OsveziKraj();
    }

    private void OsveziKraj()
    {
        var program = StatusPrograma?.Invoke();
        StatusStavke = program is { } p0 ? p0.Segment : Red.Ukupno > 0 ? Rec.T("Stavki: {0} · {1}", Red.Ukupno, Podaci.Vreme.Dugo(Red.SvePesme.Sum(p => p.Trajanje))) : "";
        if (Red.Tekuca == null || Ponavljanje != Ponavljanje.Ne || _zvuk.Stanje == ZvukStanje.Stoji)
        {
            KrajVidljiv = false;
            StatusKraj = program?.Sledece ?? "";
            return;
        }

        var preostale = Red.Preostale.ToList();
        double trajanje = _zvuk.Trajanje > 0 ? _zvuk.Trajanje : Red.Tekuca.Trajanje;
        double sekundi = trajanje - _zvuk.Pozicija, prelaz = 0;
        var prethodna = Red.Tekuca;
        foreach (var p in preostale)
        {
            double preklop = PrelazIzmedju(prethodna, p);
            prelaz = Math.Max(prelaz, preklop);
            sekundi += p.Trajanje - Math.Min(preklop, Math.Min(prethodna == Red.Tekuca ? trajanje : prethodna.Trajanje, p.Trajanje) / 2);
            prethodna = p;
        }

        KrajVidljiv = true;
        KrajSat = DateTime.Now.AddSeconds(sekundi).ToString("HH:mm:ss");
        StatusKraj = program?.Sledece ?? Rec.T("Još {0} · kraj u {1}", Podaci.Vreme.Dugo(sekundi), KrajSat);
        var opis = Rec.T("{0} · još {1}", Rec.Pesama(preostale.Count + 1), Podaci.Vreme.Dugo(sekundi));
        KrajOpis = prelaz > 0 ? Rec.T("{0} · prelaz {1:0.#} s", opis, prelaz) : Rec.T("{0} · bez prelaza", opis);
    }

    // ---- output devices ----

    public bool PostaviIzlaz(string? naziv)
    {
        var uredjaj = ZvukPlejer.Uredjaji().FirstOrDefault(u => u.Naziv == (naziv ?? "Default"));
        if (uredjaj != null && _zvuk.PromeniUredjaj(uredjaj.Broj))
        {
            if (MonitorMikrofona)
            {
                _zvuk.IskljuciMonitorMikrofona();
                OsveziStanjeMikrofona();
            }
            return true;
        }
        Poruka?.Invoke(Rec.T("Izlaz „{0}“ nije dostupan.", naziv ?? Rec.T("Podrazumevani izlaz")));
        return false;
    }

    public string? AktivniIzlaz => ZvukPlejer.Uredjaji().FirstOrDefault(u => u.Broj == _zvuk.Uredjaj)?.Naziv;

    /// <summary>Devices usable for headphones cue: real ones, without the "Default" alias.</summary>
    public static IReadOnlyList<IzlazniUredjaj> StvarniUredjaji() =>
        ZvukPlejer.Uredjaji().Where(u => u.Broj > 1 || u.Naziv != "Default").ToList();

    public bool MozePreslusavanje => StvarniUredjaji().Count >= 2;

    public void Preslusaj(Pesma pesma)
    {
        if (PokreniPreslusavanje(pesma, _podesavanja.Slusalice) is { } greska)
            Poruka?.Invoke(greska);
    }

    public string? ProbajPreslusavanje(string? slusalice) =>
        Tekuca is { } pesma
            ? PokreniPreslusavanje(pesma, slusalice)
            : Rec.T("Prvo pusti pesmu da bi je probao na izlazu za preslušavanje.");

    private string? PokreniPreslusavanje(Pesma pesma, string? slusalice)
    {
        var uredjaji = StvarniUredjaji();
        var glavni = uredjaji.FirstOrDefault(u => u.Broj == _zvuk.Uredjaj)
                     ?? uredjaji.FirstOrDefault(u => u.Podrazumevani);
        var uredjaj = uredjaji.FirstOrDefault(u => u.Naziv == slusalice)
                      ?? uredjaji.FirstOrDefault(u => u.Broj != glavni?.Broj);
        if (uredjaj == null)
            return Rec.T("Za preslušavanje treba drugi izlazni uređaj.");

        var (ukljucen, bas, srednji, visoki) = _obrada.Preslusavanje;
        if (!_preslusavanje.Pusti(pesma.Putanja, uredjaj.Broj, ukljucen, bas, srednji, visoki))
            return Rec.T("Preslušavanje na uređaju „{0}“ nije uspelo.", uredjaj.Naziv);

        PreslusaNaslov = $"{pesma.Izvodjac} - {pesma.Naslov}";
        PreslusaVreme = "";
        return null;
    }

    /// <summary>
    /// Listens to a file or an address beside the programme: never through the mixer, so it cannot go on air.
    /// With one output it waits until nothing plays.
    /// </summary>
    public async void PreslusajAdresu(string adresa, string naslov)
    {
        var uredjaji = StvarniUredjaji();
        var glavni = uredjaji.FirstOrDefault(u => u.Broj == _zvuk.Uredjaj) ?? uredjaji.FirstOrDefault(u => u.Podrazumevani);
        var uredjaj = uredjaji.FirstOrDefault(u => u.Naziv == _podesavanja.Slusalice)
                      ?? uredjaji.FirstOrDefault(u => u.Broj != glavni?.Broj)
                      ?? (Svira ? null : glavni ?? uredjaji.FirstOrDefault());
        if (uredjaj == null || (Svira && uredjaj.Broj == glavni?.Broj))
        {
            Poruka?.Invoke(Rec.T("Dok muzika svira, za slušanje sa strane treba drugi izlaz (slušalice)."));
            return;
        }
        PreslusaNaslov = naslov;
        PreslusaVreme = Rec.T("Povezivanje…");
        PreslusaPozicija = 0;
        PreslusaPauza = false;
        bool uspelo = adresa.Contains("://")
            ? await _preslusavanje.PustiAdresu(adresa, uredjaj.Broj)
            : _preslusavanje.Pusti(adresa, uredjaj.Broj);
        if (!uspelo)
        {
            PreslusaNaslov = null;
            Poruka?.Invoke(Rec.T("Preslušavanje na uređaju „{0}“ nije uspelo.", uredjaj.Naziv));
        }
    }

    [RelayCommand]
    public void ZaustaviPreslusavanje()
    {
        _preslusavanje.Zaustavi();
        PreslusaNaslov = null;
    }

    // ---- emitovanje (stream) ----

    private static readonly Brush SivaEmitovanja = new SolidColorBrush(Color.FromRgb(0x9A, 0xA1, 0xA7));
    private static readonly Brush ZelenaEmitovanja = new SolidColorBrush(Color.FromRgb(0x3F, 0xB2, 0x7F));
    private static readonly Brush ZutaEmitovanja = new SolidColorBrush(Color.FromRgb(0xE8, 0xB3, 0x3A));
    private static readonly Brush CrvenaEmitovanja = new SolidColorBrush(Color.FromRgb(0xD9, 0x4A, 0x3A));

    /// <summary>True once the connection was up, so a drop reads differently from a first failure.</summary>
    private bool _bioNaEtru;

    private static readonly Brush PovrsinaEmitovanja = new SolidColorBrush(Color.FromRgb(0x22, 0x22, 0x2B));
    private static readonly Brush IvicaMira = new SolidColorBrush(Color.FromRgb(0x2E, 0x2E, 0x39));

    [ObservableProperty] private string _statusEmitovanja = Rec.T("Nije povezan");
    [ObservableProperty] private Brush _bojaEmitovanja = SivaEmitovanja;
    [ObservableProperty] private Brush _pozadinaEmitovanja = PovrsinaEmitovanja;
    [ObservableProperty] private Brush _ivicaEmitovanja = IvicaMira;
    [ObservableProperty] private bool _emitovanjeUToku;
    [ObservableProperty] private bool _povezanNaServer;

    /// <summary>„Uključi emitovanje“ until the user turns it on, then „Prekini emitovanje“.</summary>
    public string NaslovEmitovanja => _stream.Zeljeno ? Rec.T("Prekini emitovanje") : Rec.T("Uključi emitovanje");

    /// <summary>Always visible next to the connection: where the stream would go.</summary>
    private ProfilEmitovanja? _profilProbe;
    public ProfilEmitovanja? ProfilZaSlusanje => _stream.Zeljeno && _profilProbe != null ? _profilProbe : _podesavanja.AktivniProfil;

    public string OznakaCilja => ProfilZaSlusanje is { } profil
        ? profil.Id == ProfilEmitovanja.LokalniId ? Rec.T(profil.Naziv) : profil.Naziv
        : Rec.T("Izaberi kanal");

    internal void OsveziJezik()
    {
        OsveziJezikStudija();
        OnPropertyChanged(nameof(OznakaCilja));
        OnPropertyChanged(nameof(NaslovEmitovanja));
        OnPropertyChanged(nameof(OpisEmitovanja));
        StatusEmitovanja = Rec.T(StatusEmitovanja);
        OsveziSledi();
    }

    public Brush BojaCilja => ProfilZaSlusanje?.Id == ProfilEmitovanja.LokalniId ? SivaEmitovanja : ZutaEmitovanja;

    /// <summary>Settings were saved: the target may have changed. A connection to the old one is closed.</summary>
    public void PosleIzmenePodesavanja(bool ciljPromenjen)
    {
        if (MonitorMikrofona && _monitorIzlaz != _podesavanja.Slusalice)
        {
            _zvuk.IskljuciMonitorMikrofona();
            OsveziStanjeMikrofona();
        }
        if (ciljPromenjen && _stream.Zeljeno)
        {
            SacuvajOporavakEmitovanja(null);
            _stream.Prekini();
            _bioNaEtru = false;
            Poruka?.Invoke(Rec.T("Promenjeno je kuda se emituje, pa je veza prekinuta. Uključi emitovanje ponovo."));
        }
        OnPropertyChanged(nameof(OznakaCilja));
        OnPropertyChanged(nameof(BojaCilja));
        OsveziEmitovanje();
    }

    /// <summary>Tooltip: the server it goes to, and why it is not there when something is wrong.</summary>
    public string OpisEmitovanja
    {
        get
        {
            var probno = $" ({OznakaCilja})";
            if (_stream.Stanje == StreamStanje.Iskljucen)
                return _stream.Poruka ?? (_stream.Adresa.Length > 0
                    ? $"Emitovanje je isključeno ({_stream.Adresa}{probno})"
                    : Rec.T("Emitovanje je isključeno") + probno);
            return _stream.Stanje == StreamStanje.Greska || _stream.CekaZvuk
                ? $"{_stream.Adresa}{probno}: {_stream.Poruka}"
                : $"Povezan na {_stream.Adresa}{probno}";
        }
    }

    partial void OnEmitovanjeUTokuChanged(bool value) => OnPropertyChanged(nameof(NaslovEmitovanja));

    /// <summary>The local test server: fixed, it never reaches the internet.</summary>

    /// <summary>
    /// „Pošalji test ton": 30 seconds of a quiet 1 kHz tone as „Bronxamp - test ton", to hear and see on the server
    /// that sound and title arrive. Only while nothing plays, since it takes the player's place.
    /// </summary>
    public async Task<(bool Uspelo, string Poruka)> PosaljiTestTon(ProfilEmitovanja profil)
    {
        if (!Stoji) return (false, Rec.T("Prvo zaustavi muziku: test ton se pušta umesto nje."));
        if (_stream.Zeljeno) return (false, Rec.T("Test veze je dostupan kada je emitovanje isključeno."));
        if (profil.GreskaVeze() is { } greska) return (false, Rec.T(greska));

        var putanja = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "bronxamp-test-ton.wav");
        NapisiTon(putanja, 30, 1000, 0.125);
        var pesma = DanStrana.Privremena(new FajlDana(putanja, "Bronxamp", Rec.T("test ton"), 30), Rec.T("Test ton"));
        Red.Postavi([pesma], 0, Rec.T("Test ton"));

        await PustiTekucu();
        _profilProbe = profil;
        if (!PoveziStream(profil))
        {
            string poruka = _stream.Poruka ?? Rec.T("Veza nije uspela.");
            _stream.Prekini();
            _profilProbe = null;
            _zvuk.Zaustavi();
            OsveziStanje();
            return (false, poruka);
        }

        // A connection opened just for the tone is closed again once the tone is over.
        _ = Task.Delay(TimeSpan.FromSeconds(33)).ContinueWith(_ => _ui.BeginInvoke(() =>
            {
                if (ReferenceEquals(_profilProbe, profil) && _stream.Zeljeno)
                {
                    _stream.Prekini();
                    OsveziEmitovanje();
                }
            }));
        return (true, Rec.T("Test ton ide na server 30 sekundi, sa naslovom „Bronxamp - test ton“. Poslušaj ga na stranici stanice."));
    }

    /// <summary>A 16-bit stereo WAV of a sine at the given level (0.125 is about −18 dBFS).</summary>
    internal static void NapisiTon(string putanja, int sekundi, double hz, double jacina)
    {
        const int frekvencija = 44100;
        int sempala = frekvencija * sekundi;
        using var w = new System.IO.BinaryWriter(System.IO.File.Create(putanja));
        int bajtova = sempala * 4;
        w.Write("RIFF"u8.ToArray()); w.Write(36 + bajtova); w.Write("WAVE"u8.ToArray());
        w.Write("fmt "u8.ToArray()); w.Write(16); w.Write((short)1); w.Write((short)2);
        w.Write(frekvencija); w.Write(frekvencija * 4); w.Write((short)4); w.Write((short)16);
        w.Write("data"u8.ToArray()); w.Write(bajtova);
        for (int i = 0; i < sempala; i++)
        {
            // Short fades at both ends, so the tone does not click.
            double omotnica = Math.Min(1, Math.Min(i, sempala - i) / (0.05 * frekvencija));
            short v = (short)(jacina * omotnica * short.MaxValue * Math.Sin(2 * Math.PI * hz * i / frekvencija));
            w.Write(v); w.Write(v);
        }
    }

    /// <param name="uPozadini">The connection opens off the window's thread; the bar shows how it goes.</param>
    private bool PoveziStream(ProfilEmitovanja profil, bool uPozadini = false)
    {
        bool ok = _stream.Povezi(profil.Server, profil.Port, profil.Mount, profil.Korisnik,
            Sistem.Zastita.Desifruj(profil.Lozinka), profil.Kbps, ImePrograma, profil.Hz, profil.Protokol, profil.StreamId, uPozadini);
        if (ok && Tekuca is { } pesma) _stream.NaslovPesme(pesma.Izvodjac, pesma.Naslov);
        OsveziEmitovanje();
        return ok;
    }

    private static OporavakEmitovanja TrenutniOporavakEmitovanja(ProfilEmitovanja profil) =>
        new(DateTime.Today, profil.Id, profil.Server, profil.Port, profil.Mount, profil.Korisnik, profil.Protokol, profil.StreamId);

    private void SacuvajOporavakEmitovanja(OporavakEmitovanja? oporavak, bool iRezervu = false)
    {
        if (_podesavanja.StreamOporavak == oporavak && !iRezervu) return;
        _podesavanja.StreamOporavak = oporavak;
        _podesavanja.Sacuvaj(iRezervu);
    }

    /// <param name="datumPrograma">Date of the programme that runs, or null. A night show belongs to the evening
    /// before, so after midnight a cast turned on that evening still comes back.</param>
    public void NastaviEmitovanje(DateTime? datumPrograma)
    {
        if (_podesavanja.StreamOporavak is not { } oporavak || _stream.Zeljeno) return;
        if (datumPrograma is { } program && _podesavanja.AktivniProfil is { } profil && profil.GreskaVeze() == null
            && (oporavak.Datum == DateTime.Today || oporavak.Datum == program)
            && oporavak == TrenutniOporavakEmitovanja(profil) with { Datum = oporavak.Datum })
            PoveziStream(profil, uPozadini: true);
        else
            SacuvajOporavakEmitovanja(null);
    }

    /// <summary>The name of the chosen channel, if it has everything a connection needs.</summary>
    public string? SpremanKanal => _podesavanja.AktivniProfil is { } p && p.GreskaVeze() == null ? Rec.T(p.Naziv) : null;

    /// <summary>The day starts on a later date and should go on air when it does.</summary>
    public bool EmitujKadKreneDan
    {
        get => _podesavanja.EmitujKadKreneDan;
        set
        {
            if (_podesavanja.EmitujKadKreneDan == value) return;
            _podesavanja.EmitujKadKreneDan = value;
            _podesavanja.Sacuvaj();
        }
    }

    internal void EmitujAkoJeDogovoreno()
    {
        if (!EmitujKadKreneDan) return;
        EmitujKadKreneDan = false;
        if (!_stream.Zeljeno) UkljuciEmitovanje();
    }

    [RelayCommand]
    private void UkljuciEmitovanje()
    {
        if (_stream.Zeljeno)
        {
            EmitujKadKreneDan = false;
            SacuvajOporavakEmitovanja(null, iRezervu: true);
            _stream.Prekini();
            _bioNaEtru = false;
            OsveziEmitovanje();
            return;
        }
        if (_podesavanja.AktivniProfil is not { } profil)
        {
            Poruka?.Invoke(Rec.T("Izaberi kanal"));
            return;
        }
        if (profil.GreskaVeze() is { } greska)
        {
            Poruka?.Invoke(Rec.T(greska));
            return;
        }
        _bioNaEtru = false;   // a fresh turn-on: a drop is reported only once it has really been on air
        SacuvajOporavakEmitovanja(TrenutniOporavakEmitovanja(profil));
        if (!PoveziStream(profil, uPozadini: true))
            Poruka?.Invoke(_stream.Poruka ?? "Emitovanje nije uspelo.");
    }

    /// <summary>„Test veze" in Settings: connect, report, and disconnect straight away.</summary>
    public (bool Uspelo, string Poruka) TestirajEmitovanje(ProfilEmitovanja profil)
    {
        if (_stream.Zeljeno)
            return (false, Rec.T("Test veze je dostupan kada je emitovanje isključeno."));

        if (profil.GreskaVeze() is { } greska) return (false, Rec.T(greska));
        return TestirajStanicu(profil);
    }

    public async Task<string> TestirajLokalnoEmitovanje()
    {
        if (_stream.Zeljeno)
            return Rec.T("Test veze je dostupan kada je emitovanje isključeno.");

        var profil = ProfilEmitovanja.Lokalni();
        using var klijent = new System.Net.Sockets.TcpClient();
        using var rok = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        try
        {
            await klijent.ConnectAsync(profil.Server, profil.Port, rok.Token);
        }
        catch (Exception ex) when (ex is System.Net.Sockets.SocketException or OperationCanceledException)
        {
            return Rec.T("Na 127.0.0.1:8000 nema dostupnog probnog servera. Ako ne koristiš lokalni Icecast, ovaj korak možeš da preskočiš.");
        }

        if (_stream.Zeljeno)
            return Rec.T("Test veze je dostupan kada je emitovanje isključeno.");

        var (uspeo, poruka) = TestirajStanicu(profil);
        if (uspeo) return poruka;
        Dnevnik.Upisi($"Proba lokalnog Icecasta: {poruka}");
        return Rec.T("Port je dostupan, ali proba emitovanja nije uspela. Proveri da li je na njemu Icecast i da li prihvata probnu vezu za /test.mp3.");
    }

    private (bool Uspelo, string Poruka) TestirajStanicu(ProfilEmitovanja profil)
    {
        var greska = _stream.TestirajVezu(profil.Server, profil.Port, profil.Mount, profil.Korisnik,
            Sistem.Zastita.Desifruj(profil.Lozinka), profil.Kbps, ImePrograma, profil.Hz, profil.Protokol, profil.StreamId);
        return greska == ManagedBass.Errors.OK
            ? (true, Rec.T("Veza sa serverom je uspostavljena."))
            : (false, Rec.T("Veza nije uspela: {0}", greska));
    }

    public void PodesiObraduZvuka(ObradaZvuka obrada)
    {
        var prethodna = _obrada;
        Volatile.Write(ref _obrada, obrada);
        if (prethodna.Glavni != obrada.Glavni) _zvuk.PodesiEkvilajzer(obrada.Glavni);
        if (prethodna.Preslusavanje != obrada.Preslusavanje) _preslusavanje.PostaviEkvilajzer(obrada.Preslusavanje);
        if (prethodna.Limiter != obrada.Limiter)
        {
            _zvuk.PodesiLimiter(obrada.Limiter);
            OnPropertyChanged(nameof(MasterLimiter));
        }
        if ((prethodna.Normalizuj, prethodna.CiljLufs, prethodna.PragDb) != (obrada.Normalizuj, obrada.CiljLufs, obrada.PragDb))
            _zvuk.OsveziPojacanja();
    }

    internal void PostaviKrajNocnogPrograma(DateTime? kraj) => _stream.PostaviKrajNocnogPrograma(kraj);
    /// <summary>The day says whether something follows soon, so a short silence does not drop the connection.</summary>
    internal void CuvajVezuUPauzi(bool cuvaj) => _stream.CuvajUPauzi = cuvaj;
    internal void ZavrsiNocniProgram() => _stream.ZavrsiNocniProgram();

    private void OsveziEmitovanje()
    {
        if (_stream.Ponoc) SacuvajOporavakEmitovanja(null);
        if (!_stream.Zeljeno) _profilProbe = null;
        OnPropertyChanged(nameof(OznakaCilja));
        OnPropertyChanged(nameof(BojaCilja));
        EmitovanjeUToku = _stream.Zeljeno;
        PovezanNaServer = _stream.Stanje == StreamStanje.NaEtru;
        if (_stream.Stanje == StreamStanje.NaEtru) _bioNaEtru = true;
        var prekidOd = _stream.PrekidOd;

        switch (_stream.Stanje)
        {
            case StreamStanje.NaEtru:
                StatusEmitovanja = Rec.T("Povezan na server");
                BojaEmitovanja = ZelenaEmitovanja;
                if (Tekuca is { } pesma) _stream.NaslovPesme(pesma.Izvodjac, pesma.Naslov);
                break;
            case StreamStanje.Povezuje:
                if (prekidOd is { } pocetak && !_stream.CekaZvuk)
                {
                    StatusEmitovanja = Rec.T("Prekid od {0} — povezivanje…", pocetak.ToLocalTime().ToString("HH:mm:ss"));
                    BojaEmitovanja = ZutaEmitovanja;
                }
                else if (_stream.CekaZvuk)
                {
                    StatusEmitovanja = Rec.T("Čeka muziku");
                    BojaEmitovanja = SivaEmitovanja;
                }
                else
                {
                    StatusEmitovanja = Rec.T("Povezivanje…");
                    BojaEmitovanja = ZutaEmitovanja;
                }
                break;
            case StreamStanje.Greska:
                StatusEmitovanja = prekidOd is { } prethodni
                    ? Rec.T("Prekid od {0} — vraćam se…", prethodni.ToLocalTime().ToString("HH:mm:ss"))
                    : _bioNaEtru ? Rec.T("Veza pukla — vraćam se…") : Rec.T("Nije se povezao…");
                BojaEmitovanja = CrvenaEmitovanja;
                break;
            default:
                StatusEmitovanja = _stream.Poruka == StreamEmisija.PorukaKrajPrograma ? Rec.T("Program je završen")
                    : _stream.Ponoc ? Rec.T("Prekinuto u ponoć") : Rec.T("Nije povezan");
                BojaEmitovanja = SivaEmitovanja;
                break;
        }

        OnPropertyChanged(nameof(NaslovEmitovanja));
        OnPropertyChanged(nameof(OpisEmitovanja));
        ObuciEmitovanje(_stream.Stanje == StreamStanje.Iskljucen ? null : BojaEmitovanja);
    }

    /// <summary>Paints the little bar in the status row: plain while off, tinted by the state while it is on.</summary>
    private void ObuciEmitovanje(Brush? boja)
    {
        if (boja is not SolidColorBrush cetka)
        {
            PozadinaEmitovanja = PovrsinaEmitovanja;
            IvicaEmitovanja = IvicaMira;
            return;
        }
        var c = cetka.Color;
        PozadinaEmitovanja = new SolidColorBrush(Color.FromArgb(0x24, c.R, c.G, c.B));
        IvicaEmitovanja = new SolidColorBrush(Color.FromArgb(0x70, c.R, c.G, c.B));
    }

    public void Dispose()
    {
        _sat.Stop();
        // After a Windows restart the day goes on, and so does the broadcast.
        if (!App.SistemSeGasi) _podesavanja.StreamOporavak = null;
        _preslusavanje.Dispose();
        _stream.Dispose();
        _zvuk.Dispose();
        ZvukPlejer.Ugasi();
    }
}
