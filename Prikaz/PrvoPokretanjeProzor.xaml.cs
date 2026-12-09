using System.Windows;
using Bronxamp.Vm;
using Bronxamp.Zvuk;
using Microsoft.Win32;

namespace Bronxamp.Prikaz;

public partial class PrvoPokretanjeProzor : Window
{
    private readonly GlavniVm _vm;
    private readonly Preslusavanje _proba = new();
    private readonly IReadOnlyList<IzlazniUredjaj> _izlazi = ZvukPlejer.Uredjaji();
    private readonly IReadOnlyList<IzlazniUredjaj> _slusalice = PlejerVm.StvarniUredjaji();
    private string? _ton;
    private string? _folder;

    public PrvoPokretanjeProzor(GlavniVm vm)
    {
        _vm = vm;
        InitializeComponent();
        Izlaz.ItemsSource = _izlazi.Select(u => u.Naziv).ToArray();
        Slusalice.ItemsSource = _slusalice.Select(u => u.Naziv).ToArray();
        Izlaz.SelectedItem = _izlazi.FirstOrDefault(u => u.Naziv == (vm.Podesavanja.Izlaz ?? "Default"))?.Naziv
                            ?? _izlazi.FirstOrDefault(u => u.Podrazumevani)?.Naziv;
        Slusalice.SelectedItem = vm.Podesavanja.Slusalice;
        Closed += (_, _) =>
        {
            _proba.Dispose();
            if (_ton != null)
            {
                try { File.Delete(_ton); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    Dnevnik.Greska("Brisanje probnog tona", ex);
                }
            }
        };
    }

    private void NaDalje(object sender, RoutedEventArgs e)
    {
        if (Koraci.SelectedIndex < Koraci.Items.Count - 1) Koraci.SelectedIndex++;
    }

    private void NaPromenuKoraka(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (!ReferenceEquals(e.Source, Koraci) || Dalje == null) return;
        Dalje.IsEnabled = Koraci.SelectedIndex < Koraci.Items.Count - 1;
        Rezultat.Text = "";
    }

    private void NaProbniTon(object sender, RoutedEventArgs e)
    {
        bool glavni = Koraci.SelectedIndex == 0;
        var naziv = (glavni ? Izlaz : Slusalice).SelectedItem as string;
        var uredjaj = (glavni ? _izlazi : _slusalice).FirstOrDefault(u => u.Naziv == naziv);
        if (uredjaj == null)
        {
            Rezultat.Text = Rec.T("Izaberi uređaj.");
            return;
        }
        try
        {
            if (_ton == null)
            {
                var putanja = Path.Combine(Path.GetTempPath(), $"bronxamp-proba-{Guid.NewGuid():N}.wav");
                PlejerVm.NapisiTon(putanja, 2, 440, 0.05);
                _ton = putanja;
            }
            Rezultat.Text = Rec.T(_proba.Pusti(_ton, uredjaj.Broj) ? "Probni ton je pokrenut." : "Uređaj nije dostupan.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Dnevnik.Greska("Probni ton", ex);
            Rezultat.Text = Rec.T("Probni ton nije uspeo.");
        }
    }

    private void NaFolder(object sender, RoutedEventArgs e)
    {
        var dijalog = new OpenFolderDialog { Title = Rec.T("Izaberi folder sa muzikom") };
        if (dijalog.ShowDialog(this) != true) return;
        _folder = dijalog.FolderName;
        Folder.Text = _folder;
    }

    private async void NaIcecast(object sender, RoutedEventArgs e)
    {
        ProveriIcecast.IsEnabled = false;
        Rezultat.Text = Rec.T("Proveravam vezu…");
        try
        {
            string poruka = await _vm.Plejer.TestirajLokalnoEmitovanje();
            if (IsVisible && Koraci.SelectedIndex == 3) Rezultat.Text = poruka;
        }
        finally
        {
            ProveriIcecast.IsEnabled = true;
        }
    }

    private void NaSacuvaj(object sender, RoutedEventArgs e)
    {
        var p = _vm.Podesavanja;
        if (Izlaz.SelectedItem is string izlaz)
        {
            if (!_vm.Plejer.PostaviIzlaz(izlaz))
            {
                Koraci.SelectedIndex = 0;
                Rezultat.Text = Rec.T("Izlaz „{0}“ nije dostupan.", izlaz);
                return;
            }
            p.Izlaz = izlaz == "Default" ? null : izlaz;
        }
        if (Slusalice.SelectedItem is string slusalice) p.Slusalice = slusalice;
        if (_folder != null) _vm.DodajFolder(_folder);
        p.Sacuvaj();
        DialogResult = true;
    }
}
