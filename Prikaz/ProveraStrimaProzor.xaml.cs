using System.Windows;
using Bronxamp.Vm;
using Bronxamp.Zvuk;

namespace Bronxamp.Prikaz;

public partial class ProveraStrimaProzor : Window
{
    private readonly GlavniVm _vm;
    private CancellationTokenSource? _provera;

    public ProveraStrimaProzor(GlavniVm vm)
    {
        _vm = vm;
        InitializeComponent();
        DataContext = vm.Plejer;
        Adresa.Text = vm.Podesavanja.StreamJavniUrl;
        Closed += (_, _) => _provera?.Cancel();
    }

    private async void NaProveru(object sender, RoutedEventArgs e)
    {
        if (!ProveraStrima.ProbajAdresu(Adresa.Text, out var adresa))
        {
            Rezultat.Text = Rec.T("Unesi javnu HTTP ili HTTPS adresu strima.");
            return;
        }

        using var provera = new CancellationTokenSource();
        _provera = provera;
        Proveri.IsEnabled = false;
        Adresa.IsReadOnly = true;
        Rezultat.Text = Rec.T("Proveravam zvuk…");
        try
        {
            var ishod = await ProveraStrima.Proveri(adresa, provera.Token);
            Rezultat.Text = Rec.T(ishod switch
            {
                RezultatStrima.Zvuk => "Na adresi za slušanje ima zvuka.",
                RezultatStrima.Tisina => "Na strimu je izmerena tišina.",
                RezultatStrima.NemaAudioPodataka => "Adresa nije vratila prepoznatljiv zvuk.",
                RezultatStrima.Isteklo => "Isteklo je vreme za proveru.",
                _ => "Adresa za slušanje nije dostupna.",
            }) + $"  ({DateTime.Now:HH:mm:ss})";
            _vm.Podesavanja.StreamJavniUrl = adresa.AbsoluteUri;
            _vm.Podesavanja.Sacuvaj();
        }
        catch (OperationCanceledException) when (provera.IsCancellationRequested) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Dnevnik.Greska("Provera zvuka", ex);
            Rezultat.Text = Rec.T("Provera zvuka nije uspela.");
        }
        finally
        {
            _provera = null;
            Proveri.IsEnabled = true;
            Adresa.IsReadOnly = false;
        }
    }
}
