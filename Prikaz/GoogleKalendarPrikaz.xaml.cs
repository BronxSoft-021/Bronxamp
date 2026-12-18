using System.Windows;
using System.Windows.Controls;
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
    public string Izvor => Folder is { } folder ? Path.GetFileName(Path.TrimEndingDirectorySeparator(folder)) : Rec.T("Izaberi folder");
    [ObservableProperty] private bool _cela;
    [ObservableProperty] private bool _ukljucen = folder != null;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(ImaFolder)), NotifyPropertyChangedFor(nameof(Izvor))]
    private string? _folder = folder;
}

public partial class GoogleKalendarPrikaz : UserControl
{
    private readonly DanStrana _strana;
    private readonly DateTime _datum;
    private readonly CancellationTokenSource _zatvoren = new();
    private List<RedGoogleKalendara> _redovi = [];

    public GoogleKalendarPrikaz(DanStrana strana)
    {
        _strana = strana;
        _datum = strana.DatumPregleda;
        InitializeComponent();
        Loaded += async (_, _) => await UcitajSaAdrese();
        Unloaded += (_, _) => _zatvoren.Cancel();
    }

    private async void NaIcal(object sender, RoutedEventArgs e) => await UcitajSaAdrese();

    private async void NaPodesavanja(object sender, RoutedEventArgs e)
    {
        new PodesavanjaProzor { Owner = Window.GetWindow(this) }.ShowDialog();
        await UcitajSaAdrese();
    }

    private async Task UcitajSaAdrese()
    {
        string adresa = GoogleIcal.UcitajAdresu();
        Primeni.IsEnabled = false;
        Lista.ItemsSource = null;
        _redovi = [];
        Ical.IsEnabled = adresa.Length > 0;
        if (adresa.Length == 0)
        {
            Stanje.Text = Rec.T("Dodaj privatnu iCal adresu u Podešavanja → Opšte.");
            return;
        }

        PodesiKalendar.IsEnabled = Ical.IsEnabled = false;
        try
        {
            var termini = await GoogleIcal.Ucitaj(adresa, _datum, _zatvoren.Token);
            if (_zatvoren.IsCancellationRequested) return;
            string koren = _strana.FolderSema;
            var izabraniHit = _strana.HitNadjenSam ? null : _strana.IzabranHit?.Putanja;
            var redovi = await Task.Run(() =>
            {
                var folderi = Directory.Exists(koren) ? Directory.GetDirectories(koren) : [];
                var fajlovi = Directory.Exists(koren)
                    ? IzvorDana.Fajlovi(koren).Where(p => !string.Equals(p, izabraniHit, StringComparison.OrdinalIgnoreCase)).ToArray()
                    : [];
                return termini.Select(t =>
                {
                    _zatvoren.Token.ThrowIfCancellationRequested();
                    return new RedGoogleKalendara(t, GoogleKalendar.PredloziIzvor(t.Naziv, folderi, fajlovi));
                }).ToList();
            }, _zatvoren.Token);
            if (_zatvoren.IsCancellationRequested) return;
            _redovi = redovi;
            Lista.ItemsSource = _redovi;
            Stanje.Text = Rec.T(_redovi.Count == 0 ? "Za ovaj datum nema termina za uvoz."
                : "Proveri ponuđene foldere i označi termine koje želiš u šemi.");
        }
        catch (OperationCanceledException)
        {
            Stanje.Text = Rec.T("Učitavanje je prekinuto.");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException
            or System.Net.Http.HttpRequestException
            or InvalidOperationException or KeyNotFoundException or ArgumentException or FormatException
            or global::Ical.Net.Evaluation.EvaluationOutOfRangeException)
        {
            Stanje.Text = Rec.T("Učitavanje nije uspelo. Proveri izvor i pristup Google kalendaru.");
        }
        finally
        {
            PodesiKalendar.IsEnabled = Ical.IsEnabled = true;
            Primeni.IsEnabled = _redovi.Count > 0;
        }
    }

    private void NaFolder(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: RedGoogleKalendara red }) return;
        var izbor = new OpenFolderDialog { InitialDirectory = Directory.Exists(red.Folder) ? red.Folder : _strana.FolderSema };
        if (izbor.ShowDialog(Window.GetWindow(this)) != true) return;
        red.Folder = izbor.FolderName;
        red.Cela = false;
        red.Ukljucen = true;
    }

    private void NaFajl(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: RedGoogleKalendara red }) return;
        var izbor = new OpenFileDialog { Filter = DanPrikaz.FilterMuzike, InitialDirectory = _strana.FolderSema };
        if (izbor.ShowDialog(Window.GetWindow(this)) != true) return;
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
        Primeni.IsEnabled = false;
        try { await _strana.Slozi(); }
        finally { Primeni.IsEnabled = _redovi.Count > 0; }
    }
}
