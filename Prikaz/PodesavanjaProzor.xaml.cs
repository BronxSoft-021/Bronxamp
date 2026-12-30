using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Bronxamp.Podaci;
using Bronxamp.Sistem;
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

    private readonly List<ProfilEmitovanja> _kanali = [];
    private int _indeksKanala = -1;
    private bool _menjaKanal;

    public PodesavanjaProzor()
    {
        InitializeComponent();
        MaxHeight = SystemParameters.WorkArea.Height - 24;
        SourceInitialized += (_, _) => Sistem.ProzorStil.ZaobljeneIvice(this);

        var p = _vm.Podesavanja;
        IzgledUEtru.SelectedIndex = p.MagnetofonUEtru ? 4 : p.KonzolaUEtru ? 3 : p.StudioUEtru ? 2 : p.GraphiteUEtru ? 1 : 0;
        Closed += (_, _) => _vm.PrimeniTemu(p.GraphiteUEtru, p.StudioUEtru, p.KonzolaUEtru, p.MagnetofonUEtru);
        IcalAdresa.Password = _sacuvanaIcalAdresa = GoogleIcal.UcitajAdresu();
        TestKalendara.IsEnabled = _sacuvanaIcalAdresa.Length > 0;
        Closed += (_, _) => _testKalendara?.Cancel();
        Jezik.SelectedItem = Jezik.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (string?)i.Tag == p.Jezik) ?? Jezik.Items[0];
        _jezikSpreman = true;
        OsveziFoldere();
        PutanjaJinglova.Text = p.FolderJinglovi;
        Prelaz.Value = p.Prelaz;
        PrelazUAlbumima.IsChecked = p.PrelazUAlbumima;
        PrelazUDanu.IsChecked = p.PrelazUDanu;
        TelefonPolje.IsChecked = p.Telefon;
        TelefonServer.Text = p.TelefonServer;
        TelefonKljucPolje.Password = Zastita.Desifruj(p.TelefonKljuc);
        TelefonRacunar.Text = p.TelefonRacunar;
        PrikaziTelefon();
        var satProbe = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        satProbe.Tick += (_, _) => PrikaziProbu();
        Closed += (_, _) => satProbe.Stop();
        PrikaziProbu();
        satProbe.Start();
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
        _vm.Plejer.OsveziMikrofoneCommand.Execute(null);
        IzborMikrofona.ItemsSource = _vm.Plejer.Mikrofoni.Select(d => d.Naziv).ToList();
        IzborMikrofona.SelectedItem = _vm.Plejer.IzabranMikrofon?.Naziv;
        OsveziStatusIzlaza();
        EkvilajzerPreslusavanja.IsChecked = p.EkvilajzerPreslusavanja;
        BasPreslusavanja.Value = p.BasPreslusavanja;
        SrednjiPreslusavanja.Value = p.SrednjiPreslusavanja;
        VisokiPreslusavanja.Value = p.VisokiPreslusavanja;
        _pregledZvuka = ObradaZvuka.Iz(p);
        Closed += (_, _) => _vm.Plejer.PodesiObraduZvuka(ObradaZvuka.Iz(p));
        Closed += (_, _) => PrekiniProbuPreslusavanja();

        _kanali.AddRange(p.ProfiliEmitovanja);
        if (_kanali.Count == 0) _kanali.Add(ProfilEmitovanja.Lokalni());
        StreamProtokol.ItemsSource = new[] { "Icecast (SOURCE)", "Icecast (PUT)", "SHOUTcast" };
        StreamKbps.ItemsSource = new[] { 96, 128, 160, 192, 256, 320 };
        StreamHz.ItemsSource = new[] { "44.1 kHz", "48 kHz", "32 kHz", "22.05 kHz", "Auto" };
        IzaberiKanal(Math.Max(0, _kanali.FindIndex(k => k.Id == p.AktivniProfilId)));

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
        OsveziSpisakKanala();
        OsveziProtokol();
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

    private void OsveziSpisakKanala()
    {
        _menjaKanal = true;
        Kanali.ItemsSource = _kanali.Select(k => k.Id == ProfilEmitovanja.LokalniId ? Rec.T(k.Naziv) : k.Naziv).ToList();
        Kanali.SelectedIndex = _indeksKanala;
        _menjaKanal = false;
    }

    private void IzaberiKanal(int indeks)
    {
        _indeksKanala = indeks;
        OsveziSpisakKanala();
        var kanal = _kanali[indeks];
        bool lokalni = kanal.Id == ProfilEmitovanja.LokalniId;
        NazivKanala.Text = lokalni ? Rec.T(kanal.Naziv) : kanal.Naziv;
        StreamServer.Text = kanal.Server;
        StreamPort.Text = kanal.Port > 0 ? kanal.Port.ToString(CultureInfo.InvariantCulture) : "";
        StreamMount.Text = kanal.Mount;
        StreamSid.Text = kanal.StreamId?.ToString(CultureInfo.InvariantCulture) ?? "";
        StreamKorisnik.Text = kanal.Korisnik;
        StreamSlusaoci.Text = kanal.AdresaSlusaoca;
        LozinkaVidljiva.Text = "";
        LozinkaVidljiva.Visibility = Visibility.Collapsed;
        LozinkaSkrivena.Password = Sistem.Zastita.Desifruj(kanal.Lozinka);
        DugmeLozinka.Content = Rec.T("Prikaži");
        StreamKbps.SelectedItem = kanal.Kbps;
        StreamHz.SelectedIndex = Math.Max(0, Array.IndexOf(UcestanostiStrima, kanal.Hz));
        StreamProtokol.SelectedIndex = (int)kanal.Protokol;
        NazivKanala.IsReadOnly = StreamServer.IsReadOnly = StreamPort.IsReadOnly =
            StreamMount.IsReadOnly = StreamKorisnik.IsReadOnly = lokalni;
        StreamProtokol.IsEnabled = DugmeLozinka.IsEnabled = LozinkaSkrivena.IsEnabled = UkloniKanal.IsEnabled = !lokalni;
        OsveziProtokol();
    }

    private ProfilEmitovanja ZapamtiKanal()
    {
        var kanal = _kanali[_indeksKanala];
        string lozinka = UpisanaLozinka;
        var protokol = StreamProtokol.SelectedIndex < 0 ? kanal.Protokol : (ProtokolEmitovanja)StreamProtokol.SelectedIndex;
        if (kanal.Id != ProfilEmitovanja.LokalniId)
        {
            kanal = kanal with
            {
                Naziv = NazivKanala.Text.Trim() is { Length: > 0 } naziv ? naziv : Rec.T("Novi kanal"),
                Server = StreamServer.Text.Trim(),
                Port = int.TryParse(StreamPort.Text, out int port) ? port : 0,
                Mount = StreamMount.Text.Trim(),
                Korisnik = StreamKorisnik.Text.Trim(),
                Lozinka = Sistem.Zastita.Desifruj(kanal.Lozinka) == lozinka ? kanal.Lozinka : Sistem.Zastita.Sifruj(lozinka),
                Protokol = protokol,
                StreamId = string.IsNullOrWhiteSpace(StreamSid.Text) ? null : int.TryParse(StreamSid.Text, out int sid) ? sid : 0,
            };
        }
        kanal = kanal with
        {
            AdresaSlusaoca = StreamSlusaoci.Text.Trim(),
            Kbps = StreamKbps.SelectedItem is int kbps ? kbps : kanal.Kbps,
            Hz = StreamHz.SelectedIndex >= 0 ? UcestanostiStrima[StreamHz.SelectedIndex] : kanal.Hz,
        };
        _kanali[_indeksKanala] = kanal;
        return kanal;
    }

    private void NaKanal(object sender, SelectionChangedEventArgs e)
    {
        int indeks = Kanali.SelectedIndex;
        if (_menjaKanal || _indeksKanala < 0 || indeks < 0 || indeks == _indeksKanala) return;
        ZapamtiKanal();
        IzaberiKanal(indeks);
    }

    private void NaDodajKanal(object sender, RoutedEventArgs e)
    {
        ZapamtiKanal();
        _kanali.Add(new(Guid.NewGuid().ToString("N"), Rec.T("Novi kanal"), Korisnik: ""));
        IzaberiKanal(_kanali.Count - 1);
        NazivKanala.Focus();
        NazivKanala.SelectAll();
    }

    private void NaUkloniKanal(object sender, RoutedEventArgs e)
    {
        if (_kanali[_indeksKanala].Id == ProfilEmitovanja.LokalniId ||
            !Potvrda.Pitaj(this, "Ukloniti kanal za emitovanje?", "Kanal će biti uklonjen kada sačuvaš podešavanja.", "Ukloni")) return;
        _kanali.RemoveAt(_indeksKanala);
        IzaberiKanal(Math.Min(_indeksKanala, _kanali.Count - 1));
    }

    private void NaProtokol(object sender, SelectionChangedEventArgs e) => OsveziProtokol();

    private void OsveziProtokol()
    {
        if (OznakaMounta == null || StreamSid == null) return;
        bool icecast = StreamProtokol.SelectedIndex != (int)ProtokolEmitovanja.Shoutcast;
        OznakaMounta.Text = icecast ? "Mount" : Rec.T("ID strima");
        StreamMount.Visibility = icecast ? Visibility.Visible : Visibility.Collapsed;
        StreamSid.Visibility = icecast ? Visibility.Collapsed : Visibility.Visible;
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
    /// Measures the whole library and the jingles again, with a counter. It takes a while on a big library, so the window
    /// stays open and the button is off until the job is done.
    /// </summary>
    private async void NaIzmeri(object sender, RoutedEventArgs e)
    {
        DugmeIzmeri.IsEnabled = false;
        try
        {
            int izmereno = await _vm.Skener.IzmeriAsync(sve: true);
            izmereno += await _vm.Skener.IzmeriFajloveAsync(_vm.Dan.FajloviZaMerenje(), sve: true);
            await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
            MerenjeTekst.Text = Rec.T("Izmereno: {0:N0}.", izmereno);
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

    private void NaTelefon(object sender, RoutedEventArgs e) => PrikaziTelefon();

    private void PrikaziTelefon()
    {
        bool ukljucen = TelefonPolje.IsChecked == true;
        TelefonPodaci.Visibility = ukljucen ? Visibility.Visible : Visibility.Collapsed;
        TelefonOpis.Text = Rec.T("Posle klika na Pokreni dan računar šalje termin i ponovo se povezuje minut pre početka. Komande uključi u prozoru Telefoni.");
    }

    private string _porukaProbe = "";

    private void PrikaziProbu()
    {
        DugmeProbaNadzora.Content = Rec.T(_vm.ProbaNadzora ? "Prekini probu" : "Proba nadzora · 2 min");
        PrekidProbe.IsEnabled = GreskaProbe.IsEnabled = !_vm.ProbaNadzora;
        StatusProbe.Text = _porukaProbe.Length > 0 ? _porukaProbe : _vm.OpisProbe.Length > 0
            ? _vm.OpisProbe : Rec.T("Povezani uređaji mogu da se oglase. Studio ne emituje.");
    }

    private void NaVrstuProbe(object sender, RoutedEventArgs e)
    {
        if (sender == PrekidProbe) GreskaProbe.IsChecked = false;
        else PrekidProbe.IsChecked = false;
    }

    private void NaProbuNadzora(object sender, RoutedEventArgs e)
    {
        var p = _vm.Podesavanja;
        _porukaProbe = "";
        if (!_vm.ProbaNadzora && (!p.Telefon || TelefonServer.Text.Trim() != p.TelefonServer
            || TelefonKljucPolje.Password.Trim() != Zastita.Desifruj(p.TelefonKljuc)
            || ServerTelefona.Ime(TelefonRacunar.Text) != p.TelefonRacunar))
            _porukaProbe = Rec.T("Prvo sačuvaj podešavanja telefona.");
        else _vm.ProbajNadzor(GreskaProbe.IsChecked == true, PrekidProbe.IsChecked == true);
        PrikaziProbu();
    }

    private void NaUvozTelefona(object sender, RoutedEventArgs e)
    {
        var izbor = new Microsoft.Win32.OpenFileDialog { Filter = Rec.T("Tekst fajl") + "|*.txt|" + Rec.T("Svi fajlovi") + "|*.*" };
        if (izbor.ShowDialog(this) == true) UveziTelefon(izbor.FileName);
    }

    /// <summary>Fills the fields only; like anything typed, they count once saved.</summary>
    public void UveziTelefon(string putanja)
    {
        var (adresa, token) = ("", "");
        try
        {
            if (new System.IO.FileInfo(putanja).Length < 100_000) (adresa, token) = ServerTelefona.IzFajla(System.IO.File.ReadAllText(putanja));
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            Dnevnik.Greska("Uvoz podataka za telefone", ex);
        }
        if (adresa.Length == 0) adresa = TelefonServer.Text.Trim();
        if (token.Length == 0 || adresa.Length == 0)
        {
            TelefonOpis.Text = Rec.T("U fajlu nisu nađeni adresa servera i token.");
            return;
        }
        TelefonPolje.IsChecked = true;
        TelefonServer.Text = adresa;
        TelefonKljucPolje.Password = token;
        TelefonOpis.Text = Rec.T("Podaci su uvezeni. Klikni Sačuvaj, pa obriši taj fajl.");
    }

    private void NaTelefoni(object sender, RoutedEventArgs e)
    {
        if (ServerTelefona.Adresa(TelefonServer.Text) is not { } adresa || TelefonKljucPolje.Password.Trim().Length == 0)
        {
            TelefonOpis.Text = Rec.T("Upiši adresu servera (https) i token računara.");
            return;
        }
        using var server = new ServerTelefona(adresa, TelefonKljucPolje.Password.Trim());
        new TelefoniProzor(server, _vm.Podesavanja) { Owner = this }.ShowDialog();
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

    private void NaTemu(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || sender is not ComboBox { SelectedItem: ComboBoxItem izbor }) return;
        _vm.PrimeniTemu(izbor.Tag is "Graphite", izbor.Tag is "Studio", izbor.Tag is "Console", izbor.Tag is "Magnetofon");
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
        p.PrelazUDanu = PrelazUDanu.IsChecked == true;
        if (int.TryParse(Nedelja.Text, out int nedelja) && nedelja is >= 1 and <= 520) p.UpozorenjeNedelja = nedelja;

        p.Telefon = TelefonPolje.IsChecked == true;
        p.TelefonServer = TelefonServer.Text.Trim();
        var kljucServera = TelefonKljucPolje.Password.Trim();
        if (kljucServera != Zastita.Desifruj(p.TelefonKljuc)) p.TelefonKljuc = Zastita.Sifruj(kljucServera);
        p.TelefonRacunar = ServerTelefona.Ime(TelefonRacunar.Text);
        bool telefonRadi = _vm.OsveziTelefon();
        _porukaProbe = "";
        PrikaziTelefon();
        if (!telefonRadi) TelefonOpis.Text = Rec.T("Upiši adresu servera (https) i token računara.");

        p.Slusalice = Slusalice.SelectedIndex > 0 ? Slusalice.SelectedItem as string : null;
        _vm.Plejer.IzaberiMikrofon(IzborMikrofona.SelectedItem as string);

        PrimeniEmitovanje();

        if (!string.Equals(p.FolderJinglovi, PutanjaJinglova.Text, StringComparison.OrdinalIgnoreCase))
            _vm.Dan.PostaviFolderJinglovi(PutanjaJinglova.Text);
        p.GraphiteUEtru = IzgledUEtru.SelectedItem is ComboBoxItem { Tag: "Graphite" };
        p.StudioUEtru = IzgledUEtru.SelectedItem is ComboBoxItem { Tag: "Studio" };
        p.KonzolaUEtru = IzgledUEtru.SelectedItem is ComboBoxItem { Tag: "Console" };
        p.MagnetofonUEtru = IzgledUEtru.SelectedItem is ComboBoxItem { Tag: "Magnetofon" };
        p.Sacuvaj();
        _vm.Plejer.PripremiSledecu();
        return true;
    }

    /// <summary>Copies the stream fields from the window into settings; used by Save and Test veze.</summary>
    private void PrimeniEmitovanje()
    {
        var p = _vm.Podesavanja;
        var bio = p.AktivniProfil;
        var kanal = ZapamtiKanal();
        p.ProfiliEmitovanja = [.. _kanali];
        p.AktivniProfilId = kanal.Id;
        bool vezaPromenjena = bio == null || bio != (kanal with { Naziv = bio.Naziv, AdresaSlusaoca = bio.AdresaSlusaoca });
        _vm.Plejer.PosleIzmenePodesavanja(vezaPromenjena);
        _vm.IzmeriFajloveDana();
        OsveziSpisakKanala();
    }

    private async void NaTestTon(object sender, RoutedEventArgs e)
    {
        var kanal = ZapamtiKanal();
        if (!_vm.Plejer.EmitovanjeUToku && kanal.GreskaVeze() == null
            && kanal.Id != ProfilEmitovanja.LokalniId
            && !Potvrda.Pitaj(this, "Poslati test ton na ovaj kanal?", "Slušaoci priključeni na kanal mogu da čuju test ton.", "Pošalji test ton")) return;
        DugmeTestTon.IsEnabled = false;
        try
        {
            var (uspeo, poruka) = await _vm.Plejer.PosaljiTestTon(kanal);
            MessageBox.Show(this, poruka, Rec.T("Test ton"), MessageBoxButton.OK, uspeo ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }
        finally
        {
            DugmeTestTon.IsEnabled = true;
        }
    }

    private void NaTestVeze(object sender, RoutedEventArgs e)
    {
        var (uspeo, poruka) = _vm.Plejer.TestirajEmitovanje(ZapamtiKanal());
        MessageBox.Show(this, poruka, Rec.T("Test veze"), MessageBoxButton.OK,
            uspeo ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    private void NaProveruStrima(object sender, RoutedEventArgs e) =>
        new ProveraStrimaProzor(ZapamtiKanal(), adresa => StreamSlusaoci.Text = adresa) { Owner = this }.ShowDialog();

    private void NaVodic(object sender, RoutedEventArgs e)
    {
        if (new PrvoPokretanjeProzor(_vm) { Owner = this }.ShowDialog() != true) return;
        PodesiUredjaje(_vm.Podesavanja.Izlaz, _vm.Podesavanja.Slusalice);
        OsveziStatusIzlaza();
        OsveziFoldere();
    }
}
