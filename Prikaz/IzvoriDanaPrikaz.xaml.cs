using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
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

        /// <summary>When it already plays in today's schedule ("" when it does not).</summary>
        public string USemi { get; private set; } = "";
        public bool Iskoriscen => USemi.Length > 0;
        public bool Svira { get; private set; }
        public string DugmePreslusaj => Svira ? "■" : "▶";
        public event PropertyChangedEventHandler? PropertyChanged;

        public void Oznaci(bool vrednost)
        {
            Oznacen = vrednost;
            Javi(nameof(Oznacen));
        }

        public void PostaviUSemi(string vreme)
        {
            if (vreme == USemi) return;
            USemi = vreme;
            Javi(nameof(USemi));
            Javi(nameof(Iskoriscen));
        }

        public void PostaviSvira(bool svira)
        {
            if (svira == Svira) return;
            Svira = svira;
            Javi(nameof(Svira));
            Javi(nameof(DugmePreslusaj));
        }

        private void Javi(string ime) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(ime));
    }

    /// <summary>What the jingle list shows: every jingle, or only one kind.</summary>
    private sealed record FilterJinglova(VrstaJingla? Vrsta, string Naziv)
    {
        public override string ToString() => Naziv;
    }

    private readonly DanStrana _strana;
    private readonly DateTime _datum;
    private readonly string? _pocetniFolder;
    private readonly ObservableCollection<Red> _redovi = [];
    private int _zahtev;
    private Red? _svira;
    private Point _pocetakPrevlacenja;
    private Red? _hvatanRed;

    private Vrsta? TrenutnaVrsta => Folderi.SelectedItem is TreeViewItem { Tag: IzborIzvora izvor } ? izvor.Vrsta : null;

    /// <summary>Checked songs or jingles that can go into the schedule.</summary>
    public IReadOnlyList<FajlDana> OznacenePesme => TrenutnaVrsta is Vrsta.Muzika or Vrsta.Hit or Vrsta.Jingl
        ? _redovi.Where(r => r.Oznacen).Select(r => r.Fajl).ToList() : [];

    public VrstaStavke VrstaOznacenih => TrenutnaVrsta == Vrsta.Jingl ? VrstaStavke.Jingl : VrstaStavke.Pesma;
    public event Action? IzborPromenjen;

    public IzvoriDanaPrikaz(DanStrana strana, string? pocetniFolder = null)
    {
        _strana = strana;
        _datum = strana.DatumPregleda;
        _pocetniFolder = pocetniFolder;
        InitializeComponent();
        Datum.Text = _datum.ToString("dd.MM.yyyy");
        Pesme.ItemsSource = _redovi;
        CollectionViewSource.GetDefaultView(_redovi).Filter = ProdjeFilter;
        OznakaJingla.ItemsSource = new[] { new FilterJinglova(null, Rec.T("Svi jinglovi")) }
            .Concat(DanStrana.VrsteJinglova.Where(v => v != VrstaJingla.NeKoristi)
                .Select(v => new FilterJinglova(v, Rec.T(DanStrana.NazivVrste(v))))).ToList();
        OznakaJingla.SelectedIndex = 1;
        Loaded += (_, _) =>
        {
            if (Folderi.Items.Count == 0)
            {
                ObnoviStablo(_pocetniFolder == null ? Vrsta.Muzika : null);
                if (_pocetniFolder != null) IzaberiFolder(_pocetniFolder);
            }
            _strana.Stavke.CollectionChanged += NaPromenuSeme;
            _strana.PreslusavanjeStalo += NaKrajPreslusavanja;
        };
        Unloaded += (_, _) =>
        {
            ++_zahtev;
            PrekiniPreslusavanje();
            _strana.Stavke.CollectionChanged -= NaPromenuSeme;
            _strana.PreslusavanjeStalo -= NaKrajPreslusavanja;
        };
    }

    private bool ProdjeFilter(object o)
    {
        if (o is not Red red) return true;
        if (SakrijIskoriscene.IsChecked == true && red.Iskoriscen && !red.Oznacen) return false;
        if (TrenutnaVrsta == Vrsta.Jingl && OznakaJingla.SelectedItem is FilterJinglova { Vrsta: { } vrsta })
            return _strana.Jinglovi.FirstOrDefault(j => string.Equals(j.Putanja, red.Fajl.Putanja, StringComparison.OrdinalIgnoreCase))?.Vrsta == vrsta;
        return true;
    }

    private void Filtriraj() => CollectionViewSource.GetDefaultView(_redovi).Refresh();
    private void NaSakrivanje(object sender, RoutedEventArgs e) => Filtriraj();
    private void NaVrstuJingla(object sender, SelectionChangedEventArgs e) => Filtriraj();

    /// <summary>The times of the day are worked out right after the list changes, so the marks wait for them.</summary>
    private void NaPromenuSeme(object? sender, NotifyCollectionChangedEventArgs e) =>
        Dispatcher.BeginInvoke(OznaciIskoriscene, System.Windows.Threading.DispatcherPriority.Background);

    /// <summary>Marks what is already in today's schedule, with the time it goes.</summary>
    private void OznaciIskoriscene()
    {
        var uSemi = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in _strana.Stavke)
            uSemi.TryAdd(s.Stavka.Fajl.Putanja, s.Stavka.Pocetak.ToString("HH:mm"));
        foreach (var red in _redovi)
            red.PostaviUSemi(uSemi.TryGetValue(red.Fajl.Putanja, out var vreme) ? vreme : "");
        if (SakrijIskoriscene.IsChecked == true) Filtriraj();
    }

    internal void IzaberiFolder(string folder)
    {
        var cvor = Folderi.Items.OfType<TreeViewItem>().FirstOrDefault(i => i.Tag is IzborIzvora { Vrsta: Vrsta.Muzika } p
            && string.Equals(p.Folder, folder, StringComparison.OrdinalIgnoreCase));
        if (cvor == null)
        {
            cvor = Cvor(Vrsta.Muzika, Path.GetFileName(Path.TrimEndingDirectorySeparator(folder)), folder);
            Folderi.Items.Insert(0, cvor);
        }
        cvor.IsSelected = true;
    }

    internal void UkljuciDopunu(bool dopuna)
    {
        _dopuna = dopuna;
        AkcijeIzvora.Visibility = dopuna ? Visibility.Collapsed : Visibility.Visible;
        Termin.Visibility = !dopuna && TrenutnaVrsta is (Vrsta.Muzika or Vrsta.Emisija) ? Visibility.Visible : Visibility.Collapsed;
    }

    private bool _dopuna;

    private void ObnoviStablo(Vrsta? otvori = Vrsta.Muzika)
    {
        Folderi.Items.Clear();
        DodajKoren(Vrsta.Muzika, Rec.T("Folderi šeme"), _strana.FolderSema, otvori);
        DodajKoren(Vrsta.Jingl, Rec.T("Jinglovi"), _strana.FolderJinglovi, otvori);
        DodajKoren(Vrsta.Hit, Rec.T("Hit dana"), "", otvori);
        DodajKoren(Vrsta.Emisija, Rec.T("Emisije"), _strana.FolderEmisija, otvori);
    }

    private void DodajKoren(Vrsta vrsta, string naslov, string putanja, Vrsta? otvori)
    {
        var stavka = Cvor(vrsta, naslov, putanja, vrsta == otvori);
        Folderi.Items.Add(stavka);
        if (vrsta == otvori)
        {
            stavka.IsExpanded = true;
            stavka.IsSelected = true;
        }
    }

    /// <summary>A node of the tree. An open one gets its subfolders right away; a closed one a placeholder that is
    /// replaced when it opens (replacing it before the tree is drawn left a stray binding error).</summary>
    private TreeViewItem Cvor(Vrsta vrsta, string naslov, string putanja, bool otvoren = false)
    {
        var cvor = new TreeViewItem { Header = naslov, Tag = new IzborIzvora(vrsta, putanja), Foreground = Foreground, HorizontalContentAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Center };
        if (vrsta is not (Vrsta.Muzika or Vrsta.Emisija) || !Directory.Exists(putanja)) return cvor;
        if (otvoren)
        {
            foreach (var podfolder in Direktorijumi(putanja))
                cvor.Items.Add(Cvor(vrsta, Path.GetFileName(podfolder), podfolder));
            return cvor;
        }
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
        Termin.Visibility = !_dopuna && vrsta is (Vrsta.Muzika or Vrsta.Emisija) ? Visibility.Visible : Visibility.Collapsed;
        OznakaJingla.Visibility = vrsta == Vrsta.Jingl ? Visibility.Visible : Visibility.Collapsed;
        Dodaj.Visibility = vrsta == Vrsta.Jingl ? Visibility.Collapsed : Visibility.Visible;
        Kraj.Visibility = KrajOznaka.Visibility = vrsta == Vrsta.Muzika ? Visibility.Visible : Visibility.Collapsed;
        Cela.Visibility = vrsta == Vrsta.Emisija ? Visibility.Visible : Visibility.Collapsed;
        Cela.IsChecked = vrsta == Vrsta.Emisija;
        var vremeIzImena = IzvorDana.VremeIzImena(Path.GetFileName(izvor.Folder));
        Pocetak.Text = vremeIzImena?.Vreme.ToString(@"hh\:mm") ?? "";
        Kraj.Text = "";
        Dodaj.Content = Rec.T(vrsta switch
        {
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
            OznaciIskoriscene();
            Status.Text = fajlovi.Count == 0 ? Rec.T("Nema audio fajlova u ovom izvoru.")
                : vrsta is Vrsta.Jingl or Vrsta.Muzika ? Rec.T("Prevuci u šemu desno, ili označi pa klikni Ubaci.") : "";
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
        if (Folderi.SelectedItem is TreeViewItem { Tag: IzborIzvora { Vrsta: Vrsta.Hit } } && polje.IsChecked == true)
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

    /// <summary>▶ cues on the headphones, and the same button (now ■) stops it, as in any player.</summary>
    private void NaPreslusavanje(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: Red red }) return;
        if (red.Svira)
        {
            PrekiniPreslusavanje();
            return;
        }
        _svira?.PostaviSvira(false);
        _strana.PreslusajIzvor(red.Fajl);
        _svira = red;
        red.PostaviSvira(true);
    }

    private void NaKrajPreslusavanja()
    {
        _svira?.PostaviSvira(false);
        _svira = null;
    }

    public void PrekiniPreslusavanje()
    {
        if (_svira == null) return;
        _strana.ZaustaviPreslusavanjeIzvora();
        NaKrajPreslusavanja();
    }

    private void NaPocetakPrevlacenja(object sender, MouseButtonEventArgs e)
    {
        _hvatanRed = null;
        if (e.OriginalSource is DependencyObject izvor && !UDugmetu(izvor)
            && ItemsControl.ContainerFromElement(Pesme, izvor) is ListViewItem { Content: Red red })
        {
            _hvatanRed = red;
            _pocetakPrevlacenja = e.GetPosition(Pesme);
        }
    }

    /// <summary>Dragging a row carries it, or all checked rows when it is one of them, onto the schedule.</summary>
    private void NaPrevlacenje(object sender, MouseEventArgs e)
    {
        if (_hvatanRed is not { } red || e.LeftButton != MouseButtonState.Pressed
            || TrenutnaVrsta is not (Vrsta.Muzika or Vrsta.Jingl)) return;
        var pomak = e.GetPosition(Pesme) - _pocetakPrevlacenja;
        if (Math.Abs(pomak.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(pomak.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        _hvatanRed = null;
        var fajlovi = red.Oznacen ? _redovi.Where(r => r.Oznacen).Select(r => r.Fajl).ToList() : [red.Fajl];
        DragDrop.DoDragDrop(Pesme, new DataObject(typeof(PrevuceniFajlovi), new PrevuceniFajlovi(fajlovi, VrstaOznacenih)), DragDropEffects.Copy);
    }

    private static bool UDugmetu(DependencyObject element)
    {
        for (var d = element; d != null && d is not ListViewItem; d = System.Windows.Media.VisualTreeHelper.GetParent(d) ?? LogicalTreeHelper.GetParent(d))
            if (d is ButtonBase) return true;
        return false;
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
        if (izvor.Vrsta == Vrsta.Jingl) return;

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
