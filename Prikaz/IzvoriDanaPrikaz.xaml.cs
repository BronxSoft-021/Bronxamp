using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Bronxamp.Podaci;
using Bronxamp.Vm;
using Microsoft.Win32;

namespace Bronxamp.Prikaz;

public partial class IzvoriDanaPrikaz : UserControl
{
    private enum Vrsta { Muzika, Jingl, Hit, Emisija }
    private sealed record IzborIzvora(Vrsta Vrsta, string Folder);

    private sealed class Red(FajlDana fajl, int broj) : INotifyPropertyChanged
    {
        public FajlDana Fajl { get; } = fajl;
        public int Broj { get; } = broj;
        public string Izvodjac => Fajl.Izvodjac == "Nepoznat izvođač" ? Rec.T("Nepoznat izvođač") : Fajl.Izvodjac;
        public string Trajanje => Vreme.Kratko(Fajl.Trajanje);
        public bool Oznacen { get; private set; }
        public event PropertyChangedEventHandler? PropertyChanged;

        public void Oznaci(bool vrednost)
        {
            Oznacen = vrednost;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Oznacen)));
        }
    }

    private readonly DanStrana _strana;
    private readonly DateTime _datum;
    private readonly ObservableCollection<Red> _redovi = [];
    private int _zahtev;
    private bool _preslusava;
    public IReadOnlyList<FajlDana> OznacenePesme => Folderi.SelectedItem is TreeViewItem { Tag: IzborIzvora { Vrsta: Vrsta.Muzika or Vrsta.Hit } }
        ? _redovi.Where(r => r.Oznacen).Select(r => r.Fajl).ToList() : [];
    public event Action? IzborPromenjen;

    public IzvoriDanaPrikaz(DanStrana strana)
    {
        _strana = strana;
        _datum = strana.DatumPregleda;
        InitializeComponent();
        Datum.Text = _datum.ToString("dd.MM.yyyy");
        Pesme.ItemsSource = _redovi;
        OznakaJingla.ItemsSource = DanPrikaz.Vrste;
        OznakaJingla.SelectedIndex = 0;
        Loaded += (_, _) => ObnoviStablo();
        Unloaded += (_, _) =>
        {
            ++_zahtev;
            PrekiniPreslusavanje();
        };
    }

    private void ObnoviStablo(Vrsta otvori = Vrsta.Muzika)
    {
        Folderi.Items.Clear();
        DodajKoren(Vrsta.Muzika, Rec.T("Folderi šeme"), _strana.FolderSema, otvori);
        DodajKoren(Vrsta.Jingl, Rec.T("Jinglovi"), _strana.FolderJinglovi, otvori);
        DodajKoren(Vrsta.Hit, Rec.T("Hit dana"), "", otvori);
        DodajKoren(Vrsta.Emisija, Rec.T("Emisije"), _strana.FolderEmisija, otvori);
    }

    private void DodajKoren(Vrsta vrsta, string naslov, string putanja, Vrsta otvori)
    {
        var stavka = Cvor(vrsta, naslov, putanja);
        Folderi.Items.Add(stavka);
        if (vrsta == otvori)
        {
            stavka.IsExpanded = true;
            stavka.IsSelected = true;
        }
    }

    private TreeViewItem Cvor(Vrsta vrsta, string naslov, string putanja)
    {
        var cvor = new TreeViewItem { Header = naslov, Tag = new IzborIzvora(vrsta, putanja), Foreground = Foreground, HorizontalContentAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Center };
        if (vrsta is not (Vrsta.Muzika or Vrsta.Emisija) || !Directory.Exists(putanja)) return cvor;
        cvor.Items.Add(new TreeViewItem { HorizontalContentAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Center });
        cvor.Expanded += (_, e) =>
        {
            if (!ReferenceEquals(e.OriginalSource, cvor) || cvor.Items.Count != 1 || cvor.Items[0] is not TreeViewItem { Tag: null }) return;
            cvor.Items.Clear();
            foreach (var podfolder in Direktorijumi(putanja))
                cvor.Items.Add(Cvor(vrsta, Path.GetFileName(podfolder), podfolder));
        };
        return cvor;
    }

    private static List<string> Direktorijumi(string root)
    {
        try
        {
            return Directory.EnumerateDirectories(root, "*", new EnumerationOptions
            {
                IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint,
            }).Order(StringComparer.CurrentCultureIgnoreCase).ToList();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return []; }
    }

    private async void NaIzvor(object sender, RoutedPropertyChangedEventArgs<object> e) => await OsveziPesme();
    private async void NaPodfoldere(object sender, RoutedEventArgs e) => await OsveziPesme();

    private async Task OsveziPesme()
    {
        if (Folderi?.SelectedItem is not TreeViewItem { Tag: IzborIzvora izvor } cvor) return;
        int zahtev = ++_zahtev;
        Izvor.Text = cvor.Header.ToString();
        var vrsta = izvor.Vrsta;
        Podfolderi.Visibility = vrsta is Vrsta.Muzika or Vrsta.Emisija ? Visibility.Visible : Visibility.Collapsed;
        Termin.Visibility = vrsta is Vrsta.Muzika or Vrsta.Emisija ? Visibility.Visible : Visibility.Collapsed;
        OznakaJingla.Visibility = vrsta == Vrsta.Jingl ? Visibility.Visible : Visibility.Collapsed;
        Kraj.Visibility = KrajOznaka.Visibility = vrsta == Vrsta.Muzika ? Visibility.Visible : Visibility.Collapsed;
        Cela.Visibility = vrsta == Vrsta.Emisija ? Visibility.Visible : Visibility.Collapsed;
        Cela.IsChecked = vrsta == Vrsta.Emisija;
        var vremeIzImena = IzvorDana.VremeIzImena(Path.GetFileName(izvor.Folder));
        Pocetak.Text = vremeIzImena?.Vreme.ToString(@"hh\:mm") ?? "";
        Kraj.Text = "";
        Dodaj.Content = Rec.T(vrsta switch
        {
            Vrsta.Jingl => "Označi jingl",
            Vrsta.Hit => "Postavi kao hit dana",
            Vrsta.Emisija => "Dodaj kao emisiju",
            _ => "Dodaj označene pesme",
        });
        _redovi.Clear();
        Dodaj.IsEnabled = false;
        OsveziZbir();
        Status.Text = Rec.T("Učitavam izvore...");
        var predlozi = vrsta switch
        {
            Vrsta.Hit => _strana.Hitovi.Select(h => h.Putanja).OfType<string>().ToList(),
            Vrsta.Emisija when !Directory.Exists(izvor.Folder) => _strana.Emisije.Select(e => e.Izvor).Where(File.Exists)
                .Concat(_strana.OstaliFajlovi.Select(f => f.Folder).Where(File.Exists)).Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            _ => [],
        };
        bool rekurzivno = Podfolderi.IsChecked == true;
        try
        {
            var fajlovi = await Task.Run(() =>
            {
                var putanje = predlozi.Count > 0 || vrsta == Vrsta.Hit ? predlozi
                    : vrsta == Vrsta.Jingl ? IzvorDana.FajloviJinglova(izvor.Folder)
                    : !Directory.Exists(izvor.Folder) ? []
                    : rekurzivno ? FajloviSaPodfolderima(izvor.Folder).ToList() : IzvorDana.Fajlovi(izvor.Folder);
                var lista = new List<FajlDana>();
                foreach (var putanja in putanje)
                {
                    try { lista.Add(IzvorDana.Procitaj(putanja)); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
                return lista;
            });
            if (zahtev != _zahtev) return;
            for (int i = 0; i < fajlovi.Count; i++) _redovi.Add(new Red(fajlovi[i], i + 1));
            Status.Text = fajlovi.Count > 0 ? "" : Rec.T("Nema audio fajlova u ovom izvoru.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (zahtev == _zahtev) Status.Text = Rec.T("Izvor nije dostupan.");
        }
    }

    private static IEnumerable<string> FajloviSaPodfolderima(string folder)
    {
        foreach (var fajl in IzvorDana.Fajlovi(folder)) yield return fajl;
        foreach (var podfolder in Direktorijumi(folder))
            foreach (var fajl in FajloviSaPodfolderima(podfolder)) yield return fajl;
    }

    private void NaFolderEmisija(object sender, RoutedEventArgs e)
    {
        var dijalog = new OpenFolderDialog { InitialDirectory = _strana.FolderEmisija };
        if (dijalog.ShowDialog(Window.GetWindow(this)) != true) return;
        _strana.FolderEmisija = dijalog.FolderName;
        ObnoviStablo(Vrsta.Emisija);
    }

    private void NaOznaku(object sender, RoutedEventArgs e)
    {
        if (sender is not CheckBox { DataContext: Red red } polje) return;
        if (Folderi.SelectedItem is TreeViewItem { Tag: IzborIzvora { Vrsta: Vrsta.Hit or Vrsta.Jingl } } && polje.IsChecked == true)
            foreach (var drugi in _redovi.Where(r => r != red && r.Oznacen)) drugi.Oznaci(false);
        if (Folderi.SelectedItem is TreeViewItem { Tag: IzborIzvora { Vrsta: Vrsta.Emisija } }
            && Pocetak.Text.Length == 0 && IzvorDana.VremeIzImena(Path.GetFileNameWithoutExtension(red.Fajl.Putanja)) is { } izImena)
            Pocetak.Text = izImena.Vreme.ToString(@"hh\:mm");
        red.Oznaci(polje.IsChecked == true);
        OsveziZbir();
    }

    private void OsveziZbir()
    {
        var izabrani = _redovi.Where(r => r.Oznacen).ToList();
        Zbir.Text = Rec.T("Označeno {0} · ukupno {1}", izabrani.Count, Vreme.Kratko(izabrani.Sum(r => r.Fajl.Trajanje)));
        Dodaj.IsEnabled = izabrani.Count > 0;
        IzborPromenjen?.Invoke();
    }

    private void NaPreslusavanje(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: Red red }) return;
        _strana.PreslusajIzvor(red.Fajl);
        _preslusava = true;
        Stop.IsEnabled = true;
    }

    private void NaStop(object sender, RoutedEventArgs e) => PrekiniPreslusavanje();

    public void PrekiniPreslusavanje()
    {
        if (!_preslusava) return;
        _strana.ZaustaviPreslusavanjeIzvora();
        _preslusava = Stop.IsEnabled = false;
    }

    private void NaDodavanje(object sender, RoutedEventArgs e)
    {
        if (!_strana.MozeIzmena || _strana.DatumPregleda != _datum
            || Folderi.SelectedItem is not TreeViewItem { Tag: IzborIzvora izvor }) return;
        var izabrani = _redovi.Where(r => r.Oznacen).Select(r => r.Fajl).ToList();
        if (izabrani.Count == 0) return;
        if (izvor.Vrsta == Vrsta.Hit)
        {
            _strana.PostaviHitSaDiska(izabrani[0].Putanja);
            Status.Text = Rec.T("Hit dana je izabran.");
            return;
        }
        if (izvor.Vrsta == Vrsta.Jingl)
        {
            if (OznakaJingla.SelectedItem is VrstaIzbor izbor && _strana.Jinglovi.FirstOrDefault(j => j.Putanja == izabrani[0].Putanja) is { } jingl)
            {
                jingl.Vrsta = izbor.Vrsta;
                Status.Text = Rec.T("Oznaka jingla je sačuvana.");
            }
            return;
        }

        string folder = Directory.Exists(izvor.Folder) ? izvor.Folder : Path.GetDirectoryName(izabrani[0].Putanja)!;
        string naziv = izabrani.Count == 1 ? izabrani[0].Naslov : Path.GetFileName(folder);
        if (string.IsNullOrWhiteSpace(naziv)) naziv = Path.GetFileNameWithoutExtension(izabrani[0].Putanja);
        var kraj = Kraj.IsVisible ? DanStrana.ProcitajVreme(Kraj.Text) : null;
        if (DanStrana.ProcitajVreme(Pocetak.Text) is not { } pocetak ||
            Kraj.IsVisible && Kraj.Text.Trim().Length > 0 && kraj == null)
        {
            Status.Text = Rec.T("Upiši vreme u formatu HH:mm.");
            return;
        }
        if (_strana.DodajIzvorSaDiska(naziv, folder, pocetak, kraj, Cela.IsChecked == true, izabrani.Select(f => f.Putanja).ToList()))
            Status.Text = Rec.T("Termin je dodat u šemu.");
        else Status.Text = Rec.T("Termin je zauzet ili izvor nije dostupan.");
    }
}
