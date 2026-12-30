using ManagedBass;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Testovi")]

namespace Bronxamp.Zvuk;

/// <summary>Studio's three-channel PCM mixer. The record callback only copies live input into bounded buffers;
/// the mixer callback combines it with music ahead of the existing master limiter and encoder.</summary>
internal sealed class StudioMikser : IDisposable
{
    private readonly DSPProcedure _obrada;
    private readonly DSPProcedure _zvucnici;
    // The music of the block being mixed, without the microphone, for the speakers.
    private float[] _bezMikrofona = [];
    private int _duzinaBezMikrofona;
    private readonly DSPProcedure _metar;
    private readonly RecordProcedure _snimanje;
    private readonly StreamProcedure _monitor;
    private readonly object _brava = new();
    private float[] _red = [], _redMonitora = [];
    private int _citanje, _velicina, _citanjeMonitora, _velicinaMonitora;
    private int _frekvencija, _ulaz, _izlazMonitora, _ulazniUredjaj = -1;
    private int _kanaliUlaza = 1;
    /// <summary>For tests: the input is otherwise set when a recording device is opened.</summary>
    internal int KanaliUlaza { set => _kanaliUlaza = value; }
    private bool _nasUredjaj;
    private volatile bool _prima, _prati;
    private volatile float _muzika = 1, _mikrofon = 1, _master = 1;
    private volatile bool _talkover;
    private float _otvoren = 1;
    private int _zadrzi;
    private float _napad, _otpust;
    private volatile float _zadrska = KratkaZadrska;
    private double _muzikaL, _muzikaR, _micL, _masterL, _masterR;

    public StudioMikser()
    {
        _obrada = Obradi;
        _zvucnici = SkloniMikrofon;
        _metar = IzmeriMaster;
        _snimanje = Primi;
        _monitor = PustiMonitor;
    }

    private float[]? _jingl;
    private int _mestoJingla;

    /// <summary>A jingle played by hand over whatever is on: stereo samples at the mixer's rate. Null stops it.</summary>
    public void PustiJingl(float[]? semplovi)
    {
        lock (_brava)
        {
            _jingl = semplovi;
            _mestoJingla = 0;
        }
    }

    /// <summary>Seconds of the jingle still to play; 0 when none is playing.</summary>
    public double OstaloJingla
    {
        get
        {
            lock (_brava) return _jingl == null || _frekvencija <= 0 ? 0 : Math.Max(0, _jingl.Length - _mestoJingla) / (2.0 * _frekvencija);
        }
    }

    public float JacinaMuzike { get => _muzika; set => _muzika = Math.Clamp(value, 0, 1); }
    public float JacinaMikrofona { get => _mikrofon; set => _mikrofon = Math.Clamp(value, 0, 2); }
    public float JacinaMastera { get => _master; set => _master = Math.Clamp(value, 0, 1); }
    public bool Talkover { get => _talkover; set => _talkover = value; }

    public const float KratkaZadrska = 1f / 3, DugaZadrska = 2f;
    /// <summary>How long the music stays down after the last word, in seconds. Longer while the microphone is
    /// latched on, so it does not come back up between sentences.</summary>
    public float Zadrska { get => _zadrska; set => _zadrska = value; }
    public bool Mikrofon => Volatile.Read(ref _ulaz) != 0;
    /// <summary>For tests: mix the fed input as a microphone, without a recording device.</summary>
    internal bool Proba { get; set; }
    public bool Monitor => Volatile.Read(ref _izlazMonitora) != 0;
    public double MuzikaL => Volatile.Read(ref _muzikaL);
    public double MuzikaR => Volatile.Read(ref _muzikaR);
    public double MikrofonNivo => Mikrofon ? Volatile.Read(ref _micL) : 0;
    public double MasterL => Volatile.Read(ref _masterL);
    public double MasterR => Volatile.Read(ref _masterR);

    private const int EncodePriority = 0x10300;

    public bool Postavi(int mikser, int frekvencija)
    {
        PodesiFormat(frekvencija);
        // The encoder taps the mixer at priority -1000, set here so it cannot differ. What runs after that is
        // heard on this computer only: there the microphone is taken out, or the speakers would feed it back.
        Bass.Configure((Configuration)EncodePriority, -1000);
        return Bass.ChannelSetDSP(mikser, _obrada, IntPtr.Zero, 3) != 0 &&
               Bass.ChannelSetDSP(mikser, _zvucnici, IntPtr.Zero, -10000) != 0 &&
               Bass.ChannelSetDSP(mikser, _metar, IntPtr.Zero, 0) != 0;
    }

    internal void PodesiFormat(int frekvencija)
    {
        _frekvencija = frekvencija;
        _red = new float[Math.Max(1, frekvencija / 4)];
        _redMonitora = new float[_red.Length];
        _napad = (float)Math.Exp(-1.0 / (frekvencija * 0.045));
        _otpust = (float)Math.Exp(-1.0 / (frekvencija * 0.35));
    }

    public bool PokreniMikrofon(int uredjaj)
    {
        if (Mikrofon) return true;
        if (_frekvencija <= 0) return false;
        _nasUredjaj = Bass.RecordInit(uredjaj);
        if (!_nasUredjaj && Bass.LastError != Errors.Already) return false;
        if (!_nasUredjaj) Bass.CurrentRecordingDevice = uredjaj;
        _ulazniUredjaj = Bass.CurrentRecordingDevice;
        // Both channels are asked for first. A mono request gives only the left one, and on an audio
        // interface the microphone is often plugged into the second input: the programme then heard silence.
        _kanaliUlaza = 2;
        lock (_brava) _citanje = _velicina = 0;
        _prima = true;
        int handle = Bass.RecordStart(_frekvencija, 2, BassFlags.Float, _snimanje, IntPtr.Zero);
        if (handle == 0)
        {
            _kanaliUlaza = 1;
            handle = Bass.RecordStart(_frekvencija, 1, BassFlags.Float, _snimanje, IntPtr.Zero);
        }
        if (handle == 0)
        {
            ZaustaviMikrofon();
            return false;
        }
        Volatile.Write(ref _ulaz, handle);
        return true;
    }

    public bool ProveriMikrofon() => Proba || Mikrofon && Bass.ChannelIsActive(Volatile.Read(ref _ulaz)) == PlaybackState.Playing;

    public void ZaustaviMikrofon()
    {
        _prima = false;
        ZaustaviMonitor();
        int ulaz = Interlocked.Exchange(ref _ulaz, 0);
        if (ulaz != 0) Bass.ChannelStop(ulaz);
        if (_nasUredjaj && _ulazniUredjaj >= 0)
        {
            Bass.CurrentRecordingDevice = _ulazniUredjaj;
            Bass.RecordFree();
        }
        _nasUredjaj = false;
        _ulazniUredjaj = -1;
        lock (_brava) _citanje = _velicina = 0;
        Volatile.Write(ref _micL, 0);
    }

    public bool PokreniMonitor(int uredjaj)
    {
        if (!Mikrofon || uredjaj <= 0) return false;
        if (Monitor) return true;
        int prethodni = Bass.CurrentDevice;
        try
        {
            if (!Bass.Init(uredjaj, 44100, DeviceInitFlags.Default, IntPtr.Zero, IntPtr.Zero) && Bass.LastError != Errors.Already)
                return false;
            Bass.CurrentDevice = uredjaj;
            lock (_brava) _citanjeMonitora = _velicinaMonitora = 0;
            int kanal = Bass.CreateStream(_frekvencija, 1, BassFlags.Float, _monitor, IntPtr.Zero);
            if (kanal == 0) return false;
            Volatile.Write(ref _izlazMonitora, kanal);
            _prati = true;
            if (Bass.ChannelPlay(kanal)) return true;
            ZaustaviMonitor();
            return false;
        }
        finally
        {
            Bass.CurrentDevice = prethodni;
        }
    }

    public void ZaustaviMonitor()
    {
        _prati = false;
        int kanal = Interlocked.Exchange(ref _izlazMonitora, 0);
        if (kanal != 0) Bass.StreamFree(kanal);
        lock (_brava) _citanjeMonitora = _velicinaMonitora = 0;
    }

    private static void Dodaj(float[] red, ref int citanje, ref int velicina, float sempl)
    {
        // Drop the oldest captured sample rather than accumulate latency if the input clock runs faster.
        if (velicina == red.Length)
        {
            citanje = (citanje + 1) % red.Length;
            velicina--;
        }
        red[(citanje + velicina) % red.Length] = sempl;
        velicina++;
    }

    private static float Uzmi(float[] red, ref int citanje, ref int velicina)
    {
        if (velicina == 0) return 0;
        float vrednost = red[citanje];
        citanje = (citanje + 1) % red.Length;
        velicina--;
        return vrednost;
    }

    private unsafe bool Primi(int kanal, IntPtr bafer, int bajtova, IntPtr korisnik)
    {
        if (!_prima) return false;
        var semplovi = new ReadOnlySpan<float>(bafer.ToPointer(), bajtova / sizeof(float));
        lock (_brava)
        {
            if (!_prima) return false;
            DodajUlaz(semplovi);
        }
        return true;
    }

    // The caller serializes input with the mixer's PCM callback.
    internal void DodajUlaz(ReadOnlySpan<float> semplovi)
    {
        // A channel with nothing on it (20 dB under the other) is left out, so one microphone keeps its level.
        float levo = 1, desno = 0;
        if (_kanaliUlaza == 2)
        {
            float vrhL = 0, vrhD = 0;
            for (int i = 0; i + 1 < semplovi.Length; i += 2)
            {
                vrhL = Math.Max(vrhL, Math.Abs(semplovi[i]));
                vrhD = Math.Max(vrhD, Math.Abs(semplovi[i + 1]));
            }
            levo = vrhD < vrhL / 10 ? 1 : vrhL < vrhD / 10 ? 0 : 0.5f;
            desno = 1 - levo;
        }
        for (int i = 0; i + _kanaliUlaza <= semplovi.Length; i += _kanaliUlaza)
        {
            float sempl = _kanaliUlaza == 1 ? semplovi[i] : semplovi[i] * levo + semplovi[i + 1] * desno;
            Dodaj(_red, ref _citanje, ref _velicina, sempl);
            if (_prati) Dodaj(_redMonitora, ref _citanjeMonitora, ref _velicinaMonitora, sempl);
        }
    }

    private unsafe int PustiMonitor(int kanal, IntPtr bafer, int bajtova, IntPtr korisnik)
    {
        var semplovi = new Span<float>(bafer.ToPointer(), bajtova / sizeof(float));
        float jacina = _mikrofon;
        lock (_brava)
        {
            for (int i = 0; i < semplovi.Length; i++)
                semplovi[i] = _prati ? Math.Clamp(Uzmi(_redMonitora, ref _citanjeMonitora, ref _velicinaMonitora) * jacina, -1f, 1f) : 0;
        }
        return bajtova;
    }

    private unsafe void Obradi(int efekat, int kanal, IntPtr bafer, int bajtova, IntPtr korisnik)
    {
        var semplovi = new Span<float>(bafer.ToPointer(), bajtova / sizeof(float));
        ObradiSemplove(semplovi, Mikrofon || Proba);
    }

    internal void ObradiSemplove(Span<float> semplovi, bool ukljucen)
    {
        float muzika = _muzika, mikrofon = _mikrofon, master = _master;
        float vrhL = 0, vrhR = 0, vrhMic = 0;
        bool talkover = _talkover && ukljucen;
        float duck = _otvoren;
        int zadrzi = _zadrzi;
        if (ukljucen && _bezMikrofona.Length < semplovi.Length) _bezMikrofona = new float[semplovi.Length];
        _duzinaBezMikrofona = ukljucen ? semplovi.Length : 0;
        lock (_brava)
        {
            for (int i = 0; i + 1 < semplovi.Length; i += 2)
            {
                float mic = ukljucen ? Uzmi(_red, ref _citanje, ref _velicina) * mikrofon : 0;
                if (talkover && Math.Abs(mic) >= 0.025f) zadrzi = (int)(_frekvencija * _zadrska);
                else if (zadrzi > 0) zadrzi--;
                float jinglL = 0, jinglD = 0;
                bool jingl = _jingl != null && _mestoJingla + 1 < _jingl.Length;
                if (jingl)
                {
                    jinglL = _jingl![_mestoJingla];
                    jinglD = _jingl[_mestoJingla + 1];
                    _mestoJingla += 2;
                }
                float cilj = jingl || talkover && zadrzi > 0 ? 0.178f : 1f;  // −15 dB with a smooth attack and release
                duck = cilj + (duck - cilj) * (cilj < duck ? _napad : _otpust);
                // The jingle is not ducked and goes to the speakers too: the person who started it has to hear it.
                float levo = semplovi[i] * muzika * duck + jinglL, desno = semplovi[i + 1] * muzika * duck + jinglD;
                vrhL = Math.Max(vrhL, Math.Abs(levo));
                vrhR = Math.Max(vrhR, Math.Abs(desno));
                vrhMic = Math.Max(vrhMic, Math.Abs(mic));
                if (ukljucen)
                {
                    _bezMikrofona[i] = Math.Clamp(levo * master, -1f, 1f);
                    _bezMikrofona[i + 1] = Math.Clamp(desno * master, -1f, 1f);
                }
                semplovi[i] = (levo + mic) * master;
                semplovi[i + 1] = (desno + mic) * master;
            }
        }
        _otvoren = duck;
        _zadrzi = zadrzi;
        float pad = (float)Math.Exp(-semplovi.Length / (2.0 * _frekvencija * 0.18));
        Volatile.Write(ref _muzikaL, Math.Clamp(Math.Max(vrhL, MuzikaL * pad), 0, 1));
        Volatile.Write(ref _muzikaR, Math.Clamp(Math.Max(vrhR, MuzikaR * pad), 0, 1));
        Volatile.Write(ref _micL, ukljucen ? Math.Clamp(Math.Max(vrhMic, Volatile.Read(ref _micL) * pad), 0, 1) : 0);
    }

    private unsafe void SkloniMikrofon(int efekat, int kanal, IntPtr bafer, int bajtova, IntPtr korisnik)
    {
        var semplovi = new Span<float>(bafer.ToPointer(), bajtova / sizeof(float));
        if (_duzinaBezMikrofona == semplovi.Length) _bezMikrofona.AsSpan(0, semplovi.Length).CopyTo(semplovi);
        _duzinaBezMikrofona = 0;
    }

    private unsafe void IzmeriMaster(int efekat, int kanal, IntPtr bafer, int bajtova, IntPtr korisnik)
    {
        var semplovi = new ReadOnlySpan<float>(bafer.ToPointer(), bajtova / sizeof(float));
        float levo = 0, desno = 0;
        for (int i = 0; i + 1 < semplovi.Length; i += 2)
        {
            levo = Math.Max(levo, Math.Abs(semplovi[i]));
            desno = Math.Max(desno, Math.Abs(semplovi[i + 1]));
        }
        float pad = (float)Math.Exp(-semplovi.Length / (2.0 * _frekvencija * 0.18));
        Volatile.Write(ref _masterL, Math.Clamp(Math.Max(levo, MasterL * pad), 0, 1));
        Volatile.Write(ref _masterR, Math.Clamp(Math.Max(desno, MasterR * pad), 0, 1));
    }

    public void Dispose() => ZaustaviMikrofon();
}
