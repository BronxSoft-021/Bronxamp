using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Bronxamp.Prikaz;

public sealed record DanDnevnika(DateTime Datum, string Naziv)
{
    public override string ToString() => Naziv;
}

public sealed record RedDnevnika(string Vreme, string Opis, VrstaZapisaRada Vrsta);

/// <summary>The activity log in the left menu: newest on top, followed live while today is open.</summary>
public partial class DnevnikRadaPrikaz : UserControl
{
    private readonly DispatcherTimer _sat = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private long _revizija = -1;
    private DateTime _danas;
    private bool _puniDane;
    private bool _pratim;

    public DnevnikRadaPrikaz()
    {
        InitializeComponent();
        _sat.Tick += (_, _) => Osvezi();
        Loaded += (_, _) => PratiVidljivost();
        IsVisibleChanged += (_, _) => PratiVidljivost();
        Unloaded += (_, _) => Zaustavi();
    }

    private DateTime Izabran => (Dani.SelectedItem as DanDnevnika)?.Datum ?? DateTime.Today;

    private void PratiVidljivost()
    {
        if (!IsLoaded || !IsVisible)
        {
            Zaustavi();
            return;
        }
        if (_pratim) return;
        _pratim = true;
        Rec.Promenjen += NaJezik;
        _sat.Start();
        PopuniDane();
        Osvezi(prinudno: true);
    }

    private void Zaustavi()
    {
        if (!_pratim) return;
        _pratim = false;
        Rec.Promenjen -= NaJezik;
        _sat.Stop();
    }

    private void NaJezik()
    {
        PopuniDane();
        Osvezi(prinudno: true);
    }

    /// <summary>Whoever was following today goes on following it after midnight.</summary>
    private void PopuniDane()
    {
        // Opened because of the red number: start with the day of the oldest error nobody has seen.
        var izabran = Dani.SelectedItem == null
            ? DnevnikRada.PrvaGreskaOd(App.Vm.Podesavanja.DnevnikPregledan)?.LocalDateTime.Date ?? DateTime.Today
            : Izabran;
        bool pratioDanas = Dani.SelectedItem != null && Izabran == _danas;
        _danas = DateTime.Today;
        var dani = DnevnikRada.Dani()
            .Select(d => new DanDnevnika(d, d == _danas ? $"{Rec.T("Danas")}, {d:dd.MM.yyyy.}" : $"{d:dd.MM.yyyy.}")).ToList();
        _puniDane = true;
        Dani.ItemsSource = dani;
        Dani.SelectedItem = dani.FirstOrDefault(d => d.Datum == (pratioDanas ? _danas : izabran)) ?? dani.First(d => d.Datum == _danas);
        _puniDane = false;
    }

    private void NaDan(object sender, SelectionChangedEventArgs e)
    {
        if (!_puniDane) Osvezi(prinudno: true);
    }

    private void NaFilter(object sender, RoutedEventArgs e) => Osvezi(prinudno: true);

    private void Osvezi(bool prinudno = false)
    {
        if (_danas != DateTime.Today)
        {
            PopuniDane();
            prinudno = true;
        }

        // Read only when somebody can see it: a minimized window leaves the red number in the menu.
        if (Window.GetWindow(this) is { WindowState: not WindowState.Minimized }) App.Vm.PregledanDnevnik(Izabran);

        long revizija = DnevnikRada.Revizija;
        if (!prinudno && revizija == _revizija) return;
        _revizija = revizija;

        bool danas = Izabran == _danas;
        Oznaci.Visibility = KopirajDeset.Visibility = danas ? Visibility.Visible : Visibility.Collapsed;
        KopirajPrikazano.Visibility = danas ? Visibility.Collapsed : Visibility.Visible;

        bool samoGreske = SamoGreske.IsChecked == true;
        var redovi = Prikazani().Reverse()
            .Select(z => new RedDnevnika(z.Vreme.ToString("HH:mm:ss"), Opis(z), z.Vrsta)).ToArray();
        Zapisi.ItemsSource = redovi;
        Prazno.Text = Rec.T(samoGreske ? "Tog dana nema zabeleženih grešaka." : "Za taj dan nema zapisa.");
        Prazno.Visibility = redovi.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Errors are always in: with no filter, with details and alone.</summary>
    private IEnumerable<ZapisRada> Prikazani() => DnevnikRada.ZaDan(Izabran)
        .Where(z => z.Vrsta == VrstaZapisaRada.Greska
            || (SamoGreske.IsChecked != true && (Detalji.IsChecked == true || z.Vrsta != VrstaZapisaRada.Detalj)));

    private void NaOznaku(object sender, RoutedEventArgs e)
    {
        var opis = Rec.T("Trenutak označio operater.");
        DnevnikRada.Upisi(VrstaZapisaRada.Oznaka, opis);
        Dnevnik.Upisi(opis);
        PovratnaPoruka.Text = Rec.T("Trenutak je zabeležen.");
        Osvezi();
    }

    private void NaKopiranje(object sender, RoutedEventArgs e)
    {
        bool deset = sender == KopirajDeset;
        var redovi = deset ? DnevnikRada.PoslednjihDesetMinuta(DateTimeOffset.Now) : Prikazani().ToArray();
        if (redovi.Length == 0)
        {
            PovratnaPoruka.Text = Rec.T(deset ? "Nema zapisa u poslednjih 10 minuta." : "Za taj dan nema zapisa.");
            return;
        }
        try
        {
            Clipboard.SetText(string.Join(Environment.NewLine, redovi.Select(z => $"{z.Vreme:yyyy-MM-dd HH:mm:ss}  [{Naziv(z.Vrsta)}]  {z.Opis}")));
            PovratnaPoruka.Text = Rec.T(deset ? "Poslednjih 10 minuta je kopirano." : "Prikazani zapisi su kopirani.");
        }
        catch (ExternalException)
        {
            PovratnaPoruka.Text = Rec.T("Kopiranje nije uspelo. Pokušaj ponovo.");
        }
    }

    private static string Opis(ZapisRada z) => z.Vrsta == VrstaZapisaRada.Greska ? $"{Naziv(z.Vrsta)}: {z.Opis}" : z.Opis;

    private static string Naziv(VrstaZapisaRada vrsta) => Rec.T(vrsta switch
    {
        VrstaZapisaRada.Greska => "Greška",
        VrstaZapisaRada.Oznaka => "Oznaka",
        VrstaZapisaRada.Detalj => "Detalj",
        _ => "Događaj",
    });
}
