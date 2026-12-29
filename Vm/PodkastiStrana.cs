using System.Collections.ObjectModel;
using System.Globalization;
using System.Net.Http;
using System.Text.RegularExpressions;
using Bronxamp.Podaci;
using Bronxamp.Prikaz;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Bronxamp.Vm;

public sealed partial class EpizodaRed(Epizoda e, string podkast) : ObservableObject
{
    public string Serija { get; init; } = "";
    public int? RedniBroj { get; init; }
    public Epizoda Epizoda { get; } = e;
    public string Fajl { get; } = Podkasti.Fajl(podkast, e);
    public string Naslov => Epizoda.Naslov;
    public string Opis => Epizoda.Opis.Length > 160 ? Epizoda.Opis[..160] + "…" : Epizoda.Opis;
    public string Datum => Epizoda.Datum?.ToString("dd.MM.yyyy.") ?? "";
    public string Trajanje => Epizoda.Trajanje <= 0 ? "" : TimeSpan.FromSeconds(Epizoda.Trajanje).ToString(Epizoda.Trajanje >= 3600 ? @"h\:mm\:ss" : @"m\:ss");

    [ObservableProperty] private string _stanje = "";
}

public sealed partial class PodkastIzbor(PodkastFeed feed) : ObservableObject
{
    public PodkastFeed Feed { get; } = feed;
    public string Naziv => Feed.Naziv;
    [ObservableProperty] private bool _aktivan;
}

public sealed partial class SerijaIzbor(string kljuc, string naziv) : ObservableObject
{
    public string Kljuc { get; } = kljuc;
    public string Naziv { get; } = naziv;
    [ObservableProperty] private bool _aktivna;
}

/// <summary>One line of the "what is listed" menu; the key "" is everything outside a show.</summary>
public sealed record EmisijaPodkasta(string Kljuc, string Naziv, int Broj, bool Vidi);

public sealed partial class PodkastiStrana(Podesavanja podesavanja, DanStrana dan, PlejerVm plejer) : Strana
{
    private readonly List<EpizodaRed> _sve = [];
    private readonly Dictionary<string, double> _skidanja = [];
    private PodkastIzbor? _izabran;
    private List<(string Kljuc, string Ime, int Broj)> _serije = [];

    public ObservableCollection<PodkastIzbor> Spisak { get; } = [];
    public ObservableCollection<SerijaIzbor> Serije { get; } = [];
    public ObservableCollection<EpizodaRed> Epizode { get; } = [];

    [ObservableProperty] private string _upit = "";
    [ObservableProperty] private string _status = "";
    [ObservableProperty] private string _broj = "";
    [ObservableProperty] private bool _imaPodkasta;

    // Adding a feed
    [ObservableProperty] private bool _dodajeSe;
    [ObservableProperty] private string _novaAdresa = "";
    [ObservableProperty] private string _nadjeno = "";
    [ObservableProperty] private bool _mozeDodati;
    private PodkastFeed? _proveren;

    // Adding an episode to the schedule
    [ObservableProperty] private EpizodaRed? _zaProgram;
    [ObservableProperty] private string _datumTekst = "";
    [ObservableProperty] private string _vremeTekst = "";
    [ObservableProperty] private string _krajTekst = "";

    partial void OnUpitChanged(string value) => Filtriraj();
    partial void OnNovaAdresaChanged(string value) => (_proveren, MozeDodati, Nadjeno) = (null, false, "");
    partial void OnVremeTekstChanged(string value) => OsveziKraj();

    public void Otvori()
    {
        var bio = _izabran?.Feed.Adresa;
        Spisak.Clear();
        foreach (var f in podesavanja.Podkasti) Spisak.Add(new PodkastIzbor(f));
        ImaPodkasta = Spisak.Count > 0;
        DodajeSe = !ImaPodkasta;
        var novi = Spisak.FirstOrDefault(p => p.Feed.Adresa == bio) ?? Spisak.FirstOrDefault();
        if (novi != null) _ = Izaberi(novi);
        else Prikazi(null);
    }

    public async Task Izaberi(PodkastIzbor p)
    {
        _izabran = p;
        foreach (var x in Spisak) x.Aktivan = x == p;
        ZaProgram = null;
        var kes = Podkasti.IzKesa(p.Feed.Adresa);
        Prikazi(kes);
        if (kes == null || Podkasti.Zastareo(p.Feed.Adresa)) await Osvezi();
    }

    public async Task Osvezi()
    {
        if (_izabran is not { } p) return;
        Status = Rec.T("Čitam spisak epizoda…");
        try
        {
            var podkast = await Podkasti.Preuzmi(p.Feed.Adresa);
            if (_izabran != p) return;
            Prikazi(podkast);
            Status = "";
        }
        catch (Exception ex) when (Ocekivana(ex))
        {
            Dnevnik.Greska("Podkast", ex);
            if (_izabran == p)
                Status = Rec.T(_sve.Count > 0 ? "Nema veze sa podkastom. Ovo je ranije sačuvan spisak." : "Spisak epizoda nije mogao da se pročita.");
        }
    }

    private static bool Ocekivana(Exception ex) => ex is HttpRequestException or OperationCanceledException or IOException
        or UnauthorizedAccessException or System.Xml.XmlException or InvalidDataException or InvalidOperationException;

    private void Prikazi(Podkast? p)
    {
        _sve.Clear();
        Serije.Clear();
        Status = "";
        if (p != null && _izabran != null)
        {
            var uredjene = NaziviEpizoda.Uredi(p.Epizode);
            _sve.AddRange(uredjene.OrderByDescending(u => u.Epizoda.Datum)
                .Select(u => new EpizodaRed(u.Epizoda, _izabran.Naziv) { Serija = u.Serija, RedniBroj = u.Broj }));
            _serije = uredjene.Where(u => u.Serija.Length > 0).GroupBy(u => u.Serija)
                .OrderByDescending(g => g.Count()).Select(g => (g.Key, g.First().ImeSerije, g.Count())).ToList();
            foreach (var red in _sve) OsveziStanje(red);
        }
        else _serije = [];
        SloziDugmad();
    }

    // The buttons above the list: the shows the user has not switched off, eight at most.
    private void SloziDugmad()
    {
        var bila = Serije.FirstOrDefault(s => s.Aktivna)?.Kljuc ?? "";
        Serije.Clear();
        var vidljive = _serije.Where(s => !Sakrivena(s.Kljuc)).Take(8).ToList();
        if (vidljive.Count > 1)
        {
            Serije.Add(new SerijaIzbor("", Rec.T("Sve")));
            foreach (var s in vidljive) Serije.Add(new SerijaIzbor(s.Kljuc, s.Ime));
            (Serije.FirstOrDefault(s => s.Kljuc == bila) ?? Serije[0]).Aktivna = true;
        }
        Filtriraj();
    }

    // ---- what is listed ----

    private bool Sakrivena(string kljuc) => podesavanja.SkriveneEmisije.Contains(kljuc);

    public IReadOnlyList<EmisijaPodkasta> Emisije
    {
        get
        {
            var sve = _serije.Select(s => new EmisijaPodkasta(s.Kljuc, s.Ime, s.Broj, !Sakrivena(s.Kljuc))).ToList();
            int ostalo = _sve.Count(e => e.Serija.Length == 0);
            if (ostalo > 0) sve.Add(new EmisijaPodkasta("", Rec.T("Posebna izdanja i pojedinačne"), ostalo, !Sakrivena("")));
            return sve;
        }
    }

    public void PrikaziEmisiju(string kljuc, bool vidi)
    {
        podesavanja.SkriveneEmisije.Remove(kljuc);
        if (!vidi) podesavanja.SkriveneEmisije.Add(kljuc);
        podesavanja.Sacuvaj();
        SloziDugmad();
    }

    public void PrikaziSveEmisije(bool vidi)
    {
        foreach (var e in Emisije)
        {
            podesavanja.SkriveneEmisije.Remove(e.Kljuc);
            if (!vidi) podesavanja.SkriveneEmisije.Add(e.Kljuc);
        }
        podesavanja.Sacuvaj();
        SloziDugmad();
    }

    public bool VidiOpis { get => !podesavanja.EpizodaBezOpisa; set => Zapamti(() => podesavanja.EpizodaBezOpisa = !value); }
    public bool VidiDatum { get => !podesavanja.EpizodaBezDatuma; set => Zapamti(() => podesavanja.EpizodaBezDatuma = !value); }
    public bool VidiTrajanje { get => !podesavanja.EpizodaBezTrajanja; set => Zapamti(() => podesavanja.EpizodaBezTrajanja = !value); }
    public bool SamoSkinute { get => podesavanja.SamoSkinuteEpizode; set => Zapamti(() => podesavanja.SamoSkinuteEpizode = value); }

    private void Zapamti(Action promena, [System.Runtime.CompilerServices.CallerMemberName] string? ime = null)
    {
        promena();
        podesavanja.Sacuvaj();
        OnPropertyChanged(ime);
        if (ime == nameof(SamoSkinute)) Filtriraj();
    }

    public void IzaberiSeriju(SerijaIzbor s)
    {
        foreach (var x in Serije) x.Aktivna = x == s;
        Filtriraj();
    }

    private void Filtriraj()
    {
        var serija = Serije.FirstOrDefault(s => s.Aktivna)?.Kljuc ?? "";
        var reci = Upit.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Epizode.Clear();
        // One show goes by its numbers, newest first; everything together goes by date.
        foreach (var e in serija.Length == 0 ? _sve.AsEnumerable() : _sve.OrderByDescending(e => e.RedniBroj ?? -1))
        {
            if (serija.Length > 0 ? e.Serija != serija : Sakrivena(e.Serija)) continue;
            if (SamoSkinute && !File.Exists(e.Fajl)) continue;
            var tekst = e.Naslov + " " + e.Epizoda.Opis;
            if (reci.All(r => CultureInfo.CurrentCulture.CompareInfo.IndexOf(tekst, r, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0))
                Epizode.Add(e);
        }
        Broj = _sve.Count == 0 ? "" : Rec.T("Epizoda: {0}", Epizode.Count);
    }

    // ---- feeds ----

    public void PocniDodavanje() => DodajeSe = true;

    public async Task Proveri()
    {
        var adresa = NovaAdresa.Trim();
        (_proveren, MozeDodati) = (null, false);
        if (!Podkasti.JeAdresa(adresa)) { Nadjeno = Rec.T("Nalepi celu RSS adresu, koja počinje sa https://"); return; }
        if (podesavanja.Podkasti.Any(f => f.Adresa == adresa)) { Nadjeno = Rec.T("Taj podkast je već na spisku."); return; }
        Nadjeno = Rec.T("Proveravam…");
        try
        {
            var p = await Podkasti.Preuzmi(adresa);
            if (NovaAdresa.Trim() != adresa) return;
            if (p.Epizode.Count == 0) { Nadjeno = Rec.T("Na toj adresi nema epizoda."); return; }
            _proveren = new PodkastFeed(adresa, p.Naziv.Length > 0 ? p.Naziv : new Uri(adresa).Host);
            MozeDodati = true;
            Nadjeno = Rec.T("Nađeno: „{0}“, epizoda: {1}", _proveren.Naziv, p.Epizode.Count);
        }
        catch (Exception ex) when (Ocekivana(ex))
        {
            Dnevnik.Greska("Podkast", ex);
            Nadjeno = Rec.T("Na toj adresi nije RSS podkasta ili nema veze sa internetom.");
        }
    }

    public void Dodaj()
    {
        if (_proveren is not { } f) return;
        podesavanja.Podkasti.Add(f);
        podesavanja.Sacuvaj();
        NovaAdresa = "";
        _izabran = new PodkastIzbor(f);
        Otvori();
    }

    public void Ukloni(PodkastIzbor p)
    {
        podesavanja.Podkasti.Remove(p.Feed);
        podesavanja.Sacuvaj();
        Podkasti.Zaboravi(p.Feed.Adresa);
        if (_izabran?.Feed == p.Feed) _izabran = null;
        Otvori();
    }

    // ---- episodes ----

    public void Poslusaj(EpizodaRed e) =>
        plejer.PreslusajAdresu(File.Exists(e.Fajl) ? e.Fajl : e.Epizoda.Adresa, e.Naslov);

    public void OtvoriZaProgram(EpizodaRed e)
    {
        ZaProgram = e;
        if (DatumTekst.Length == 0) DatumTekst = DateTime.Today.AddDays(1).ToString("dd.MM.yyyy.");
        OsveziKraj();
    }

    private void OsveziKraj() =>
        KrajTekst = ZaProgram is { } e && e.Epizoda.Trajanje > 0 && DanStrana.ProcitajVreme(VremeTekst) is { } od
            ? Rec.T("završava oko {0}", (od + TimeSpan.FromSeconds(e.Epizoda.Trajanje)).ToString(@"hh\:mm"))
            : "";

    public async Task SkiniIDodaj()
    {
        if (ZaProgram is not { } e) return;
        if (!DateTime.TryParseExact(DatumTekst.Trim().TrimEnd('.'), ["d.M.yyyy", "dd.MM.yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var datum))
        { Status = Rec.T("Upiši dan ovako: 29.12.2026."); return; }
        if (DanStrana.ProcitajVreme(VremeTekst) is not { } vreme) { Status = Rec.T("Upiši vreme ovako: 20:00"); return; }
        if (dan.ProveriSnimak(datum) is { } smeta) { Status = smeta; return; }
        if (_skidanja.ContainsKey(e.Fajl)) return;
        Status = "";
        ZaProgram = null;
        if (!File.Exists(e.Fajl))
        {
            _skidanja[e.Fajl] = 0;
            OsveziSveSa(e.Fajl);
            try
            {
                var ui = System.Windows.Threading.Dispatcher.CurrentDispatcher;
                int bio = -1;
                await Task.Run(() => Podkasti.Skini(e.Epizoda.Adresa, e.Fajl, deo =>
                {
                    int procenat = (int)(deo * 100);
                    if (procenat == bio) return;
                    bio = procenat;
                    ui.BeginInvoke(() =>
                    {
                        if (!_skidanja.ContainsKey(e.Fajl)) return;
                        _skidanja[e.Fajl] = deo;
                        OsveziSveSa(e.Fajl);
                    });
                }));
            }
            catch (Exception ex) when (Ocekivana(ex))
            {
                Dnevnik.Greska("Skidanje epizode", ex);
                Status = Rec.T("Epizoda „{0}“ nije skinuta. Probaj ponovo.", e.Naslov);
                return;
            }
            finally
            {
                _skidanja.Remove(e.Fajl);
                OsveziSveSa(e.Fajl);
            }
        }
        Status = dan.DodajSnimak(datum, e.Fajl, vreme)
                 ?? Rec.T("„{0}“ je u programu za {1:dd.MM.} u {2}.", e.Naslov, datum, vreme.ToString(@"hh\:mm"));
        OsveziSveSa(e.Fajl);
    }

    // The list may have been read again while the download ran.
    private void OsveziSveSa(string fajl)
    {
        foreach (var red in _sve.Where(r => r.Fajl == fajl)) OsveziStanje(red);
    }

    private void OsveziStanje(EpizodaRed red)
    {
        if (_skidanja.TryGetValue(red.Fajl, out var deo)) { red.Stanje = Rec.T("Skidam… {0}%", (int)(deo * 100)); return; }
        if (!File.Exists(red.Fajl)) { red.Stanje = ""; return; }
        var termin = podesavanja.ListPoDanu.OrderBy(d => d.Key)
            .SelectMany(d => (d.Value.Rucno ?? []).Where(t => t.Izvor == red.Fajl).Select(t => (Dan: d.Key, Pocetak: t.Vreme)))
            .LastOrDefault();
        red.Stanje = termin.Dan != null && DateTime.TryParse(termin.Dan, CultureInfo.InvariantCulture, DateTimeStyles.None, out var kada)
            ? Rec.T("✓ Skinuto · u programu {0:dd.MM.} u {1}", kada, termin.Pocetak)
            : Rec.T("✓ Skinuto");
    }
}
