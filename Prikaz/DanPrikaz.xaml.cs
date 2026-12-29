using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using Bronxamp.Podaci;
using Bronxamp.Vm;
using Microsoft.Win32;

namespace Bronxamp.Prikaz;

public sealed record VrstaIzbor(VrstaJingla Vrsta, string Naziv)
{
    public override string ToString() => Naziv;
}

/// <summary>What is dragged from the sources onto the schedule.</summary>
public sealed record PrevuceniFajlovi(IReadOnlyList<FajlDana> Fajlovi, VrstaStavke Vrsta);

/// <summary>The orange line that shows where a dragged jingle or song will land.</summary>
public sealed class LinijaUbacivanja(UIElement lista) : System.Windows.Documents.Adorner(lista)
{
    private static readonly System.Windows.Media.Brush Boja = Zamrznuta(new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0xF0, 0x77, 0x2F)));
    private double _y;

    public void Pomeri(double y)
    {
        if (Math.Abs(y - _y) < 0.5) return;
        _y = y;
        InvalidateVisual();
    }

    protected override void OnRender(System.Windows.Media.DrawingContext dc) =>
        dc.DrawRoundedRectangle(Boja, null, new Rect(4, _y - 1.5, Math.Max(0, AdornedElement.RenderSize.Width - 8), 3), 1.5, 1.5);

    private static System.Windows.Media.Brush Zamrznuta(System.Windows.Media.SolidColorBrush cetka)
    {
        cetka.Freeze();
        return cetka;
    }
}

public partial class DanPrikaz : UserControl
{
    public static IReadOnlyList<VrstaIzbor> Vrste { get; } = DanStrana.VrsteJinglova.Select(v => new VrstaIzbor(v, DanStrana.NazivVrste(v))).ToList();

    public DanPrikaz()
    {
        InitializeComponent();
        _koloneDana = new PamtiKolone(ListaDana, "dan",
            ["rb", "pocetak", "kraj", "vrsta", "segment", "izvodjac", "naslov", "trajanje", "jacina", "pustano", "zadato", "odstupanje", "alati"],
            zadnjaStoji: true, Rastegni, DodajUzKolone);
        _ = new PamtiKolone(RadnaLista, "sema", ["rb", "pocetak", "naslov", "vrsta", "trajanje"], zadnjaStoji: false);
        RadniRaspored.IsVisibleChanged += (_, _) =>
        {
            if (Strana is { } strana) strana.RadniRasporedOtvoren = RadniRaspored.IsVisible;
        };
        Unloaded += (_, _) => ZatvoriIzvore();
        ListaDana.SizeChanged += (_, _) => Rastegni();
        Priprema.SizeChanged += (_, e) => RasporediPripremu(e.NewSize.Width >= 1100);
        RasporediPripremu(false);
        ListaDana.SelectionChanged += (_, _) => App.Vm.Izabrana.Izaberi(
            ListaDana.SelectedItem is DanRed red ? DanStrana.Privremena(red.Stavka.Fajl, red.VrstaNaziv) : null);
        DataContextChanged += (_, e) =>
        {
            ZatvoriIzvore();
            if (e.OldValue is DanStrana stara)
            {
                stara.RadniRasporedOtvoren = false;
                stara.TekucaPromenjena -= Prati;
            }
            if (e.NewValue is DanStrana nova) nova.TekucaPromenjena += Prati;
        };
    }

    private void NaOpcijeDana(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is not GlavniProzor glavni || Strana is not { } strana) return;
        var meni = new ContextMenu
        {
            PlacementTarget = DugmeOpcijeDana,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom,
        };
        meni.Items.Add(KontekstMeni.Stavka("+ Dodaj album", glavni.DodajAlbum));
        meni.Items.Add(KontekstMeni.Stavka("+ Dodaj pesme", glavni.DodajPesme));
        meni.Items.Add(new Separator());
        meni.Items.Add(KontekstMeni.Stavka("Obriši sve", strana.UkloniSve));
        meni.IsOpen = true;
    }

    // The button opens the same menu as a right click on the headers.
    private void NaKolone(object sender, RoutedEventArgs e)
    {
        var meni = ((GridView)ListaDana.View).ColumnHeaderContextMenu!;
        meni.PlacementTarget = DugmeKolone;
        meni.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        void Vrati(object o, RoutedEventArgs a)
        {
            meni.Closed -= Vrati;
            meni.ClearValue(ContextMenu.PlacementTargetProperty);
            meni.ClearValue(ContextMenu.PlacementProperty);
        }
        meni.Closed += Vrati;
        meni.IsOpen = true;
    }

    private void DodajUzKolone(ContextMenu meni)
    {
        if (Strana is not { } strana) return;
        meni.Items.Add(new Separator());
        meni.Items.Add(Kvacica("Sakrij odsvirano", strana.SakrijOdsvirano, v => strana.SakrijOdsvirano = v));
        meni.Items.Add(Kvacica("Zbijeni redovi", strana.ZbijeniRedovi, v => strana.ZbijeniRedovi = v));
    }

    private static MenuItem Kvacica(string naziv, bool ukljuceno, Action<bool> promena)
    {
        var stavka = new MenuItem { Header = Rec.T(naziv), IsCheckable = true, StaysOpenOnClick = true, IsChecked = ukljuceno };
        stavka.Click += (_, _) => promena(stavka.IsChecked);
        return stavka;
    }

    private void NaVesti(object sender, RoutedEventArgs e)
    {
        if (Strana is not { } strana) return;
        new VestiProzor(strana) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private void NaGoogleKalendar(object sender, RoutedEventArgs e)
    {
        if (Strana is not { MozeIzmena: true } strana) return;
        if (IzvoriRadnogRasporeda.Content is IzvoriDanaPrikaz izvori) izvori.PrekiniPreslusavanje();
        KalendarRadnogRasporeda.Content ??= new GoogleKalendarPrikaz(strana);
        PrikaziRadniRaspored(strana, kalendar: true);
    }

    private void NaCelodnevnuSemu(object sender, RoutedEventArgs e)
    {
        if (Strana is { } strana)
            new CelodnevnaSemaProzor(strana) { Owner = Window.GetWindow(this) }.ShowDialog();
    }

    private void Prati(DanRed red) => ListaDana.ScrollIntoView(red);

    private DanStrana? Strana => DataContext as DanStrana;

    private void NaProblemFajla(object sender, RoutedEventArgs e)
    {
        if (Strana is not { } strana || sender is not FrameworkElement { DataContext: ProblemFajlaDana problem }) return;
        if (!strana.Stavke.Contains(problem.Red)) return;
        strana.Tab = TabDana.Dan;
        ListaDana.SelectedItem = problem.Red;
        ListaDana.ScrollIntoView(problem.Red);
    }

    private readonly PamtiKolone _koloneDana;

    /// <summary>Artist and title share what the other columns leave; a width set by the user stays.</summary>
    private void Rastegni()
    {
        var dodatne = new[] { (KolonaSegment, 120), (KolonaJacina, 68), (KolonaPustano, 96), (KolonaKraj, 72) };
        double ostalo = ListaDana.ActualWidth - 16;
        foreach (var kolona in ((GridView)ListaDana.View).Columns)
            if (kolona != KolonaIzvodjac && kolona != KolonaNaslov && !dodatne.Any(d => d.Item1 == kolona))
                ostalo -= _koloneDana.Skrivena(kolona) ? 0 : _koloneDana.Zadata(kolona) ?? kolona.Width;
        // The extra columns show only while artist and title still have room, the more useful ones first.
        foreach (var (kolona, sirina) in dodatne)
        {
            var zadata = _koloneDana.Zadata(kolona);
            bool stane = !_koloneDana.Skrivena(kolona) && (zadata != null || ostalo - sirina >= 320);
            kolona.Width = stane ? zadata ?? sirina : 0;
            if (stane) ostalo -= zadata ?? sirina;
        }
        var izvodjac = _koloneDana.Zadata(KolonaIzvodjac);
        var naslov = _koloneDana.Zadata(KolonaNaslov);
        bool bezIzvodjaca = _koloneDana.Skrivena(KolonaIzvodjac);
        KolonaIzvodjac.Width = bezIzvodjaca ? 0 : izvodjac ?? Math.Max(135, naslov is { } n ? ostalo - n : ostalo * 0.45);
        KolonaNaslov.Width = naslov ?? Math.Max(165, bezIzvodjaca ? ostalo : izvodjac is { } i ? ostalo - i : ostalo * 0.55);
    }

    private const string FormatPrevlacenja = "bronxamp-stavka-dana";

    private Point? _pocetakPrevlacenja;
    private DanRed? _vucen;

    private static DanRed? RedPod(object? izvor)
    {
        for (var e = izvor as DependencyObject; e != null; e = VisualTreeHelper.GetParent(e))
        {
            if (e is Button or GridViewColumnHeader) return null;
            if (e is ListBoxItem { DataContext: DanRed red }) return red;
        }
        return null;
    }

    private void NaPocetakPrevlacenja(object sender, MouseButtonEventArgs e)
    {
        _vucen = RedPod(e.OriginalSource);
        _pocetakPrevlacenja = _vucen == null ? null : e.GetPosition(ListaDana);
    }

    private void NaPrevlacenje(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _pocetakPrevlacenja is not { } pocetak || _vucen is not { } vucen) return;
        var pomak = e.GetPosition(ListaDana) - pocetak;
        if (Math.Abs(pomak.Y) < SystemParameters.MinimumVerticalDragDistance) return;

        _pocetakPrevlacenja = null;
        DragDrop.DoDragDrop(ListaDana, new DataObject(FormatPrevlacenja, vucen), DragDropEffects.Move);
    }

    private void NaSpustanje(object sender, DragEventArgs e)
    {
        if (Strana is not { } strana || e.Data.GetData(FormatPrevlacenja) is not DanRed red) return;
        var cilj = RedPod(e.OriginalSource);
        strana.Premesti(red, cilj == null ? strana.Stavke.Count - 1 : strana.Stavke.IndexOf(cilj));
    }

    private void NaDesniKlik(object sender, MouseButtonEventArgs e)
    {
        if (Strana is not { } strana || RedPod(e.OriginalSource) is not { } red) return;

        // Right click inside a selection works on the whole selection, as in Winamp and AIMP.
        if (!ListaDana.SelectedItems.Contains(red))
        {
            ListaDana.SelectedItems.Clear();
            ListaDana.SelectedItems.Add(red);
        }
        var izabrani = ListaDana.SelectedItems.Cast<DanRed>().ToList();

        var meni = new ContextMenu();
        if (izabrani.Count == 1 && App.Vm.Plejer.MozePreslusavanje)
            meni.Items.Add(KontekstMeni.Stavka("Preslušaj na slušalicama", () => strana.Preslusaj(red)));
        meni.Items.Add(KontekstMeni.Stavka(izabrani.Count > 1 ? $"Obriši izabrano ({izabrani.Count})" : "Obriši iz plejliste",
            () => strana.UkloniVise(izabrani)));
        meni.Items.Add(KontekstMeni.Stavka("Obriši sve", strana.UkloniSve));
        meni.Items.Add(new Separator());
        meni.Items.Add(KontekstMeni.Stavka("Dodaj jingl posle ovoga...", () => DodajJingl(strana, red)));
        meni.Items.Add(KontekstMeni.Stavka("Dodaj pesmu posle ovoga...", () => DodajPesmu(strana, red)));
        meni.PlacementTarget = ListaDana;
        meni.IsOpen = true;
        e.Handled = true;
    }

    /// <summary>Ctrl+A selects everything, Delete removes the selection — as in a classic player.</summary>
    private void NaTasterDana(object sender, KeyEventArgs e)
    {
        if (Strana is not { } strana) return;
        if (e.Key == Key.A && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            ListaDana.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.Delete)
        {
            var izabrani = ListaDana.SelectedItems.Cast<DanRed>().ToList();
            if (izabrani.Count == 0) return;
            strana.UkloniVise(izabrani);
            e.Handled = true;
        }
    }


    private void DodajJingl(DanStrana strana, DanRed posle)
    {
        var izbor = new IzborJingla(strana.SviJinglovi) { Owner = Window.GetWindow(this) };
        if (izbor.ShowDialog() == true && izbor.Izabran?.Putanja is { } putanja)
            strana.Ubaci(posle, strana.ProcitajJingl(putanja), VrstaStavke.Jingl);
    }

    private void DodajPesmu(DanStrana strana, DanRed posle)
    {
        var dijalog = new OpenFileDialog { Title = "Izaberi pesme", Filter = FilterMuzike, InitialDirectory = strana.FolderSema, Multiselect = true };
        if (dijalog.ShowDialog() != true) return;

        // Each goes right after the one before it, so they keep the order they were picked in.
        var red = posle;
        foreach (var putanja in dijalog.FileNames)
        {
            strana.Ubaci(red, strana.ProcitajPesmu(putanja), VrstaStavke.Pesma);
            red = strana.Stavke[Math.Min(strana.Stavke.IndexOf(red) + 1, strana.Stavke.Count - 1)];
        }
    }

    private void NaIznova(object sender, RoutedEventArgs e)
    {
        if (Strana is not { } strana) return;
        if (!Potvrda.Pitaj(Window.GetWindow(this)!, "Složiti dan iznova?",
                "Ručne izmene u listi za izabrani dan se brišu, a dan se slaže iz foldera iznova. Muzika na disku se ne dira.", "Složi iznova"))
            return;
        strana.Ocisti();
        strana.Osvezi();
        _ = strana.Slozi();
    }

    private void NaIsprazni(object sender, RoutedEventArgs e)
    {
        if (Strana is not { } strana) return;
        if (!Potvrda.Pitaj(Window.GetWindow(this)!, "Isprazniti dan?",
                "Briše sve što je u danu za izabrani datum: emisije, plejliste i hit. Spisak ostaje prazan da ga sastaviš iznova. Muzika na disku se ne dira.",
                "Isprazni"))
            return;
        strana.Ocisti();
        strana.Stanje = Rec.T("Dan je ispražnjen. Dodaj šta ide u dan — spisak se slaže sam.");
    }

    private void NaBlok(object sender, MouseButtonEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is BlokDana { JeKraj: false } blok) blok.Otvoren = !blok.Otvoren;
    }

    /// <summary>Wide: the content on the left, starting the day and the day by the hours on the right. Narrow: one column, in the order of the steps.</summary>
    private void RasporediPripremu(bool siroko)
    {
        Grid.SetColumnSpan(LeviKoraci, siroko ? 1 : 2);
        Grid.SetColumnSpan(DesniKoraci, siroko ? 1 : 2);
        Grid.SetColumn(DesniKoraci, siroko ? 1 : 0);
        Grid.SetRow(DesniKoraci, siroko ? 0 : 1);
        DesniKoraci.Margin = new Thickness(siroko ? 12 : 0, 0, 0, 0);
        var (stari, novi) = siroko ? (PripremaRedom, LeviKoraci) : (LeviKoraci, PripremaRedom);
        if (stari.Children.Contains(NaprednoDeo))
        {
            stari.Children.Remove(NaprednoDeo);
            novi.Children.Add(NaprednoDeo);
        }
        Grid.SetRow(KarticaPokreni, siroko ? 0 : 1);
        Grid.SetRow(KarticaSati, siroko ? 1 : 0);
    }

    private void NaNapredno(object sender, RoutedEventArgs e)
    {
        if (Strana is { } strana) strana.NaprednoOtvoreno = !strana.NaprednoOtvoreno;
    }

    private void NaOznakeJinglova(object sender, RoutedEventArgs e)
    {
        if (Strana is not { } strana) return;
        strana.Tab = TabDana.Jinglovi;
        strana.JingloviIzPripreme = true;
    }

    /// <summary>A folder or a file dragged in from Explorer joins the day, as "+ Dodaj" would add it.</summary>
    private static string[] Prevuceno(DragEventArgs e) =>
        e.Data.GetData(DataFormats.FileDrop) is string[] putanje
            ? putanje.Where(p => Directory.Exists(p) || (File.Exists(p) && Tagovi.JeMuzika(p))).ToArray()
            : [];

    private void NaPrevlacenjeFoldera(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(FormatPrevlacenja)) return;
        e.Effects = Strana?.MozeIzmena == true && Prevuceno(e).Length > 0 ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void NaSpustanjeFoldera(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(FormatPrevlacenja) || Strana is not { MozeIzmena: true } strana) return;
        foreach (var putanja in Prevuceno(e)) strana.DodajEmisiju(putanja);
        e.Handled = true;
    }

    private void NaZaustavi(object sender, RoutedEventArgs e)
    {
        if (Strana is not { } strana) return;
        var prozor = Window.GetWindow(this)!;
        if (!strana.Aktivan || Potvrda.Pitaj(prozor, "Zaustaviti dan?", "Muzika prestaje da svira.", "Zaustavi")) strana.Zaustavi();
    }

    private void NaIzaberiHit(object sender, RoutedEventArgs e)
    {
        if (Strana is not { } strana) return;
        var dijalog = new OpenFileDialog { Title = "Izaberi hit dana", Filter = FilterMuzike, InitialDirectory = strana.FolderSema };
        if (dijalog.ShowDialog() != true) return;
        var izbor = new IzborFajla(dijalog.FileName, Path.GetFileNameWithoutExtension(dijalog.FileName));
        strana.Hitovi.Add(izbor);
        strana.IzabranHit = izbor;
    }

    internal const string FilterMuzike = "Muzika|*.mp3;*.flac;*.ogg;*.opus;*.m4a;*.wav";

    private void NaIzvoreDana(object sender, RoutedEventArgs e)
    {
        if (Strana is not { } strana) return;
        OtvoriIzvore(strana);
    }

    private void OtvoriIzvore(DanStrana strana, string? folder = null)
    {
        if (IzvoriRadnogRasporeda.Content is IzvoriDanaPrikaz izvori)
        {
            if (folder != null) izvori.IzaberiFolder(folder);
        }
        else
        {
            izvori = new IzvoriDanaPrikaz(strana, folder);
            izvori.IzborPromenjen += OsveziUbacivanje;
            IzvoriRadnogRasporeda.Content = izvori;
        }
        PrikaziRadniRaspored(strana, kalendar: false);
    }

    private void PrikaziRadniRaspored(DanStrana strana, bool kalendar)
    {
        KalendarRadnogRasporeda.Visibility = kalendar ? Visibility.Visible : Visibility.Collapsed;
        IzvoriRadnogRasporeda.Visibility = kalendar ? Visibility.Collapsed : Visibility.Visible;
        if (LeviPanelRadnogRasporeda.Visibility == Visibility.Collapsed) PostaviPanelIzvora(skupi: false);
        ObicnaPriprema.Visibility = Visibility.Collapsed;
        RadniRaspored.Visibility = Visibility.Visible;
        strana.RadniRasporedOtvoren = true;
        IshodUbacivanja.Text = "";
        OsveziUbacivanje();
    }

    private void NaDopunuBloka(object sender, RoutedEventArgs e)
    {
        if (Strana is not { MozeIzmena: true } strana
            || sender is not FrameworkElement { DataContext: BlokDana blok }
            || blok.Stavke.LastOrDefault() is not { } kraj
            || strana.RadneStavke.OfType<RupaRed>().FirstOrDefault(r => r.Prethodni == kraj) is not { } rupa) return;
        if (rupa.Folder is { } folder && Directory.Exists(folder)) PrikaziDopunu(strana, rupa, folder);
        else IzaberiDrugiFolder(strana, rupa);
    }

    private void NaIzvorRupe(object sender, RoutedEventArgs e)
    {
        if (Strana is not { MozeIzmena: true } strana || sender is not Button { DataContext: RupaRed rupa } dugme) return;
        if ((string?)dugme.Tag != "drugi" && rupa.Folder is { } folder && Directory.Exists(folder))
            PrikaziDopunu(strana, rupa, folder);
        else
            IzaberiDrugiFolder(strana, rupa);
    }

    private void IzaberiDrugiFolder(DanStrana strana, RupaRed rupa)
    {
        var izbor = new OpenFolderDialog { Title = Rec.T("Izaberi drugi folder"),
            InitialDirectory = Directory.Exists(rupa.Folder) ? rupa.Folder : strana.FolderSema };
        if (izbor.ShowDialog(Window.GetWindow(this)) == true) PrikaziDopunu(strana, rupa, izbor.FolderName);
    }

    private void PrikaziDopunu(DanStrana strana, RupaRed rupa, string folder)
    {
        if (!strana.RadneStavke.Contains(rupa)) return;
        OtvoriIzvore(strana, folder);
        RadnaLista.SelectedItem = rupa;
        RadnaLista.ScrollIntoView(rupa);
        OsveziUbacivanje();
    }

    private GridLength _otvorenaSirinaIzvora = new(1.1, GridUnitType.Star);

    private void NaPanelIzvora(object sender, RoutedEventArgs e)
        => PostaviPanelIzvora(LeviPanelRadnogRasporeda.Visibility == Visibility.Visible);

    private void PostaviPanelIzvora(bool skupi)
    {
        if (skupi) _otvorenaSirinaIzvora = KolonaIzvora.Width;
        LeviPanelRadnogRasporeda.Visibility = PregradaIzvora.Visibility = skupi ? Visibility.Collapsed : Visibility.Visible;
        KolonaIzvora.MinWidth = skupi ? 0 : 205;
        KolonaIzvora.Width = skupi ? new GridLength(0) : _otvorenaSirinaIzvora;
        KolonaPregrade.Width = new GridLength(skupi ? 0 : 8);
        DugmePanelIzvora.Content = Rec.T(skupi ? "Prikaži izvore" : "Skupi izvore");
        if (skupi && IzvoriRadnogRasporeda.Content is IzvoriDanaPrikaz izvori) izvori.PrekiniPreslusavanje();
        OsveziUbacivanje();
    }

    private void NaZatvoriIzvore(object sender, RoutedEventArgs e) => ZatvoriIzvore();

    private void ZatvoriIzvore()
    {
        if (IzvoriRadnogRasporeda == null) return;
        if (IzvoriRadnogRasporeda.Content is IzvoriDanaPrikaz izvori)
        {
            izvori.IzborPromenjen -= OsveziUbacivanje;
            izvori.PrekiniPreslusavanje();
        }
        IzvoriRadnogRasporeda.Content = null;
        KalendarRadnogRasporeda.Content = null;
        RadniRaspored.Visibility = Visibility.Collapsed;
        if (Strana is { } strana) strana.RadniRasporedOtvoren = false;
        ObicnaPriprema.Visibility = Visibility.Visible;
    }

    private void NaRadniRed(object sender, SelectionChangedEventArgs e) => OsveziUbacivanje();

    private void OsveziUbacivanje()
    {
        if (Dopuni == null || RadnaLista == null) return;
        var izvori = IzvoriRadnogRasporeda.Content as IzvoriDanaPrikaz;
        bool prikazani = LeviPanelRadnogRasporeda.Visibility == Visibility.Visible
            && IzvoriRadnogRasporeda.Visibility == Visibility.Visible && izvori != null;
        bool imaPesama = prikazani && izvori!.OznacenePesme.Count > 0 && Strana is { MozeIzmena: true, Radi: false };
        var izabran = RadnaLista.SelectedItem;
        bool dopuna = izabran is RupaRed && izvori?.VrstaOznacenih != VrstaStavke.Jingl;
        izvori?.UkljuciDopunu(dopuna);
        UbaciPre.Visibility = UbaciPosle.Visibility = UbaciNaKraj.Visibility = prikazani && !dopuna ? Visibility.Visible : Visibility.Collapsed;
        Dopuni.Visibility = prikazani && dopuna ? Visibility.Visible : Visibility.Collapsed;
        Dopuni.IsEnabled = imaPesama;
        UbaciPre.IsEnabled = UbaciPosle.IsEnabled = imaPesama && izabran != null;
        UbaciNaKraj.IsEnabled = imaPesama;
        MestoUbacivanja.Text = izabran switch
        {
            DanRed red => Rec.T("Red {0} · {1}", red.RedniBroj, red.Ceo),
            RupaRed rupa => Rec.T("Preostalo za dopunu: {0}", rupa.Trajanje),
            _ => Rec.T("Prevuci jingl ili pesmu na mesto u šemi, ili označi red pa klikni Ubaci."),
        };
    }

    private void NaUbaciIzIzvora(object sender, RoutedEventArgs e)
    {
        if (IzvoriRadnogRasporeda.Content is not IzvoriDanaPrikaz izvori || sender is not Button dugme) return;
        var izabran = (string?)dugme.Tag == "kraj" ? null : RadnaLista.SelectedItem;
        Ubaci(izabran, (string?)dugme.Tag == "pre", izvori.OznacenePesme, izvori.VrstaOznacenih);
    }

    /// <summary>Puts files before or after a row of the schedule; a hole row means "into the hole".</summary>
    private void Ubaci(object? gde, bool pre, IReadOnlyList<FajlDana> fajlovi, VrstaStavke vrsta)
    {
        if (Strana is not { } strana || fajlovi.Count == 0) return;
        var (oslonac, ispred) = gde switch
        {
            RupaRed rupa => (rupa.Sledeci, rupa.Sledeci != null),
            DanRed red => (red, pre),
            _ => ((DanRed?)null, false),
        };
        if (gde is RupaRed zaDopunu && vrsta == VrstaStavke.Pesma &&
            fajlovi.Sum(f => f.Trajanje) > zaDopunu.Sekundi + 0.001)
        {
            IshodUbacivanja.Text = Rec.T("Označene pesme traju {0}, a na raspolaganju je {1}.",
                Vreme.Dugo(fajlovi.Sum(f => f.Trajanje)), zaDopunu.Trajanje);
            return;
        }
        bool uspelo = gde is RupaRed cilj && vrsta == VrstaStavke.Pesma
            ? strana.DopuniRupu(cilj, fajlovi)
            : strana.UbaciOznacenePesme(oslonac, ispred, fajlovi, vrsta);
        if (uspelo && gde is RupaRed stara)
        {
            var trenutna = strana.RadneStavke.OfType<RupaRed>().FirstOrDefault(r => r.Sledeci == stara.Sledeci);
            RadnaLista.SelectedItem = (object?)trenutna ?? stara.Sledeci;
            if (RadnaLista.SelectedItem is { } red) RadnaLista.ScrollIntoView(red);
        }
        IshodUbacivanja.Text = !uspelo ? Rec.T("Ubacivanje nije moguće. Proveri fajlove i izaberi mesto između celih stavki.")
            : vrsta == VrstaStavke.Pesma ? Rec.T("Dodato pesama: {0}", fajlovi.Count) : Rec.T("Dodato jinglova: {0}", fajlovi.Count);
        OsveziUbacivanje();
    }

    private LinijaUbacivanja? _linija;

    /// <summary>Where a drop lands: the row under the mouse, before it in its upper half, after it in the lower.</summary>
    private (object? Gde, bool Pre, double Y) MestoSpustanja(DragEventArgs e)
    {
        var tacka = e.GetPosition(RadnaLista);
        if (RadnaLista.InputHitTest(tacka) is DependencyObject pogodak
            && ItemsControl.ContainerFromElement(RadnaLista, pogodak) is ListViewItem red)
        {
            var gornji = red.TranslatePoint(new Point(0, 0), RadnaLista).Y;
            bool pre = red.Content is RupaRed || tacka.Y < gornji + red.ActualHeight / 2;
            return (red.Content, pre, pre ? gornji : gornji + red.ActualHeight);
        }
        var poslednji = RadnaLista.Items.Count > 0 ? RadnaLista.ItemContainerGenerator.ContainerFromIndex(RadnaLista.Items.Count - 1) as ListViewItem : null;
        double y = poslednji != null ? poslednji.TranslatePoint(new Point(0, poslednji.ActualHeight), RadnaLista).Y : 30;
        return (null, false, y);
    }

    private void NaPrevlacenjeUSemu(object sender, DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(typeof(PrevuceniFajlovi)) || Strana is not { MozeIzmena: true })
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }
        e.Effects = DragDropEffects.Copy;
        e.Handled = true;
        var (_, _, y) = MestoSpustanja(e);
        if (_linija == null && AdornerLayer.GetAdornerLayer(RadnaLista) is { } sloj)
        {
            _linija = new LinijaUbacivanja(RadnaLista);
            sloj.Add(_linija);
        }
        _linija?.Pomeri(y);
    }

    private void NaNapustanjeSeme(object sender, DragEventArgs e) => SkloniLiniju();

    private void SkloniLiniju()
    {
        if (_linija == null) return;
        AdornerLayer.GetAdornerLayer(RadnaLista)?.Remove(_linija);
        _linija = null;
    }

    private void NaSpustanjeUSemu(object sender, DragEventArgs e)
    {
        SkloniLiniju();
        if (e.Data.GetData(typeof(PrevuceniFajlovi)) is not PrevuceniFajlovi prevuceno) return;
        var (gde, pre, _) = MestoSpustanja(e);
        Ubaci(gde, pre, prevuceno.Fajlovi, prevuceno.Vrsta);
        e.Handled = true;
    }

    private async void NaNocnuEmisiju(object sender, RoutedEventArgs e)
    {
        if (Strana is not { DanTraje: true } strana || sender is not Button dugme) return;
        if (DanStrana.ProcitajVreme(VremeNocneEmisije.Text) is not { } vreme)
        {
            StanjeNocneEmisije.Text = Rec.T("Upiši vreme u formatu HH:mm.");
            VremeNocneEmisije.Focus();
            return;
        }

        var dijalog = new OpenFileDialog
        {
            Title = Rec.T("Dodaj noćnu emisiju"), Filter = FilterMuzike, InitialDirectory = strana.FolderSema,
        };
        if (dijalog.ShowDialog() != true) return;
        dugme.IsEnabled = false;
        try
        {
            var pocetak = await strana.DodajNocnuEmisijuUToku(dijalog.FileName, vreme);
            StanjeNocneEmisije.Text = pocetak is { } termin
                ? Rec.T("Noćna emisija je dodata za {0:dd.MM. u HH:mm:ss}.", termin)
                : Rec.T("Izaberi čitljiv audio fajl i vreme posle ponoći. Program mora još da traje.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Dnevnik.Greska("Dodavanje noćne emisije", ex);
            StanjeNocneEmisije.Text = Rec.T("Fajl ne može da se otvori");
        }
        finally { dugme.IsEnabled = true; }
    }

    private void NaDodajEmisiju(object sender, RoutedEventArgs e)
    {
        if (Strana is not { } strana) return;

        var meni = new ContextMenu();
        foreach (var h in strana.Hitovi.Where(h => h != strana.IzabranHit).ToList())
            meni.Items.Add(KontekstMeni.Stavka(h.Naziv, () => strana.DodajEmisiju(h.Putanja!)));
        foreach (var p in strana.Plejliste.ToList())
            meni.Items.Add(KontekstMeni.Stavka(p.Naziv, () => strana.DodajEmisiju(p.Folder)));
        if (meni.Items.Count > 0) meni.Items.Add(new Separator());
        meni.Items.Add(KontekstMeni.Stavka("Izaberi fajl...", () =>
        {
            var dijalog = new OpenFileDialog { Title = "Izaberi emisiju", Filter = FilterMuzike, InitialDirectory = strana.FolderSema };
            if (dijalog.ShowDialog() == true) strana.DodajEmisiju(dijalog.FileName);
        }));
        meni.Items.Add(KontekstMeni.Stavka("Izaberi folder...", () =>
        {
            var dijalog = new OpenFolderDialog { Title = "Izaberi folder sa emisijom", InitialDirectory = strana.FolderSema };
            if (dijalog.ShowDialog() == true) strana.DodajEmisiju(dijalog.FolderName);
        }));
        meni.PlacementTarget = DugmeEmisija;
        meni.IsOpen = true;
    }

    private void NaUkloniEmisiju(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is EmisijaRed red) Strana?.UkloniEmisiju(red);
    }

    private void NaPlejlistaGore(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is PlejlistaRed red) Strana?.PomeriPlejlistu(red, -1);
    }

    private void NaPlejlistaDole(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is PlejlistaRed red) Strana?.PomeriPlejlistu(red, 1);
    }

    private void NaGore(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is DanRed red) Strana?.Pomeri(red, -1);
    }

    private void NaDole(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is DanRed red) Strana?.Pomeri(red, 1);
    }

    private void NaUkloni(object sender, RoutedEventArgs e)
    {
        if (((FrameworkElement)sender).DataContext is DanRed red) Strana?.Ukloni(red);
    }

    private void NaFolderSema(object sender, RoutedEventArgs e)
    {
        var dijalog = new OpenFolderDialog { Title = "Folder sa šemom dana", InitialDirectory = Strana?.FolderSema };
        if (dijalog.ShowDialog() == true) Strana?.PostaviFolderSema(dijalog.FolderName);
    }

    private void NaFolderJinglovi(object sender, RoutedEventArgs e)
    {
        var dijalog = new OpenFolderDialog { Title = Rec.T("Izaberi folder sa jinglovima"), InitialDirectory = Strana?.FolderJinglovi };
        if (dijalog.ShowDialog() == true) Strana?.PostaviFolderJinglovi(dijalog.FolderName);
    }
}
