using System.Windows;
using Bronxamp.Podaci;
using Bronxamp.Vm;
using Microsoft.Win32;

namespace Bronxamp.Prikaz;

public partial class VestiProzor : Window
{
    private readonly DanStrana _strana;
    private string _putanja = "";

    public VestiProzor(DanStrana strana)
    {
        _strana = strana;
        InitializeComponent();
        Datum.Text = strana.DatumPregleda.ToString("dd.MM.yyyy");
        if (strana.VestiZaDatum is { } vesti)
        {
            _putanja = vesti.Putanja;
            Sati.Text = vesti.Sati;
            PreHita.IsChecked = vesti.PreHita;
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
        if (_strana.ZakaziVesti(new VestiZaDan(_putanja, Sati.Text.Trim(), PreHita.IsChecked == true))) Close();
        else Poruka.Text = Rec.T("Proveri audio fajl i upisane termine vesti.");
    }

    private void NaUkloni(object sender, RoutedEventArgs e)
    {
        if (_strana.ZakaziVesti(null)) Close();
    }
}
