using System.Text.Json;
using System.Windows;
using Bronxamp.Podaci;
using Bronxamp.Vm;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Win32;

namespace Bronxamp.Prikaz;

public sealed partial class RedGoogleKalendara(GoogleTermin termin, string? folder) : ObservableObject
{
    public GoogleTermin Termin { get; } = termin;
    public string Red => $"{Termin.Pocetak:HH:mm}–{(Termin.Kraj.Date > Termin.Pocetak.Date ? "24:00" : Termin.Kraj.ToString("HH:mm"))}  {Termin.Naziv}";
    public bool ImaFolder => Folder != null;
    public string Izvor => Folder ?? Rec.T("Izaberi folder sa muzikom za ovaj termin.");
    [ObservableProperty] private bool _cela;
    [ObservableProperty] private bool _ukljucen = folder != null;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(ImaFolder)), NotifyPropertyChangedFor(nameof(Izvor))]
    private string? _folder = folder;
}

public partial class GoogleKalendarProzor : Window
{
    private readonly DanStrana _strana;
    private readonly DateTime _datum;
    private readonly CancellationTokenSource _zatvoren = new();
    private List<RedGoogleKalendara> _redovi = [];

    public GoogleKalendarProzor(DanStrana strana)
    {
        _strana = strana;
        _datum = strana.DatumPregleda;
        InitializeComponent();
        Datum.Text = _datum.ToString("dd.MM.yyyy");
        Loaded += async (_, _) => await UcitajSaAdrese();
        Closed += (_, _) => _zatvoren.Cancel();
    }

    private async void NaIcal(object sender, RoutedEventArgs e) => await UcitajSaAdrese();

    private async void NaPodesavanja(object sender, RoutedEventArgs e)
    {
        new PodesavanjaProzor { Owner = this }.ShowDialog();
        await UcitajSaAdrese();
    }

    private async Task UcitajSaAdrese()
    {
        string adresa = GoogleIcal.UcitajAdresu();
        Ical.IsEnabled = adresa.Length > 0;
        if (adresa.Length == 0)
        {
            Stanje.Text = Rec.T("Dodaj privatnu iCal adresu u Podešavanja → Opšte.");
            return;
        }

        await Ucitaj(() => GoogleIcal.Ucitaj(adresa, _datum, _zatvoren.Token));
    }

    private async void NaGoogle(object sender, RoutedEventArgs e)
    {
        var izbor = new OpenFileDialog { Title = Rec.T("Izaberi Google OAuth datoteku za Desktop app"),
            Filter = "Google OAuth JSON (*.json)|*.json" };
        if (izbor.ShowDialog(this) != true) return;
        await Ucitaj(async () =>
        {
            using var rok = CancellationTokenSource.CreateLinkedTokenSource(_zatvoren.Token);
            rok.CancelAfter(TimeSpan.FromMinutes(3));
            Stanje.Text = Rec.T("Dovrši prijavu u pregledaču.");
            return await GoogleKalendar.Ucitaj(izbor.FileName, _datum, rok.Token);
        });
    }

    private async void NaDatoteku(object sender, RoutedEventArgs e)
    {
        var izbor = new OpenFileDialog { Title = Rec.T("Učitaj probni raspored"), Filter = "JSON (*.json)|*.json" };
        if (izbor.ShowDialog(this) != true) return;
        await Ucitaj(async () => GoogleKalendar.Termini(await File.ReadAllTextAsync(izbor.FileName, _zatvoren.Token), _datum));
    }

    private async Task<bool> Ucitaj(Func<Task<List<GoogleTermin>>> ucitaj)
    {
        Google.IsEnabled = Datoteka.IsEnabled = PodesiKalendar.IsEnabled = Ical.IsEnabled = Primeni.IsEnabled = false;
        Lista.ItemsSource = null;
        _redovi = [];
        try
        {
            var termini = await ucitaj();
            if (_zatvoren.IsCancellationRequested) return false;
            string koren = Directory.Exists(_strana.FolderSema) ? _strana.FolderSema : @"D:\Shema dana UG radija";
            var folderi = Directory.Exists(koren) ? Directory.GetDirectories(koren) : [];
            var izabraniHit = _strana.HitNadjenSam ? null : _strana.IzabranHit?.Putanja;
            var fajlovi = Directory.Exists(koren)
                ? IzvorDana.Fajlovi(koren).Where(p => !string.Equals(p, izabraniHit, StringComparison.OrdinalIgnoreCase)).ToArray()
                : [];
            _redovi = termini.Select(t =>
            {
                var folder = GoogleKalendar.PredloziIzvor(t.Naziv, folderi, fajlovi);
                return new RedGoogleKalendara(t, folder);
            }).ToList();
            Lista.ItemsSource = _redovi;
            Stanje.Text = Rec.T(_redovi.Count == 0 ? "Za ovaj datum nema termina za uvoz."
                : "Proveri ponuđene foldere i označi termine koje želiš u šemi.");
            return true;
        }
        catch (OperationCanceledException)
        {
            Stanje.Text = Rec.T("Učitavanje je prekinuto.");
            return false;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException
            or System.Net.Http.HttpRequestException or System.Net.HttpListenerException
            or System.Net.Sockets.SocketException or System.ComponentModel.Win32Exception
            or InvalidOperationException or KeyNotFoundException or ArgumentException or FormatException
            or global::Ical.Net.Evaluation.EvaluationOutOfRangeException)
        {
            Stanje.Text = Rec.T("Učitavanje nije uspelo. Proveri izvor i pristup Google kalendaru.");
            return false;
        }
        finally
        {
            Google.IsEnabled = Datoteka.IsEnabled = PodesiKalendar.IsEnabled = Ical.IsEnabled = true;
            Primeni.IsEnabled = _redovi.Count > 0;
        }
    }

    private void NaFolder(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: RedGoogleKalendara red }) return;
        var izbor = new OpenFolderDialog { InitialDirectory = red.Folder ?? _strana.FolderSema };
        if (izbor.ShowDialog(this) != true) return;
        red.Folder = izbor.FolderName;
        red.Cela = false;
        red.Ukljucen = true;
    }

    private void NaFajl(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: RedGoogleKalendara red }) return;
        var izbor = new OpenFileDialog { Filter = DanPrikaz.FilterMuzike, InitialDirectory = _strana.FolderSema };
        if (izbor.ShowDialog(this) != true) return;
        red.Folder = izbor.FileName;
        red.Cela = true;
        red.Ukljucen = true;
    }

    private async void NaPrimenu(object sender, RoutedEventArgs e)
    {
        var oznaceni = _redovi.Where(r => r.Ukljucen && r.Folder != null).ToList();
        int dodato = _strana.DodajTermineKalendara(_datum, oznaceni.Select(r => (r.Termin, r.Folder!, r.Cela)));
        Stanje.Text = Rec.T("Dodato: {0} od {1} označenih termina. Zauzeti počeci se preskaču.", dodato, oznaceni.Count);
        if (dodato == 0) return;
        await _strana.Slozi();
    }
}
