﻿using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using Bronxamp.Podaci;
using Bronxamp.Prikaz;
using Bronxamp.Sistem;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Bronxamp.Vm;

public enum TabDana { Priprema, Dan, Jinglovi }
public sealed record ProblemFajlaDana(DanRed Red, string Opis);

public enum PrikazDana { Sve, Pesme, Zadato }

public sealed record OstatakRed(string Vreme, string Naziv);

// The drop-down lists show ToString in their closed state.
public sealed record IzborDana(DateTime Datum, string Naziv)
{
    public override string ToString() => Naziv;
}

public sealed record IzborFajla(string? Putanja, string Naziv)
{
    public override string ToString() => Naziv;
}

/// <summary>
/// A folder of songs without a time (it fills the day in order), or a file at the top of the schedule folder that
/// is not the hit. Typing a time makes it a block or a show at that time.
/// </summary>
public sealed partial class PlejlistaRed(string putanja, Action izmenjeno, Action<PlejlistaRed> dobiloVreme) : ObservableObject
{
    public string Folder { get; } = putanja;
    public string Naziv { get; } = File.Exists(putanja) ? Path.GetFileNameWithoutExtension(putanja) : Path.GetFileName(putanja);
    public int Pesama { get; } = File.Exists(putanja) ? 1 : IzvorDana.Fajlovi(putanja).Count;

    [ObservableProperty] private string _opis = "";
    [ObservableProperty] private bool _ukljucena = true;
    [ObservableProperty] private string _vreme = "";

    /// <summary>The end, about (11:00 is the hit at 10:59:45). It goes along when the row becomes a block.</summary>
    [ObservableProperty] private string _kraj = "";

    partial void OnUkljucenaChanged(bool value) => izmenjeno();

    partial void OnVremeChanged(string value)
    {
        if (DanStrana.ProcitajVreme(value) != null) dobiloVreme(this);
    }
}

public sealed partial class EmisijaRed(string naziv, string izvor) : ObservableObject
{
    public string Naziv { get; } = naziv;

    /// <summary>A file, or a folder of songs.</summary>
    public string Izvor { get; } = izvor;

    /// <summary>A folder is a block of songs that takes jingles and the hit. A single file is not touched.</summary>
    public bool JeFolder { get; } = Directory.Exists(izvor);
    public bool VezanaZaDatum { get; init; }
    public bool Rucna { get; init; }
    public List<string>? IzabraniFajlovi { get; init; }
    public bool JeBlok => JeFolder && !Cela;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(JeBlok)), NotifyPropertyChangedFor(nameof(VrstaOpis))]
    private bool _cela;

    partial void OnCelaChanged(bool value)
    {
        OsveziKraj();
        Izmenjeno?.Invoke();
    }

    /// <summary>The time was in the folder's name, so nobody typed it.</summary>
    public bool VremeIzImena { get; init; }

    public Action? Izmenjeno { get; set; }

    [ObservableProperty] private string _vreme = "";
    public string? RucniJingl { get; set; }
    public Action<EmisijaRed, IzborFajla>? PromenaJingla { get; set; }
    [ObservableProperty] private IzborFajla? _jingl;
    [ObservableProperty] private string _opis = "";

    /// <summary>
    /// The end of a block, as typed. Empty means two hours after the start, which is one slot between two hits
    /// of the day. A show in one file has no box: its end is its length.
    /// </summary>
    [ObservableProperty] private string _kraj = "";

    /// <summary>The end that applies when nothing is typed: start + 2 h for a block, start + length for a show.</summary>
    [ObservableProperty] private string _krajOpis = "";

    /// <summary>Seconds; known for a show in one file once it has been read.</summary>
    public double Trajanje { get; set; }

    public string VrstaOpis => Rec.T(JeBlok ? "blok" : "emisija");

    public static readonly TimeSpan PodrazumevanoTraje = TimeSpan.FromHours(2);

    /// <summary>The end of a block for the day: typed, or two hours after the start; after midnight it runs past 24:00.</summary>
    public TimeSpan? KrajBloka()
    {
        if (!JeBlok || DanStrana.ProcitajVreme(Vreme) is not { } pocetak) return null;
        var kraj = DanStrana.ProcitajVreme(Kraj) ?? pocetak + PodrazumevanoTraje;
        return kraj <= pocetak ? kraj + TimeSpan.FromDays(1) : kraj;
    }

    public void OsveziKraj()
    {
        var pocetak = DanStrana.ProcitajVreme(Vreme);
        KrajOpis = pocetak == null ? ""
            : JeBlok ? (pocetak.Value + PodrazumevanoTraje).ToString(@"hh\:mm")
            : Trajanje > 0 ? (pocetak.Value + TimeSpan.FromSeconds(Trajanje)).ToString(@"hh\:mm") : "";
    }

    partial void OnVremeChanged(string value)
    {
        OsveziKraj();
        // Half a time ("20:", "2") is not worth building a day for; the whole one is.
        if (DanStrana.ProcitajVreme(value) != null) Izmenjeno?.Invoke();
    }

    partial void OnKrajChanged(string value)
    {
        if (value.Length == 0 || DanStrana.ProcitajVreme(value) != null) Izmenjeno?.Invoke();
    }

    partial void OnJinglChanged(IzborFajla? value)
    {
        if (value != null) PromenaJingla?.Invoke(this, value);
        Izmenjeno?.Invoke();
    }
}

/// <summary>One line of the day by the hours. A click opens its songs.</summary>
public sealed partial class BlokDana(string vreme, string naziv, VrstaDela vrsta, string opis) : ObservableObject
{
    public string Vreme { get; } = vreme;
    public string Naziv { get; } = naziv;
    public VrstaDela Vrsta { get; } = vrsta;
    public string Opis { get; } = opis;
    public bool JeHit => Vrsta is VrstaDela.Hit or VrstaDela.Pocetak;
    public bool JeEmisija => Vrsta == VrstaDela.Emisija && Naziv != Rec.T(PodelaDana.ZavrsnaSpica);

    /// <summary>The last line of the day: nothing to open there.</summary>
    public bool JeKraj { get; init; }

    public string? Upozorenje { get; init; }
    public bool ImaUpozorenje => Upozorenje != null;
    public string? Visak { get; init; }
    public IReadOnlyList<DanRed> Stavke { get; init; } = [];
    public IReadOnlyList<string> Izostavljene { get; init; } = [];
    public bool ImaIzostavljenih => Izostavljene.Count > 0;

    [ObservableProperty] private bool _otvoren;
}

public sealed record TerminPregleda(string Naziv, DateTime? Zadato, DateTime Pocetak, DateTime Kraj,
    DateTime Granica, DanRed? Poslednji, bool MozeDopuna)
{
    public double Rupa => Math.Max(0, (Granica - Kraj).TotalSeconds);
}

public sealed partial class JinglRed(string putanja, VrstaJingla vrsta, Action<JinglRed> izmenjeno) : ObservableObject
{
    public string Putanja { get; } = putanja;
    public string Naziv { get; } = Path.GetFileNameWithoutExtension(putanja);

    [ObservableProperty] private VrstaJingla _vrsta = vrsta;

    partial void OnVrstaChanged(VrstaJingla value) => izmenjeno(this);
}

/// <summary>One line of the light: a note can be confirmed with OK, a shortage goes away only when it is filled.</summary>
public sealed record StavkaSemafora(string Tekst, bool JeNapomena, string Kljuc);

/// <summary>A hole in the working schedule, shown as its own row so a jingle or a song can be dropped on it.</summary>
public sealed class RupaRed(DanRed? prethodni, DanRed? sledeci, DateTime od, double sekundi, DateTime doKad, string staje, string? folder)
{
    public DanRed? Prethodni { get; } = prethodni;
    /// <summary>The row after the hole; null when the hole runs to the end of the day.</summary>
    public DanRed? Sledeci { get; } = sledeci;
    public string? Folder { get; } = folder;
    public bool ImaFolder => Folder != null;
    public string DodajIzFoldera => Folder == null ? "" : Rec.T("Dodaj pesme iz „{0}“", Path.GetFileName(Path.TrimEndingDirectorySeparator(Folder)));
    public double Sekundi { get; } = sekundi;
    public bool JeRupa => true;
    public string RedniBroj => "";
    public string Pocetak { get; } = od.ToString("HH:mm:ss");
    public string Ceo { get; } = Rec.T("— fali {0} do {1} —", Vreme.Kratko(sekundi), doKad.ToString("HH:mm"))
        + (staje.Length > 0 ? "   " + Rec.T("staje: {0}", staje) : "");
    public string VrstaNaziv => Rec.T("fali");
    public string Trajanje { get; } = Vreme.Kratko(sekundi);
    public bool Gotova => false;
    public bool Istaknuta => false;
    public bool JeJingl => false;
    public bool Tekuca => false;
}

public sealed partial class DanRed(StavkaDana stavka) : ObservableObject
{
    public StavkaDana Stavka { get; } = stavka;
    public bool JeRupa => false;

    public string Izvodjac => Stavka.Fajl.Izvodjac;
    public string Naslov => Stavka.Fajl.Naslov;
    public string Ceo => Izvodjac.Length > 0 ? $"{Izvodjac} - {Naslov}" : Naslov;
    public string Trajanje => Vreme.Kratko(Stavka.Fajl.Trajanje);
    public string Zadato => Stavka.Zadato?.ToString("HH:mm:ss") ?? "";
    public VrstaStavke Vrsta => Stavka.Vrsta;
    public string VrstaNaziv => Rec.T(DanStrana.NazivVrste(Stavka.Vrsta));
    public bool Istaknuta => Stavka.Vrsta is VrstaStavke.HitDana or VrstaStavke.Emisija or VrstaStavke.Spica or VrstaStavke.ZavrsnaSpica;
    public bool JeJingl => Stavka.Vrsta is VrstaStavke.Jingl or VrstaStavke.JinglHit or VrstaStavke.JinglEmisije;

    internal void OsveziJezik() => OnPropertyChanged(nameof(VrstaNaziv));

    [ObservableProperty] private string _pocetak = "";
    [ObservableProperty] private int _redniBroj;
    [ObservableProperty] private string _odstupanje = "";
    [ObservableProperty] private bool _vanGranice;
    [ObservableProperty] private bool _tekuca;
    [ObservableProperty] private bool _gotova;
    [ObservableProperty] private string _kraj = "";
    [ObservableProperty] private string _segment = "";
    [ObservableProperty] private string _jacina = "";
    [ObservableProperty] private string _pustano = "";

    public void Osvezi(double tolerancija)
    {
        Pocetak = Stavka.Pocetak.ToString("HH:mm:ss");
        Kraj = Stavka.Pocetak.AddSeconds(Stavka.Fajl.Trajanje).ToString("HH:mm:ss");
        if (Stavka.Zadato is not { } zadato)
        {
            Odstupanje = "";
            VanGranice = false;
            return;
        }

        double sekundi = Math.Round((Stavka.Pocetak - zadato).TotalSeconds);
        var t = TimeSpan.FromSeconds(Math.Abs(sekundi));
        Odstupanje = $"{(sekundi < 0 ? "-" : "+")}{(int)t.TotalMinutes:00}:{t.Seconds:00}";
        VanGranice = Math.Abs(sekundi) > (Stavka.Okvirno ? TokDana.PragOdstupanjaEmisije : tolerancija);
    }
}

/// <summary>"Sastavi dan": the people say what goes on air, the program builds the day and plays it by the clock.</summary>
public sealed partial class DanStrana : Strana
{
    private const int PrviTermin = 11;
    private const int PoslednjiTermin = 23;
    private static readonly TimeSpan PocetakPrograma = SlaganjeDana.PocetakPrograma;

    private readonly PlejerVm _plejer;
    public PlejerVm Plejer => _plejer;
    private readonly Podesavanja _podesavanja;
    private readonly DispatcherTimer _sat;
    private readonly ConcurrentDictionary<string, (long Izmenjeno, FajlDana Fajl)> _procitano = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<Pesma, StavkaDana> _uRedu = [];
    private readonly Dictionary<StavkaDana, Pesma> _pesmeDana = [];
    private readonly BudanRacunar _budan = new();

    private bool _vracaPocetak;
    private SlozenDan? _dan;
    private int _tekuca = -1;
    private double _pomakPocetkaReda;
    private StavkaDana? _poslednjaURedu;
    private DateTime _pustenoU;

    /// <summary>Tests run a day on their own clock.</summary>
    public Func<DateTime> Sada { get; set; } = () => DateTime.Now;

    /// <summary>Asks whether to stop the running day. The view shows the question.</summary>
    public Func<bool>? PitajPrekid { get; set; }

    /// <summary>The day is about to start with the broadcast off. Gets the channel: true turns it on, false goes
    /// without it, null gives up on the start.</summary>
    public Func<string, bool?>? PitajEmitovanje { get; set; }

    public event Action<string>? Poruka;

    public ObservableCollection<IzborDana> Datumi { get; } = [];
    public ObservableCollection<IzborFajla> Hitovi { get; } = [];
    public ObservableCollection<PlejlistaRed> Plejliste { get; } = [];

    /// <summary>Files at the top of the schedule folder besides the hit: usually a show in one file, waiting for its time.</summary>
    public ObservableCollection<PlejlistaRed> OstaliFajlovi { get; } = [];
    public ObservableCollection<EmisijaRed> Emisije { get; } = [];
    public ObservableCollection<IzborFajla> JingloviEmisija { get; } = [];
    public ObservableCollection<IzborFajla> SviJinglovi { get; } = [];
    public ObservableCollection<IzborFajla> ZavrsneSpice { get; } = [];
    public ObservableCollection<JinglRed> Jinglovi { get; } = [];
    public ObservableCollection<DanRed> Stavke { get; } = [];
    public ObservableCollection<string> Problemi { get; } = [];

    /// <summary>What the light lists: the problems not yet confirmed, each with its own OK.</summary>
    public ObservableCollection<StavkaSemafora> SemaforStavke { get; } = [];

    /// <summary>The working schedule next to the sources: the rows of the day with the holes between them.</summary>
    public ObservableCollection<object> RadneStavke { get; } = [];

    /// <summary>The cue on the headphones stopped (ended or was stopped), so a ■ goes back to ▶.</summary>
    public event Action? PreslusavanjeStalo;
    public ObservableCollection<ProblemFajlaDana> ProblemiFajlova { get; } = [];
    public ObservableCollection<OstatakRed> Ostatak { get; } = [];
    public ObservableCollection<BlokDana> Blokovi { get; } = [];

    /// <summary>The list on screen follows the song that is playing.</summary>
    public event Action<DanRed>? TekucaPromenjena;

    private static readonly Brush BojaMirna = Zamrznuto(0x2B, 0x2B, 0x33);
    private static readonly Brush BojaCeka = Zamrznuto(0x6B, 0x52, 0x14);
    private static readonly Brush BojaTraje = Zamrznuto(0x7A, 0x4A, 0x12);

    private static Brush Zamrznuto(byte r, byte g, byte b)
    {
        var cetka = new SolidColorBrush(Color.FromRgb(r, g, b));
        cetka.Freeze();
        return cetka;
    }

    public Brush BojaStanja => Aktivan ? BojaTraje : Ceka ? BojaCeka : BojaMirna;
    public string NatpisStanja => Aktivan ? Rec.T("Dan svira") : Ceka ? Rec.T("Čeka") : Rec.T("Dan nije pokrenut");
    public bool DanTraje => Aktivan || Ceka;
    // NaTekucu confirms the first item from the actual programme queue.
    public bool DanPoceo => DanTraje && _tekuca >= 0;
    public DateTime? NajavaPocetka => DanTraje && !DanPoceo ? _dan?.Stavke.FirstOrDefault()?.Pocetak : null;

    /// <summary>The date of the running programme; after midnight it is still the previous evening.</summary>
    public DateTime? DatumPrograma => DanTraje ? _dan?.Pocetak.Date : null;

    /// <summary>The right panel shows the day while it runs, and a built day while nothing else is queued.</summary>
    public bool PrikaziOstatak => DanTraje || (Ostatak.Count > 0 && !_plejer.ImaRed);

    public void NaPromenuReda() => OnPropertyChanged(nameof(PrikaziOstatak));

    public static IReadOnlyList<VrstaJingla> VrsteJinglova { get; } = Enum.GetValues<VrstaJingla>();

    [ObservableProperty] private TabDana _tab;
    [ObservableProperty] private IzborDana? _izabranDan;
    [ObservableProperty] private IzborFajla? _izabranHit;
    [ObservableProperty] private IzborFajla? _spica;
    [ObservableProperty] private IzborFajla? _spicaKraj;
    [ObservableProperty] private string _folderSema = "";
    [ObservableProperty] private string _folderJinglovi = "";
    [ObservableProperty] private string _tolerancijaTekst = "";
    [ObservableProperty] private bool _radi;
    [ObservableProperty] private bool _aktivan;
    [ObservableProperty] private bool _ceka;
    [ObservableProperty] private string _stanje = Rec.T("Dan nije složen.");
    [ObservableProperty] private string _opisDana = "";
    [ObservableProperty] private string _opisJinglova = "";
    [ObservableProperty] private string _opisStanja = "";
    [ObservableProperty] private string? _karticaZadato;
    [ObservableProperty] private string _karticaZadatoVreme = "";
    [ObservableProperty] private string _krajPrograma = "00:00:00";
    [ObservableProperty] private PrikazDana _prikaz;
    [ObservableProperty] private bool _naprednoOtvoreno;

    /// <summary>"ok", "paznja" or "prazno": the colour of the light on top of the page.</summary>
    [ObservableProperty] private string _semafor = "prazno";
    [ObservableProperty] private string? _rezultatProvereFajlova;
    [ObservableProperty] private string _naslovSemafora = Rec.T("Dan još nije složen.");

    /// <summary>The hit was found by the program, not picked by the people.</summary>
    [ObservableProperty] private bool _hitNadjenSam;

    private readonly DispatcherTimer _odlozenoSlaganje;
    private bool _tiho;
    private bool _josJednom;

    [ObservableProperty] private bool _radniRasporedOtvoren;

    public bool NaPripremi => Tab == TabDana.Priprema;
    public bool NaDanu => Tab == TabDana.Dan;
    public bool NaJinglovima => Tab == TabDana.Jinglovi;

    /// <summary>The jingles were opened from Build the day, so a button leads back there.</summary>
    [ObservableProperty] private bool _jingloviIzPripreme;

    /// <summary>Notes confirmed with OK, by day and text; a note whose text changes comes back on its own.</summary>
    private readonly HashSet<string> _potvrdjeno = [];
    private readonly HashSet<string> _napomene = [];

    [RelayCommand]
    private void NazadNaPripremu()
    {
        JingloviIzPripreme = false;
        Tab = TabDana.Priprema;
    }

    [RelayCommand]
    private void PotvrdiStavku(StavkaSemafora? stavka)
    {
        if (stavka is not { JeNapomena: true }) return;
        _potvrdjeno.Add(stavka.Kljuc);
        OsveziSemafor();
    }

    private string KljucProblema(string tekst) => (_dan?.Pocetak.Date ?? IzabranDan?.Datum)?.ToString("yyyy-MM-dd") + "|" + tekst;
    public bool MozeIzmena => !Aktivan && !Ceka;
    public bool MozePokretanje => _dan != null && !Aktivan && !Ceka;
    public bool MozeZaustavljanje => Aktivan || Ceka;
    public bool MozeNazad => IzabranDan != null && Datumi.IndexOf(IzabranDan) > 0;
    public bool MozeNapred => IzabranDan != null && Datumi.IndexOf(IzabranDan) < Datumi.Count - 1;

    [RelayCommand]
    private void PrethodniDan()
    {
        if (MozeNazad) IzabranDan = Datumi[Datumi.IndexOf(IzabranDan!) - 1];
    }

    [RelayCommand]
    private void SledeciDan()
    {
        if (MozeNapred) IzabranDan = Datumi[Datumi.IndexOf(IzabranDan!) + 1];
    }

    partial void OnPrikazChanged(PrikazDana value) => CollectionViewSource.GetDefaultView(Stavke).Refresh();

    public bool SakrijOdsvirano
    {
        get => _podesavanja.SakrijOdsvirano;
        set
        {
            _podesavanja.SakrijOdsvirano = value;
            _podesavanja.Sacuvaj();
            CollectionViewSource.GetDefaultView(Stavke).Refresh();
        }
    }

    public bool ZbijeniRedovi
    {
        get => _podesavanja.ZbijeniRedovi;
        set
        {
            _podesavanja.ZbijeniRedovi = value;
            _podesavanja.Sacuvaj();
            OnPropertyChanged();
        }
    }

    private bool ProdjeFilter(object o) => o is not DanRed r || !(SakrijOdsvirano && r.Gotova) && Prikaz switch
    {
        PrikazDana.Pesme => r.Vrsta is VrstaStavke.Pesma or VrstaStavke.HitDana or VrstaStavke.Emisija,
        PrikazDana.Zadato => r.Stavka.Zadato != null,
        _ => true,
    };

    partial void OnTabChanged(TabDana value)
    {
        OsveziNaslov();
        if (!NaPripremi) RadniRasporedOtvoren = false;
        if (!NaJinglovima) JingloviIzPripreme = false;
        OnPropertyChanged(nameof(NaPripremi));
        OnPropertyChanged(nameof(NaDanu));
        OnPropertyChanged(nameof(NaJinglovima));
    }

    private void OsveziNaslov() => Naslov = Rec.T(Tab switch
    {
        TabDana.Dan => "U etru",
        TabDana.Jinglovi => "Jinglovi",
        _ => "Sastavi dan",
    });

    internal void OsveziJezik()
    {
        OsveziNaslov();
        OnPropertyChanged(nameof(NatpisStanja));
        Stanje = Rec.T(Stanje);
        if (RezultatProvereFajlova != null) RezultatProvereFajlova = Rec.T(RezultatProvereFajlova);
        foreach (var red in Stavke) red.OsveziJezik();
        OsveziKolone();
        OsveziOpisDana();
    }

    partial void OnAktivanChanged(bool value) => OsveziDugmad();

    partial void OnRadiChanged(bool value)
    {
        if (_dan == null) OsveziSemafor();
    }

    partial void OnCekaChanged(bool value) => OsveziDugmad();

    private void OsveziDugmad()
    {
        OnPropertyChanged(nameof(BojaStanja));
        OnPropertyChanged(nameof(NatpisStanja));
        OnPropertyChanged(nameof(DanTraje));
        OnPropertyChanged(nameof(PrikaziOstatak));
        OnPropertyChanged(nameof(MozeIzmena));
        OnPropertyChanged(nameof(MozePokretanje));
        OnPropertyChanged(nameof(MozeZaustavljanje));
    }

    public DanStrana(PlejerVm plejer, Podesavanja podesavanja, Dispatcher ui)
    {
        _plejer = plejer;
        _plejer.PrelazDana = (pesma, sledeca) => _dan != null && _uRedu.TryGetValue(pesma, out var a) && _uRedu.TryGetValue(sledeca, out var b)
            ? TokDana.Preklop(a, b, _dan.Prelaz) : 0;
        _podesavanja = podesavanja;
        _plejer.StatusPrograma = StatusPrograma;
        Naslov = Rec.T("Sastavi dan");
        CollectionViewSource.GetDefaultView(Stavke).Filter = ProdjeFilter;
        _folderSema = podesavanja.FolderSema;
        _folderJinglovi = podesavanja.FolderJinglovi;
        _tolerancijaTekst = podesavanja.Tolerancija.ToString("0");

        _plejer.Poruka += p =>
        {
            if (Aktivan) UpisiUDnevnik($"GREŠKA  {p}");
        };
        _plejer.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PlejerVm.PreslusaNaslov) && _plejer.PreslusaNaslov == null) PreslusavanjeStalo?.Invoke();
        };

        _sat = new DispatcherTimer(DispatcherPriority.Background, ui) { Interval = TimeSpan.FromMilliseconds(200) };
        _sat.Tick += (_, _) => Otkucaj();

        // The day builds itself a moment after the last change, so there is no "build" button to forget.
        _odlozenoSlaganje = new DispatcherTimer(DispatcherPriority.Background, ui) { Interval = TimeSpan.FromMilliseconds(700) };
        _odlozenoSlaganje.Tick += (_, _) =>
        {
            _odlozenoSlaganje.Stop();
            _ = Slozi();
        };
    }

    /// <summary>The jingles or the day changed, so there may be files whose loudness was never measured.</summary>
    public event Action? FajloviPromenjeni;

    /// <summary>
    /// The jingles, and the songs and jingles of the day on screen. Shows and news are left out: they keep the
    /// loudness they were recorded with.
    /// </summary>
    public List<string> FajloviZaMerenje() =>
        Jinglovi.Where(j => j.Vrsta != VrstaJingla.NeKoristi).Select(j => j.Putanja)
            .Concat(_dan?.Stavke.Where(s => s.Vrsta is not (VrstaStavke.Emisija or VrstaStavke.Vesti)).Select(s => s.Fajl.Putanja) ?? [])
            .ToList();

    /// <summary>Something the people changed: build the day again, once things settle.</summary>
    private void Izmenjeno()
    {
        if (_tiho || !MozeIzmena) return;
        // Closing or switching dates need not wait for the delayed build to finish.
        if (IzabranDan is { } dan && dan.Datum == _listZa) ZapamtiList(dan.Datum);
        _odlozenoSlaganje.Stop();
        _odlozenoSlaganje.Start();
    }

    public static TimeSpan? ProcitajVreme(string tekst)
    {
        var m = System.Text.RegularExpressions.Regex.Match(tekst.Trim(), @"^(\d{1,2})(?:[:.](\d{2})|h)$");
        if (!m.Success) return null;
        int sati = int.Parse(m.Groups[1].Value), minuta = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 0;
        return sati <= 23 && minuta <= 59 ? new TimeSpan(sati, minuta, 0) : null;
    }

    public static string NazivVrste(VrstaStavke v) => v switch
    {
        VrstaStavke.Pesma => "Pesma",
        VrstaStavke.Jingl => "Jingl",
        VrstaStavke.JinglHit => "Jingl hita",
        VrstaStavke.HitDana => "HIT DANA",
        VrstaStavke.Spica => "Špica",
        VrstaStavke.ZavrsnaSpica => PodelaDana.ZavrsnaSpica,
        VrstaStavke.JinglEmisije => "Jingl emisije",
        _ => "Emisija",
    };

    public static string NazivVrste(VrstaJingla v) => v switch
    {
        VrstaJingla.Opsti => "Nasumičan",
        VrstaJingla.HitDana => "Hit dana",
        VrstaJingla.Spica => "Špica",
        VrstaJingla.Emisija => "Emisija",
        VrstaJingla.Retko => "Ručno",
        _ => "Ne koristi se",
    };

    // ---- preparing ----

    /// <summary>Reads the folders again. They change outside the program, so this runs every time the page opens.</summary>
    public void Osvezi()
    {
        try
        {
            Procitaj();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Dnevnik.Greska("Čitanje foldera dana", ex);
            Stanje = Rec.T("Folder sa šemom ili jinglovima nije dostupan.");
        }
    }

    private void Procitaj()
    {
        _tiho = true;
        try
        {
            var danas = Sada().Date;
            if (Datumi.Count < 2 || Datumi[1].Datum != danas)
            {
                var aktivniDatum = DanTraje ? _dan?.Pocetak.Date : null;
                Datumi.Clear();
                for (int i = -1; i < 14; i++)
                {
                    var d = danas.AddDays(i);
                    Datumi.Add(new IzborDana(d, Rec.T("{0} {1:dd.MM.yyyy.}", Rec.Dan((int)d.DayOfWeek), d)));
                }
                IzabranDan = Datumi.FirstOrDefault(d => d.Datum == aktivniDatum) ?? Datumi[1];
            }

            OsveziJinglove();
            OsveziSemu();
        }
        finally
        {
            _tiho = false;
        }

        // A day already built (maybe changed by hand) stays as it is; otherwise it is built right away.
        if (_dan == null && MozeIzmena) Izmenjeno();
    }

    private DateTime? _listZa;

    private void ZapamtiList(DateTime datum)
    {
        foreach (var stari in _podesavanja.ListPoDanu.Keys.Where(k => string.CompareOrdinal(k, KljucDana(Sada().Date.AddDays(-1))) < 0).ToList())
            _podesavanja.ListPoDanu.Remove(stari);
        _podesavanja.ListPoDanu[KljucDana(datum)] = new ZapamcenList(IzabranHit?.Putanja,
            Plejliste.Where(p => !p.Ukljucena).Select(p => p.Folder).ToList(),
            [], Emisije.Where(e => e.Rucna)
                .Select(e => new TerminKalendaraZaDan(e.Naziv, e.Izvor, e.Vreme, e.Kraj, e.Cela, Jingl: e.RucniJingl)).ToList());
    }

    private void OsveziSemu()
    {
        bool pre = _tiho;
        _tiho = true;
        try { UcitajSemu(); }
        finally { _tiho = pre; }
    }

    private void UcitajSemu()
    {
        var bioHit = IzabranHit?.Putanja;
        Hitovi.Clear();
        var bile = Plejliste.ToDictionary(p => p.Folder, p => p.Ukljucena, StringComparer.OrdinalIgnoreCase);

        // On coming to a day that was prepared before, what was chosen then wins over what is on screen now.
        if (IzabranDan is { } izabran && izabran.Datum != _listZa)
        {
            _listZa = izabran.Datum;
            bioHit = null;
            bile.Clear();
            if (_podesavanja.ListPoDanu.GetValueOrDefault(KljucDana(izabran.Datum)) is { } list)
            {
                bioHit = list.Hit;
                bile = list.Iskljucene.ToDictionary(p => p, _ => false, StringComparer.OrdinalIgnoreCase);
                foreach (var termin in list.Rucno ?? []) DodajRedTermina(termin, rucna: true);
                // Earlier settings stored external paths only.
                foreach (var izvor in list.Dodato.Where(p => (File.Exists(p) || Directory.Exists(p)) && Emisije.All(e => e.Izvor != p)))
                    DodajEmisiju(izvor);
            }
        }
        Plejliste.Clear();
        if (!Directory.Exists(FolderSema))
        {
            VratiHit(bioHit);
            Stanje = Rec.T("Folder „{0}“ nije dostupan.", FolderSema);
            return;
        }

        // A previous day's remembered time is a suggested value, not a recurring booking.
        foreach (var f in IzvorDana.Fajlovi(FolderSema).Where(f => Emisije.All(e => e.Izvor != f)))
        {
            var ime = Path.GetFileNameWithoutExtension(f);
            if (IzvorDana.VremeIzImena(ime) != null && !string.Equals(f, bioHit, StringComparison.OrdinalIgnoreCase))
                DodajEmisiju(f, rucna: false);
            else Hitovi.Add(new IzborFajla(f, ime));
        }

        VratiHit(bioHit);

        var datum = IzabranDan?.Datum.Date;
        foreach (var folder in Directory.EnumerateDirectories(FolderSema).OrderBy(f => f, StringComparer.CurrentCultureIgnoreCase))
        {
            var ime = Path.GetFileName(folder);
            if (IzvorDana.DatumFoldera(ime) is { } saDatumom)
            {
                if (saDatumom.Datum == datum && Emisije.All(e => e.Izvor != folder)) DodajEmisiju(folder, rucna: false);
                continue;
            }
            if (Emisije.Any(e => e.Izvor == folder)) continue;
            if (IzvorDana.VremeIzImena(ime) != null)
            {
                DodajEmisiju(folder, rucna: false);
                continue;
            }
            Plejliste.Add(new PlejlistaRed(folder, Izmenjeno, DobiloVreme) { Ukljucena = bile.GetValueOrDefault(folder, true) });
        }
        OsveziOstaleFajlove();
        _ = OsveziTrajanja();
    }

    private void VratiHit(string? bioHit)
    {
        var izbor = Hitovi.FirstOrDefault(h => string.Equals(h.Putanja, bioHit, StringComparison.OrdinalIgnoreCase));
        if (bioHit != null && izbor == null)
        {
            var naziv = Path.GetFileNameWithoutExtension(bioHit);
            if (!File.Exists(bioHit)) naziv = $"{Rec.T("Fajl nije dostupan")} — {naziv}";
            izbor = new IzborFajla(bioHit, naziv);
            Hitovi.Add(izbor);
        }
        // Never promote yesterday's manually scheduled interview to today's hit.
        HitNadjenSam = izbor == null && Hitovi.Count == 1 && !_podesavanja.Emisije.ContainsKey(Hitovi[0].Naziv);
        IzabranHit = izbor ?? (HitNadjenSam ? Hitovi[0] : null);
    }

    /// <summary>Files at the top besides the hit, each with a box for its time.</summary>
    private void OsveziOstaleFajlove()
    {
        OstaliFajlovi.Clear();
        foreach (var h in Hitovi.Where(h => h != IzabranHit && h.Putanja != null))
            OstaliFajlovi.Add(new PlejlistaRed(h.Putanja!, Izmenjeno, DobiloVreme));
    }

    private static TimeSpan RedosledTermina(EmisijaRed red) => ProcitajVreme(red.Vreme) is { } vreme
        ? SlaganjeDana.VremePrograma(vreme, PocetakPrograma) : TimeSpan.MaxValue;

    /// <summary>The schedule reads like the day: earlier times above. A row without a time stays at the bottom.</summary>
    private void PoVremenu(EmisijaRed red)
    {
        var vreme = RedosledTermina(red);
        int i = Emisije.IndexOf(red);
        int gde = Emisije.Where(e => e != red).Count(e => RedosledTermina(e) <= vreme);
        if (i >= 0 && gde != i) Emisije.Move(i, gde);
    }

    /// <summary>A time was typed next to a folder or a file: from now on it is a block or a show at that time.</summary>
    private void DobiloVreme(PlejlistaRed red)
    {
        if (_tiho || !MozeIzmena || ProcitajVreme(red.Vreme) is not { } vreme) return;
        DodajEmisiju(red.Folder);
        if (Emisije.LastOrDefault(e => e.Izvor == red.Folder) is { } e)
        {
            e.Vreme = vreme.ToString(@"hh\:mm");
            if (e.JeFolder && ProcitajVreme(red.Kraj) is { } kraj) e.Kraj = kraj.ToString(@"hh\:mm");
            PoVremenu(e);
        }
        OstaliFajlovi.Remove(red);
        _ = OsveziTrajanja();
    }

    /// <summary>
    /// How long each folder and file runs: measured when the day was built, read from the tags until then.
    /// It runs in the background, the folders may be large.
    /// </summary>
    private async Task OsveziTrajanja()
    {
        var redovi = Plejliste.Select(p => (Red: (object)p, p.Folder, p.Pesama))
            .Concat(OstaliFajlovi.Select(p => (Red: (object)p, p.Folder, p.Pesama)))
            .Concat(Emisije.Select(e => (Red: (object)e, Folder: e.Izvor, Pesama: e.JeFolder ? -1 : 1)))
            .ToList();
        var trajanja = await Task.Run(() => redovi.Select(r =>
        {
            try
            {
                var fajlovi = r.Red is EmisijaRed { IzabraniFajlovi: { } izbor } ? izbor.Where(File.Exists).ToList()
                    : Directory.Exists(r.Folder) ? IzvorDana.Fajlovi(r.Folder) : File.Exists(r.Folder) ? [r.Folder] : [];
                double ukupno = fajlovi.Sum(f => _procitano.TryGetValue(f, out var bio) ? bio.Fajl.Trajanje : IzvorDana.Procitaj(f).Trajanje);
                return (fajlovi.Count, ukupno);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return (0, 0.0);
            }
        }).ToList());

        for (int i = 0; i < redovi.Count; i++)
        {
            var (broj, ukupno) = trajanja[i];
            string opis = broj == 1 && !Directory.Exists(redovi[i].Folder) ? Vreme.Dugo(ukupno)
                : broj == 0 ? Rec.T("prazan") : $"{Rec.Pesama(broj)} · {Vreme.Dugo(ukupno)}";
            switch (redovi[i].Red)
            {
                case PlejlistaRed p: p.Opis = opis; break;
                case EmisijaRed e:
                    e.Opis = opis;
                    e.Trajanje = ukupno;
                    e.OsveziKraj();
                    break;
            }
        }
    }

    public void OsveziJinglove(bool ponovo = false)
    {
        // The drop-downs are bound to these lists: clearing them would clear what the people picked, so unless
        // the folder really changed everything stays as it is.
        var fajlovi = IzvorDana.FajloviJinglova(FolderJinglovi);
        if (!ponovo && fajlovi.SequenceEqual(Jinglovi.Select(j => j.Putanja), StringComparer.OrdinalIgnoreCase) && Jinglovi.Count > 0) return;

        bool biloTiho = _tiho;
        _tiho = true;
        _vracaPocetak = true;
        var jinglEmisije = Emisije.ToDictionary(e => e, e => e.Jingl?.Putanja);
        Jinglovi.Clear();
        JingloviEmisija.Clear();
        JingloviEmisija.Add(new IzborFajla(null, Rec.T("(bez jingla)")));
        SviJinglovi.Clear();
        ZavrsneSpice.Clear();
        ZavrsneSpice.Add(new IzborFajla(null, Rec.T("(bez špice)")));
        int novih = 0;
        foreach (var f in fajlovi)
        {
            var ime = Path.GetFileName(f);
            if (!_podesavanja.OznakeJinglova.TryGetValue(ime, out var vrsta))
            {
                vrsta = IzvorDana.PredlogZa(ime);
                _podesavanja.OznakeJinglova[ime] = vrsta;
                novih++;
            }
            var red = new JinglRed(f, vrsta, PromenjenaOznaka);
            Jinglovi.Add(red);
            SviJinglovi.Add(new IzborFajla(f, red.Naziv));
            ZavrsneSpice.Add(SviJinglovi[^1]);
            if (vrsta == VrstaJingla.Emisija) JingloviEmisija.Add(new IzborFajla(f, red.Naziv));
        }

        // What the people picked for the opening and the closing, and nothing else: the program does not choose them.
        foreach (var (e, jingl) in jinglEmisije)
            e.Jingl = JingloviEmisija.FirstOrDefault(j => string.Equals(j.Putanja, jingl, StringComparison.OrdinalIgnoreCase) && j.Putanja != null)
                ?? IzaberiJinglEmisije(e.Naziv, e.RucniJingl);
        Spica = SviJinglovi.FirstOrDefault(j => j.Putanja == _podesavanja.PocetakSpica);
        SpicaKraj = ZavrsneSpice.FirstOrDefault(j => j.Putanja == _podesavanja.KrajSpica) ?? ZavrsneSpice[0];
        _vracaPocetak = false;
        _tiho = biloTiho;

        if (novih > 0) _podesavanja.Sacuvaj();
        var poVrsti = Jinglovi.GroupBy(j => j.Vrsta).ToDictionary(g => g.Key, g => g.Count());
        OpisJinglova = string.Join(" · ", VrsteJinglova.Where(poVrsti.ContainsKey).Select(v => Rec.T("{0}: {1}", Rec.T(NazivVrste(v)), poVrsti[v])));
        FajloviPromenjeni?.Invoke();
        if (novih > 0 && novih < Jinglovi.Count) Poruka?.Invoke(Rec.T("Novih jinglova: {0}. Proveri njihove oznake u delu Jinglovi.", novih));
    }

    partial void OnSpicaChanged(IzborFajla? value) => ZapamtiPocetak();

    partial void OnSpicaKrajChanged(IzborFajla? value) => ZapamtiPocetak();

    private void ZapamtiPocetak()
    {
        if (_vracaPocetak) return;
        Izmenjeno();
        _podesavanja.PocetakSpica = Spica?.Putanja;
        _podesavanja.KrajSpica = SpicaKraj?.Putanja;
        _podesavanja.Sacuvaj();
    }

    private void PromenjenaOznaka(JinglRed red)
    {
        _podesavanja.OznakeJinglova[Path.GetFileName(red.Putanja)] = red.Vrsta;
        _podesavanja.Sacuvaj();
        OsveziJinglove(ponovo: true);
        Izmenjeno();
    }

    partial void OnIzabranDanChanged(IzborDana? value)
    {
        OnPropertyChanged(nameof(MozeNazad));
        OnPropertyChanged(nameof(MozeNapred));
        if (value == null) return;
        bool bioTiho = _tiho;
        _tiho = true;
        _odlozenoSlaganje.Stop();
        Emisije.Clear();
        _listZa = null;
        OsveziSemu();
        foreach (var termin in _podesavanja.KalendarPoDanu.GetValueOrDefault(KljucDana(value.Datum)) ?? [])
            DodajRedKalendara(termin);
        OnPropertyChanged(nameof(OpisVesti));
        _tiho = bioTiho;

        if (!Aktivan && !Ceka && SlozenDan.Ucitaj(Putanje.Dani, value.Datum) is { } sacuvan) Prikazi(sacuvan);
        else if (!Aktivan && !Ceka)
        {
            Prikazi(null);
            if (!_tiho) Izmenjeno();
        }
    }

    partial void OnIzabranHitChanged(IzborFajla? value)
    {
        OsveziOstaleFajlove();
        if (!_tiho) HitNadjenSam = false;
        Izmenjeno();
    }

    public void DodajEmisiju(string izvor, bool rucna = true)
    {
        var ime = Path.GetFileName(izvor);
        var naziv = IzvorDana.DatumFoldera(ime)?.Naziv ?? (File.Exists(izvor) ? Path.GetFileNameWithoutExtension(izvor) : ime);

        // "20.00 Koncertacija": the time in the name wins over anything remembered.
        var izImena = IzvorDana.VremeIzImena(naziv);
        if (izImena != null) naziv = izImena.Value.Naziv;
        var red = new EmisijaRed(naziv, izvor) { Jingl = IzaberiJinglEmisije(naziv, null), VremeIzImena = izImena != null, Rucna = rucna };

        // A show comes back under the same name, usually at the same time and with the same jingle.
        if (_podesavanja.Emisije.TryGetValue(naziv, out var zapamceno))
        {
            red.Cela = zapamceno.Cela;
            red.Vreme = zapamceno.Vreme;
            red.Kraj = zapamceno.Kraj ?? "";
            if (!_podesavanja.JinglPoEmisiji.ContainsKey(IzvorDana.KljucEmisije(naziv)) && zapamceno.Jingl != null)
                red.Jingl = IzaberiJinglEmisije(naziv, zapamceno.Jingl);
        }
        if (izImena != null) red.Vreme = izImena.Value.Vreme.ToString(@"hh\:mm");
        red.Izmenjeno = Izmenjeno;
        red.PromenaJingla = ZapamtiJinglEmisije;

        Emisije.Add(red);
        PoVremenu(red);
        Izmenjeno();
        if (Plejliste.FirstOrDefault(p => p.Folder == izvor) is { } plejlista) Plejliste.Remove(plejlista);

        // A file at the top of the folder is either a show or the hit, so taking it as a show settles both.
        if (Hitovi.FirstOrDefault(h => h.Putanja == izvor) is { } fajl)
        {
            Hitovi.Remove(fajl);
            if (IzabranHit == fajl) IzabranHit = null;
            if (IzabranHit == null && Hitovi.Count == 1) IzabranHit = Hitovi[0];
        }
    }

    /// <summary>Why a recording cannot be put in the schedule of that day now; null when it can.</summary>
    public string? ProveriSnimak(DateTime datum)
    {
        if (!MozeIzmena) return Rec.T("Dok dan ide u etar ili čeka početak, programska šema se ne menja. Zaustavi dan, dodaj epizodu i pokreni ga ponovo.");
        var danas = Sada().Date;
        return datum.Date < danas || datum.Date > danas.AddDays(13) ? Rec.T("Izaberi dan od danas do dve nedelje unapred.") : null;
    }

    /// <summary>Puts a recording (a downloaded podcast episode) in the schedule of a day, at a time.</summary>
    public string? DodajSnimak(DateTime datum, string fajl, TimeSpan vreme)
    {
        if (ProveriSnimak(datum) is { } smeta) return smeta;
        Osvezi();
        if (Datumi.FirstOrDefault(d => d.Datum == datum.Date) is not { } izbor) return Rec.T("Izaberi dan od danas do dve nedelje unapred.");
        IzabranDan = izbor;
        if (Emisije.All(e => e.Izvor != fajl)) DodajEmisiju(fajl);
        if (Emisije.LastOrDefault(e => e.Izvor == fajl) is not { } red) return Rec.T("Epizoda nije dodata u programsku šemu.");
        red.Vreme = vreme.ToString(@"hh\:mm");
        PoVremenu(red);
        Izmenjeno();
        return null;
    }

    /// <summary>Back to an empty sheet for the chosen day. The opening stays, it hardly ever changes.</summary>
    public void Ocisti()
    {
        if (!MozeIzmena || IzabranDan is not { } dan) return;
        _odlozenoSlaganje.Stop();
        _tiho = true;
        try
        {
            SlozenDan.Obrisi(Putanje.Dani, dan.Datum);
            Emisije.Clear();
            _podesavanja.KalendarPoDanu.Remove(KljucDana(dan.Datum));
            _podesavanja.VestiPoDanu.Remove(KljucDana(dan.Datum));
            _podesavanja.ListPoDanu.Remove(KljucDana(dan.Datum));
            _listZa = null;
            _podesavanja.Sacuvaj();
            OnPropertyChanged(nameof(OpisVesti));
            IzabranHit = null;
            Prikazi(null);
            Plejliste.Clear();
            OsveziSemu();
        }
        finally
        {
            _tiho = false;
        }
        Tab = TabDana.Priprema;
    }

    public void UkloniEmisiju(EmisijaRed red)
    {
        Emisije.Remove(red);
        if (red.VezanaZaDatum) SacuvajKalendar(DatumPregleda);
        if (!red.JeFolder && _podesavanja.Emisije.Remove(red.Naziv)) _podesavanja.Sacuvaj();
        bool bioTiho = _tiho;
        _tiho = true;
        OsveziSemu();
        _tiho = bioTiho;
        Izmenjeno();
    }

    public void PomeriPlejlistu(PlejlistaRed red, int za)
    {
        int i = Plejliste.IndexOf(red);
        int gde = i + za;
        if (i >= 0 && gde >= 0 && gde < Plejliste.Count)
        {
            Plejliste.Move(i, gde);
            Izmenjeno();
        }
    }


    public void PostaviFolderSema(string folder)
    {
        FolderSema = folder;
        _podesavanja.FolderSema = folder;
        _podesavanja.Sacuvaj();
        Plejliste.Clear();
        OsveziSemu();
        Izmenjeno();
    }

    public void PostaviFolderJinglovi(string folder)
    {
        FolderJinglovi = folder;
        _podesavanja.FolderJinglovi = folder;
        _podesavanja.Sacuvaj();
        OsveziJinglove();
    }

    private FajlDana Fajl(string putanja)
    {
        long izmenjeno = File.GetLastWriteTimeUtc(putanja).Ticks;
        if (_procitano.TryGetValue(putanja, out var bio) && bio.Izmenjeno == izmenjeno) return bio.Fajl;
        var fajl = IzvorDana.Procitaj(putanja);
        double stvarno = _plejer.Zvuk.Izmeri(putanja);
        if (stvarno > 0) fajl = fajl with { Trajanje = stvarno };
        _procitano[putanja] = (izmenjeno, fajl);
        return fajl;
    }

    /// <summary>Jingles carry no useful tags; their file name says what they are.</summary>
    private static FajlDana Bez(FajlDana f)
    {
        var ime = Path.GetFileNameWithoutExtension(f.Putanja);
        return f with { Izvodjac = "", Naslov = ime.StartsWith("Jingle - ") ? ime["Jingle - ".Length..] : ime };
    }

    private FajlDana Jingl(string putanja) => Bez(Fajl(putanja));

    private List<FajlDana> Fajlovi(IEnumerable<string> putanje)
    {
        var spisak = putanje.ToList();
        var rezultat = new FajlDana[spisak.Count];
        Parallel.For(0, spisak.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i => rezultat[i] = Fajl(spisak[i]));
        return [.. rezultat];
    }

    private Task? _slaganje;

    /// <summary>Builds the day. Asked again while it builds, it builds once more at the end, and both callers wait for that.</summary>
    [RelayCommand]
    public Task Slozi()
    {
        if (IzabranDan == null || !MozeIzmena) return Task.CompletedTask;
        _odlozenoSlaganje.Stop();
        if (_slaganje is { IsCompleted: false })
        {
            _josJednom = true;
            return _slaganje;
        }
        return _slaganje = SloziDokTreba();
    }

    private async Task SloziDokTreba()
    {
        do
        {
            _josJednom = false;
            await SloziJednom();
        }
        while (_josJednom && MozeIzmena);
    }

    private async Task SloziJednom()
    {
        if (IzabranDan is not { } dan || !MozeIzmena) return;
        Radi = true;
        Stanje = Rec.T("Slažem dan...");
        try
        {
            if (double.TryParse(TolerancijaTekst, out double tolerancija) && tolerancija is >= 0 and <= 60)
                _podesavanja.Tolerancija = tolerancija;
            TolerancijaTekst = _podesavanja.Tolerancija.ToString("0");

            var neispravne = new List<string>();
            var emisije = Emisije.ToList();
            var vesti = VestiZaDatum;
            var plejliste = Plejliste.Where(p => p.Ukljucena).Select(p => p.Folder).ToList();
            var jinglovi = Jinglovi.ToList();
            var hit = IzabranHit?.Putanja;
            if (hit != null && !File.Exists(hit))
            {
                Stanje = $"{Rec.T("Hit dana")} — {Rec.T("Fajl nije dostupan")} — {hit}";
                return;
            }
            var (spica, spicaKraj) = (Spica?.Putanja, SpicaKraj?.Putanja);

            var ulaz = await Task.Run(() =>
            {
                var izabrani = new List<EmisijaDana>();
                foreach (var e in emisije)
                {
                    if (ProcitajVreme(e.Vreme) is not { } vreme)
                    {
                        neispravne.Add($"Upiši vreme za emisiju „{e.Naziv}“ (na primer 20:00).");
                        continue;
                    }
                    var fajlovi = e.IzabraniFajlovi != null ? Fajlovi(e.IzabraniFajlovi.Where(File.Exists))
                        : Directory.Exists(e.Izvor) ? Fajlovi(IzvorDana.Fajlovi(e.Izvor)) : File.Exists(e.Izvor) ? [Fajl(e.Izvor)] : [];
                    if (fajlovi.Count == 0 && !Directory.Exists(e.Izvor) && !File.Exists(e.Izvor))
                        neispravne.Add(Rec.T("{0} — „{1}“: izvor nije dostupan ({2}).", vreme.ToString(@"hh\:mm"), e.Naziv, e.Izvor));
                    izabrani.Add(new EmisijaDana(e.Naziv, vreme, fajlovi, e.Jingl?.Putanja is { } j ? Jingl(j) : null, e.JeBlok, e.KrajBloka()));
                }

                List<FajlDana> Jingle(VrstaJingla v) => Fajlovi(jinglovi.Where(j => j.Vrsta == v).Select(j => j.Putanja)).Select(Bez).ToList();
                var pocetak = dan.Datum + PocetakPrograma;
                return new UlazDana
                {
                    Pocetak = pocetak,
                    Kraj = dan.Datum.AddDays(1),
                    TerminiHita = Enumerable.Range(0, (PoslednjiTermin - PrviTermin) / 2 + 1).Select(i => dan.Datum.AddHours(PrviTermin + 2 * i)).ToList(),
                    Vesti = vesti is { } vest && File.Exists(vest.Putanja)
                        ? TerminiVesti(vest.Sati).Select(t => new VestiDana(Fajl(vest.Putanja), dan.Datum + t, vest.PreHita)).ToList()
                        : [],
                    Spica = spica != null ? Jingl(spica) : null,
                    SpicaKraj = spicaKraj != null ? Jingl(spicaKraj) : null,
                    HitDana = hit != null ? Fajl(hit) : null,
                    JingloviHita = Jingle(VrstaJingla.HitDana),
                    Jinglovi = Jingle(VrstaJingla.Opsti),
                    Plejliste = plejliste.Select(f => (Path.GetFileName(f), (IReadOnlyList<FajlDana>)Fajlovi(IzvorDana.Fajlovi(f)))).ToList(),
                    Emisije = izabrani,
                    Prelaz = _podesavanja.PrelazUDanu ? _podesavanja.Prelaz : 0,
                    Tolerancija = _podesavanja.Tolerancija,
                };
            });

            if (vesti is { PreHita: true } && hit == null) neispravne.Add(Rec.T("Za vesti pre hita izaberi hit dana."));
            if (vesti != null && !File.Exists(vesti.Putanja)) neispravne.Add(Rec.T("Datoteka za vesti nije dostupna."));
            if (IzabranDan?.Datum != dan.Datum || !MozeIzmena) return;
            SacuvajKalendar(dan.Datum);
            foreach (var e in emisije.Where(e => !e.VezanaZaDatum && ProcitajVreme(e.Vreme) != null))
                _podesavanja.Emisije[e.Naziv] = new ZapamcenaEmisija(e.Vreme, e.Jingl?.Putanja, e.Kraj.Length > 0 ? e.Kraj : null, e.Cela);
            ZapamtiList(dan.Datum);
            _podesavanja.Sacuvaj();

            // The same day draws the same jingles, so changing one thing does not reshuffle the whole list.
            var slozen = SlaganjeDana.Slozi(ulaz, dan.Datum.Year * 1000 + dan.Datum.DayOfYear);
            slozen.Problemi.InsertRange(0, neispravne);
            if (IzabranDan?.Datum != dan.Datum || !MozeIzmena) return;
            slozen.Sacuvaj(Putanje.Dani);
            Prikazi(slozen);
            DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Rec.T("Šema je složena za {0:dd.MM.yyyy}.", dan.Datum));
            _ = OsveziTrajanja();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Dnevnik.Greska("Slaganje dana", ex);
            Stanje = Rec.T("Dan nije složen: neki fajl nije dostupan.");
        }
        finally
        {
            Radi = false;
        }
    }

    /// <summary>Shows a day that is already built. Tests use it to play a short day of their own.</summary>
    public void Prikazi(SlozenDan? dan)
    {
        _dan = dan;
        Stavke.Clear();
        RadneStavke.Clear();
        Problemi.Clear();
        ProblemiFajlova.Clear();
        RezultatProvereFajlova = null;
        _tekuca = -1;
        OsveziDugmad();
        if (dan == null)
        {
            Ostatak.Clear();
            KarticaZadato = null;
            OnPropertyChanged(nameof(PrikaziOstatak));
            OpisDana = "";
            Stanje = Rec.T("Dan nije složen.");
            Blokovi.Clear();
            OsveziSemafor();
            return;
        }

        // Older plans may contain overlapping jingles or scheduled items that were pulled forward.
        if (dan.Stavke.Any(s => s.Zadato is { } termin && s.Pocetak < termin)
            || dan.Stavke.Zip(dan.Stavke.Skip(1)).Any(p => p.Second.Pocetak.AddSeconds(0.5)
                < p.First.Pocetak.AddSeconds(p.First.Fajl.Trajanje - TokDana.Preklop(p.First, p.Second, dan.Prelaz))))
            PreracunajOdPocetka(dan);
        foreach (var s in dan.Stavke) Stavke.Add(new DanRed(s));
        _pustanja = ProslaPustanja.Ucitaj(Putanje.Emitovano, Enum.GetValues<VrstaStavke>().Select(NazivVrste).Append("Vesti").Distinct());
        OsveziProbleme();
        OsveziRedove();
        OsveziOstatak();
        OsveziBlokove();
        OnPropertyChanged(nameof(PrikaziOstatak));
        Stanje = Problemi.Count == 0 ? Rec.T("Dan je složen. Pogledaj listu i pokreni ga.") : Rec.T("Dan je složen, ali proveri upozorenja.");
        FajloviPromenjeni?.Invoke();
    }

    private void OsveziRedove()
    {
        if (_dan == null) return;
        for (int i = 0; i < Stavke.Count; i++)
        {
            Stavke[i].RedniBroj = i + 1;
            Stavke[i].Osvezi(_dan.Tolerancija);
        }

        // A block written on a hit's term starts when the hit block is over, as chosen ("hit, then the block"):
        // that is not lateness.
        for (int i = 1; i < Stavke.Count; i++)
        {
            var r = Stavke[i];
            if (r.Stavka is not { Okvirno: true, Zadato: { } zadato } || !r.VanGranice) continue;
            bool posleHita = Stavke.Skip(Math.Max(0, i - 4)).Take(Math.Min(i, 4)).Any(p => p.Stavka.Vrsta == VrstaStavke.HitDana);
            if (posleHita && (r.Stavka.Pocetak - zadato).TotalMinutes is > 0 and < 9) r.VanGranice = false;
        }

        OsveziKolone();
        OsveziOpisDana();
    }

    private Dictionary<string, List<DateTime>> _pustanja = [];

    /// <summary>Which segment each item is in, how much loudness normalization changes it and when it was last on air.</summary>
    public void OsveziKolone()
    {
        if (_dan == null || Stavke.Count != _dan.Stavke.Count) return;
        foreach (var deo in PodelaDana.Podeli(_dan.Stavke))
            for (int i = deo.Od; i < deo.Do; i++) Stavke[i].Segment = Rec.T(deo.Naziv);
        foreach (var red in Stavke)
        {
            red.Jacina = _plejer.OpisPojacanja(red.Stavka.Fajl.Putanja);
            var kada = ProslaPustanja.Poslednje(_pustanja, Opis(red.Stavka), red.Stavka.Pocetak);
            red.Pustano = kada is not { } k ? ""
                : k.Date == red.Stavka.Pocetak.Date ? Rec.T("danas {0:HH:mm}", k)
                : k.Date == red.Stavka.Pocetak.Date.AddDays(-1) ? Rec.T("juče {0:HH:mm}", k)
                : k.ToString("dd.MM. HH:mm");
        }
    }

    private void OsveziOpisDana()
    {
        if (_dan == null) return;
        var s = _dan.Stavke;
        double pesama = s.Count(x => x.Vrsta == VrstaStavke.Pesma);
        string kraj = s.Count > 0 ? s[^1].Pocetak.AddSeconds(s[^1].Fajl.Trajanje).ToString("HH:mm:ss") : "";
        var ostalo = _dan.Neiskorisceno > 0 ? Rec.T(" · ostalo neiskorišćeno: {0}", Rec.Pesama(_dan.Neiskorisceno)) : "";
        OpisDana = Rec.T("{0} · {1} · kraj u {2}{3}", Rec.Pesama((int)pesama), Rec.Jinglova(s.Count(x => x.Vrsta == VrstaStavke.Jingl)), kraj, ostalo);
    }

    /// <summary>What already played stays as it was, and so does the opening of the day.</summary>
    private bool Slobodan(int i) => _dan != null && i > 0 && i < Stavke.Count && (!Aktivan || i > _tekuca);

    public void Pomeri(DanRed red, int za) => Premesti(red, Stavke.IndexOf(red) + za);

    public void Premesti(DanRed red, int gde)
    {
        int i = Stavke.IndexOf(red);
        if (i == gde || !Slobodan(i) || !Slobodan(gde)) return;
        Stavke.Move(i, gde);
        var s = _dan!.Stavke[i];
        _dan.Stavke.RemoveAt(i);
        _dan.Stavke.Insert(gde, s);
        PosleIzmene();
    }

    public void Ukloni(DanRed red)
    {
        if (!Slobodan(Stavke.IndexOf(red))) return;
        _dan!.Stavke.Remove(red.Stavka);
        Stavke.Remove(red);
        PosleIzmene();
    }

    /// <summary>Removes several rows at once, as Ctrl+A and Delete in a classic player do. What already played
    /// and the song on air stay; the opening of the day stays too.</summary>
    public void UkloniVise(IEnumerable<DanRed> redovi)
    {
        if (_dan == null) return;
        bool bilo = false;
        foreach (var red in redovi.ToList())
        {
            if (!Slobodan(Stavke.IndexOf(red))) continue;
            _dan.Stavke.Remove(red.Stavka);
            Stavke.Remove(red);
            bilo = true;
        }
        if (bilo) PosleIzmene();
    }

    /// <summary>Classic "clear playlist": empties the list in U etru. While the day plays, what already played and
    /// the song on air stay, because the program must not go quiet; otherwise the whole day goes and the sheet
    /// stays empty.</summary>
    public void UkloniSve()
    {
        if (_dan == null) return;
        if (Aktivan)
        {
            UkloniVise(Stavke.ToList());
            return;
        }
        if (Ceka) Zavrsi(Rec.T("Dan je zaustavljen."));
        SlozenDan.Obrisi(Putanje.Dani, _dan.Pocetak.Date);
        Prikazi(null);
    }

    /// <summary>Puts something the people picked right after the given row.</summary>
    public void Ubaci(DanRed posle, FajlDana fajl, VrstaStavke vrsta)
    {
        if (_dan == null) return;
        int gde = Stavke.IndexOf(posle) + 1;
        if (gde <= 0) gde = Stavke.Count;
        if (Aktivan && gde <= _tekuca) gde = _tekuca + 1;

        var stavka = new StavkaDana { Vrsta = vrsta, Fajl = fajl };
        _dan.Stavke.Insert(gde, stavka);
        Stavke.Insert(gde, new DanRed(stavka));
        PosleIzmene();
    }

    /// <summary>Puts songs or jingles from the sources into the day, before or after a row (or at the end).</summary>
    public bool UbaciOznacenePesme(DanRed? oslonac, bool pre, IReadOnlyList<FajlDana> pesme, VrstaStavke vrsta = VrstaStavke.Pesma)
        => UbaciOznacenePesme(oslonac, pre, pesme, vrsta, dopuna: false);

    public bool DopuniRupu(RupaRed rupa, IReadOnlyList<FajlDana> pesme)
    {
        if (!RadneStavke.Contains(rupa) || pesme.Any(p => !(p.Trajanje > 0) || !double.IsFinite(p.Trajanje))
            || pesme.Sum(p => p.Trajanje) > rupa.Sekundi + 0.001) return false;
        return UbaciOznacenePesme(rupa.Sledeci, rupa.Sledeci != null, pesme, VrstaStavke.Pesma, dopuna: true);
    }

    private bool UbaciOznacenePesme(DanRed? oslonac, bool pre, IReadOnlyList<FajlDana> pesme, VrstaStavke vrsta, bool dopuna)
    {
        if (!MozeIzmena || Radi || IzabranDan is not { } dan || pesme.Count == 0
            || pesme.Any(f => !File.Exists(f.Putanja))) return false;
        int mesto = oslonac == null ? Stavke.Count : Stavke.IndexOf(oslonac);
        if (mesto < 0) return false;
        if (oslonac != null && !pre) mesto++;
        // A show of one file stays whole; in one of several files anything may go between two of its songs.
        bool uEmisiji = false;
        if (_dan != null)
            foreach (var d in PodelaDana.Podeli(_dan.Stavke))
            {
                if (d.Vrsta is not (VrstaDela.Emisija or VrstaDela.Hit or VrstaDela.Pocetak) || mesto <= d.Od || mesto >= d.Do) continue;
                int prvi = Enumerable.Range(d.Od, d.Do - d.Od).FirstOrDefault(i => _dan.Stavke[i].Vrsta == VrstaStavke.Emisija, -1);
                int fajlova = Enumerable.Range(d.Od, d.Do - d.Od).Count(i => _dan.Stavke[i].Vrsta == VrstaStavke.Emisija);
                if (d.Vrsta != VrstaDela.Emisija || fajlova < 2 || mesto <= prvi) return false;
                uEmisiji = true;
            }
        // A song put into a show belongs to it, so the show is not cut in two.
        if (uEmisiji && vrsta == VrstaStavke.Pesma) vrsta = VrstaStavke.Emisija;

        _odlozenoSlaganje.Stop();
        if (_dan == null) Prikazi(new SlozenDan { Pocetak = dan.Datum + PocetakPrograma, Kraj = dan.Datum.AddDays(1) });
        string? blok = mesto < _dan!.Stavke.Count && pre && !dopuna ? _dan.Stavke[mesto].Blok
            : mesto > 0 ? _dan.Stavke[mesto - 1].Blok : null;
        foreach (var pesma in pesme)
        {
            var stavka = new StavkaDana { Vrsta = vrsta, Fajl = pesma, Blok = blok };
            _dan.Stavke.Insert(mesto, stavka);
            Stavke.Insert(mesto++, new DanRed(stavka));
        }
        PosleIzmene();
        OsveziDugmad();
        return true;
    }

    public int DodajTermineKalendara(DateTime datum, IEnumerable<(GoogleTermin Termin, string Folder)> izbor) =>
        DodajTermineKalendara(datum, izbor.Select(x => (x.Termin, x.Folder, false)));

    public int DodajTermineKalendara(DateTime datum, IEnumerable<(GoogleTermin Termin, string Folder, bool Cela)> izbor)
    {
        if (!MozeIzmena || DatumPregleda != datum) return 0;
        int dodato = 0;
        foreach (var (termin, folder, cela) in izbor)
        {
            if (SlaganjeDana.DatumPrograma(termin.Pocetak) != datum || (!Directory.Exists(folder) && !File.Exists(folder))
                || Emisije.Any(e => ProcitajVreme(e.Vreme) == termin.Pocetak.TimeOfDay)) continue;
            DodajRedKalendara(new(termin.Naziv, folder, termin.Pocetak.ToString("HH:mm"), termin.Kraj.ToString("HH:mm"), cela || File.Exists(folder)));
            dodato++;
        }
        if (dodato > 0)
        {
            SacuvajKalendar(datum);
            Izmenjeno();
        }
        return dodato;
    }

    public string FolderEmisija
    {
        get => _podesavanja.FolderEmisija;
        set { _podesavanja.FolderEmisija = value; _podesavanja.Sacuvaj(); }
    }

    public bool DodajIzvorSaDiska(string naziv, string izvor, TimeSpan vreme, TimeSpan? kraj, bool cela, List<string>? fajlovi)
    {
        if (!MozeIzmena || IzabranDan == null || (!File.Exists(izvor) && !Directory.Exists(izvor))
            || Emisije.Any(e => ProcitajVreme(e.Vreme) == vreme)) return false;
        DodajRedKalendara(new(naziv, izvor, vreme.ToString(@"hh\:mm"), kraj?.ToString(@"hh\:mm") ?? "", cela, fajlovi));
        SacuvajKalendar(DatumPregleda);
        Izmenjeno();
        return true;
    }

    public void PostaviHitSaDiska(string putanja)
    {
        if (!MozeIzmena || !File.Exists(putanja)) return;
        var izbor = Hitovi.FirstOrDefault(h => string.Equals(h.Putanja, putanja, StringComparison.OrdinalIgnoreCase));
        if (izbor == null)
        {
            izbor = new IzborFajla(putanja, Path.GetFileNameWithoutExtension(putanja));
            Hitovi.Add(izbor);
        }
        IzabranHit = izbor;
    }

    public void PreslusajIzvor(FajlDana fajl) => _plejer.Preslusaj(Privremena(fajl, ""));
    public void ZaustaviPreslusavanjeIzvora() => _plejer.ZaustaviPreslusavanje();

    private static string KljucDana(DateTime datum) => datum.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    private IzborFajla? IzaberiJinglEmisije(string naziv, string? rucniJingl)
    {
        var putanja = rucniJingl ?? _podesavanja.JinglPoEmisiji.GetValueOrDefault(IzvorDana.KljucEmisije(naziv))
            ?? IzvorDana.PredloziJinglEmisije(naziv, JingloviEmisija.Select(j => j.Putanja).OfType<string>());
        return JingloviEmisija.FirstOrDefault(j => string.Equals(j.Putanja, putanja, StringComparison.OrdinalIgnoreCase))
            ?? JingloviEmisija.FirstOrDefault();
    }

    private void ZapamtiJinglEmisije(EmisijaRed red, IzborFajla izbor)
    {
        if (_tiho || _vracaPocetak || !MozeIzmena) return;
        red.RucniJingl = izbor.Putanja ?? "";
        var serija = IzvorDana.KljucEmisije(red.Naziv);
        if (serija.Length > 0) _podesavanja.JinglPoEmisiji[serija] = red.RucniJingl;
        if (red.VezanaZaDatum) SacuvajKalendar(DatumPregleda);
        else _podesavanja.Sacuvaj();
    }

    private void DodajRedKalendara(TerminKalendaraZaDan termin) => DodajRedTermina(termin, rucna: false);

    private void DodajRedTermina(TerminKalendaraZaDan termin, bool rucna)
    {
        var red = new EmisijaRed(termin.Naziv, termin.Izvor)
        {
            Vreme = termin.Vreme,
            Kraj = termin.Kraj,
            Cela = termin.Cela,
            VezanaZaDatum = !rucna,
            Rucna = rucna,
            IzabraniFajlovi = termin.Fajlovi,
            RucniJingl = termin.Jingl,
            Jingl = IzaberiJinglEmisije(termin.Naziv, termin.Jingl),
            PromenaJingla = ZapamtiJinglEmisije,
            Izmenjeno = Izmenjeno,
        };
        Emisije.Add(red);
        PoVremenu(red);
        if (Plejliste.FirstOrDefault(p => p.Folder == termin.Izvor) is { } plejlista) Plejliste.Remove(plejlista);
    }

    private void SacuvajKalendar(DateTime datum)
    {
        var kljuc = KljucDana(datum);
        var redovi = Emisije.Where(e => e.VezanaZaDatum)
            .Select(e => new TerminKalendaraZaDan(e.Naziv, e.Izvor, e.Vreme, e.Kraj, e.Cela, e.IzabraniFajlovi, e.RucniJingl)).ToList();
        if (redovi.Count > 0) _podesavanja.KalendarPoDanu[kljuc] = redovi;
        else _podesavanja.KalendarPoDanu.Remove(kljuc);
        _podesavanja.Sacuvaj();
    }

    public VestiZaDan? VestiZaDatum => _podesavanja.VestiPoDanu.GetValueOrDefault(KljucDana(DatumPregleda));
    public string OpisVesti => VestiZaDatum is { } v
        ? $"{Path.GetFileName(v.Putanja)} · {v.Sati} · {Rec.T(v.PreHita ? "Pre hita dana" : "Zadati sati")}"
        : Rec.T("Vesti nisu zakazane.");

    public bool ZakaziVesti(VestiZaDan? vesti)
    {
        if (!MozeIzmena || IzabranDan == null) return false;
        if (vesti != null)
        {
            var sati = TerminiVesti(vesti.Sati);
            // Before the hit: the opening hit of 9 h, or one of the slots.
            if (!File.Exists(vesti.Putanja) || sati.Count == 0 || sati.Any(t => t < PocetakPrograma)
                || vesti.PreHita && sati.Any(t => t != TimeSpan.FromHours(9) && (t.Minutes != 0 || t.Hours < PrviTermin
                    || t.Hours > PoslednjiTermin || (t.Hours - PrviTermin) % 2 != 0)))
                return false;
            _podesavanja.VestiPoDanu[KljucDana(DatumPregleda)] = vesti;
        }
        else _podesavanja.VestiPoDanu.Remove(KljucDana(DatumPregleda));
        _podesavanja.Sacuvaj();
        OnPropertyChanged(nameof(OpisVesti));
        Izmenjeno();
        return true;
    }

    public static List<TimeSpan> TerminiVesti(string tekst)
    {
        var raspon = tekst.Split(['-', '–']);
        if (raspon.Length == 2 && ProcitajVreme(raspon[0]) is { } od && ProcitajVreme(raspon[1]) is { } kraj
            && od <= kraj && od.Minutes == 0 && kraj.Minutes == 0 && od.Hours % 2 == kraj.Hours % 2)
            return Enumerable.Range(0, (kraj.Hours - od.Hours) / 2 + 1).Select(i => od.Add(TimeSpan.FromHours(2 * i))).ToList();

        var sati = tekst.Split([',', ' ', ';'], StringSplitOptions.RemoveEmptyEntries).Select(ProcitajVreme).ToList();
        return sati.All(s => s.HasValue) ? sati.Select(s => s!.Value).Distinct().Order().ToList() : [];
    }

    public DateTime DatumPregleda => IzabranDan?.Datum.Date ?? _dan?.Pocetak.Date ?? DateTime.Today;

    public List<TerminPregleda> CelodnevniPregled()
    {
        var datum = DatumPregleda;
        var ponoc = datum.AddDays(1);
        var pregled = new List<TerminPregleda>();
        var od = datum;
        if (_dan is { } dan && dan.Stavke.Count > 0)
        {
            if (dan.Stavke[0].Pocetak > datum)
                pregled.Add(new("Auto DJ", null, datum, dan.Stavke[0].Pocetak, dan.Stavke[0].Pocetak, null, false));

            var delovi = PodelaDana.Podeli(dan.Stavke);
            for (int i = 0; i < delovi.Count; i++)
            {
                var deo = delovi[i];
                var prvi = dan.Stavke[deo.Od];
                var kraj = dan.Stavke[deo.Do - 1];
                od = kraj.Pocetak.AddSeconds(kraj.Fajl.Trajanje);
                var sledeci = i + 1 < delovi.Count ? dan.Stavke[delovi[i + 1].Od] : null;
                var granica = sledeci?.Zadato ?? sledeci?.Pocetak ?? dan.Kraj;
                if (deo.Vrsta == VrstaDela.Blok)
                {
                    var izvor = Emisije.Where(e => e.JeFolder && e.Naziv == deo.Naziv)
                        .Where(e => RedosledTermina(e) < TimeSpan.MaxValue && datum + RedosledTermina(e) <= prvi.Pocetak)
                        .OrderByDescending(RedosledTermina).FirstOrDefault();
                    if (izvor?.KrajBloka() is { } krajBloka && ProcitajVreme(izvor.Vreme) is { } vreme)
                    {
                        var krajTermina = datum + RedosledTermina(izvor) + (krajBloka - vreme);
                        if (krajTermina < granica) granica = krajTermina;
                    }
                }

                bool moze = MozeIzmena && !Radi && deo.Vrsta is VrstaDela.Blok or VrstaDela.Pesme
                    && (granica - od).TotalSeconds > dan.Tolerancija;
                pregled.Add(new(Blokovi[i].Naziv, prvi.Zadato, prvi.Pocetak, od, granica, Stavke[deo.Do - 1], moze));

                if (sledeci != null && granica > od && sledeci.Pocetak > granica)
                    pregled.Add(new(Rec.T("Prazan termin"), null, granica, sledeci.Pocetak, sledeci.Pocetak, null, false));
            }
        }

        if (od < ponoc)
            pregled.Add(new("Auto DJ", null, od, ponoc, ponoc, null, false));
        return pregled;
    }

    public List<FajlDana> PredloziDopunu(TerminPregleda termin, IEnumerable<FajlDana> kandidati)
    {
        if (!termin.MozeDopuna || !MozeIzmena || Radi) return [];
        var zauzete = Stavke.Select(s => s.Stavka.Fajl.Putanja)
            .Concat(Jinglovi.Select(j => j.Putanja)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        int budzet = (int)Math.Clamp(Math.Floor(termin.Rupa), 0, 86400);
        var prethodni = new (FajlDana? Pesma, int Zbir)[budzet + 1];

        // Round up to whole seconds and use full track lengths as a safe upper bound.
        foreach (var pesma in kandidati)
        {
            if (!(pesma.Trajanje > 0 && pesma.Trajanje <= budzet) || !zauzete.Add(pesma.Putanja)) continue;
            int duzina = (int)Math.Ceiling(pesma.Trajanje);
            for (int zbir = budzet; zbir >= duzina; zbir--)
                if (prethodni[zbir].Pesma == null && (zbir == duzina || prethodni[zbir - duzina].Pesma != null))
                    prethodni[zbir] = (pesma, zbir - duzina);
        }

        var izbor = new List<FajlDana>();
        int kraj = Array.FindLastIndex(prethodni, x => x.Pesma != null);
        while (kraj > 0 && prethodni[kraj].Pesma is { } pesma)
        {
            izbor.Add(pesma);
            kraj = prethodni[kraj].Zbir;
        }

        izbor.Reverse();
        return izbor;
    }

    public bool PrimeniDopunu(TerminPregleda termin, IReadOnlyList<FajlDana> pesme)
    {
        if (_dan == null || !MozeIzmena || Radi || pesme.Count == 0 || termin.Poslednji == null) return false;
        var tekuci = CelodnevniPregled().FirstOrDefault(t => t.Poslednji == termin.Poslednji);
        if (tekuci != termin || PredloziDopunu(termin, pesme).Count != pesme.Count) return false;

        int indeks = Stavke.IndexOf(termin.Poslednji) + 1;
        foreach (var pesma in pesme)
        {
            var stavka = new StavkaDana { Vrsta = VrstaStavke.Pesma, Fajl = pesma, Blok = termin.Poslednji.Stavka.Blok };
            _dan.Stavke.Insert(indeks, stavka);
            Stavke.Insert(indeks++, new DanRed(stavka));
        }

        PosleIzmene();
        return true;
    }

    public FajlDana ProcitajPesmu(string putanja) => Fajl(putanja);

    public FajlDana ProcitajJingl(string putanja) => Jingl(putanja);

    public async Task<DateTime?> DodajNocnuEmisijuUToku(string putanja, TimeSpan vreme)
    {
        if (!DanTraje || _dan is not { } dan || !File.Exists(putanja)) return null;
        var snimak = await Task.Run(() => IzvorDana.Procitaj(putanja) with { Trajanje = _plejer.Zvuk.Izmeri(putanja) });
        if (!DanTraje || _dan != dan || !File.Exists(putanja)
            || !TokDana.DodajNocnuEmisiju(dan, Sada(), vreme, snimak)) return null;

        Stavke.Add(new DanRed(dan.Stavke[^1]));
        _plejer.PostaviKrajNocnogPrograma(dan.Kraj);
        PosleIzmene();
        var pocetak = dan.Stavke[^1].Pocetak;
        DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Rec.T("Dodata noćna emisija: {0}, početak po šemi u {1:HH:mm:ss}.",
            snimak.Naslov, pocetak));
        return pocetak;
    }

    public void Preslusaj(DanRed red) => _plejer.Preslusaj(UPesmu(red.Stavka));

    private void PosleIzmene()
    {
        var dan = _dan!;
        if (Aktivan && _tekuca >= 0)
        {
            TokDana.Preracunaj(dan.Stavke, _tekuca, _pustenoU, dan.Prelaz);
            OsveziRedZaEmitovanje(_tekuca, uvek: true);
        }
        else
        {
            PreracunajOdPocetka(dan);
        }
        dan.Sacuvaj(Putanje.Dani);
        OsveziRedove();
        ProblemiFajlova.Clear();
        RezultatProvereFajlova = null;
        OsveziProbleme();
        OsveziOstatak();
        OsveziBlokove();
        FajloviPromenjeni?.Invoke();
    }

    private static void PreracunajOdPocetka(SlozenDan dan)
    {
        var prviTermin = dan.Stavke.FirstOrDefault()?.Zadato;
        var pocetak = prviTermin is { } vreme && vreme > dan.Pocetak ? vreme : dan.Pocetak;
        TokDana.Preracunaj(dan.Stavke, 0, pocetak, dan.Prelaz);
    }

    /// <summary>The day by the hours: one line per block, with what is short and what did not fit.</summary>
    private void OsveziBlokove()
    {
        var otvoreni = Blokovi.Where(b => b.Otvoren).Select(b => b.Vreme + b.Naziv).ToHashSet();
        Blokovi.Clear();
        if (_dan == null || _dan.Stavke.Count == 0) return;

        var s = _dan.Stavke;
        var delovi = PodelaDana.Podeli(s);
        var poslednjiDeoBloka = delovi.Select((d, i) => (d, i)).Where(x => x.d.Vrsta == VrstaDela.Blok)
            .GroupBy(x => x.d.Naziv).ToDictionary(g => g.Key, g => g.Last().i);

        for (int k = 0; k < delovi.Count; k++)
        {
            var d = delovi[k];
            var deo = s.Skip(d.Od).Take(d.Do - d.Od).ToList();
            var kraj = deo[^1].Pocetak.AddSeconds(deo[^1].Fajl.Trajanje);
            var sledeci = k + 1 < delovi.Count ? s[delovi[k + 1].Od].Pocetak : _dan.Kraj;
            double rupa = (sledeci - kraj).TotalSeconds;

            int pesama = deo.Count(x => x.Vrsta == VrstaStavke.Pesma);
            int jinglova = deo.Count(x => x.Vrsta == VrstaStavke.Jingl);
            double trajanje = deo.Sum(x => x.Fajl.Trajanje) - deo.Zip(deo.Skip(1), (a, b) => TokDana.Preklop(a, b, _dan.Prelaz)).Sum();
            string opis = d.Vrsta switch
            {
                VrstaDela.Hit or VrstaDela.Pocetak when pesama == 0 => $"{Math.Max(1, (int)Math.Round(trajanje / 60))} min",
                VrstaDela.Emisija => Vreme.Kratko(trajanje),
                _ => (jinglova > 0 ? $"{Rec.Pesama(pesama)} · {Rec.Jinglova(jinglova)}" : Rec.Pesama(pesama))
                     + $" · {Vreme.Dugo(trajanje)}",
            };

            List<string> izostavljene = [];
            if (d.Vrsta == VrstaDela.Blok && poslednjiDeoBloka.GetValueOrDefault(d.Naziv) == k)
                izostavljene = _dan.Izostavljeno.GetValueOrDefault(d.Naziv) ?? [];

            // Start and end of every line, so a block reads as a slot of the day.
            var format = d.Vrsta is VrstaDela.Pocetak or VrstaDela.Hit ? "HH:mm:ss" : "HH:mm";
            var vreme = $"{s[d.Od].Pocetak.ToString(format)} – {kraj:HH:mm}";
            var ime = ImeDela(d.Naziv);
            var naziv = d.Nastavak ? $"{ime}, {Rec.T("nastavak")}" : ime;
            var blok = new BlokDana(vreme, naziv, d.Vrsta, opis)
            {
                Stavke = Stavke.Skip(d.Od).Take(d.Do - d.Od).ToList(),
                Upozorenje = rupa > _dan.Tolerancija ? Rec.T("Fali {0}", Vreme.Dugo(rupa)) : null,
                Visak = izostavljene.Count > 0 ? Rec.T("{0} ne staje", izostavljene.Count) : null,
                Izostavljene = izostavljene,
            };
            blok.Otvoren = otvoreni.Contains(blok.Vreme + blok.Naziv);
            Blokovi.Add(blok);
        }

        var poslednja = s[^1];
        var krajDana = poslednja.Pocetak.AddSeconds(poslednja.Fajl.Trajanje);
        Blokovi.Add(new BlokDana(krajDana.ToString("HH:mm"), Rec.T("Kraj programa, kreće Auto DJ"), VrstaDela.Pesme, "") { JeKraj = true });
    }

    /// <summary>Green when there is nothing to fix, yellow with how many things there are.</summary>
    private void OsveziSemafor()
    {
        if (_dan == null)
        {
            Semafor = "prazno";
            NaslovSemafora = Radi ? Rec.T("Slažem dan...") : Rec.T("Dan još nije složen.");
            return;
        }
        // Notes that only tell what the program did can be confirmed; a shortage cannot, it goes away when filled.
        SemaforStavke.Clear();
        foreach (var p in Problemi)
        {
            var kljuc = KljucProblema(p);
            if (!_potvrdjeno.Contains(kljuc)) SemaforStavke.Add(new StavkaSemafora(p, _napomene.Contains(p), kljuc));
        }
        int n = SemaforStavke.Count + ProblemiFajlova.Count;
        Semafor = ProblemiFajlova.Count > 0 ? "greska" : n == 0 ? "ok" : "paznja";
        if (Problemi.Any(p => p.Contains("Napredno") || p.Contains("Advanced"))) NaprednoOtvoreno = true;
        NaslovSemafora = n == 0 && Problemi.Count > 0 ? Rec.T("Sve je spremno (napomene su pročitane)") : n switch
        {
            0 => Rec.T("Sve je spremno"),
            1 => Rec.T("Jedna stvar treba da se sredi"),
            < 5 => Rec.T("{0} stvari treba da se srede", n),
            _ => Rec.T("{0} stvari treba da se sredi", n),
        };
    }

    /// <summary>Holes are worked out from the list, so a shortage disappears the moment it is filled.</summary>
    private void OsveziProbleme()
    {
        if (_dan == null) return;
        var s = _dan.Stavke;
        var novi = _dan.Problemi.Where(p => !p.StartsWith("Fali pesama") && !p.StartsWith("Not enough songs for ")).ToList();
        var rupe = new List<(int Pre, double Sekundi, DateTime Do)>();
        var krajPrethodne = _dan.Pocetak;
        for (int i = 0; i < s.Count; i++)
        {
            double rupa = (s[i].Pocetak - krajPrethodne).TotalSeconds;
            if (rupa > _dan.Tolerancija)
            {
                novi.Add(Rec.T("Fali pesama za {0} do {1}.", Vreme.Dugo(rupa), s[i].Pocetak.ToString("HH:mm")));
                rupe.Add((i, rupa, s[i].Pocetak));
            }
            krajPrethodne = s[i].Pocetak.AddSeconds(s[i].Fajl.Trajanje);
        }
        if (s.Count > 0)
        {
            double doKraja = (_dan.Kraj - s[^1].Pocetak).TotalSeconds - s[^1].Fajl.Trajanje;
            if (doKraja > _dan.Tolerancija)
            {
                novi.Add(Rec.T("Fali pesama za {0} do {1}.", Vreme.Dugo(doKraja), _dan.Kraj.ToString("HH:mm")));
                rupe.Add((s.Count, doKraja, _dan.Kraj));
            }
        }
        Problemi.Clear();
        _napomene.Clear();
        foreach (var p in novi)
        {
            var tekst = Rec.ProblemDana(p);
            if (JeNapomena(p)) _napomene.Add(tekst);
            Problemi.Add(tekst);
        }
        OsveziSemafor();
        OsveziRadneStavke(rupe);
    }

    /// <summary>Keeps the working schedule in step with the day, with a row for every hole. Rows that stay are not
    /// rebuilt, so the list keeps its place and what is selected.</summary>
    private void OsveziRadneStavke(List<(int Pre, double Sekundi, DateTime Do)> rupe)
    {
        var zeljeno = new List<object>(Stavke.Count + rupe.Count);
        int r = 0;
        for (int i = 0; i <= Stavke.Count; i++)
        {
            while (r < rupe.Count && rupe[r].Pre == i)
            {
                var (_, sekundi, doKad) = rupe[r++];
                var od = doKad.AddSeconds(-sekundi);
                var prethodni = i > 0 ? Stavke[i - 1] : null;
                var sledeci = i < Stavke.Count ? Stavke[i] : null;
                var folder = FolderZaDopunu(i, od);
                var staro = RadneStavke.OfType<RupaRed>().FirstOrDefault(x => x.Prethodni == prethodni
                    && x.Sledeci == sledeci && x.Pocetak == od.ToString("HH:mm:ss")
                    && x.Folder == folder && Math.Abs(x.Sekundi - sekundi) < 0.01);
                zeljeno.Add(staro ?? new RupaRed(prethodni, sledeci, od, sekundi, doKad, JingloviKojiStaju(sekundi), folder));
            }
            if (i < Stavke.Count) zeljeno.Add(Stavke[i]);
        }
        var ostaje = new HashSet<object>(zeljeno);
        for (int i = RadneStavke.Count - 1; i >= 0; i--)
            if (!ostaje.Contains(RadneStavke[i])) RadneStavke.RemoveAt(i);
        for (int i = 0; i < zeljeno.Count; i++)
        {
            if (i < RadneStavke.Count && ReferenceEquals(RadneStavke[i], zeljeno[i])) continue;
            int bilo = RadneStavke.IndexOf(zeljeno[i]);
            if (bilo > i) RadneStavke.Move(bilo, i);
            else RadneStavke.Insert(i, zeljeno[i]);
        }
    }

    private string? FolderZaDopunu(int pre, DateTime od)
    {
        if (pre == 0 || Stavke[pre - 1].Stavka is not { Vrsta: VrstaStavke.Pesma or VrstaStavke.Jingl } prethodna)
            return null;

        if (prethodna.Blok is { } naziv)
        {
            var blok = Emisije.Where(e => e.JeBlok && e.Naziv == naziv
                    && RedosledTermina(e) < TimeSpan.MaxValue && DatumPregleda + RedosledTermina(e) <= od)
                .OrderByDescending(RedosledTermina).FirstOrDefault();
            if (blok != null && Directory.Exists(blok.Izvor)) return blok.Izvor;
        }

        for (int i = pre - 1; i >= 0 && Stavke[i].Stavka.Blok == prethodna.Blok; i--)
        {
            var stavka = Stavke[i].Stavka;
            if (stavka.Vrsta == VrstaStavke.Jingl) continue;
            if (stavka.Vrsta == VrstaStavke.Pesma && Path.GetDirectoryName(stavka.Fajl.Putanja) is { } folder
                && Directory.Exists(folder)) return folder;
            break;
        }
        return null;
    }

    /// <summary>For a short hole: up to three random jingles not yet in the day that together fit in it.</summary>
    private string JingloviKojiStaju(double sekundi)
    {
        if (_dan == null || sekundi > 150) return "";
        var uDanu = new HashSet<string>(_dan.Stavke.Select(x => x.Fajl.Putanja), StringComparer.OrdinalIgnoreCase);
        var slobodni = Jinglovi.Where(j => j.Vrsta == VrstaJingla.Opsti && !uDanu.Contains(j.Putanja))
            .Select(j => _procitano.TryGetValue(j.Putanja, out var bio) ? bio.Fajl.Trajanje : 0)
            .Where(t => t > 0).OrderByDescending(t => t).ToList();
        var izabrano = new List<double>();
        double ostalo = sekundi + (_dan.Tolerancija);
        foreach (var t in slobodni)
        {
            if (t > ostalo) continue;
            izabrano.Add(t);
            ostalo -= t;
            if (izabrano.Count == 3) break;
        }
        return string.Join(" + ", izabrano.Select(Vreme.Kratko));
    }

    /// <summary>A line that tells what the program did on its own, with nothing for the people to add.</summary>
    public static bool JeNapomena(string problem) =>
        problem.Contains(" pada u emisiju, pa ide posle nje") || problem.Contains(" kreće tek u ");

    [RelayCommand]
    private async Task ProveriFajlove()
    {
        await OsveziProveruFajlova();
    }

    private async Task<bool> OsveziProveruFajlova()
    {
        if (_dan == null || Radi)
        {
            RezultatProvereFajlova = NaslovSemafora;
            return false;
        }
        var dan = _dan;
        var redovi = Stavke.Select(red => (Red: red, red.Stavka.Pocetak, red.Stavka.Fajl.Putanja)).ToArray();
        RezultatProvereFajlova = Rec.T("Proveravam fajlove…");
        var problemi = await Task.Run(() =>
        {
            var greske = new List<ProblemFajlaDana>();
            foreach (var grupa in redovi.GroupBy(red => red.Putanja, StringComparer.OrdinalIgnoreCase))
            {
                var prvi = grupa.First();
                var razlog = !File.Exists(prvi.Putanja) ? "Fajl nije dostupan" :
                    _plejer.Zvuk.Izmeri(prvi.Putanja) <= 0 ? "Fajl ne može da se otvori" : null;
                if (razlog != null)
                    greske.Add(new(prvi.Red, $"{prvi.Pocetak:HH:mm} — {Rec.T(razlog)}: {prvi.Putanja}"));
            }
            return greske;
        });
        if (!ReferenceEquals(dan, _dan) || !redovi.SequenceEqual(
                Stavke.Select(red => (red, red.Stavka.Pocetak, red.Stavka.Fajl.Putanja))))
        {
            RezultatProvereFajlova = Rec.T("Raspored se promenio. Ponovi proveru fajlova.");
            return false;
        }
        ProblemiFajlova.Clear();
        foreach (var problem in problemi) ProblemiFajlova.Add(problem);
        OsveziSemafor();
        RezultatProvereFajlova = Rec.T(problemi.Count == 0 ? "Svi fajlovi u rasporedu su dostupni." : "Proveri označene fajlove u rasporedu.");
        return problemi.Count == 0;
    }

    // ---- on air ----

    [RelayCommand]
    public async Task Pokreni()
    {
        if (_dan == null || _dan.Stavke.Count == 0 || Aktivan || Ceka) return;
        if (!await OsveziProveruFajlova())
        {
            Poruka?.Invoke(RezultatProvereFajlova ?? Rec.T("Proveri označene fajlove u rasporedu."));
            if (ProblemiFajlova.Count > 0) Tab = TabDana.Priprema;
            return;
        }
        if (_dan == null || Sada() < _dan.Kraj && !SpremiEmitovanje(_dan)) return;
        await PokreniPoSatu();
    }

    private bool SpremiEmitovanje(SlozenDan dan)
    {
        bool kasnijiDatum = dan.Pocetak.Date > Sada().Date;
        _plejer.EmitujKadKreneDan = false;
        if (!_plejer.EmitovanjeUToku)
        {
            if (PitajEmitovanje == null || _plejer.SpremanKanal is not { } kanal) return true;
            if (PitajEmitovanje(kanal) is not { } ukljuci) return false;
            if (!ukljuci) return true;
            if (!kasnijiDatum) _plejer.UkljuciEmitovanjeCommand.Execute(null);
        }
        // A broadcast turned on the evening before goes off at midnight, so the first item turns it on again.
        _plejer.EmitujKadKreneDan = kasnijiDatum;
        if (kasnijiDatum && !_plejer.EmitovanjeUToku) Poruka?.Invoke(Rec.T("Emitovanje se uključuje samo kad dan krene."));
        return true;
    }

    /// <summary>The bottom bar while the day plays: how long the segment lasts, and what comes next by the clock.</summary>
    public string SegmentNaEtru => StatusPrograma()?.Segment ?? "";

    private (string Segment, string Sledece)? StatusPrograma()
    {
        if (!Aktivan || _dan == null || _tekuca < 0 || PodelaDana.Segment(_dan.Stavke, _tekuca) is not { } segment) return null;
        var sada = Sada();
        static DateTime Kraj(StavkaDana s) => s.Pocetak.AddSeconds(s.Fajl.Trajanje);
        static string Za(TimeSpan t) => Vreme.Dugo(Math.Max(0, Math.Ceiling(t.TotalSeconds)));

        var kraj = Kraj(_dan.Stavke[segment.Poslednja]);
        var levo = Rec.T("{0} · još {1} · do {2}", ImeDela(segment.Naziv), Za(kraj - sada), kraj.ToString("HH:mm"));
        if (_dan.Stavke.Skip(_tekuca + 1).FirstOrDefault(s => s.Zadato != null) is not { } sledeca)
        {
            var krajDana = Kraj(_dan.Stavke[^1]);
            return (levo, Rec.T("{0} u {1} · za {2}", Rec.T("Kraj programa"), krajDana.ToString("HH:mm"), Za(krajDana - sada)));
        }
        var ime = sledeca.NazivZadatog is { } naziv ? Rec.T(naziv) : Opis(sledeca);
        return (levo, sledeca.Pocetak > sada
            ? Rec.T("{0} u {1} · za {2}", ime, sledeca.Pocetak.ToString("HH:mm"), Za(sledeca.Pocetak - sada))
            : Rec.T("{0} čeka kraj trenutne stavke.", ime));
    }

    /// <summary>The fixed names are the program's own words; a folder's name stays as it is.</summary>
    private static string ImeDela(string naziv) =>
        naziv is PodelaDana.PesmeBezBloka or "Hit dana" or "Početak dana" or "Emisija" or "Vesti" or PodelaDana.ZavrsnaSpica ? Rec.T(naziv) : naziv;

    /// <summary>The programme of the day has started (true) or ended (false).</summary>
    public event Action<bool>? ProgramDana;

    private async Task PokreniPoSatu()
    {
        if (_dan == null || _dan.Stavke.Count == 0 || Aktivan || Ceka) return;
        var sada = Sada();
        if (sada >= _dan.Kraj)
        {
            Stanje = Rec.T("Taj dan je prošao.");
            return;
        }

        _dan.Pokrenut = true;
        _plejer.PostaviKrajNocnogPrograma(_dan.Kraj > _dan.Pocetak.Date.AddDays(1) ? _dan.Kraj : null);
        _tekuca = -1;
        _dan.Sacuvaj(Putanje.Dani);
        _budan.Ukljuci();
        _sat.Start();
        DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Rec.T("Program dana je pokrenut."));
        ProgramDana?.Invoke(true);

        OsveziOstatak();
        await PustiPoSatu(sada);
    }

    private DateTime? _pocinjeU;

    /// <summary>How long until the first item of a day that has not started yet; null in every other state.</summary>
    public TimeSpan? DoPocetka => Ceka && _pocinjeU is { } t ? t - Sada() : null;

    private async Task PustiPoSatu(DateTime sada)
    {
        if (_dan == null) return;
        if (sada >= _dan.Kraj)
        {
            Zavrsi(Rec.T("Taj dan je prošao."));
            return;
        }
        int od = _tekuca + 1;
        var mesto = TokDana.ZaVreme(_dan.Stavke, sada, od);
        if (mesto is { } tekuca)
        {
            await PustiOd(tekuca.Indeks, tekuca.Pomak);
            return;
        }

        var sledeca = _dan.Stavke.Skip(od).FirstOrDefault(s => s.Pocetak > sada && s.Pocetak < _dan.Kraj);
        if (sledeca == null)
        {
            Zavrsi(Rec.T("Za danas više nema šta da svira."));
            return;
        }
        if (!Ceka)
            DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Rec.T("Čeka se {0:dd.MM. u HH:mm:ss}.", sledeca.Pocetak));
        _pocinjeU = od == 0 ? sledeca.Pocetak : null;
        Ceka = true;
        Stanje = Rec.T("Čeka se {0:dd.MM. u HH:mm:ss}.", sledeca.Pocetak);
        var ostalo = sledeca.Pocetak - sada;
        var odbrojavanje = $"{(int)ostalo.TotalHours}:{ostalo.Minutes:00}:{ostalo.Seconds:00}";
        OpisStanja = Rec.T(od == 0 ? "dan kreće {0:dd.MM. u HH:mm:ss} · još {1}" : "dan se nastavlja {0:dd.MM. u HH:mm:ss} · još {1}", sledeca.Pocetak,
            odbrojavanje);
        KarticaZadato = sledeca.NazivZadatog ?? Opis(sledeca);
        KarticaZadatoVreme = Rec.T("{0} za {1}", KarticaZadato, odbrojavanje);
        _plejer.ZamenaSledi = (Opis(sledeca), od == 0 ? Rec.T("Prvo ide u {0:HH:mm:ss}", sledeca.Pocetak)
            : Rec.T("Sledi u {0}", sledeca.Pocetak.ToString("HH:mm:ss")));
    }

    /// <summary>After a crash the file still says the day was running, and the clock says where it got to.</summary>
    public async Task NastaviAkoTreba()
    {
        var sada = Sada();
        if (SlozenDan.UToku(Putanje.Dani, sada) is not { } dan)
        {
            _plejer.EmitujKadKreneDan = false;
            return;
        }
        IzabranDan = Datumi.FirstOrDefault(d => d.Datum == dan.Pocetak.Date) ?? IzabranDan;
        Prikazi(dan);
        Tab = TabDana.Dan;
        UpisiUDnevnik("NASTAVAK  program je ponovo pokrenut");
        Poruka?.Invoke("Dan je nastavljen od mesta na kome treba da bude po satu.");
        await PokreniPoSatu();
    }

    private async Task PustiOd(int od, double pomak)
    {
        Ceka = false;
        Aktivan = true;
        _plejer.EmitujAkoJeDogovoreno();
        _uRedu.Clear();
        _pesmeDana.Clear();

        _pomakPocetkaReda = pomak > 1 ? pomak : 0;
        int kraj = TokDana.KrajNeprekidnogReda(_dan!.Stavke, od);
        _poslednjaURedu = _dan.Stavke[kraj - 1];
        var pesme = _dan.Stavke.GetRange(od, kraj - od).Select(PesmaZa).ToList();

        await _plejer.PustiDan(pesme, $"Dan {_dan.Pocetak:dd.MM.}", pomak);
    }

    private void OsveziRedZaEmitovanje(int od, bool uvek = false)
    {
        var stavke = _dan!.Stavke;
        int kraj = TokDana.KrajNeprekidnogReda(stavke, od);
        if (!uvek && _poslednjaURedu == stavke[kraj - 1]) return;
        _poslednjaURedu = stavke[kraj - 1];
        _plejer.Red.OsveziEmisiju(stavke.GetRange(od, kraj - od).Select(PesmaZa).ToList());
        _plejer.PripremiSledecu();
    }

    private Pesma PesmaZa(StavkaDana s)
    {
        if (_pesmeDana.TryGetValue(s, out var bila)) return bila;
        var p = UPesmu(s);
        _uRedu[p] = s;
        _pesmeDana[s] = p;
        return p;
    }

    private static long Oznaka(string putanja)
    {
        ulong h = 14695981039346656037;
        foreach (char c in putanja.ToLowerInvariant()) h = (h ^ c) * 1099511628211;
        return -(long)(h & 0x3FFFFFFFFFFFFFFF) - 1;
    }

    /// <summary>The player works with songs. Items of a day are not in the library, so their ids are negative.</summary>
    private static Pesma UPesmu(StavkaDana s) => Privremena(s.Fajl, NazivVrste(s.Vrsta));

    public static Pesma Privremena(FajlDana f, string naziv)
    {
        long id = Oznaka(f.Putanja);
        var album = new Album
        {
            Id = id,
            Naziv = naziv,
            Izvodjac = f.Izvodjac,
            Folder = Path.GetDirectoryName(f.Putanja) ?? "",
        };
        var pesma = new Pesma
        {
            Id = id,
            Putanja = f.Putanja,
            Naslov = f.Naslov,
            Izvodjac = f.Izvodjac,
            Trajanje = f.Trajanje,
            AlbumId = id,
            Album = album,
        };
        album.Pesme.Add(pesma);
        return pesma;
    }

    /// <summary>A new song just started. This is where the clock gets its say about what comes next.</summary>
    public void NaTekucu(Pesma? pesma)
    {
        if (!Aktivan || _dan == null || pesma == null || !_uRedu.TryGetValue(pesma, out var stavka)) return;

        int i = _dan.Stavke.IndexOf(stavka);
        if (i < 0) return;

        var sada = Sada();
        _pustenoU = sada.AddSeconds(-_pomakPocetkaReda);
        _pomakPocetkaReda = 0;
        for (int k = 0; k < Stavke.Count; k++)
        {
            Stavke[k].Tekuca = k == i;
            Stavke[k].Gotova = k < i;
        }
        _tekuca = i;
        if (SakrijOdsvirano) CollectionViewSource.GetDefaultView(Stavke).Refresh();

        TokDana.Preracunaj(_dan.Stavke, i, _pustenoU, _dan.Prelaz);
        var zabelezeno = stavka.Zadato is { } z ? $"  [zadato {z:HH:mm:ss}, {(sada - z).TotalSeconds:+0;-0;0} s]" : "";
        UpisiUDnevnik($"{NazivVrste(stavka.Vrsta),-13} {Opis(stavka)}{zabelezeno}");
        var opis = stavka.Zadato is { } termin
            ? Rec.T("Pušteno: {0}. Zadato {1:HH:mm:ss}. Odstupanje {2:+0;-0;0} s.", Opis(stavka), termin, (sada - termin).TotalSeconds)
            : Rec.T("Pušteno: {0}", Opis(stavka));
        DnevnikRada.Upisi(stavka.Zadato.HasValue ? VrstaZapisaRada.Dogadjaj : VrstaZapisaRada.Detalj, opis);

        var kraj = _pustenoU.AddSeconds(stavka.Fajl.Trajanje);
        var izbaci = TokDana.ZaPreskakanje(_dan.Stavke, i, kraj, _dan.Prelaz, _dan.Tolerancija);
        if (izbaci.Count > 0)
        {
            foreach (int k in izbaci)
            {
                var s = _dan.Stavke[k];
                UpisiUDnevnik($"PRESKOČENO  {Opis(s)} (zbog vremena)");
                DnevnikRada.Upisi(VrstaZapisaRada.Detalj, Rec.T("Preskočeno zbog satnice: {0}", Opis(s)));
                _dan.Stavke.RemoveAt(k);
                Stavke.RemoveAt(k);
            }
            TokDana.Preracunaj(_dan.Stavke, i, _pustenoU, _dan.Prelaz);
        }
        OsveziRedZaEmitovanje(i, uvek: izbaci.Count > 0);

        OsveziRedove();
        OsveziOstatak();
        Stanje = Rec.T("Svira: {0}", Opis(stavka));
        if (Stavke.Count > i) TekucaPromenjena?.Invoke(Stavke[i]);
    }

    private static string Opis(StavkaDana s) => s.Fajl.Izvodjac.Length > 0 ? $"{s.Fajl.Izvodjac} - {s.Fajl.Naslov}" : s.Fajl.Naslov;

    /// <summary>The song was moved by hand, so everything after it starts at a different time.</summary>
    public void NaPremotavanje()
    {
        if (!Aktivan || _dan == null || _tekuca < 0 || _tekuca >= _dan.Stavke.Count) return;

        _pustenoU = Sada().AddSeconds(-_plejer.Pozicija);
        TokDana.Preracunaj(_dan.Stavke, _tekuca, _pustenoU, _dan.Prelaz);
        OsveziRedZaEmitovanje(_tekuca);
        OsveziRedove();
        OsveziOstatak();
    }

    /// <summary>Fixed times still ahead, for the right panel and the card up top.</summary>
    private void OsveziOstatak()
    {
        if (_dan == null) return;
        var sada = Sada();
        var ostalo = _dan.Stavke.Skip(Math.Max(0, _tekuca + 1)).Where(s => s.Zadato != null).ToList();

        var redovi = ostalo.Select(s => new OstatakRed(s.Zadato!.Value.ToString("HH:mm"), s.NazivZadatog is { } n ? Rec.T(n) : Opis(s))).ToList();
        if (!redovi.SequenceEqual(Ostatak))
        {
            Ostatak.Clear();
            foreach (var r in redovi) Ostatak.Add(r);
        }

        var s0 = _dan.Stavke.Count > 0 ? _dan.Stavke[^1] : null;
        KrajPrograma = s0?.Pocetak.AddSeconds(s0.Fajl.Trajanje).ToString("HH:mm:ss") ?? "00:00:00";

        if (ostalo.FirstOrDefault(s => Aktivan || s.Pocetak > sada) is not { } sledeca)
        {
            KarticaZadato = null;
            return;
        }

        var za = sledeca.Pocetak - sada;
        KarticaZadato = sledeca.NazivZadatog is { } naziv ? Rec.T(naziv) : Opis(sledeca);
        KarticaZadatoVreme = za > TimeSpan.Zero
            ? Rec.T("{0} za {1}", KarticaZadato, Vreme.Kratko(Math.Ceiling(za.TotalSeconds)))
            : Rec.T("{0} čeka kraj trenutne stavke.", KarticaZadato);
    }

    /// <summary>
    /// While an item plays the next one is enough: how long the wait will be is known only once it ends, and this
    /// is asked again 200 ms later. After the last item there is nothing to wait for and the cast closes as always.
    /// </summary>
    private bool SledecaJeBlizu(DateTime sada)
    {
        int sledeca = _tekuca + 1;
        if (_dan == null || sledeca >= _dan.Stavke.Count || (!Aktivan && !Ceka)) return false;
        if (Aktivan && !_plejer.Stoji) return true;
        return _dan.Stavke[sledeca].Pocetak < _dan.Kraj
            && (_dan.Stavke[sledeca].Pocetak - sada).TotalSeconds <= Zvuk.StreamEmisija.NajduzaPauza;
    }

    private void Otkucaj()
    {
        if (_dan == null) return;
        var sada = Sada();
        _plejer.CuvajVezuUPauzi(SledecaJeBlizu(sada));

        if (Ceka)
        {
            _ = PustiPoSatu(sada);
            return;
        }
        else if (Aktivan)
        {
            _plejer.ZamenaSledi = null;
            OpisStanja = Rec.T("od {0:HH:mm:ss} · kraj u {1}", _dan.Pocetak, KrajPrograma);
            OsveziOstatak();
        }

        if (!Aktivan || !_plejer.Stoji || _plejer.UcitavaSe) return;

        // The list ran out, or the player gave up after several bad files. The day has to go on regardless.
        int sledeca = _tekuca + 1;
        if (sledeca < _dan.Stavke.Count && sada < _dan.Kraj)
        {
            if (_dan.Stavke[sledeca].Pocetak > sada
                && (_dan.Stavke[sledeca].Zadato != null || (_tekuca >= 0 && _poslednjaURedu == _dan.Stavke[_tekuca])))
            {
                if (_tekuca >= 0) Stavke[_tekuca].Tekuca = false;
                Aktivan = false;
                _plejer.IsprazniRed();
                _ = PustiPoSatu(sada);
                return;
            }
            UpisiUDnevnik("NASTAVAK  plejer je stao, ide sledeća stavka");
            _tekuca = sledeca - 1;
            _ = PustiOd(sledeca, 0);
        }
        else
        {
            Zavrsi("Dan je završen.");
        }
    }

    private void Zavrsi(string poruka, bool prirodanKraj = true)
    {
        _plejer.EmitujKadKreneDan = false;
        _plejer.CuvajVezuUPauzi(false);
        if (prirodanKraj) _plejer.ZavrsiNocniProgram();
        else _plejer.PostaviKrajNocnogPrograma(null);
        _sat.Stop();
        _budan.Iskljuci();
        Ceka = false;
        Aktivan = false;
        OpisStanja = "";
        KarticaZadato = null;
        Ostatak.Clear();
        OnPropertyChanged(nameof(PrikaziOstatak));
        _plejer.ZamenaSledi = null;
        _plejer.Otkljucaj();
        if (_dan != null)
        {
            _dan.Pokrenut = false;
            _dan.Sacuvaj(Putanje.Dani, iRezervu: true);
        }
        ProgramDana?.Invoke(false);
        foreach (var r in Stavke) r.Tekuca = false;
        Stanje = Rec.T(poruka);
        UpisiUDnevnik($"KRAJ  {poruka}");
        DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Rec.T(poruka));
    }

    [RelayCommand]
    public void Zaustavi()
    {
        if (!Aktivan && !Ceka) return;
        bool bioAktivan = Aktivan;
        Zavrsi("Dan je zaustavljen.", prirodanKraj: false);
        if (bioAktivan) _plejer.IsprazniRed();
    }

    /// <summary>Something else wants the player. Replacing the queue would quietly take the day off the air.</summary>
    public bool SmePrekid()
    {
        if (!Aktivan && !(Ceka && _plejer.Zakljucan)) return true;
        if (PitajPrekid?.Invoke() == false) return false;
        Zavrsi("Dan je zaustavljen.", prirodanKraj: false);
        return true;
    }

    private void UpisiUDnevnik(string tekst)
    {
        try
        {
            Directory.CreateDirectory(Putanje.Emitovano);
            var sada = Sada();
            File.AppendAllText(Path.Combine(Putanje.Emitovano, $"{sada:yyyy-MM-dd}.txt"), $"{sada:HH:mm:ss}  {tekst}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Dnevnik.Greska("Dnevnik emitovanog", ex);
        }
    }
}
