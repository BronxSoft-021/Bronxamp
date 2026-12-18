using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Bronxamp.Prikaz;

public partial class DnevnikRadaPrikaz : Window
{
    private readonly DispatcherTimer _sat = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private long _revizija = -1;

    public DnevnikRadaPrikaz()
    {
        InitializeComponent();
        _sat.Tick += (_, _) => Osvezi();
        Loaded += (_, _) => PratiVidljivost();
        IsVisibleChanged += (_, _) => PratiVidljivost();
        Unloaded += (_, _) => _sat.Stop();
    }

    private void PratiVidljivost()
    {
        if (!IsLoaded || !IsVisible)
        {
            _sat.Stop();
            return;
        }
        Osvezi(prinudno: true);
        _sat.Start();
    }

    private void NaFilter(object sender, RoutedEventArgs e) => Osvezi(prinudno: true);

    private void Osvezi(bool prinudno = false)
    {
        long revizija = DnevnikRada.Revizija;
        if (!prinudno && revizija == _revizija) return;
        _revizija = revizija;
        bool samoGreske = SamoGreske.IsChecked == true;
        var redovi = DnevnikRada.Snimak().Reverse()
            .Where(z => samoGreske ? z.Vrsta == VrstaZapisaRada.Greska
                : Detalji.IsChecked == true || z.Vrsta != VrstaZapisaRada.Detalj)
            .Select(z => Red(z, "HH:mm:ss")).ToArray();
        Zapisi.ItemsSource = redovi;
        Prazno.Text = Rec.T(samoGreske ? "Nema zabeleženih grešaka u ovoj sesiji." : "Još nema zapisa u ovoj sesiji.");
        Prazno.Visibility = redovi.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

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
        var redovi = DnevnikRada.PoslednjihDesetMinuta(DateTimeOffset.Now);
        if (redovi.Length == 0)
        {
            PovratnaPoruka.Text = Rec.T("Nema zapisa u poslednjih 10 minuta.");
            return;
        }
        try
        {
            Clipboard.SetText(string.Join(Environment.NewLine, redovi.Select(z => Red(z, "yyyy-MM-dd HH:mm:ss"))));
            PovratnaPoruka.Text = Rec.T("Poslednjih 10 minuta je kopirano.");
        }
        catch (ExternalException)
        {
            PovratnaPoruka.Text = Rec.T("Kopiranje nije uspelo. Pokušaj ponovo.");
        }
    }

    private static string Red(ZapisRada zapis, string format)
    {
        var vrsta = Rec.T(zapis.Vrsta switch
        {
            VrstaZapisaRada.Greska => "Greška",
            VrstaZapisaRada.Oznaka => "Oznaka",
            VrstaZapisaRada.Detalj => "Detalj",
            _ => "Događaj",
        });
        return $"{zapis.Vreme.ToString(format)}  [{vrsta}]  {zapis.Opis}";
    }
}
