using Bronxamp.Prikaz;
using Bronxamp.Zvuk;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Bronxamp.Vm;

/// <summary>"Measure the delay" on the On air page. It lives here so that leaving the page does not stop it.</summary>
public partial class PlejerVm
{
    [ObservableProperty] private string _kasnjenjeTekst = "";

    [RelayCommand]
    private async Task IzmeriKasnjenje()
    {
        if (!PovezanNaServer)
        {
            KasnjenjeTekst = Rec.T("Kašnjenje se meri dok je emitovanje uključeno i muzika svira.");
            return;
        }
        if (!ProveraStrima.ProbajAdresu(ProfilZaSlusanje?.AdresaSlusaoca, out var adresa))
        {
            KasnjenjeTekst = Rec.T("Za merenje prvo podesi adresu za slušanje.");
            return;
        }
        double? sekundi = null;
        try
        {
            KasnjenjeTekst = Rec.T("Merim kašnjenje, još {0} s. Neka muzika svira.", Kasnjenje.Priprema + Kasnjenje.Slusanje);
            sekundi = await Kasnjenje.Izmeri(() => _zvuk.Mikser, _zvuk.Frekvencija, adresa,
                s => KasnjenjeTekst = Rec.T("Merim kašnjenje, još {0} s. Neka muzika svira.", s), CancellationToken.None);
        }
        // Whatever goes wrong with a measurement, the programme goes on.
        catch (Exception ex)
        {
            Dnevnik.Greska("Merenje kašnjenja", ex);
        }
        var sada = DateTime.Now.ToString("HH:mm");
        if (sekundi is not { } s)
        {
            KasnjenjeTekst = Rec.T("Kašnjenje nije izmereno ({0}). Pusti pesmu sa promenama u jačini i probaj ponovo.", sada);
            return;
        }
        KasnjenjeTekst = Rec.T("Kašnjenje do slušaoca: {0} s ({1})", s.ToString("0.0"), sada);
        DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, KasnjenjeTekst);
    }
}
