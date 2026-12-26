using System.Windows;
using System.Windows.Controls;
using Bronxamp.Vm;
using Microsoft.Win32;

namespace Bronxamp.Prikaz;

public partial class JinglPaleta : UserControl
{
    public JinglPaleta()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Osvezi();
        Loaded += (_, _) =>
        {
            Rec.Promenjen += Osvezi;
            Osvezi();
        };
        Unloaded += (_, _) => Rec.Promenjen -= Osvezi;
    }

    private PlejerVm? Plejer => DataContext as PlejerVm;

    private void Osvezi()
    {
        Naslov.Text = Rec.T("Jingl paleta");
        Objasnjenje.Text = " · " + Rec.T("jingl ide preko muzike, a muzika se dok traje utiša");
        if (Plejer is not { } plejer) return;
        Dugmad.Visibility = plejer.PaletaSakrivena ? Visibility.Collapsed : Visibility.Visible;
        Uredi.Visibility = Dugmad.Visibility;
        Sakrij.Content = Rec.T(plejer.PaletaSakrivena ? "Prikaži" : "Sakrij");
        foreach (var dugme in plejer.Paleta) dugme.OsveziPolja();
    }

    private void NaSakrij(object sender, RoutedEventArgs e)
    {
        if (Plejer is not { } plejer) return;
        plejer.PaletaSakrivena = !plejer.PaletaSakrivena;
        Uredi.IsChecked = false;
        Osvezi();
    }

    // In editing mode, and on a free button, a click chooses the file; otherwise it plays.
    private void NaDugme(object sender, RoutedEventArgs e)
    {
        if (Plejer is not { } plejer || ((FrameworkElement)sender).DataContext is not DugmePalete dugme) return;
        if (Uredi.IsChecked != true && !dugme.Prazno)
        {
            plejer.PritisniPaletu(dugme.Mesto);
            return;
        }
        var izbor = new OpenFileDialog
        {
            Title = Rec.T("Izaberi jingl za {0}", dugme.Taster),
            Filter = DanPrikaz.FilterMuzike,
            InitialDirectory = dugme.Prazno ? plejer.FolderPalete : Path.GetDirectoryName(dugme.Putanja),
        };
        if (izbor.ShowDialog(Window.GetWindow(this)) == true) plejer.PostaviDugme(dugme.Mesto, izbor.FileName);
    }
}
