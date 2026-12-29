using System.Windows;
using System.Windows.Threading;
using Bronxamp.Podaci;
using Bronxamp.Prikaz;
using Bronxamp.Sistem;
using Bronxamp.Vm;

namespace Bronxamp;

public partial class App : Application
{
    private JedanPrimerak? _primerak;
    private WindowsMediji? _mediji;
    private WindowState _poslednjeStanje = WindowState.Normal;

    public static App Trenutni => (App)Current;
    public static GlavniVm Vm { get; private set; } = null!;

    /// <summary>Windows is logging off or shutting down: then the program closes even while it is on air.</summary>
    public static bool SistemSeGasi { get; private set; }

    protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
    {
        SistemSeGasi = true;
        Cuvar.Prati(false);
        base.OnSessionEnding(e);
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += NaGresku;
        AppDomain.CurrentDomain.UnhandledException += (_, a) => Dnevnik.Greska("Neobrađena greška", a.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, a) =>
        {
            Dnevnik.Greska("Zadatak", a.Exception);
            a.SetObserved();
        };

        if (e.Args is [Cuvar.Argument, var broj, ..] && int.TryParse(broj, out int pid))
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            new Thread(() =>
            {
                try { Cuvar.Cuvaj(pid, () => SistemSeGasi); }
                catch (Exception ex) { Dnevnik.Greska("Čuvar programa", ex); }
                Dispatcher.BeginInvoke(() => Shutdown());
            }) { IsBackground = true, Name = "Cuvar" }.Start();
            return;
        }

        // A second start only hands its request over to the running player.
        _primerak = new JedanPrimerak();
        if (!_primerak.Prvi)
        {
            if (!_primerak.Posalji(string.Join(' ', e.Args)))
                MessageBox.Show("Bronxamp već radi, ali kao administrator, pa ne može da se otvori odavde.\nZatvori ga, pa ga pokreni ponovo sa ikonice.\n\n"
                    + "Bronxamp is already running as administrator, so it cannot be opened from here.\nClose it and start it again from the icon.", "BronxSoft Bronxamp");
            Shutdown();
            return;
        }

        var uvod = PrikaziUvod(e.Args);
        bool prviPut = !File.Exists(Putanje.Podesavanja);

        // The language has to be known before the menu and the window are built.
        Rec.Jezik = Podesavanja.Ucitaj().Jezik;
        DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Rec.T("Bronxamp {0} je pokrenut.", Verzije.Trenutna));

        // Every window and page is translated when it loads, and again when the language changes.
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
            new RoutedEventHandler((s, _) => PrevodSvega.Primeni(s as DependencyObject)));
        EventManager.RegisterClassHandler(typeof(System.Windows.Controls.UserControl), FrameworkElement.LoadedEvent,
            new RoutedEventHandler((s, _) => PrevodSvega.Primeni(s as DependencyObject)));
        Rec.Promenjen += PrevodSvega.PrimeniNaSve;

        Vm = new GlavniVm(Dispatcher, e.Args.Contains("--bez-zvuka"));
        // The screen tests run this class inside their own program, which must not be started again as a guard.
        if (System.Reflection.Assembly.GetEntryAssembly() == typeof(App).Assembly) Vm.Dan.ProgramDana += Cuvar.Prati;
        var prozor = new GlavniProzor(Vm);
        MainWindow = prozor;
        prozor.Show();
        uvod?.Close(TimeSpan.FromMilliseconds(400));

        _primerak.Stiglo += poruka => Dispatcher.BeginInvoke(() => NaPoruku(poruka));
        _primerak.Slusaj();

        _mediji = new WindowsMediji(Vm.Plejer, Vm.Omoti, Dispatcher);
        Vm.NedavniPromenjeni += () => SkokLista.Osvezi(Vm.Katalog);

        _ = PokreniAsync(e.Args, prviPut);
    }

    /// <summary>The logo, on screen while the library opens. Test runs go without it.</summary>
    private static SplashScreen? PrikaziUvod(string[] argumenti)
    {
        if (argumenti.Contains("--bez-zvuka")) return null;
        try
        {
            var uvod = new SplashScreen(typeof(App).Assembly, "assets/uvod.png");
            uvod.Show(false, true);
            return uvod;
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException)
        {
            Dnevnik.Greska("Uvodni ekran", ex);
            return null;
        }
    }

    private async Task PokreniAsync(string[] argumenti, bool prviPut)
    {
        await Vm.PokreniAsync();
        SkokLista.Osvezi(Vm.Katalog);
        NaPoruku(string.Join(' ', argumenti));
        if (prviPut && !argumenti.Contains("--bez-zvuka") && MainWindow is { IsVisible: true } prozor)
        {
            new PrvoPokretanjeProzor(Vm) { Owner = prozor }.ShowDialog();
            Vm.Podesavanja.Sacuvaj();
        }
    }

    /// <summary>Handles "--album 123" from the taskbar list. Anything else just brings the window forward.</summary>
    private void NaPoruku(string poruka)
    {
        var delovi = poruka.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int indeks = Array.IndexOf(delovi, "--album");
        if (indeks >= 0 && indeks + 1 < delovi.Length && long.TryParse(delovi[indeks + 1], out long id) &&
            Vm.Katalog.NadjiAlbum(id) is { } album)
        {
            Vm.PustiAlbum(album);
        }
        VratiProzor();
    }

    public void VratiProzor()
    {
        var prozor = MainWindow;
        if (prozor == null) return;
        if (prozor.WindowState == WindowState.Minimized) prozor.WindowState = _poslednjeStanje;
        prozor.Show();
        prozor.Activate();
    }

    private static void NaGresku(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Dnevnik.Greska("Greška u prozoru", e.Exception);
        e.Handled = true;
    }

    public void NaPromenuProzora(WindowState stanje)
    {
        if (stanje != WindowState.Minimized) _poslednjeStanje = stanje;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Cuvar.Prati(false);
        _mediji?.Dispose();
        _primerak?.Dispose();
        Vm?.Dispose();
        if (Vm != null) DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Rec.T("Bronxamp je zatvoren."));
        base.OnExit(e);
    }
}
