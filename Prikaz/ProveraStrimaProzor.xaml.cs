using System.Windows;
using Bronxamp.Podaci;
using Bronxamp.Zvuk;

namespace Bronxamp.Prikaz;

public partial class ProveraStrimaProzor : Window
{
    private readonly Action<string>? _zapamti;
    private CancellationTokenSource? _provera;

    public ProveraStrimaProzor(ProfilEmitovanja profil, Action<string>? zapamti = null)
    {
        _zapamti = zapamti;
        InitializeComponent();
        CiljProvere.Text = profil.Id == ProfilEmitovanja.LokalniId ? Rec.T(profil.Naziv) : profil.Naziv;
        Adresa.Text = profil.AdresaSlusaoca;
        Closed += (_, _) => _provera?.Cancel();
    }

    internal static string KljucIshoda(RezultatStrima ishod) => ishod switch
    {
        RezultatStrima.Zvuk => "Na adresi za slušanje ima zvuka.",
        RezultatStrima.Tisina => "Na strimu je izmerena tišina.",
        RezultatStrima.NemaAudioPodataka => "Adresa nije vratila prepoznatljiv zvuk.",
        RezultatStrima.Isteklo => "Isteklo je vreme za proveru.",
        _ => "Adresa za slušanje nije dostupna.",
    };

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
            Rezultat.Text = Rec.T(KljucIshoda(ishod)) + $"  ({DateTime.Now:HH:mm:ss})";
            if (!provera.IsCancellationRequested) _zapamti?.Invoke(adresa.AbsoluteUri);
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
