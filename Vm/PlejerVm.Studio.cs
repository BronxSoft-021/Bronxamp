using Bronxamp.Prikaz;
using Bronxamp.Zvuk;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Bronxamp.Vm;

public sealed partial class PlejerVm
{
    private bool _studioBezZvuka;
    private bool _osvezavaMikrofone;
    private bool _poslednjiMikrofon;
    private bool _poslednjiMonitor;
    private string? _monitorIzlaz;
    private string? _greskaMikrofona;
    private bool _studioAktivan;
    private readonly PritisakMikrofona _pritisak = new();
    private readonly System.Diagnostics.Stopwatch _satMikrofona = new();

    /// <summary>After this long the button starts to blink: a reminder, the program never closes the microphone.</summary>
    public static readonly TimeSpan DugoUkljucen = TimeSpan.FromMinutes(5);

    [ObservableProperty] private string _vremeMikrofona = "";
    [ObservableProperty] private bool _mikrofonDugo;

    [ObservableProperty] private IReadOnlyList<IzlazniUredjaj> _mikrofoni = [];
    [ObservableProperty] private IzlazniUredjaj? _izabranMikrofon;
    [ObservableProperty] private bool _mixerOtvoren;
    [ObservableProperty] private double _jacinaMuzike = 1;
    [ObservableProperty] private double _jacinaMikrofona = 0.5;
    [ObservableProperty] private double _jacinaMastera = 1;
    [ObservableProperty] private bool _talkover = true;
    [ObservableProperty] private double _nivoMuzikeL;
    [ObservableProperty] private double _nivoMuzikeR;
    [ObservableProperty] private double _nivoMikrofonaL;
    [ObservableProperty] private double _nivoMikrofonaR;
    [ObservableProperty] private double _nivoMasteraL;
    [ObservableProperty] private double _nivoMasteraR;

    public bool MikrofonUkljucen => _zvuk.MikrofonUkljucen;
    public bool StudioSignalAktivan => _zvuk.ImaZvukaZaEmitovanje;
    public string MikrofonDugme => MikrofonUkljucen ? "MIC ON" : "MIC OFF";
    public string MikrofonStatus => _greskaMikrofona ?? Rec.T(MikrofonUkljucen ? "Mikrofon je uključen." : "Mikrofon je isključen.");
    public string MikrofonOpis => MikrofonStatus + " " + Rec.T("Klik uključuje i isključuje. F9 drži dok govoriš, ili ga pritisni kratko.");
    public bool MonitorMikrofona => _zvuk.MonitorMikrofona;
    public bool MozeMonitorMikrofona => MikrofonUkljucen;
    public string MonitorMikrofonaDugme => Rec.T(MonitorMikrofona ? "Isključi monitor" : "Uključi monitor");

    public bool MasterLimiter
    {
        get => _obrada.Limiter;
        set
        {
            if (_obrada.Limiter == value) return;
            _podesavanja.Limiter = value;
            PodesiObraduZvuka(_obrada with { Limiter = value });
            _podesavanja.Sacuvaj();
        }
    }

    private void PokreniStudio(bool bezZvuka)
    {
        _studioBezZvuka = bezZvuka;
        MixerOtvoren = _podesavanja.MixerOtvoren;
        // A muted channel is never carried into a new run: the next day must not start in silence.
        JacinaMuzike = BezTisine(_podesavanja.JacinaMuzike);
        JacinaMikrofona = Ogranici(_podesavanja.JacinaMikrofona, 2);
        JacinaMastera = BezTisine(_podesavanja.JacinaMastera);
        Talkover = _podesavanja.Talkover;
        PrimeniKanale();
        OsveziMikrofone();
    }

    /// <summary>The faders are on screen only in the Console theme. Without them the channels play at full level and
    /// talkover is on, so nothing the user cannot see shapes what goes on air.</summary>
    public void PostaviStudio(bool aktivan)
    {
        if (_studioAktivan == aktivan) return;
        _studioAktivan = aktivan;
        PrimeniKanale();
    }

    private void PrimeniKanale()
    {
        _zvuk.JacinaMuzike = _studioAktivan ? (float)JacinaMuzike : 1;
        _zvuk.JacinaMastera = _studioAktivan ? (float)JacinaMastera : 1;
        _zvuk.JacinaMikrofona = (float)(_studioAktivan || JacinaMikrofona > 0 ? JacinaMikrofona : 0.5);
        _zvuk.Talkover = !_studioAktivan || Talkover;
    }

    private static double BezTisine(double v) => Ogranici(v, 1) is > 0 and var jacina ? jacina : 1;

    private static double Ogranici(double v, double max) => double.IsFinite(v) ? Math.Clamp(v, 0, max) : 1;

    partial void OnMixerOtvorenChanged(bool value) => _podesavanja.MixerOtvoren = value;
    partial void OnJacinaMuzikeChanged(double value)
    {
        _podesavanja.JacinaMuzike = Ogranici(value, 1);
        PrimeniKanale();
    }

    partial void OnJacinaMikrofonaChanged(double value)
    {
        _podesavanja.JacinaMikrofona = Ogranici(value, 2);
        PrimeniKanale();
    }

    partial void OnJacinaMasteraChanged(double value)
    {
        _podesavanja.JacinaMastera = Ogranici(value, 1);
        PrimeniKanale();
    }

    partial void OnTalkoverChanged(bool value)
    {
        _podesavanja.Talkover = value;
        PrimeniKanale();
    }
    partial void OnSviraChanged(bool value) => OnPropertyChanged(nameof(StudioSignalAktivan));

    [RelayCommand]
    private void OsveziMikrofone()
    {
        string? naziv = IzabranMikrofon?.Naziv ?? _podesavanja.Mikrofon;
        var spisak = ZvukPlejer.Mikrofoni();
        _osvezavaMikrofone = true;
        try
        {
            Mikrofoni = spisak;
            IzabranMikrofon = naziv == null
                ? spisak.FirstOrDefault(d => d.Podrazumevani) ?? spisak.FirstOrDefault()
                : spisak.FirstOrDefault(d => d.Naziv == naziv);
        }
        finally { _osvezavaMikrofone = false; }
    }

    partial void OnIzabranMikrofonChanged(IzlazniUredjaj? value)
    {
        if (_osvezavaMikrofone) return;
        if (MikrofonUkljucen) UgasiMikrofon();
        if (value != null) _podesavanja.Mikrofon = value.Naziv;
        _greskaMikrofona = null;
        OsveziStanjeMikrofona();
    }

    /// <summary>F9 went down.</summary>
    /// <param name="kada">When it happened, by the clock of input events. Opening a recording device can hold
    /// the program for longer than a click lasts, so the time the event is handled says nothing.</param>
    public void MikrofonPritisnut(int? kada = null)
    {
        if (!_pritisak.Pritisni(MikrofonUkljucen, TimeSpan.FromMilliseconds(kada ?? Environment.TickCount))) return;
        UkljuciMikrofonSada();
    }

    /// <summary>F9 came up.</summary>
    public void MikrofonPusten(int? kada = null)
    {
        if (!_pritisak.Pritisnut) return;
        if (_pritisak.Pusti(TimeSpan.FromMilliseconds(kada ?? Environment.TickCount)))
        {
            if (MikrofonUkljucen) UgasiMikrofon();
        }
        else _zvuk.ZadrskaTalkovera = StudioMikser.DugaZadrska;
    }

    /// <summary>For screen tests: an open microphone without a recording device.</summary>
    internal void ProbniMikrofon()
    {
        _zvuk.DodajUlazMikrofona([]);
        _zvuk.PokreniMikserZaMikrofon();
        OsveziStanjeMikrofona();
    }

    /// <summary>Picked in Settings.</summary>
    public void IzaberiMikrofon(string? naziv)
    {
        if (naziv == null || naziv == IzabranMikrofon?.Naziv) return;
        _podesavanja.Mikrofon = naziv;
        IzabranMikrofon = Mikrofoni.FirstOrDefault(d => d.Naziv == naziv);
    }

    [RelayCommand]
    private void MikrofonKomanda()
    {
        if (MikrofonUkljucen)
        {
            UgasiMikrofon();
            return;
        }
        UkljuciMikrofonSada();
        if (MikrofonUkljucen) _zvuk.ZadrskaTalkovera = StudioMikser.DugaZadrska;
    }

    private void UkljuciMikrofonSada()
    {
        if (IzabranMikrofon is not { } uredjaj)
        {
            PrikaziGreskuMikrofona("Izaberi mikrofon.");
            return;
        }
        // Recording device numbers may change after a USB device is plugged in or removed.
        if (!ZvukPlejer.Mikrofoni().Any(d => d.Broj == uredjaj.Broj && d.Naziv == uredjaj.Naziv))
        {
            OsveziMikrofone();
            PrikaziGreskuMikrofona("Mikrofon nije dostupan.");
            return;
        }
        if (_studioBezZvuka || !_zvuk.UkljuciMikrofon(uredjaj.Broj))
        {
            PrikaziGreskuMikrofona("Mikrofon nije dostupan.");
            return;
        }

        _podesavanja.Mikrofon = uredjaj.Naziv;
        _greskaMikrofona = null;
        _zvuk.ZadrskaTalkovera = StudioMikser.KratkaZadrska;
        DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Rec.T("Mikrofon je uključen: {0}", uredjaj.Naziv));
        OsveziStanjeMikrofona();
        // With broadcasting on, the connection opens a moment later, now that there is something to send.
        if (!PovezanNaServer && !EmitovanjeUToku) Poruka?.Invoke(Rec.T("Mikrofon je uključen, a program nije povezan na server: slušaoci te ne čuju."));
    }

    private void UgasiMikrofon()
    {
        _zvuk.IskljuciMikrofon();
        _greskaMikrofona = null;
        DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Rec.T("Mikrofon je isključen."));
        OsveziStanjeMikrofona();
    }

    private void PrikaziGreskuMikrofona(string kljuc)
    {
        _greskaMikrofona = Rec.T(kljuc);
        Poruka?.Invoke(_greskaMikrofona);
        DnevnikRada.Upisi(VrstaZapisaRada.Greska, _greskaMikrofona);
        OnPropertyChanged(nameof(MikrofonStatus));
    }

    [RelayCommand]
    private void MonitorMikrofonaKomanda()
    {
        if (MonitorMikrofona)
        {
            _zvuk.IskljuciMonitorMikrofona();
            DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Rec.T("Monitor mikrofona je isključen."));
        }
        else if (MikrofonUkljucen)
        {
            var uredjaj = StvarniUredjaji().FirstOrDefault(d => d.Naziv == _podesavanja.Slusalice);
            if (uredjaj == null || uredjaj.Broj == _zvuk.Uredjaj)
            {
                Poruka?.Invoke(Rec.T("Za monitor mikrofona izaberi zaseban izlaz za slušalice u Podešavanja → Zvuk."));
                return;
            }
            if (!_zvuk.UkljuciMonitorMikrofona(uredjaj.Broj))
            {
                Poruka?.Invoke(Rec.T("Monitor mikrofona nije dostupan."));
                return;
            }
            _monitorIzlaz = uredjaj.Naziv;
            DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Rec.T("Monitor mikrofona je uključen."));
        }
        OsveziStanjeMikrofona();
    }

    private void OsveziStanjeMikrofona()
    {
        _poslednjiMikrofon = MikrofonUkljucen;
        _poslednjiMonitor = MonitorMikrofona;
        OnPropertyChanged(nameof(MikrofonUkljucen));
        OnPropertyChanged(nameof(StudioSignalAktivan));
        OnPropertyChanged(nameof(MikrofonDugme));
        OnPropertyChanged(nameof(MikrofonStatus));
        OnPropertyChanged(nameof(MikrofonOpis));
        if (!MikrofonUkljucen) _satMikrofona.Reset();
        else if (!_satMikrofona.IsRunning) _satMikrofona.Restart();
        OsveziVremeMikrofona();
        OnPropertyChanged(nameof(MonitorMikrofona));
        OnPropertyChanged(nameof(MonitorMikrofonaDugme));
        OnPropertyChanged(nameof(MozeMonitorMikrofona));
    }

    private void OsveziVremeMikrofona()
    {
        var t = _satMikrofona.Elapsed;
        VremeMikrofona = MikrofonUkljucen ? $"{(int)t.TotalMinutes}:{t.Seconds:00}" : "";
        MikrofonDugo = MikrofonUkljucen && t >= DugoUkljucen;
    }

    private void OsveziStudio()
    {
        OsveziVremeMikrofona();
        OsveziPaletu();
        if (_poslednjiMikrofon && !_zvuk.ProveriMikrofon())
            PrikaziGreskuMikrofona("Mikrofon je isključen jer je uređaj nedostupan.");
        if (_poslednjiMikrofon != MikrofonUkljucen || _poslednjiMonitor != MonitorMikrofona)
            OsveziStanjeMikrofona();

        NivoMuzikeL = _zvuk.NivoMuzikeL;
        NivoMuzikeR = _zvuk.NivoMuzikeR;
        NivoMikrofonaL = _zvuk.NivoMikrofonaL;
        NivoMikrofonaR = _zvuk.NivoMikrofonaR;
        NivoMasteraL = _zvuk.NivoMasteraL;
        NivoMasteraR = _zvuk.NivoMasteraR;
    }

    private void OsveziJezikStudija()
    {
        _greskaMikrofona = null;
        OsveziStanjeMikrofona();
    }
}
