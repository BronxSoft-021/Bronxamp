using System.Windows;
using Bronxamp.Podaci;
using Bronxamp.Vm;
using Microsoft.Win32;

namespace Bronxamp.Prikaz;

public partial class VestiProzor : Window
{
    private readonly DanStrana _strana;
    private string _putanja = "";
    public const string SatiOd9 = "9:00, 11:00, 13:00, 15:00", SatiOd10 = "10:00, 12:00, 14:00, 16:00";

    public VestiProzor(DanStrana strana)
    {
        _strana = strana;
        InitializeComponent();
        Datum.Text = strana.DatumPregleda.ToString("dd.MM.yyyy");
        if (strana.VestiZaDatum is { } vesti)
        {
            _putanja = vesti.Putanja;
            // Times saved another way select neither, so the choice is made again.
            var sati = DanStrana.TerminiVesti(vesti.Sati);
            Od9.IsChecked = vesti.PreHita && sati.SequenceEqual(DanStrana.TerminiVesti(SatiOd9));
            Od10.IsChecked = !vesti.PreHita && sati.SequenceEqual(DanStrana.TerminiVesti(SatiOd10));
        }
        OsveziFajl();
    }

    private void OsveziFajl() => Fajl.Text = _putanja.Length > 0 ? Path.GetFileName(_putanja) : Rec.T("Izaberi audio fajl");

    private void NaFajl(object sender, RoutedEventArgs e)
    {
        var izbor = new OpenFileDialog { Filter = DanPrikaz.FilterMuzike, InitialDirectory = _strana.FolderSema };
        if (izbor.ShowDialog(this) != true) return;
        _putanja = izbor.FileName;
        OsveziFajl();
    }

    private void NaSacuvaj(object sender, RoutedEventArgs e)
    {
        if ((Od9.IsChecked == true || Od10.IsChecked == true)
            && _strana.ZakaziVesti(new VestiZaDan(_putanja, Od9.IsChecked == true ? SatiOd9 : SatiOd10, Od9.IsChecked == true))) Close();
        else Poruka.Text = Rec.T("Izaberi audio fajl i kada vesti idu.");
    }

    private void NaUkloni(object sender, RoutedEventArgs e)
    {
        if (_strana.ZakaziVesti(null)) Close();
    }
}
