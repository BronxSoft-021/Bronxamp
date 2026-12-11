using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Bronxamp.Podaci;
using Bronxamp.Vm;
using Microsoft.Win32;

namespace Bronxamp.Prikaz;

public partial class PodesavanjaProzor : Window
{
    /// <summary>Same order as the list "44.1 / 48 / 32 / 22.05 kHz / Auto" (0 = the sound card's rate). MP3 allows nothing above 48 kHz.</summary>
    private static readonly int[] UcestanostiStrima = { 44100, 48000, 32000, 22050, 0 };

    private const string Podrazumevani = "Podrazumevani izlaz";
    private const string Automatski = "Automatski (prvi koji nije glavni)";

    private readonly GlavniVm _vm = App.Vm;

    private bool _jezikSpreman;
    private List<string> _naziviUredjaja = [];
    private int _brojUklonjenih;
    private string _sacuvanaIcalAdresa = "";
    private CancellationTokenSource? _testKalendara;
    private ObradaZvuka? _pregledZvuka;
    private bool _probaPreslusavanja;

    /// <summary>One Zeno station as typed in the window; the password stays plain only while the window is open.</summary>
    private sealed class Stanica
    {
        public string Server = "", Mount = "", Korisnik = "", Lozinka = "";
        public int Port = 80;
    }

    private readonly Stanica _test = new(), _etar = new();
    private CiljEmitovanja _cilj, _bioCilj;
    private bool _menjaCilj;

    public PodesavanjaProzor()
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height - 24;
        SourceInitialized += (_, _) => Sistem.ProzorStil.ZaobljeneIvice(this);

        var p = _vm.Podesavanja;
        IcalAdresa.Password = _sacuvanaIcalAdresa = GoogleIcal.UcitajAdresu();
        TestKalendara.IsEnabled = _sacuvanaIcalAdresa.Length > 0;
        Closed += (_, _) => _testKalendara?.Cancel();
        Jezik.SelectedItem = Jezik.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (string?)i.Tag == p.Jezik) ?? Jezik.Items[0];
        _jezikSpreman = true;
        OsveziFoldere();
        PutanjaJinglova.Text = p.FolderJinglovi;
        Prelaz.Value = p.Prelaz;
        PrelazUAlbumima.IsChecked = p.PrelazUAlbumima;
        LimiterPolje.IsChecked = p.Limiter;
        NormalizujPolje.IsChecked = p.Normalizuj;
        CiljLufs.Text = p.CiljLufs.ToString(CultureInfo.InvariantCulture);
        PragDb.Text = p.PragDb.ToString("0.#", CultureInfo.InvariantCulture);
        EkvilajzerGlavnogIzlaza.IsChecked = p.EkvilajzerGlavnogIzlaza;
        BasGlavnogIzlaza.Value = p.BasGlavnogIzlaza;
        SrednjiGlavnogIzlaza.Value = p.SrednjiGlavnogIzlaza;
        VisokiGlavnogIzlaza.Value = p.VisokiGlavnogIzlaza;
        Nedelja.Text = p.UpozorenjeNedelja.ToString();

        _vm.Skener.NapredakMerenja += NaMerenje;
        Closed += (_, _) => _vm.Skener.NapredakMerenja -= NaMerenje;

        PodesiUredjaje(p.Izlaz, p.Slusalice);
        OsveziStatusIzlaza();
        EkvilajzerPreslusavanja.IsChecked = p.EkvilajzerPreslusavanja;
        BasPreslusavanja.Value = p.BasPreslusavanja;
        SrednjiPreslusavanja.Value = p.SrednjiPreslusavanja;
        VisokiPreslusavanja.Value = p.VisokiPreslusavanja;
        _pregledZvuka = ObradaZvuka.Iz(p);
        Closed += (_, _) => _vm.Plejer.PodesiObraduZvuka(ObradaZvuka.Iz(p));
        Closed += (_, _) => PrekiniProbuPreslusavanja();

        _etar.Server = p.StreamServer; _etar.Port = p.StreamPort; _etar.Mount = p.StreamMount;
        _etar.Korisnik = p.StreamKorisnik; _etar.Lozinka = Sistem.Zastita.Desifruj(p.StreamLozinka);
        _test.Server = p.StreamTestServer; _test.Port = p.StreamTestPort; _test.Mount = p.StreamTestMount;
        _test.Korisnik = p.StreamTestKorisnik; _test.Lozinka = Sistem.Zastita.Desifruj(p.StreamTestLozinka);
        StreamFormat.ItemsSource = new[] { "MP3", "AAC" };
        StreamFormat.SelectedItem = p.StreamFormat;
        StreamKbps.ItemsSource = new[] { 96, 128, 160, 192, 256, 320 };
        StreamKbps.SelectedItem = p.StreamKbps;
        StreamHz.ItemsSource = new[] { "44.1 kHz", "48 kHz", "32 kHz", "22.05 kHz", "Auto" };
        StreamHz.SelectedIndex = Array.IndexOf(UcestanostiStrima, p.StreamHz) is var hz and >= 0 ? hz : 0;
        _cilj = _bioCilj = p.StreamCilj;
        _menjaCilj = true;
        (p.StreamCilj switch { CiljEmitovanja.Etar => CiljEtar, CiljEmitovanja.Lokalno => CiljLokalno, _ => CiljTest }).IsChecked = true;
        _menjaCilj = false;
        PrikaziStanicu();

        Verzija.Text = Verzije.Trenutna;
    }

    private void NaJezik(object sender, SelectionChangedEventArgs e)
    {
        if (!_jezikSpreman || Jezik.SelectedItem is not ComboBoxItem { Tag: string jezik } || Rec.Jezik == jezik) return;
        var izlaz = Izlaz.SelectedIndex > 0 ? Izlaz.SelectedItem as string : null;
        var slusalice = Slusalice.SelectedIndex > 0 ? Slusalice.SelectedItem as string : null;
        _vm.Podesavanja.Jezik = jezik;
        _vm.Podesavanja.Sacuvaj();
        Rec.Jezik = jezik;
        PrikaziUredjaje(izlaz, slusalice);
        OsveziStatusIzlaza();
        OsveziDugmeVrati();
    }

    private void PodesiUredjaje(string? izlaz, string? slusalice)
    {
        _naziviUredjaja = PlejerVm.StvarniUredjaji().Select(u => u.Naziv).ToList();
        PrikaziUredjaje(izlaz, slusalice);
    }

    private void PrikaziUredjaje(string? izlaz, string? slusalice)
    {
        Izlaz.ItemsSource = _naziviUredjaja.Prepend(Rec.T(Podrazumevani)).ToList();
        Slusalice.ItemsSource = _naziviUredjaja.Prepend(Rec.T(Automatski)).ToList();
        Izlaz.SelectedIndex = izlaz == null ? 0 : _naziviUredjaja.IndexOf(izlaz) + 1;
        Slusalice.SelectedIndex = slusalice == null ? 0 : _naziviUredjaja.IndexOf(slusalice) + 1;
    }

    private void OsveziStatusIzlaza()
    {
        var izlaz = _vm.Plejer.AktivniIzlaz;
        StatusIzlaza.Text = izlaz == null ? "" : Rec.T("Aktivni izlaz: {0}", izlaz == "Default" ? Rec.T(Podrazumevani) : izlaz);
    }

    private string UpisanaLozinka => LozinkaVidljiva.Visibility == Visibility.Visible ? LozinkaVidljiva.Text : LozinkaSkrivena.Password;

    private Stanica? Izabrana => _cilj switch { CiljEmitovanja.Etar => _etar, CiljEmitovanja.Test => _test, _ => null };

    /// <summary>The fields hold the chosen station; the local server is fixed and only shown.</summary>
    private void PrikaziStanicu()
    {
        var s = Izabrana;
        var lokalno = PlejerVm.LokalniServer;
        StreamServer.Text = s?.Server ?? lokalno.Host;
        StreamPort.Text = (s?.Port ?? lokalno.Port).ToString();
        StreamMount.Text = s?.Mount ?? lokalno.Mount;
        StreamKorisnik.Text = s?.Korisnik ?? lokalno.Korisnik;
        LozinkaSkrivena.Password = LozinkaVidljiva.Text = s?.Lozinka ?? lokalno.Lozinka;
        PoljaStanice.IsEnabled = s != null;
        OpisCilja.Text = Rec.T(_cilj switch
        {
            CiljEmitovanja.Etar => "Ovo je pravi etar: slušaoci UnderGRAND-a čuju sve što se pusti.",
            CiljEmitovanja.Lokalno => "Lokalni probni server na ovom računaru (127.0.0.1:8000): ništa ne izlazi na internet.",
            _ => "Zeno test stanica: proba preko pravog Zena, bez uticaja na etar.",
        });
    }

    /// <summary>What is typed goes back into the station it belongs to.</summary>
    private void ZapamtiStanicu()
    {
        if (Izabrana is not { } s) return;
        s.Server = StreamServer.Text.Trim();
        if (int.TryParse(StreamPort.Text, out int port) && port is > 0 and < 65536) s.Port = port;
        s.Mount = StreamMount.Text.Trim();
        s.Korisnik = StreamKorisnik.Text.Trim();
        s.Lozinka = UpisanaLozinka;
    }

    private void NaCilj(object sender, RoutedEventArgs e)
    {
        if (_menjaCilj || !IsLoaded) return;
        var novi = sender == CiljEtar ? CiljEmitovanja.Etar : sender == CiljLokalno ? CiljEmitovanja.Lokalno : CiljEmitovanja.Test;
        if (novi == _cilj) return;
        if (novi == CiljEmitovanja.Etar && !Potvrda.Pitaj(this, Rec.T("Emitovati u pravi etar?"),
                Rec.T("Sve što Bronxamp pusti posle uključivanja emitovanja čuće slušaoci UnderGRAND-a. Dok RadioBOSS emituje, ne uključuj emitovanje: drugi izvor bi prekinuo program."),
                Rec.T("Da, u etar")))
        {
            _menjaCilj = true;
            (_cilj == CiljEmitovanja.Lokalno ? CiljLokalno : CiljTest).IsChecked = true;
            _menjaCilj = false;
            return;
        }
        ZapamtiStanicu();
        _cilj = novi;
        PrikaziStanicu();
    }

    private void NaPrikaziLozinku(object sender, RoutedEventArgs e)
    {
        bool prikazi = LozinkaVidljiva.Visibility != Visibility.Visible;
        if (prikazi) LozinkaVidljiva.Text = LozinkaSkrivena.Password;
        else LozinkaSkrivena.Password = LozinkaVidljiva.Text;
        LozinkaVidljiva.Visibility = prikazi ? Visibility.Visible : Visibility.Collapsed;
        DugmeLozinka.Content = Rec.T(prikazi ? "Sakrij" : "Prikaži");
    }

    private void OsveziFoldere()
    {
        Folderi.ItemsSource = _vm.Baza.Folderi();
        _brojUklonjenih = _vm.Baza.BrojIskljucenihPesama();
        OsveziDugmeVrati();
    }

    private void OsveziDugmeVrati()
    {
        DugmeVrati.Content = Rec.T("Vrati uklonjeno ({0})", Rec.Pesama(_brojUklonjenih));
        DugmeVrati.Visibility = _brojUklonjenih > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void NaVratiAlbume(object sender, RoutedEventArgs e)
    {
        _vm.VratiAlbume();
        OsveziFoldere();
    }

    private void NaPrevlacenje(object sender, MouseButtonEventArgs e) => DragMove();

    private void NaTaster(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) DialogResult = false;
    }

    private void NaPrelaz(object sender, RoutedPropertyChangedEventArgs<double> e) =>
        PrelazTekst.Text = e.NewValue == 0 ? Rec.T("bez") : $"{e.NewValue:0.#} s";

    private void NaDodajFolder(object sender, RoutedEventArgs e)
    {
        var dijalog = new OpenFolderDialog { Title = Rec.T("Izaberi folder sa muzikom") };
        if (dijalog.ShowDialog(this) != true) return;
        _vm.DodajFolder(dijalog.FolderName);
        OsveziFoldere();
    }

    private void NaUkloniFolder(object sender, RoutedEventArgs e)
    {
        if (Folderi.SelectedItem is not string folder) return;
        if (!Potvrda.Pitaj(this, Rec.T("Ukloniti folder iz biblioteke?"),
                $"{folder}\n{Rec.T("Fajlovi na disku se ne diraju, samo pesme nestaju iz plejera.")}")) return;
        _vm.UkloniFolder(folder);
        OsveziFoldere();
    }

    private void NaFolderJinglovi(object sender, RoutedEventArgs e)
    {
        var dijalog = new OpenFolderDialog
        {
            Title = Rec.T("Izaberi folder sa jinglovima"),
            InitialDirectory = Directory.Exists(PutanjaJinglova.Text) ? PutanjaJinglova.Text : null,
        };
        if (dijalog.ShowDialog(this) == true) PutanjaJinglova.Text = dijalog.FolderName;
    }

    private void NaSkeniraj(object sender, RoutedEventArgs e) => _ = _vm.Skener.SkenirajAsync();

    /// <summary>
    /// Measures the whole library again, with a counter. It takes a while on a big library, so the window
    /// stays open and the button is off until the job is done.
    /// </summary>
    private async void NaIzmeri(object sender, RoutedEventArgs e)
    {
        DugmeIzmeri.IsEnabled = false;
        try
        {
            await _vm.Skener.IzmeriAsync(sve: true);
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("Merenje biblioteke", ex);
        }
        finally
        {
            DugmeIzmeri.IsEnabled = true;
        }
    }

    /// <summary>The measurement runs in the background; the counter is put on screen from the UI thread.</summary>
    private void NaMerenje(Podaci.NapredakMerenja m) => Dispatcher.BeginInvoke(() =>
    {
        MerenjeTraka.Visibility = m.Gotovo ? Visibility.Collapsed : Visibility.Visible;
        MerenjeTraka.Maximum = Math.Max(1, m.Ukupno);
        MerenjeTraka.Value = m.Obradjeno;
        if (m.Gotovo)
            MerenjeTekst.Text = m.Ukupno == 0
                ? Rec.T("Sve pesme imaju izmerenu glasnoću.")
                : Rec.T("Izmereno: {0:N0}.", m.Obradjeno);
        else
            MerenjeTekst.Text = Rec.T("Merenje… {0:N0} / {1:N0}", m.Obradjeno, m.Ukupno);
    });

    /// <summary>A number typed the way people type it: minus may be the long one, and the decimal comma is fine.</summary>
    private static double Broj(string tekst, double staro)
    {
        tekst = tekst.Replace('−', '-').Replace(',', '.').Trim();
        return double.TryParse(tekst, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && double.IsFinite(v) ? v : staro;
    }

    private void NaOtkazi(object sender, RoutedEventArgs e) => DialogResult = false;

    private void NaRavanEkvilajzer(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: "main" })
        {
            BasGlavnogIzlaza.Value = 0;
            SrednjiGlavnogIzlaza.Value = 0;
            VisokiGlavnogIzlaza.Value = 0;
        }
        else
        {
            BasPreslusavanja.Value = 0;
            SrednjiPreslusavanja.Value = 0;
            VisokiPreslusavanja.Value = 0;
        }
    }

    private void NaObraduZvuka(object sender, RoutedEventArgs e)
    {
        if (_pregledZvuka is not { } prethodna) return;
        var obrada = new ObradaZvuka(
            new(EkvilajzerGlavnogIzlaza.IsChecked == true, BasGlavnogIzlaza.Value, SrednjiGlavnogIzlaza.Value, VisokiGlavnogIzlaza.Value),
            new(EkvilajzerPreslusavanja.IsChecked == true, BasPreslusavanja.Value, SrednjiPreslusavanja.Value, VisokiPreslusavanja.Value),
            LimiterPolje.IsChecked == true, NormalizujPolje.IsChecked == true,
            Math.Clamp(Broj(CiljLufs.Text, prethodna.CiljLufs), -30, -5),
            Math.Clamp(Broj(PragDb.Text, prethodna.PragDb), 0, 6));
        if (obrada == prethodna) return;
        _pregledZvuka = obrada;
        _vm.Plejer.PodesiObraduZvuka(obrada);
        StatusCuvanja.Text = "";
    }

    private void NaProbuPreslusavanja(object sender, RoutedEventArgs e)
    {
        var slusalice = Slusalice.SelectedIndex > 0 ? Slusalice.SelectedItem as string : null;
        var greska = _vm.Plejer.ProbajPreslusavanje(slusalice);
        _probaPreslusavanja |= greska == null;
        StatusPreslusavanja.Text = greska ?? Rec.T("Probno preslušavanje je pokrenuto.");
    }

    private void NaPrekidProbePreslusavanja(object sender, RoutedEventArgs e) => PrekiniProbuPreslusavanja();

    private void PrekiniProbuPreslusavanja()
    {
        if (!_probaPreslusavanja) return;
        _vm.Plejer.ZaustaviPreslusavanje();
        _probaPreslusavanja = false;
        StatusPreslusavanja.Text = "";
    }

    private void NaSacuvaj(object sender, RoutedEventArgs e)
    {
        if (SacuvajPodesavanja()) StatusCuvanja.Text = Rec.T("Sačuvano");
    }

    private void NaUredu(object sender, RoutedEventArgs e)
    {
        if (SacuvajPodesavanja()) Close();
    }

    private void NaPromenuIcalAdrese(object sender, RoutedEventArgs e)
    {
        _testKalendara?.Cancel();
        if (StatusKalendara == null) return;
        StatusKalendara.Text = "";
        TestKalendara.IsEnabled = !string.IsNullOrWhiteSpace(IcalAdresa.Password);
    }

    private async void NaTestKalendara(object sender, RoutedEventArgs e)
    {
        using var test = new CancellationTokenSource();
        _testKalendara = test;
        TestKalendara.IsEnabled = false;
        StatusKalendara.Text = Rec.T("Proveravam kalendar...");
        try
        {
            await GoogleIcal.Proveri(IcalAdresa.Password, test.Token);
            if (!test.IsCancellationRequested) StatusKalendara.Text = Rec.T("Kalendar je dostupan.");
        }
        catch (OperationCanceledException) when (test.IsCancellationRequested) { }
        catch (Exception ex) when (ex is System.Net.Http.HttpRequestException or OperationCanceledException
            or FormatException or ArgumentException or InvalidOperationException)
        {
            if (!test.IsCancellationRequested) StatusKalendara.Text = Rec.T("Provera nije uspela. Proveri privatnu iCal adresu.");
        }
        finally
        {
            if (_testKalendara == test)
            {
                _testKalendara = null;
                TestKalendara.IsEnabled = !string.IsNullOrWhiteSpace(IcalAdresa.Password);
            }
        }
    }

    private bool SacuvajPodesavanja()
    {
        var p = _vm.Podesavanja;
        string adresa = IcalAdresa.Password.Trim();
        var noviIzlaz = Izlaz.SelectedIndex > 0 ? Izlaz.SelectedItem as string : null;
        var aktivniIzlaz = _vm.Plejer.AktivniIzlaz;
        bool menjaIzlaz = noviIzlaz != p.Izlaz || (aktivniIzlaz != null && aktivniIzlaz != (noviIzlaz ?? "Default"));
        if (menjaIzlaz && !_vm.Plejer.PostaviIzlaz(noviIzlaz))
        {
            Kartice.SelectedIndex = 2;
            StatusIzlaza.Text = Rec.T("Prebacivanje na „{0}“ nije uspelo. Aktivni izlaz: {1}.",
                noviIzlaz ?? Rec.T(Podrazumevani), _vm.Plejer.AktivniIzlaz ?? "—");
            StatusCuvanja.Text = "";
            return false;
        }

        if (adresa != _sacuvanaIcalAdresa)
        {
            try { GoogleIcal.SacuvajAdresu(adresa); }
            catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException
                or System.Security.Cryptography.CryptographicException)
            {
                Kartice.SelectedIndex = 0;
                StatusKalendara.Text = Rec.T("iCal adresa nije sačuvana.");
                return false;
            }
            _sacuvanaIcalAdresa = adresa;
        }

        p.Izlaz = noviIzlaz;
        OsveziStatusIzlaza();
        p.Prelaz = Math.Clamp(Prelaz.Value, 0, 12);
        _pregledZvuka?.Upisi(p);
        p.PrelazUAlbumima = PrelazUAlbumima.IsChecked == true;
        if (int.TryParse(Nedelja.Text, out int nedelja) && nedelja is >= 1 and <= 520) p.UpozorenjeNedelja = nedelja;

        p.Slusalice = Slusalice.SelectedIndex > 0 ? Slusalice.SelectedItem as string : null;

        PrimeniEmitovanje();

        if (!string.Equals(p.FolderJinglovi, PutanjaJinglova.Text, StringComparison.OrdinalIgnoreCase))
            _vm.Dan.PostaviFolderJinglovi(PutanjaJinglova.Text);
        p.Sacuvaj();
        _vm.Plejer.PripremiSledecu();
        return true;
    }

    /// <summary>Copies the stream fields from the window into settings; used by Save and Test veze.</summary>
    private void PrimeniEmitovanje()
    {
        var p = _vm.Podesavanja;
        ZapamtiStanicu();
        p.StreamServer = _etar.Server; p.StreamPort = _etar.Port; p.StreamMount = _etar.Mount;
        p.StreamKorisnik = _etar.Korisnik; p.StreamLozinka = Sistem.Zastita.Sifruj(_etar.Lozinka);
        p.StreamTestServer = _test.Server; p.StreamTestPort = _test.Port; p.StreamTestMount = _test.Mount;
        p.StreamTestKorisnik = _test.Korisnik; p.StreamTestLozinka = Sistem.Zastita.Sifruj(_test.Lozinka);
        p.StreamFormat = StreamFormat.SelectedItem as string ?? p.StreamFormat;
        p.StreamKbps = StreamKbps.SelectedItem as int? ?? p.StreamKbps;
        p.StreamHz = StreamHz.SelectedIndex is >= 0 and < 5 ? UcestanostiStrima[StreamHz.SelectedIndex] : 44100;
        p.StreamCilj = _cilj;
        _vm.Plejer.PosleIzmenePodesavanja(_cilj != _bioCilj);
        _bioCilj = _cilj;
    }

    private async void NaTestTon(object sender, RoutedEventArgs e)
    {
        PrimeniEmitovanje();
        _vm.Podesavanja.Sacuvaj();
        DugmeTestTon.IsEnabled = false;
        try
        {
            var (uspeo, poruka) = await _vm.Plejer.PosaljiTestTon();
            MessageBox.Show(this, poruka, Rec.T("Test ton"), MessageBoxButton.OK, uspeo ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }
        finally
        {
            DugmeTestTon.IsEnabled = true;
        }
    }

    private void NaTestVeze(object sender, RoutedEventArgs e)
    {
        if (!_vm.Plejer.EmitovanjeUToku)
        {
            PrimeniEmitovanje();
            _vm.Podesavanja.Sacuvaj();
        }
        var (uspeo, poruka) = _vm.Plejer.TestirajEmitovanje();
        MessageBox.Show(this, poruka, Rec.T("Test veze"), MessageBoxButton.OK,
            uspeo ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    private void NaProveruStrima(object sender, RoutedEventArgs e) =>
        new ProveraStrimaProzor(_vm) { Owner = this }.ShowDialog();

    private void NaVodic(object sender, RoutedEventArgs e)
    {
        if (new PrvoPokretanjeProzor(_vm) { Owner = this }.ShowDialog() != true) return;
        PodesiUredjaje(_vm.Podesavanja.Izlaz, _vm.Podesavanja.Slusalice);
        OsveziStatusIzlaza();
        OsveziFoldere();
    }
}
