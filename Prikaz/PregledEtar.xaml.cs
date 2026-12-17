using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Bronxamp.Podaci;
using Bronxamp.Vm;
using Bronxamp.Zvuk;

namespace Bronxamp.Prikaz;

public partial class PregledEtar : UserControl
{
    private readonly DispatcherTimer _sat = new() { Interval = TimeSpan.FromSeconds(1) };
    private Uri? _adresa;
    private string? _cilj;
    private CancellationTokenSource? _provera;
    private string? _ishod;
    private DateTimeOffset? _provereno;
    private DateTimeOffset _sledecaProvera;
    private bool _biloPovezano;
    private bool _pratim;

    public PregledEtar()
    {
        InitializeComponent();
        _sat.Tick += (_, _) => Osvezi();
        Loaded += (_, _) => PratiVidljivost();
        IsVisibleChanged += (_, _) => PratiVidljivost();
        Unloaded += (_, _) => ZaustaviPracenje();
    }

    private void PratiVidljivost()
    {
        if (!IsLoaded || !IsVisible)
        {
            ZaustaviPracenje();
            return;
        }
        if (_pratim) return;

        _pratim = true;
        Rec.Promenjen += Prikazi;
        _sat.Start();
        Osvezi();
        Prikazi();
    }

    private void ZaustaviPracenje()
    {
        if (!_pratim) return;

        _pratim = false;
        Rec.Promenjen -= Prikazi;
        _sat.Stop();
        _provera?.Cancel();
        _biloPovezano = false;
    }

    private void Osvezi()
    {
        OsveziAdresu();
        bool povezano = DataContext is PlejerVm { PovezanNaServer: true };
        if (povezano && !_biloPovezano) _sledecaProvera = DateTimeOffset.MinValue;
        _biloPovezano = povezano;
        if (povezano && _adresa != null && _provera == null && DateTimeOffset.UtcNow >= _sledecaProvera)
            _ = Proveri(_adresa);
    }

    private void OsveziAdresu()
    {
        var profil = App.Vm.Plejer.ProfilZaSlusanje;
        ProveraStrima.ProbajAdresu(profil?.AdresaSlusaoca, out var adresa);
        if (_cilj == profil?.Id && _adresa == adresa) return;

        _provera?.Cancel();
        _cilj = profil?.Id;
        _adresa = adresa;
        _ishod = null;
        _provereno = null;
        _sledecaProvera = DateTimeOffset.MinValue;
        Prikazi();
    }

    private async void NaProveru(object sender, RoutedEventArgs e)
    {
        OsveziAdresu();
        if (_adresa == null)
        {
            if (App.Vm.Plejer.ProfilZaSlusanje is not { } profil) return;
            new ProveraStrimaProzor(profil, adresa =>
            {
                var p = App.Vm.Podesavanja;
                int indeks = p.ProfiliEmitovanja.FindIndex(k => k.Id == profil.Id);
                if (indeks < 0) return;
                p.ProfiliEmitovanja[indeks] = p.ProfiliEmitovanja[indeks] with { AdresaSlusaoca = adresa };
                p.Sacuvaj();
            }) { Owner = Window.GetWindow(this) }.ShowDialog();
            Osvezi();
            return;
        }
        if (_provera == null) await Proveri(_adresa);
    }

    private void NaDnevnikRada(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is not { } vlasnik) return;
        if (vlasnik.OwnedWindows.OfType<DnevnikRadaPrikaz>().FirstOrDefault() is { } otvoreni)
        {
            if (otvoreni.WindowState == WindowState.Minimized) otvoreni.WindowState = WindowState.Normal;
            otvoreni.Activate();
            return;
        }
        new DnevnikRadaPrikaz { Owner = vlasnik }.Show();
    }

    private async Task Proveri(Uri adresa)
    {
        using var provera = new CancellationTokenSource();
        _provera = provera;
        Prikazi();
        try
        {
            var rezultat = await ProveraStrima.Proveri(adresa, provera.Token);
            OsveziAdresu();
            if (!provera.IsCancellationRequested)
                Zabelezi(ProveraStrimaProzor.KljucIshoda(rezultat));
        }
        catch (OperationCanceledException) when (provera.IsCancellationRequested) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Dnevnik.Greska("Provera zvuka", ex);
            if (!provera.IsCancellationRequested) Zabelezi("Provera zvuka nije uspela.");
        }
        finally
        {
            _provera = null;
            if (_pratim) Prikazi();
        }
    }

    private void Zabelezi(string ishod)
    {
        if (_ishod != ishod)
        {
            bool imaZvuka = ishod == ProveraStrimaProzor.KljucIshoda(RezultatStrima.Zvuk);
            DnevnikRada.Upisi(imaZvuka ? VrstaZapisaRada.Dogadjaj : VrstaZapisaRada.Greska, Rec.T(ishod));
        }
        _ishod = ishod;
        _provereno = DateTimeOffset.Now;
        _sledecaProvera = DateTimeOffset.UtcNow.AddSeconds(30);
    }

    private void Prikazi()
    {
        StanjeZvuka.Text = Rec.T(_adresa == null ? "Adresa za slušanje nije podešena."
            : _provera is { IsCancellationRequested: false } ? "Proveravam zvuk…"
            : _ishod ?? "Zvuk još nije proveren.");
        StanjeZvuka.Foreground = FindResource("Tekst") as Brush;
        if (_provera == null && _ishod != null)
            StanjeZvuka.Foreground = _ishod == ProveraStrimaProzor.KljucIshoda(RezultatStrima.Zvuk)
                ? Brushes.LightGreen : FindResource("Upozorenje") as Brush;
        StanjeZvuka.ToolTip = _provereno is { } vreme
            ? $"{StanjeZvuka.Text}\n{Rec.T("Poslednja provera u {0}", vreme.ToString("HH:mm:ss"))}"
            : StanjeZvuka.Text;
        ProveriZvuk.Content = Rec.T(_adresa == null ? "Podesi adresu" : "Proveri zvuk");
        ProveriZvuk.IsEnabled = _provera == null;
    }
}
