using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Bronxamp.Podaci;
using Bronxamp.Prikaz;
using Bronxamp.Vm;

namespace Bronxamp.Testovi;

/// <summary>
/// Runs the real window in this process without sound, drives it through its view models and saves what it
/// renders. Lets a person (or Claude) look at every screen without touching the mouse.
/// </summary>
public static partial class EkranTest
{
    public static int Pokreni(string folder, string scenario)
    {
        int rezultat = 1;
        var nit = new Thread(() =>
        {
            var app = new App();
            app.InitializeComponent();
            app.Startup += (_, _) => app.Dispatcher.BeginInvoke(async () =>
            {
                try
                {
                    await Scenario(folder, scenario);
                    rezultat = 0;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"PAO: {ex}");
                }
                app.Shutdown();
            });
            app.Run();
        });
        nit.SetApartmentState(ApartmentState.STA);
        nit.Start();
        nit.Join();
        return rezultat;
    }

    public static void Slikaj(FrameworkElement element, string putanja)
    {
        element.UpdateLayout();
        var slika = new RenderTargetBitmap((int)element.ActualWidth, (int)element.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        slika.Render(element);
        var koder = new PngBitmapEncoder();
        koder.Frames.Add(BitmapFrame.Create(slika));
        using var izlaz = File.Create(putanja);
        koder.Save(izlaz);
        Console.WriteLine($"slika: {putanja}");
    }

    private static async Task Cekaj(Func<bool> uslov, int ms = 15000)
    {
        var kraj = DateTime.Now.AddMilliseconds(ms);
        while (!uslov() && DateTime.Now < kraj) await Task.Delay(50);
        if (!uslov()) throw new TimeoutException("uslov nije ispunjen");
    }

    private sealed class GreskeVezivanja : TraceListener
    {
        public readonly HashSet<string> Poruke = [];
        public override void Write(string? poruka) { }
        public override void WriteLine(string? poruka)
        {
            if (poruka != null) Poruke.Add(poruka.Length > 220 ? poruka[..170] + " … " + poruka[^180..] : poruka);
        }
    }

    private static async Task Scenario(string folder, string scenario)
    {
        var greske = new GreskeVezivanja();
        PresentationTraceSources.Refresh();
        PresentationTraceSources.DataBindingSource.Listeners.Add(greske);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;

        try
        {
            await Koraci(folder, scenario);
        }
        finally
        {
            Console.WriteLine($"greške vezivanja: {greske.Poruke.Count}");
            foreach (var g in greske.Poruke.Take(12)) Console.WriteLine("  " + g);
        }
    }

    private static async Task Koraci(string folder, string scenario)
    {
        var vm = App.Vm;
        if (scenario is "studio-a" or "studio-b") { await DvaStudija.Proveri(vm, folder, scenario == "studio-a"); return; }
        vm.Dan.PitajEmitovanje = _ => false;   // a question would stop the run
        var prozor = (Window)Application.Current.MainWindow!;
        var sadrzaj = (FrameworkElement)prozor.Content;
        void Slika(string ime) => Slikaj(sadrzaj, Path.Combine(folder, ime + ".png"));

        if (scenario == "kolone")
        {
            prozor.Width = 1700;
            vm.OtvoriDan(TabDana.Dan);
            await Cekaj(() => Svi<DanPrikaz>(sadrzaj).Any(e => e.IsVisible));
            await Task.Delay(500);
            var listaDana = (ListView)Svi<DanPrikaz>(sadrzaj).First(e => e.IsVisible).FindName("ListaDana");
            string Red(ListView l) => string.Join("|", ((GridView)l.View).Columns.Select(c => c.Header as string ?? "-"));
            GridViewColumnHeader Zaglavlje(string ime) => Svi<GridViewColumnHeader>(listaDana).First(h => h.IsVisible && Equals(h.Content, ime));
            Point Na(FrameworkElement e, double x) => e.TransformToAncestor(prozor).Transform(new Point(x, e.ActualHeight / 2));
            var naslov = Zaglavlje("Naslov");
            await Prevuci(prozor, Na(naslov, naslov.ActualWidth - 2), Na(naslov, naslov.ActualWidth + 60));
            await Task.Delay(400);
            double sirina = Zaglavlje("Naslov").ActualWidth;
            var trajanje = Zaglavlje("Trajanje");
            await Prevuci(prozor, Na(trajanje, trajanje.ActualWidth / 2), Na(Zaglavlje("Vrsta"), 6));
            await Task.Delay(400);
            Console.WriteLine($"redosled: {Red(listaDana)}; naslov {sirina:0}");
            Slika("kolone");
            Spisak.Tvrdi(vm.Podesavanja.SirineListi.ContainsKey("dan:naslov"), "širina nije zapamćena");
            Spisak.Tvrdi(vm.Podesavanja.RedosledListi.TryGetValue("dan", out var r) && r.IndexOf("trajanje") < r.IndexOf("segment"), "redosled nije zapamćen");
            var nova = new DanPrikaz { DataContext = vm.Dan };
            var drugi = new Window { Content = nova, Width = 1500, Height = 700 };
            drugi.Show();
            await Task.Delay(700);
            var opet = (ListView)nova.FindName("ListaDana");
            Console.WriteLine($"posle ponovnog otvaranja: {Red(opet)}");
            Spisak.Tvrdi(Red(opet) == Red(listaDana), "redosled se nije vratio");
            var sirine = ((GridView)opet.View).Columns.First(c => Equals(c.Header, "Naslov")).Width;
            Spisak.Tvrdi(Math.Abs(sirine - sirina) < 1, "širina se nije vratila");
            drugi.Close();

            {
                var h = Zaglavlje("Naslov");
                var t = prozor.PointToScreen(Na(h, h.ActualWidth / 2));
                GetCursorPos(out var bilo);
                prozor.Topmost = true; prozor.Activate(); await Task.Delay(300);
                SetCursorPos((int)t.X, (int)t.Y); await Task.Delay(150);
                GetCursorPos(out var sada);
                Spisak.Tvrdi(WindowFromPoint(sada) == new System.Windows.Interop.WindowInteropHelper(prozor).Handle, "nije ispod misa");
                mouse_event(0x0008, 0, 0, 0, UIntPtr.Zero); await Task.Delay(100);
                mouse_event(0x0010, 0, 0, 0, UIntPtr.Zero); await Task.Delay(600);
                var m = ((GridView)listaDana.View).ColumnHeaderContextMenu!;
                Console.WriteLine($"PRAVI desni klik: otvoren={m.IsOpen} stavki={m.Items.Count} sirina={m.ActualWidth:0}x{m.ActualHeight:0}");
                Spisak.Tvrdi(m.IsOpen && m.Items.Count > 5, "pravi desni klik ne otvara meni kolona");
                Slikaj((FrameworkElement)System.Windows.Media.VisualTreeHelper.GetChild(m, 0), Path.Combine(folder, "kolone_meni.png"));
                m.IsOpen = false; SetCursorPos(bilo.X, bilo.Y); prozor.Topmost = false;
                await Task.Delay(300);
            }
            var zaglavlja = ((GridView)listaDana.View).ColumnHeaderContextMenu!;
            zaglavlja.IsOpen = true;
            await Task.Delay(300);
            foreach (var ime in new[] { "#", "Trajanje" })
            {
                var stavka = zaglavlja.Items.OfType<MenuItem>().Single(s => Equals(s.Header, ime));
                stavka.IsChecked = false;
                stavka.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, stavka));
            }
            zaglavlja.IsOpen = false;
            await Task.Delay(300);
            var skrivene = ((GridView)listaDana.View).Columns.Where(c => c.Header is "#" or "Trajanje").ToList();
            Spisak.Tvrdi(skrivene.Count == 2 && skrivene.All(c => c.Width == 0), "kolone se nisu sakrile");
            Slika("kolone_skrivene");
            return;
        }
        if (scenario == "podkasti")
        {
            var sema = Directory.CreateDirectory(Path.Combine(folder, "Shema")).FullName;
            var jinglovi = Directory.CreateDirectory(Path.Combine(folder, "Jinglovi")).FullName;
            vm.OtvoriSastaviDan();
            vm.Dan.PostaviFolderJinglovi(jinglovi);
            vm.Dan.PostaviFolderSema(sema);
            var zvuk = Path.Combine(folder, "epizoda.wav");
            NapraviTon(zvuk, 3);
            var bajtovi = File.ReadAllBytes(zvuk);
            var port = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            port.Start();
            int broj = ((System.Net.IPEndPoint)port.LocalEndpoint).Port;
            port.Stop();
            var koren = $"http://127.0.0.1:{broj}/";
            var rss = "<?xml version='1.0' encoding='UTF-8'?><rss version='2.0' xmlns:itunes='http://www.itunes.com/dtds/podcast-1.0.dtd'><channel><title>Probni podkast</title>"
                + string.Concat(new[] { "GARAŽA #1", "GARAŽA #2", "GARAŽA #3", "Gluvo Doba - #1 Noć", "Gluvo Doba - #2 Dan", "GLUVO DOBA #3: Put" }.Select((n, i) =>
                    $"<item><title>{n}</title><description>&lt;p&gt;Opis {i}&lt;/p&gt;</description><pubDate>Sat, {20 + i} Dec 2026 20:00:00 GMT</pubDate><itunes:duration>00:00:03</itunes:duration><enclosure url='{koren}e{i}.wav' type='audio/wav'/></item>"))
                + "</channel></rss>";
            using var server = new System.Net.HttpListener();
            server.Prefixes.Add(koren);
            server.Start();
            _ = Task.Run(async () =>
            {
                while (server.IsListening)
                {
                    var c = await server.GetContextAsync();
                    var telo = c.Request.Url!.AbsolutePath == "/rss" ? System.Text.Encoding.UTF8.GetBytes(rss) : bajtovi;
                    c.Response.ContentLength64 = telo.Length;
                    await c.Response.OutputStream.WriteAsync(telo);
                    c.Response.Close();
                }
            });
            vm.OtvoriPodkaste();
            var strana = (PodkastiStrana)vm.Strana!;
            Spisak.Tvrdi(!strana.ImaPodkasta && strana.DodajeSe, "prazna strana ne nudi dodavanje");
            strana.NovaAdresa = koren + "rss";
            await strana.Proveri();
            Spisak.Tvrdi(strana.MozeDodati, strana.Nadjeno);
            strana.Dodaj();
            await Cekaj(() => strana.Epizode.Count == 6);
            Spisak.Tvrdi(strana.Serije.Count == 3 && strana.Epizode[0].Naslov == "Gluvo Doba #003 – Put" && strana.Epizode[0].Opis == "Opis 5", "spisak nije dobro pročitan");
            strana.IzaberiSeriju(strana.Serije.First(s => s.Naziv.StartsWith("Gluvo", StringComparison.OrdinalIgnoreCase)));
            Spisak.Tvrdi(strana.Epizode.Count == 3, "filter po emisiji ne radi");
            var red = strana.Epizode[0];
            strana.OtvoriZaProgram(red);
            strana.VremeTekst = "20:00";
            await strana.SkiniIDodaj();
            await Task.Delay(1500);
            Console.WriteLine(strana.Status + " | " + red.Stanje);
            Spisak.Tvrdi(File.Exists(red.Fajl), "epizoda nije skinuta");
            Spisak.Tvrdi(vm.Dan.DatumPregleda == DateTime.Today.AddDays(1), "nije izabran sutrašnji dan");
            Spisak.Tvrdi(vm.Dan.Emisije.Any(e => e.Izvor == red.Fajl && e.Vreme == "20:00"), "epizoda nije u šemi");
            Spisak.Tvrdi(red.Stanje.Contains("20:00"), "stanje epizode ne kaže termin");
            strana.OtvoriZaProgram(strana.Epizode[1]);
            strana.VremeTekst = "22:00";
            await Task.Delay(400);
            Slika("podkasti");

            void SlikaMenija(string ime)
            {
                var meni = PresentationSource.CurrentSources.OfType<System.Windows.Interop.HwndSource>()
                    .SelectMany(s => s.RootVisual is FrameworkElement r ? Svi<ContextMenu>(r) : []).Single();
                Slikaj((FrameworkElement)System.Windows.Media.VisualTreeHelper.GetChild(meni, 0), Path.Combine(folder, ime + ".png"));
                meni.IsOpen = false;
            }

            var strane = Svi<PodkastiPrikaz>(sadrzaj).First(e => e.IsVisible);
            strana.ZaProgram = null;
            strana.IzaberiSeriju(strana.Serije[0]);
            Klikni((Button)strane.FindName("DugmePrikaz"));
            await Task.Delay(400);
            SlikaMenija("podkasti_meni");
            var gluvo = strana.Emisije.Single(e => e.Naziv.StartsWith("Gluvo", StringComparison.OrdinalIgnoreCase));
            strana.PrikaziEmisiju(gluvo.Kljuc, false);
            Spisak.Tvrdi(strana.Epizode.Count == 3 && strana.Serije.Count == 0, "isključena emisija se i dalje vidi");
            strana.PrikaziSveEmisije(true);
            strana.SamoSkinute = true;
            Spisak.Tvrdi(strana.Epizode.Count == 1, "samo skinute ne radi");
            strana.VidiOpis = false;
            strana.VidiDatum = false;
            await Task.Delay(400);
            Slika("podkasti_prikaz");
            server.Stop();

            vm.OtvoriDan(TabDana.Dan);
            await Cekaj(() => vm.Dan.Stavke.Count > 0 && Svi<DanPrikaz>(sadrzaj).Any(e => e.IsVisible));
            await Task.Delay(800);
            var dana = Svi<DanPrikaz>(sadrzaj).First(e => e.IsVisible);
            var listaEtra = (ListView)dana.FindName("ListaDana");
            var kolone = ((GridView)listaEtra.View).Columns;
            Klikni((Button)dana.FindName("DugmeKolone"));
            await Task.Delay(400);
            var meniKolona = ((GridView)listaEtra.View).ColumnHeaderContextMenu!;
            Spisak.Tvrdi(meniKolona.IsOpen, "dugme Kolone ne otvara meni");
            void Izaberi(string naziv)
            {
                var stavka = meniKolona.Items.OfType<MenuItem>().Single(s => Equals(s.Header, naziv));
                if (stavka.IsCheckable) stavka.IsChecked = !stavka.IsChecked;
                stavka.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, stavka));
            }
            Izaberi("Samo osnovne kolone");
            Spisak.Tvrdi(kolone.Where(k => k.Header is "Kraj" or "Segment" or "Zadato").All(k => k.Width == 0)
                && kolone.First(k => Equals(k.Header, "Trajanje")).Width > 0, "osnovne kolone nisu ostale same");
            Izaberi("Sve kolone");
            Spisak.Tvrdi(kolone.All(k => k.Width > 0), "sve kolone se ne vide");
            Izaberi("Vrati podrazumevane kolone");
            Izaberi("Zbijeni redovi");
            await Task.Delay(400);
            var redovi = Svi<ListViewItem>(listaEtra).ToList();
            Spisak.Tvrdi(redovi.Count > 0 && redovi.All(r => r.ActualHeight < 22), "redovi nisu zbijeni");
            meniKolona.IsOpen = true;
            await Task.Delay(400);
            SlikaMenija("kolone_meni");
            int svih = listaEtra.Items.Count;
            vm.Dan.Stavke[0].Gotova = true;
            vm.Dan.SakrijOdsvirano = true;
            Spisak.Tvrdi(listaEtra.Items.Count == svih - 1, "odsvirano se nije sakrilo");
            await Task.Delay(400);
            Slika("u_etru_zbijeno");
            return;
        }
        if (scenario == "izbor-dana") { await IzborDanaTest.Proveri(vm, folder); return; }
        var sat = Stopwatch.StartNew();
        if (scenario == "studio")
        {
            vm.OtvoriDan(TabDana.Dan);
            await Cekaj(() => Svi<PregledEtar>(sadrzaj).Any(e => e.IsVisible));
            var trakaStudio = (StudioTraka)prozor.FindName("TrakaStudio");
            var trakaGraphite = (GraphiteTraka)prozor.FindName("TrakaGraphite");
            var trakaClassic = (FrameworkElement)prozor.FindName("TrakaClassic");
            var metar = (NivoMetar)prozor.FindName("Nivo");
            var spektar = trakaStudio.Spektar;
            var graphiteJantar = (Brush)prozor.FindResource("GraphiteJantar");
            var gornjaTraka = (FrameworkElement)prozor.FindName("GornjaTraka");
            double visinaClassic = gornjaTraka.ActualHeight;
            Spisak.Tvrdi(trakaClassic.IsVisible && !trakaStudio.IsVisible && !trakaGraphite.IsVisible, "Classic nema svoju traku");
            var classicPozadina = prozor.Background;
            var ton = Path.Combine(folder, "proba-tema.wav");
            NapraviTon(ton, 60);
            var pesma = DanStrana.Privremena(new(ton, "Fates Warning", "Guardian", 60), "Proba teme");
            vm.Plejer.Red.Postavi([pesma], 0, "Proba teme");
            await vm.Plejer.PustiTekucu();
            await Cekaj(() => vm.Plejer.Svira && vm.Plejer.Tekuca == pesma && vm.Plejer.Pozicija > 0.5);
            double preTeme = vm.Plejer.Pozicija;
            vm.Plejer.NaEtruPesma = "Guardian";
            vm.Plejer.NaEtruIzvodjac = "Fates Warning";
            vm.Plejer.PreostaloTekst = "02:13";
            vm.Plejer.Odnos = 0.64;
            vm.Plejer.KarticaSledi = "Rush - Animate";
            vm.Plejer.KarticaSlediVreme = Rec.T("Sledi u {0}", "17:34:15");

            var prozorIzgleda = new PodesavanjaProzor { Owner = prozor };
            prozorIzgleda.Show();
            var izbor = (ComboBox)prozorIzgleda.FindName("IzgledUEtru");
            var sacuvaj = (Button)prozorIzgleda.FindName("DugmeSacuvaj");
            izbor.SelectedIndex = 1;
            var grafitnaPozadina = prozor.Background;
            var grafitniPanel = prozorIzgleda.Background;
            Spisak.Tvrdi(grafitnaPozadina != classicPozadina && vm.PrikaziGraphite && !Podesavanja.Ucitaj().GraphiteUEtru,
                "Graphite pregled nije promenio ceo prozor bez čuvanja");
            Klikni(sacuvaj);
            prozor.UpdateLayout();
            double visinaGraphite = gornjaTraka.ActualHeight;
            Spisak.Tvrdi(trakaGraphite.IsVisible && !trakaClassic.IsVisible && !trakaStudio.IsVisible, "Graphite nema svoju traku");

            izbor.SelectedIndex = 2;
            Spisak.Tvrdi(prozor.Background != grafitnaPozadina && prozorIzgleda.Background != grafitniPanel, "Studio nije promenio glavni prozor i Podešavanja");
            Klikni(sacuvaj);
            prozor.UpdateLayout();
            var studioJantar = (Brush)prozor.FindResource("GraphiteJantar");
            Spisak.Tvrdi(Podesavanja.Ucitaj() is { StudioUEtru: true, GraphiteUEtru: false } && vm.PrikaziGraphite, "Studio nije primenjen i sačuvan");
            Spisak.Tvrdi(metar.Segmentni && trakaStudio.IsVisible && !trakaGraphite.IsVisible && !trakaClassic.IsVisible && trakaStudio.Sat.Tekst.Length == 8
                && studioJantar is SolidColorBrush { Color: var boja } && boja != ((SolidColorBrush)graphiteJantar).Color,
                "Studio mora da ima svoju traku i svoje boje");
            Spisak.Tvrdi(Math.Abs(gornjaTraka.ActualHeight - visinaGraphite) < 0.5 && Math.Abs(visinaGraphite - visinaClassic) < 0.5,
                $"Studio menja veličinu (traka {visinaClassic}/{visinaGraphite}/{gornjaTraka.ActualHeight})");
            prozorIzgleda.Hide();
            metar.PostaviNivo(0.78, 0.72);
            spektar.PostaviStubice(Enumerable.Range(0, spektar.BrojStubica).Select(i => Math.Clamp(0.72 - i / 72.0 + 0.17 * Math.Sin(i), 0, 1)).ToArray());
            Slika("bronxamp-u-etru-studio");
            var jezikTeme = Rec.Jezik;
            Rec.Jezik = "en";
            await Cekaj(() => vm.Dan.Naslov == "On air");
            vm.Plejer.KarticaSlediVreme = Rec.T("Sledi u {0}", "17:34:15");
            Slika("bronxamp-on-air-studio-en");
            Rec.Jezik = jezikTeme;
            await Cekaj(() => vm.Dan.Naslov == Rec.T("U etru"));
            vm.Plejer.KarticaSlediVreme = Rec.T("Sledi u {0}", "17:34:15");

            // Tape recorder theme while a song really plays: the reels turn, the needles move and the lamp is lit on air.
            vm.PrimeniTemu(false, false, false, true);
            var magnetofon = (MagnetofonTraka)prozor.FindName("TrakaMagnetofon");
            vm.Plejer.PovezanNaServer = true;
            await Task.Delay(400);
            double ugao = ((RotateTransform)magnetofon.KolutLevo.RenderTransform).Angle;
            await Task.Delay(300);
            Spisak.Tvrdi(magnetofon.IsVisible && ((RotateTransform)magnetofon.KolutLevo.RenderTransform).Angle != ugao, "kolut se ne okrece dok svira");
            Spisak.Tvrdi(magnetofon.VuLevo.Otklon > 0.05, "VU igla se ne pomera dok svira");
            Spisak.Tvrdi(Math.Abs(gornjaTraka.ActualHeight - visinaClassic) < 0.5, "Magnetofon menja visinu trake");
            Slika("magnetofon-svira");
            vm.Plejer.PovezanNaServer = false;
            vm.PrimeniTemu(false, true, false);

            vm.OtvoriAlbume();
            await Cekaj(() => Svi<ZidPrikaz>(sadrzaj).Any(p => p.IsVisible));
            Spisak.Tvrdi(vm.PrikaziStudio && trakaStudio.IsVisible && metar.Segmentni,
                "tema se izgubila pri prelasku u Biblioteku");
            Slika("bronxamp-biblioteka-studio");
            prozorIzgleda.Show();
            izbor.SelectedIndex = 0;
            Spisak.Tvrdi(prozor.Background == classicPozadina && !metar.Segmentni && Podesavanja.Ucitaj().StudioUEtru,
                "pregled Classic teme nije bio privremen");
            prozorIzgleda.Close();
            Spisak.Tvrdi(vm.PrikaziGraphite && Podesavanja.Ucitaj().StudioUEtru, "zatvaranje bez čuvanja nije vratilo Studio");

            prozorIzgleda = new PodesavanjaProzor { Owner = prozor };
            prozorIzgleda.Show();
            izbor = (ComboBox)prozorIzgleda.FindName("IzgledUEtru");
            sacuvaj = (Button)prozorIzgleda.FindName("DugmeSacuvaj");
            izbor.SelectedIndex = 0;
            Klikni(sacuvaj);
            Spisak.Tvrdi(!metar.Segmentni && trakaClassic.IsVisible && !trakaStudio.IsVisible && ReferenceEquals(prozor.FindResource("GraphiteJantar"), graphiteJantar)
                && Podesavanja.Ucitaj() is { StudioUEtru: false, GraphiteUEtru: false }, "Classic nije vraćen posle Studija");
            prozorIzgleda.Close();
            await Cekaj(() => vm.Plejer.Pozicija > preTeme + 0.2);
            Spisak.Tvrdi(vm.Plejer.Svira && vm.Plejer.Tekuca == pesma, "promena teme je prekinula reprodukciju");
            return;
        }

        if (scenario == "konzola")
        {
            vm.OtvoriDan(TabDana.Dan);
            await Cekaj(() => Svi<PregledEtar>(sadrzaj).Any(e => e.IsVisible));
            var traka = (KonzolaTraka)prozor.FindName("TrakaKonzola");
            var trakaStudio = (StudioTraka)prozor.FindName("TrakaStudio");
            var trakaGraphite = (GraphiteTraka)prozor.FindName("TrakaGraphite");
            var mikser = (FrameworkElement)prozor.FindName("StudioMikser");
            var sledi = (FrameworkElement)prozor.FindName("StudioSledi");
            var gornjaTraka = (FrameworkElement)prozor.FindName("GornjaTraka");
            var stariSat = (LcdTekst)prozor.FindName("SatGornjeTrake");
            double visina = gornjaTraka.ActualHeight;
            var ton = Path.Combine(folder, "proba-konzola.wav");
            NapraviTon(ton, 60);
            var pesma = DanStrana.Privremena(new(ton, "Northern Signals", "The Long Way Home", 60), "Proba teme");
            vm.Plejer.Red.Postavi([pesma], 0, "Proba teme");
            await vm.Plejer.PustiTekucu();
            await Cekaj(() => vm.Plejer.Svira && vm.Plejer.Pozicija > 0.5);
            Spisak.Tvrdi(!traka.IsVisible && !mikser.IsVisible && !sledi.IsVisible && stariSat.IsVisible, "Classic pokazuje delove teme Console");

            var izgled = new PodesavanjaProzor { Owner = prozor };
            izgled.Show();
            var izbor = (ComboBox)izgled.FindName("IzgledUEtru");
            izbor.SelectedIndex = 2;
            prozor.UpdateLayout();
            Spisak.Tvrdi(!traka.IsVisible && !mikser.IsVisible && !sledi.IsVisible && !stariSat.IsVisible && trakaStudio.IsVisible, "Studio pokazuje delove teme Console");
            izbor.SelectedIndex = 3;
            Klikni((Button)izgled.FindName("DugmeSacuvaj"));
            izgled.Hide();
            prozor.UpdateLayout();
            Spisak.Tvrdi(Podesavanja.Ucitaj() is { KonzolaUEtru: true, StudioUEtru: false, GraphiteUEtru: false } && vm.PrikaziKonzolu, "Console nije sačuvan");
            Spisak.Tvrdi(traka.IsVisible && !stariSat.IsVisible && Math.Abs(gornjaTraka.ActualHeight - visina) < 0.5, "Console nema svoju gornju traku iste visine");
            Spisak.Tvrdi(mikser.IsVisible && vm.Plejer.MixerOtvoren && !vm.Plejer.MikrofonUkljucen, "Console nije prikazao mikser sa ugašenim mikrofonom");

            // The clock must not push the divider beside it as the seconds change.
            double SirinaSata(string vreme)
            {
                traka.SatTekst.SetCurrentValue(TextBlock.TextProperty, vreme);
                prozor.UpdateLayout();
                return traka.Sat.ActualWidth;
            }
            double uski = SirinaSata("11:11:11"), siroki = SirinaSata("20:48:08");
            Spisak.Tvrdi(Math.Abs(uski - siroki) < 0.01, $"sat menja širinu sa ciframa ({uski:F2} / {siroki:F2})");

            var dugmeMiksera = (System.Windows.Controls.Primitives.ToggleButton)mikser.FindName("DugmeMiksera");
            double otvoren = mikser.ActualHeight;
            dugmeMiksera.SetCurrentValue(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, false);
            await Cekaj(() => !vm.Plejer.MixerOtvoren && mikser.ActualHeight < otvoren);
            dugmeMiksera.SetCurrentValue(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, true);
            await Cekaj(() => vm.Plejer.MixerOtvoren && mikser.ActualHeight >= otvoren - 1);
            var muzika = (Slider)mikser.FindName("KlizacMuzike");
            var master = (Slider)mikser.FindName("KlizacMastera");
            muzika.SetCurrentValue(Slider.ValueProperty, 0.72);
            master.SetCurrentValue(Slider.ValueProperty, 0.82);
            Spisak.Tvrdi(Math.Abs(vm.Plejer.Zvuk.JacinaMuzike - 0.72) < 0.01 && Math.Abs(vm.Plejer.Zvuk.JacinaMastera - 0.82) < 0.01,
                "klizači miksera ne upravljaju zvukom");
            // Without the mixer on screen nothing may stay muted.
            muzika.SetCurrentValue(Slider.ValueProperty, 0.0);
            vm.PrimeniTemu(false, true, false);
            Spisak.Tvrdi(vm.Plejer.Zvuk.JacinaMuzike == 1 && vm.Plejer.Zvuk.JacinaMastera == 1, "bez miksera na ekranu muzika ostaje utišana");
            vm.PrimeniTemu(false, false, true);
            Spisak.Tvrdi(vm.Plejer.Zvuk.JacinaMuzike == 0, "povratak u Console ne vraća jačinu kanala");
            muzika.SetCurrentValue(Slider.ValueProperty, 1.0);
            master.SetCurrentValue(Slider.ValueProperty, 1.0);

            // Display-only rows for the screenshot; they do not enter the playback queue.
            var primeri = new (VrstaStavke Vrsta, string Izvodjac, string Naslov, double Trajanje)[]
            {
                (VrstaStavke.Pesma, "Northern Signals", "The Long Way Home", 260),
                (VrstaStavke.Pesma, "Velvet Horizon", "Satellite", 234),
                (VrstaStavke.Jingl, "Bronxamp", "Jingle 03", 10),
                (VrstaStavke.HitDana, "Luna Drive", "Golden Hour", 222),
                (VrstaStavke.Pesma, "The Morning Lists", "City Lights", 248),
                (VrstaStavke.Pesma, "Echo River", "Better Days", 231),
                (VrstaStavke.Vesti, "Bronxamp", "Vesti", 180),
                (VrstaStavke.Emisija, "Studio", "Pop podne", 1800),
            };
            var pocetak = DateTime.Today.AddHours(13).AddMinutes(22).AddSeconds(46);
            foreach (var (vrsta, izvodjac, naslov, trajanje) in primeri)
            {
                var red = new DanRed(new StavkaDana { Vrsta = vrsta, Fajl = new(ton, izvodjac, naslov, trajanje), Pocetak = pocetak });
                red.RedniBroj = vm.Dan.Stavke.Count + 1;
                red.Tekuca = red.RedniBroj == 1;
                red.Osvezi(15);
                vm.Dan.Stavke.Add(red);
                pocetak = pocetak.AddSeconds(trajanje);
            }
            double sirina = prozor.Width, visinaProzora = prozor.Height;
            async Task Snimi(double s, double v, string ime)
            {
                prozor.Width = s;
                prozor.Height = v;
                await Task.Delay(150);
                vm.Plejer.NaEtruPesma = "The Long Way Home";
                vm.Plejer.NaEtruIzvodjac = "Northern Signals";
                vm.Plejer.VremeTekst = "01:32";
                vm.Plejer.PreostaloTekst = "02:48";
                vm.Plejer.Odnos = 0.35;
                vm.Plejer.KarticaSledi = "Velvet Horizon - Satellite";
                vm.Plejer.KarticaSlediVreme = Rec.T("Sledi u {0}", "13:27:06");
                foreach (var spektar in new[] { traka.Spektar, trakaStudio.Spektar, trakaGraphite.Spektar, (Spektar)prozor.FindName("SpektarTrake") })
                    spektar.PostaviStubice(Enumerable.Range(0, spektar.BrojStubica).Select(i => Math.Clamp(0.72 - i / 72.0 + 0.17 * Math.Sin(i), 0, 1)).ToArray());
                Slika(ime);
            }
            foreach (var (g, st, ime) in new[] { (false, false, "classic"), (true, false, "graphite"), (false, true, "studio") })
            {
                vm.PrimeniTemu(g, st, false);
                vm.Plejer.EmitovanjeUToku = vm.Plejer.PovezanNaServer = false;
                await Snimi(1440, 860, "skin-" + ime + "-ugaseno");
                vm.Plejer.EmitovanjeUToku = vm.Plejer.PovezanNaServer = true;
                await Snimi(1914, 1010, "skin-" + ime + "-siroko");
                await Snimi(prozor.MinWidth, 760, "skin-" + ime + "-usko");
            }
            vm.PrimeniTemu(false, false, true);
            foreach (var (s, v, ime) in new[] { (1914.0, 1010.0, "siroko"), (1440.0, 860.0, "srednje"), (prozor.MinWidth, 760.0, "usko") })
            {
                vm.Plejer.EmitovanjeUToku = true;
                vm.Plejer.PovezanNaServer = ime != "usko";
                await Snimi(s, v, "bronxamp-konzola-" + ime);
            }
            vm.OtvoriAlbume();
            await Cekaj(() => Svi<ZidPrikaz>(sadrzaj).Any(p => p.IsVisible));
            Spisak.Tvrdi(traka.IsVisible && !mikser.IsVisible && !sledi.IsVisible, "mikser se vidi van ekrana U etru");
            // The corner button in every theme: grey while off, green only while connected, one click on and one click off.
            // The channel is a closed port on this computer, so nothing is sent anywhere.
            var (kanaliPre, kanalPre) = (vm.Podesavanja.ProfiliEmitovanja.ToList(), vm.Podesavanja.AktivniProfilId);
            vm.Podesavanja.ProfiliEmitovanja.Add(new("zatvoren-ugao", "Zatvoren port", "127.0.0.1", 1, "/proba", Lozinka: Bronxamp.Sistem.Zastita.Sifruj("proba")));
            vm.Podesavanja.AktivniProfilId = "zatvoren-ugao";
            foreach (var (g, st, k, dugme) in new[] { (false, false, false, (DugmeUEtru)prozor.FindName("UEtruClassic")), (true, false, false, trakaGraphite.UEtru),
                         (false, true, false, trakaStudio.UEtru), (false, false, true, traka.UEtru) })
            {
                vm.PrimeniTemu(g, st, k);
                vm.Plejer.EmitovanjeUToku = vm.Plejer.PovezanNaServer = false;
                prozor.UpdateLayout();
                var zeleno = Color.FromRgb(0x1E, 0x8E, 0x4A);
                bool Zeleno() => dugme.Dugme.Background is SolidColorBrush b && b.Color == zeleno;
                Spisak.Tvrdi(dugme.IsVisible && !Zeleno(), "dugme U ETRU je zeleno bez veze ili se ne vidi");
                vm.Plejer.EmitovanjeUToku = true;
                Spisak.Tvrdi(!Zeleno(), "dugme U ETRU je zeleno dok se tek povezuje");
                vm.Plejer.PovezanNaServer = true;
                Spisak.Tvrdi(Zeleno(), "dugme U ETRU nije pozelenelo");
                double levo = dugme.TranslatePoint(new Point(0, 0), sadrzaj).X;
                Spisak.Tvrdi(levo < 40, $"dugme U ETRU nije u levom uglu ({levo:F0})");
                vm.Plejer.EmitovanjeUToku = vm.Plejer.PovezanNaServer = false;
                Klikni(dugme.Dugme);
                Spisak.Tvrdi(vm.Plejer.EmitovanjeUToku, "klik na U ETRU ne uključuje emitovanje");
                Klikni(dugme.Dugme);
                Spisak.Tvrdi(!vm.Plejer.EmitovanjeUToku, "drugi klik na U ETRU ne gasi emitovanje odmah");
            }
            // The theme button by the volume, and the microphone button beside ON AIR (no real device in tests).
            foreach (var tema in GlavniVm.Teme)
            {
                vm.IzaberiTemu(tema);
                prozor.UpdateLayout();
                Spisak.Tvrdi(vm.Tema == tema && ((Button)prozor.FindName("DugmeTema")).IsVisible, $"dugme za temu: {tema}");
                var mik = Svi<DugmeUEtru>(prozor).Single(d => d.IsVisible).Mikrofon;
                Spisak.Tvrdi(mik.IsVisible && mik.ActualWidth > 50, $"nema dugmeta za mikrofon u temi {tema}");
            }
            // An open microphone: red with the time in every theme, stays on a theme change, and F9 closes it.
            vm.IzaberiTemu("Classic");
            vm.Plejer.ProbniMikrofon();
            await Task.Delay(1300);
            foreach (var tema in GlavniVm.Teme)
            {
                vm.IzaberiTemu(tema);
                prozor.UpdateLayout();
                var mik = Svi<DugmeUEtru>(prozor).Single(d => d.IsVisible).Mikrofon;
                Spisak.Tvrdi(vm.Plejer.MikrofonUkljucen && mik.Background is SolidColorBrush { Color: { R: 0xC6, G: 0x2F } }, $"uključen mikrofon nije crven u temi {tema}");
                Spisak.Tvrdi(Svi<TextBlock>(mik).Any(t => t.Text.StartsWith("0:0") && t.Text != "0:00"), $"vreme mikrofona ne teče u temi {tema}");
            }
            vm.IzaberiTemu("Graphite");
            await Snimi(1914, 1010, "skin-mikrofon");
            vm.Plejer.MikrofonPritisnut();
            vm.Plejer.MikrofonPusten();
            Spisak.Tvrdi(!vm.Plejer.MikrofonUkljucen && vm.Plejer.VremeMikrofona == "", "kratak pritisak ne gasi uključen mikrofon");
            vm.IzaberiTemu("Console");
            Klikni((Button)prozor.FindName("DugmeTema"));
            await Task.Delay(400);
            var meniTema = ((Button)prozor.FindName("DugmeTema")).ContextMenu!;
            Spisak.Tvrdi(meniTema.IsOpen && meniTema.Items.OfType<MenuItem>().Single(m => m.IsChecked).Header as string == "Console", "spisak tema ne pokazuje izabranu");
            meniTema.IsOpen = false;
            vm.Podesavanja.ProfiliEmitovanja.Clear();
            vm.Podesavanja.ProfiliEmitovanja.AddRange(kanaliPre);
            vm.Podesavanja.AktivniProfilId = kanalPre;
            vm.Plejer.EmitovanjeUToku = vm.Plejer.PovezanNaServer = false;
            prozor.Width = sirina;
            prozor.Height = visinaProzora;
            izgled.Close();
            return;
        }

        if (scenario == "dnevnik-rada")
        {
            var stavka = vm.NavIzvestaj[2];
            TextBlock Broj() => Svi<TextBlock>(sadrzaj).Single(b => b.Name == "" && b.DataContext == stavka && b.Text == stavka.Znacka && b.IsVisible);
            vm.OtvoriDan(TabDana.Dan);
            await Cekaj(() => stavka.Znacka == null || vm.Strana == vm.Dan);

            // Last night's error, left unseen: the log opens on that day, and today's errors stay new.
            var juce = DateTime.Today.AddDays(-1);
            if (DnevnikRada.ZaDan(juce).Length > 0)
            {
                Spisak.Tvrdi(stavka.Znacka != null, "sinoćna greška nije u broju posle pokretanja");
            }
            var pre = DnevnikRada.GresakaOd(vm.Podesavanja.DnevnikPregledan);
            Dnevnik.Greska("Probna greška dnevnika", new DirectoryNotFoundException("Fokus test"));
            DnevnikRada.Upisi(VrstaZapisaRada.Detalj, "Probni detalj");
            await Cekaj(() => stavka.Znacka == (pre + 1).ToString());
            prozor.UpdateLayout();
            Spisak.Tvrdi(Broj().ActualWidth > 0, "crveni broj nije prikazan u meniju");
            Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "bronxamp-dnevnik-znacka.png"));
            Klikni((Button)prozor.FindName("DugmeMenija"));
            prozor.UpdateLayout();
            var tacka = Svi<Border>(sadrzaj).Single(b => b.Name == "Znacka" && b.DataContext == stavka);
            Spisak.Tvrdi(tacka.IsVisible && Math.Abs(tacka.ActualWidth - 8) < 0.5 && System.Windows.Controls.Primitives.LayoutInformation.GetLayoutClip(tacka) == null,
                $"crvena tačka se ne vidi cela u skupljenom meniju: {tacka.ActualWidth:0.#}");
            Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "bronxamp-dnevnik-uzak.png"));
            Klikni((Button)prozor.FindName("DugmeMenija"));

            await Cekaj(() => Svi<Button>(sadrzaj).Any(b => b.Name == "DugmeDnevnikRada" && b.IsVisible));
            Klikni(Svi<Button>(sadrzaj).Single(b => b.Name == "DugmeDnevnikRada" && b.IsVisible));
            await Cekaj(() => Svi<DnevnikRadaPrikaz>(sadrzaj).Any(d => d.IsVisible));
            Spisak.Tvrdi(stavka.Aktivna, "stavka menija nije označena");
            var dnevnik = Svi<DnevnikRadaPrikaz>(sadrzaj).Single();
            var dani = (ComboBox)dnevnik.FindName("Dani");
            if (DnevnikRada.ZaDan(juce).Length > 0)
            {
                Spisak.Tvrdi(((DanDnevnika)dani.SelectedItem).Datum == juce, "dnevnik se nije otvorio na danu nepregledane greške");
                await Cekaj(() => stavka.Znacka == "1");
                Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "bronxamp-dnevnik-juce.png"));
                dani.SelectedIndex = 0;
            }
            var redovi = (ListBox)dnevnik.FindName("Zapisi");
            bool Ima(string tekst) => redovi.Items.OfType<RedDnevnika>().Any(r => r.Opis.Contains(tekst));
            await Cekaj(() => Ima("Fokus test") && stavka.Znacka == null);
            Spisak.Tvrdi(!Ima("Probni detalj"), "detalji su vidljivi pre uključivanja filtera");
            ((CheckBox)dnevnik.FindName("Detalji")).IsChecked = true;
            Spisak.Tvrdi(Ima("Probni detalj"), "filter ne prikazuje detalje");
            var samoGreske = (CheckBox)dnevnik.FindName("SamoGreske");
            samoGreske.IsChecked = true;
            Spisak.Tvrdi(Ima("Fokus test") && !Ima("Probni detalj"), "Samo greške ne izdvaja greške");
            samoGreske.IsChecked = false;
            Klikni((Button)dnevnik.FindName("Oznaci"));
            Spisak.Tvrdi(Ima("Trenutak označio operater."), "oznaka nije prikazana");
            var sada = DateTimeOffset.Now;
            Spisak.Tvrdi(DnevnikRada.PoslednjihDesetMinuta(sada).Any(z => z.Vrsta == VrstaZapisaRada.Oznaka)
                && DnevnikRada.PoslednjihDesetMinuta(sada.AddMinutes(11)).Length == 0, "kopiranje ne primenjuje interval od 10 minuta");
            prozor.UpdateLayout();
            Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "bronxamp-dnevnik-rada.png"));

            // An error while the log is open is seen at once; on another page it counts again.
            Dnevnik.Greska("Greška dok je dnevnik otvoren");
            await Cekaj(() => Ima("dok je dnevnik otvoren"));
            await Cekaj(() => stavka.Znacka == null);
            vm.OtvoriDan(TabDana.Dan);
            Dnevnik.Greska("Greška posle izlaska");
            await Cekaj(() => stavka.Znacka == "1");
            Rec.Jezik = "en";
            vm.OtvoriDnevnikRada();
            await Cekaj(() => stavka.Znacka == null && stavka.Naziv == "Activity log");
            prozor.UpdateLayout();
            Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "bronxamp-dnevnik-rada-en.png"));
            return;
        }
        if (scenario == "ikona-kod-sata")
        {
            // The start-up ends by bringing the window forward; let that pass before hiding it.
            prozor.Hide();
            await Cekaj(() => prozor.IsVisible);
            var zatvori = (Button)prozor.FindName("DugmeZatvori");
            prozor.WindowState = WindowState.Maximized;
            vm.Dan.Ceka = true;
            Klikni(zatvori);
            Spisak.Tvrdi(!prozor.IsVisible && vm.Dan.DanTraje, "X je prekinuo dan u čekanju ili ostavio prozor otvoren");
            App.Trenutni.VratiProzor();
            Spisak.Tvrdi(prozor.IsVisible && prozor.WindowState == WindowState.Maximized, "prozor se nije vratio u prethodno stanje");

            vm.Dan.Ceka = false;
            vm.Plejer.EmitovanjeUToku = true;
            Klikni(zatvori);
            Spisak.Tvrdi(!prozor.IsVisible && vm.Plejer.EmitovanjeUToku, "X je prekinuo emitovanje ili ostavio prozor otvoren");

            // The icon follows the song and the connection for as long as the window is hidden.
            var ikona = ((GlavniProzor)prozor).IkonaSata!;
            var zelena = Color.FromRgb(0x3F, 0xB2, 0x7F);
            var crvena = Color.FromRgb(0xD9, 0x4A, 0x3A);
            var folderTona = Directory.CreateDirectory(Path.Combine(folder, "ikona")).FullName;
            Pesma Pesma(string naslov)
            {
                var put = Path.Combine(folderTona, naslov + ".wav");
                NapraviTon(put, 20);
                return DanStrana.Privremena(new FajlDana(put, "Izvođač", naslov, 20), "");
            }
            vm.Plejer.Red.Postavi([Pesma("Prva"), Pesma("Druga")], 0, "Ikona");
            await vm.Plejer.PustiTekucu();
            await Cekaj(() => ikona.Tekst.StartsWith("Prva - Izvođač\n"), 5000);
            vm.Plejer.StatusEmitovanja = "Povezan na server";
            vm.Plejer.BojaEmitovanja = new SolidColorBrush(zelena);
            Spisak.Tvrdi(ikona.Tekst.EndsWith("Povezan na server") && ikona.Okvir == zelena, $"ikonica dok je u etru: {ikona.Tekst}, {ikona.Okvir}");
            vm.Plejer.Sledeca();
            await Cekaj(() => ikona.Tekst.StartsWith("Druga - Izvođač\n"), 5000);
            vm.Plejer.StatusEmitovanja = "Veza pukla";
            vm.Plejer.BojaEmitovanja = new SolidColorBrush(crvena);
            Spisak.Tvrdi(ikona.Tekst.EndsWith("Veza pukla") && ikona.Okvir == crvena, $"ikonica kad veza pukne: {ikona.Tekst}, {ikona.Okvir}");
            vm.Plejer.EmitovanjeUToku = false;
            Spisak.Tvrdi(ikona.Okvir == null, "okvir je ostao posle prekida emitovanja");
            ikona.Obavesti("Bronxamp, proba", "Ovo je proba obaveštenja.", false);
            Spisak.Tvrdi(ikona.Vidljiva && ikona.PoslednjeObavestenje == "Bronxamp, proba\nOvo je proba obaveštenja.", "obaveštenje nije poslato");
            vm.Plejer.IsprazniRed();
            Spisak.Tvrdi(ikona.Tekst.StartsWith(PlejerVm.ImePrograma), $"ikonica pokazuje staru pesmu: {ikona.Tekst}");
            vm.Plejer.EmitovanjeUToku = true;
            App.Trenutni.VratiProzor();
            vm.Plejer.EmitovanjeUToku = false;
            // Closing the window would end the app before the result is written down.
            Application.Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Klikni(zatvori);
            Spisak.Tvrdi(!Application.Current.Windows.OfType<Window>().Contains(prozor), "X mora da zatvori neaktivan prozor");
            return;
        }
        if (scenario == "graphite")
        {
            vm.OtvoriDan(TabDana.Dan);
            await Cekaj(() => Svi<PregledEtar>(sadrzaj).Any(e => e.IsVisible));
            var lcd = (LcdTekst)prozor.FindName("PreostaloVreme");
            var metar = (NivoMetar)prozor.FindName("Nivo");
            var trakaGraphite = (GraphiteTraka)prozor.FindName("TrakaGraphite");
            var spektar = trakaGraphite.Spektar;
            var satTrake = (LcdTekst)prozor.FindName("SatGornjeTrake");
            var podlogaTrake = (Border)prozor.FindName("GraphiteGornjaPodloga");
            var prahTrake = (Prah)prozor.FindName("PrahGornjeTrake");
            var napredak = trakaGraphite.Napredak;
            var jantar = (Brush)prozor.FindResource("GraphiteJantar");
            Spisak.Tvrdi(lcd.IsVisible && satTrake.IsVisible && !metar.Segmentni && !trakaGraphite.IsVisible
                && !podlogaTrake.IsVisible && prahTrake.IsVisible, "Classic mora da bude podrazumevan");
            vm.Plejer.NaEtruPesma = "Guardian";
            vm.Plejer.NaEtruIzvodjac = "Fates Warning";
            vm.Plejer.PreostaloTekst = "02:13";
            vm.Plejer.Odnos = 0.64;
            vm.Plejer.KarticaSledi = "Rush - Animate";
            vm.Plejer.KarticaSlediVreme = Rec.T("Sledi u {0}", "17:34:15");

            var prozorIzgleda = new PodesavanjaProzor { Owner = prozor };
            prozorIzgleda.Show();
            var izbor = (ComboBox)prozorIzgleda.FindName("IzgledUEtru");
            var sacuvaj = (Button)prozorIzgleda.FindName("DugmeSacuvaj");
            izbor.SelectedIndex = 1;
            Klikni(sacuvaj);
            prozor.UpdateLayout();
            Spisak.Tvrdi(metar.Segmentni && !lcd.IsVisible && Podesavanja.Ucitaj().GraphiteUEtru,
                "Graphite nije primenjen i sačuvan");
            Spisak.Tvrdi(trakaGraphite.IsVisible && spektar.Segmentni && trakaGraphite.Sat.Boja == jantar && napredak.BojaPopune == jantar
                && podlogaTrake.IsVisible && !prahTrake.IsVisible, "gornja traka nije prešla na Graphite");
            prozorIzgleda.Hide();
            metar.PostaviNivo(0.78, 0.72);
            spektar.PostaviStubice(Enumerable.Range(0, 31).Select(i => Math.Clamp(0.72 - i / 72.0 + 0.17 * Math.Sin(i), 0, 1)).ToArray());
            Slika("bronxamp-u-etru-graphite");
            vm.OtvoriSastaviDan();
            Spisak.Tvrdi(metar.Segmentni && spektar.Segmentni && podlogaTrake.IsVisible, "tema ne važi na drugom ekranu");
            vm.OtvoriDan(TabDana.Dan);
            Spisak.Tvrdi(metar.Segmentni, "tema se izgubila po povratku na U etru");
            prozorIzgleda.Show();
            izbor.SelectedIndex = 0;
            Klikni(sacuvaj);
            prozor.UpdateLayout();
            Spisak.Tvrdi(!metar.Segmentni && !trakaGraphite.IsVisible && satTrake.IsVisible
                && !Podesavanja.Ucitaj().GraphiteUEtru, "Classic nije vraćen");
            prozorIzgleda.Close();
            return;
        }
        if (scenario == "kanali-emitovanja")
        {
            Rec.Jezik = "sr";
            var prozorKanala = new PodesavanjaProzor { Owner = prozor };
            prozorKanala.Show();
            Svi<TabControl>(prozorKanala).First().SelectedIndex = 3;
            TextBox Polje(string ime) => (TextBox)prozorKanala.FindName(ime);
            ComboBox SpisakPolje(string ime) => (ComboBox)prozorKanala.FindName(ime);
            void Dugme(string ime) => Klikni((Button)prozorKanala.FindName(ime));

            Dugme("DodajKanal");
            Polje("NazivKanala").Text = "Glavni program";
            Polje("StreamServer").Text = "radio.example";
            Polje("StreamMount").Text = "/glavni";
            Polje("StreamSlusaoci").Text = "https://radio.example/glavni";
            ((PasswordBox)prozorKanala.FindName("LozinkaSkrivena")).Password = "lokalni-test";
            SpisakPolje("StreamProtokol").SelectedIndex = (int)ProtokolEmitovanja.IcecastPut;

            Dugme("DodajKanal");
            Polje("NazivKanala").Text = "Drugi kanal";
            SpisakPolje("StreamProtokol").SelectedIndex = (int)ProtokolEmitovanja.Shoutcast;
            Polje("StreamServer").Text = "kanal.example";
            Polje("StreamSid").Text = "3";
            SpisakPolje("Kanali").SelectedIndex = 1;
            Spisak.Tvrdi(Polje("StreamMount").Text == "/glavni" && Polje("StreamSlusaoci").Text.EndsWith("/glavni"),
                "promena kanala je izgubila podatke prvog");
            SpisakPolje("Kanali").SelectedIndex = 2;
            Dugme("DugmeSacuvaj");
            var ponovo = Podesavanja.Ucitaj();
            Spisak.Tvrdi(ponovo.ProfiliEmitovanja.Count == 3 &&
                ponovo.AktivniProfil is { Naziv: "Drugi kanal", Protokol: ProtokolEmitovanja.Shoutcast, StreamId: 3 },
                "izbor i tip kanala nisu sačuvani");
            Slikaj((FrameworkElement)prozorKanala.Content, Path.Combine(folder, "kanali-emitovanja.png"));
            Rec.Jezik = "en";
            await Task.Delay(200);
            Slikaj((FrameworkElement)prozorKanala.Content, Path.Combine(folder, "bronxamp-broadcast-channels.png"));
            prozorKanala.Close();
            return;
        }
        if (scenario == "stabilnost-etra")
        {
            await Cekaj(() => vm.Strana != null && !vm.Dan.Radi);
            var folderMuzike = Directory.CreateDirectory(Path.Combine(folder, "muzika")).FullName;
            var pesma = ZvukTestovi.NapisiWav(folderMuzike, "biblioteka.wav", 440, 0, 44100 * 4);
            var vanBiblioteke = ZvukTestovi.NapisiWav(folder, "sa-diska.wav", 440, 0, 44100 * 4);
            vm.Baza.DodajFolder(folderMuzike);
            await vm.Skener.SkenirajAsync();
            await Cekaj(() => vm.Katalog.NadjiPesmu(pesma) != null);
            var izBiblioteke = vm.Katalog.NadjiPesmu(pesma)!;
            izBiblioteke.JacinaDb = -20;
            izBiblioteke.VrhDb = -8;
            vm.Podesavanja.Normalizuj = true;
            vm.Podesavanja.CiljLufs = -14;
            vm.Plejer.PodesiObraduZvuka(ObradaZvuka.Iz(vm.Podesavanja));
            var stavkaZaZvuk = DanStrana.Privremena(new(pesma, "Izvođač", "Zakazana pesma", 4), "");
            var pojacanje = vm.Plejer.Zvuk.PojacanjeZaStavku!(new Bronxamp.Zvuk.ZvukStavka(pesma, stavkaZaZvuk));
            Spisak.Tvrdi(Math.Abs(pojacanje - 6) < 0.01, "zakazana pesma nije dobila izmereno pojačanje");

            // A jingle put into the day is measured without anybody asking, and the player uses it.
            var jinglDana = ZvukTestovi.NapisiWav(folder, "Jingle - tih.wav", 440, 0, 44100 * 2, 0.05f);
            vm.Dan.Prikazi(new SlozenDan
            {
                Pocetak = DateTime.Now, Kraj = DateTime.Now.AddMinutes(1),
                Stavke = [new StavkaDana { Vrsta = VrstaStavke.Jingl, Pocetak = DateTime.Now, Fajl = new(jinglDana, "", "tih", 2) }],
            });
            await Cekaj(() => vm.Katalog.Glasnoca(jinglDana).JacinaDb != null);
            var pojacanjeJingla = vm.Plejer.Zvuk.PojacanjeZaStavku!(new Bronxamp.Zvuk.ZvukStavka(jinglDana, DanStrana.Privremena(new(jinglDana, "", "tih", 2), "")));
            Spisak.Tvrdi(Math.Abs(pojacanjeJingla - 15.03) < 0.5, $"jingl dana nije ujednačen: {pojacanjeJingla:0.00} dB");

            var pocetak = DateTime.Now;
            var prvi = new StavkaDana { Pocetak = pocetak, Fajl = new(pesma, "Izvođač", "Zakazana pesma", 4) };
            var drugi = new StavkaDana { Pocetak = pocetak.AddSeconds(3), Fajl = new(vanBiblioteke, "Izvođač", "Sa diska", 4) };
            var neispravan = new StavkaDana { Pocetak = pocetak.AddSeconds(8), Fajl = new(Path.Combine(folder, "nedostaje.wav"), "", "", 4) };
            var plan = new SlozenDan { Pocetak = pocetak, Kraj = pocetak.AddMinutes(2), Stavke = [prvi, drugi, neispravan] };
            vm.OtvoriDan(TabDana.Dan);
            vm.Dan.Prikazi(plan);
            Spisak.Tvrdi(drugi.Pocetak == pocetak.AddSeconds(4), "stara šema u etru je zadržala preklop");
            await vm.Dan.Pokreni();
            Spisak.Tvrdi(!vm.Dan.DanTraje && vm.Dan.ProblemiFajlova.Count == 1, "neispravan fajl nije sprečio pokretanje");

            plan.Stavke.Remove(neispravan);
            vm.Dan.Prikazi(plan);
            // Nothing listens on this port, so the broadcast can be on without reaching anyone.
            vm.Podesavanja.ProfiliEmitovanja.Add(new("zatvoren", "Zatvoren port", "127.0.0.1", 1, "/proba",
                Lozinka: Bronxamp.Sistem.Zastita.Sifruj("proba")));
            vm.Podesavanja.AktivniProfilId = "zatvoren";
            var pitano = new List<string>();
            vm.Dan.PitajEmitovanje = kanal => { pitano.Add(kanal); return null; };
            await vm.Dan.Pokreni();
            Spisak.Tvrdi(!vm.Dan.DanTraje && pitano.SequenceEqual(["Zatvoren port"]), "Otkaži kod pitanja za emitovanje je pokrenulo dan");

            var sutra = DateTime.Today.AddDays(1).AddHours(9);
            vm.Dan.Prikazi(new SlozenDan { Pocetak = sutra, Kraj = sutra.AddHours(1), Stavke = [new StavkaDana { Pocetak = sutra, Fajl = prvi.Fajl }] });
            vm.Dan.PitajEmitovanje = _ => true;
            await vm.Dan.Pokreni();
            var najava = vm.StanjeZaTelefon();
            Spisak.Tvrdi(najava["startAt"]?.GetValue<long>() == new DateTimeOffset(sutra).ToUnixTimeMilliseconds() && !najava["dan"]!.GetValue<bool>(), "telefon mora čekati početak");
            Spisak.Tvrdi(vm.Dan.Ceka && vm.Plejer.EmitujKadKreneDan && !vm.Plejer.EmitovanjeUToku, "sutrašnji dan treba da uključi emitovanje tek kad krene");
            vm.Dan.Zaustavi();
            Spisak.Tvrdi(vm.StanjeZaTelefon()["startAt"] == null, "najava ostala posle zaustavljanja");
            Spisak.Tvrdi(!vm.Plejer.EmitujKadKreneDan, "zaustavljen dan i dalje bi uključio emitovanje");

            // Crossfade inside the day: the second song has to start 1.5 s before the first one ends.
            plan.Prelaz = 1.5;
            plan.Pocetak = prvi.Pocetak = DateTime.Now.AddSeconds(3);
            drugi.Pocetak = prvi.Pocetak.AddSeconds(2.5);
            vm.Dan.Prikazi(plan);
            var kreceU = new List<DateTime>();
            void Belezi(DanRed red) => kreceU.Add(DateTime.Now);
            vm.Dan.TekucaPromenjena += Belezi;
            await vm.Dan.Pokreni();
            Spisak.Tvrdi(vm.Dan.DanTraje && vm.Plejer.EmitovanjeUToku, "Uključi i pokreni nije uključilo emitovanje");
            vm.Plejer.UkljuciEmitovanjeCommand.Execute(null);
            Spisak.Tvrdi(!vm.Plejer.EmitovanjeUToku, "emitovanje se nije isključilo");
            await Cekaj(() => kreceU.Count >= 2 && vm.Baza.Najslusanije(pocetak.Date).Count == 2, 15000);
            Spisak.Tvrdi(vm.StanjeZaTelefon()["dan"]!.GetValue<bool>() && vm.StanjeZaTelefon()["startAt"] == null, "nema potvrde stvarnog početka");
            var istorija = vm.Baza.Najslusanije(pocetak.Date);
            Spisak.Tvrdi(istorija.Any(r => r.PesmaId == izBiblioteke.Id && r.Puta == 1)
                && istorija.Any(r => r.Fajl?.Putanja == vanBiblioteke && r.Puta == 1), "nedostaju puštanja iz programskog dana");
            vm.Dan.TekucaPromenjena -= Belezi;
            vm.Dan.Zaustavi();
            double razmak = kreceU.Count > 1 ? (kreceU[^1] - kreceU[^2]).TotalSeconds : 0;
            Console.WriteLine($"druga pesma krenula posle {razmak:0.00} s od 4 s");
            Spisak.Tvrdi(razmak is > 2.1 and < 2.9, $"prelaz u danu: druga pesma posle {razmak:0.00} s, očekivano 2,5");
            return;
        }
        if (scenario == "donja-traka")
        {
            await Cekaj(() => vm.Strana != null && !vm.Dan.Radi);
            var ton = ZvukTestovi.NapisiWav(folder, "ton.wav", 440, 0, 44100 * 60);
            var t = DateTime.Now.AddSeconds(-5);
            var stavke = new List<StavkaDana>();
            void Dodaj(VrstaStavke vrsta, string izvodjac, string naslov, double min, string? blok = null, string? zadato = null)
            {
                stavke.Add(new StavkaDana { Pocetak = t, Vrsta = vrsta, Blok = blok, NazivZadatog = zadato, Zadato = zadato == null ? null : t, Fajl = new(ton, izvodjac, naslov, min * 60) });
                t = t.AddMinutes(min);
            }
            Dodaj(VrstaStavke.Pesma, "Moby", "Porcelain", 30, "Rest & Relax", "Rest & Relax");
            Dodaj(VrstaStavke.Vesti, "", "Vesti", 5, null, "Vesti");
            Dodaj(VrstaStavke.Pesma, "Morcheeba", "The Sea", 85, "Rest & Relax");
            Dodaj(VrstaStavke.JinglHit, "", "Jingl hita", 1, null, "Hit dana");
            Dodaj(VrstaStavke.HitDana, "Rush", "Animate", 6);
            Dodaj(VrstaStavke.Pesma, "Air", "La Femme", 110, "Rest & Relax");
            Dodaj(VrstaStavke.Pesma, "Camel", "Ice", 60, "Focus", "Focus");
            vm.OtvoriDan(TabDana.Dan);
            var plan = new SlozenDan { Pocetak = stavke[0].Pocetak, Kraj = t.AddMinutes(1), Stavke = stavke };
            // Opening the page reads the folders once more, which may replace the day under the file check.
            for (int puta = 0; puta < 5 && !vm.Dan.DanTraje; puta++)
            {
                await Cekaj(() => !vm.Dan.Radi);
                vm.Dan.Prikazi(plan);
                await vm.Dan.Pokreni();
            }
            Spisak.Tvrdi(vm.Dan.DanTraje, $"probni dan nije krenuo: {vm.Dan.RezultatProvereFajlova}");
            foreach (var (jezik, segment, sledece) in new[]
            {
                ("sr", "Rest & Relax · još 3:5", "Vesti u "), ("en", "Rest & Relax · 3:5", "News at "),
            })
            {
                Rec.Jezik = jezik;
                await Cekaj(() => vm.Plejer.StatusStavke.StartsWith(segment) && vm.Plejer.StatusKraj.StartsWith(sledece), 5000);
                Console.WriteLine($"{vm.Plejer.StatusStavke}   |   {vm.Plejer.StatusKraj}");
                var pre = vm.Plejer.StatusStavke;
                await Cekaj(() => vm.Plejer.StatusStavke != pre, 5000);
                Slika("donja-traka-" + jezik);
                var pitanje = new PitanjeEmitovanja("UnderGRAND") { Owner = prozor };
                pitanje.Show();
                pitanje.UpdateLayout();
                Slikaj(pitanje, Path.Combine(folder, $"pitanje-emitovanja-{jezik}.png"));
                pitanje.Close();
            }
            vm.Dan.Zaustavi();
            return;
        }
        if (scenario == "proba-etar")
        {
            Rec.Jezik = "sr";
            vm.Podesavanja.ProfiliEmitovanja.Add(new("probni", "Probni kanal"));
            vm.Podesavanja.AktivniProfilId = "probni";
            vm.OtvoriDan(TabDana.Dan);
            await Cekaj(() => Svi<PregledEtar>(sadrzaj).Any(pregled => pregled.IsVisible));
            var etar = Svi<PregledEtar>(sadrzaj).Single(pregled => pregled.IsVisible);
            TextBlock Polje(string ime) => (TextBlock)etar.FindName(ime);
            Spisak.Tvrdi(Polje("StanjeZvuka").Text == "Adresa za slušanje nije podešena.", "nedostaje uputstvo za podešavanje adrese");
            var prikazDana = Svi<DanPrikaz>(sadrzaj).Single(p => p.IsVisible);
            var tabela = (ListView)prikazDana.FindName("ListaDana");
            var (sirina, visina) = (prozor.Width, prozor.Height);
            prozor.Width = prozor.MinWidth;
            prozor.Height = prozor.MinHeight;
            prozor.UpdateLayout();
            double Sredina(FrameworkElement element) => element.TranslatePoint(new Point(0, element.ActualHeight / 2), etar).Y;
            Spisak.Tvrdi(Math.Abs(Sredina(Polje("StanjeServera")) - Sredina(Polje("StanjeZvuka"))) < 2
                && Math.Abs(Sredina(Polje("StanjeZvuka")) - Sredina((Button)etar.FindName("DugmeDnevnikRada"))) < 2
                && etar.ActualHeight < 50, "status i komande nisu u jednom redu");
            Spisak.Tvrdi(tabela.ActualWidth > 700 && tabela.ActualHeight > 135
                && !((FrameworkElement)prozor.FindName("PanelReda")).IsVisible
                && !((FrameworkElement)prozor.FindName("PanelPesme")).IsVisible
                && !((FrameworkElement)prozor.FindName("TrakaBiblioteke")).IsVisible, "šema nije dobila dovoljno mesta u najmanjem prozoru");
            vm.Dan.Ceka = true;
            Spisak.Tvrdi(!((Button)prikazDana.FindName("DugmePokreni")).IsVisible
                && ((Button)prikazDana.FindName("DugmeZaustaviDan")).IsVisible, "prikazane su pogrešne komande aktivnog dana");
            vm.Dan.Ceka = false;
            prozor.Width = sirina;
            prozor.Height = visina;

            vm.Plejer.NaEtruPesma = "Guardian";
            vm.Plejer.NaEtruIzvodjac = "Fates Warning";
            vm.Plejer.PreostaloTekst = "02:52";
            vm.Plejer.Odnos = 0.62;
            Spisak.Tvrdi(((TextBlock)prozor.FindName("TrenutniNaslov")).Text == "Guardian" &&
                ((LcdTekst)prozor.FindName("PreostaloVreme")).Tekst == "02:52", "gornja traka ne prikazuje pesmu ili preostalo vreme");

            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            using var rok = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            vm.Podesavanja.ProfiliEmitovanja[^1] = vm.Podesavanja.AktivniProfil! with
            {
                AdresaSlusaoca = $"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/stream",
            };
            var ton = ZvukTestovi.NapisiWav(folder, "ton.wav", 440, 0, 44100);
            vm.Plejer.PovezanNaServer = true;
            vm.Plejer.StatusEmitovanja = "Povezan na server";
            vm.Plejer.BojaEmitovanja = Brushes.LightGreen;
            await StreamTest.PosluziUzorak(listener, File.ReadAllBytes(ton), rok.Token);
            await Cekaj(() => Polje("StanjeZvuka").Text == "Na adresi za slušanje ima zvuka.");
            Spisak.Tvrdi((Polje("StanjeZvuka").ToolTip as string)?.Contains("Poslednja provera") == true, "nedostaje vreme provere");
            var pocetak = DateTime.Now.AddMinutes(-4);
            var stavke = new[]
            {
                new StavkaDana { Pocetak = pocetak, Vrsta = VrstaStavke.Pesma, Fajl = new(ton, "Fates Warning", "Guardian", 451) },
                new StavkaDana { Pocetak = pocetak.AddSeconds(451), Vrsta = VrstaStavke.Pesma, Fajl = new(ton, "Rush", "Animate", 363) },
                new StavkaDana { Pocetak = pocetak.AddSeconds(814), Vrsta = VrstaStavke.Pesma, Fajl = new(ton, "The Pineapple Thief", "In Exile", 312) },
            };
            vm.Dan.Prikazi(new SlozenDan { Pocetak = pocetak, Kraj = pocetak.AddSeconds(1126), Stavke = stavke.ToList() });
            vm.Plejer.KarticaSledi = "Rush - Animate";
            vm.Plejer.KarticaSlediVreme = Rec.T("Sledi u {0}", DateTime.Now.AddSeconds(172).ToString("HH:mm:ss"));
            Spisak.Tvrdi(((TextBlock)prozor.FindName("SledeciNaslov")).Text == "Rush - Animate", "nedostaje sledeća pesma");
            Slika("bronxamp-u-etru-proba");
            Rec.Jezik = "en";
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Spisak.Tvrdi(vm.Dan.Naslov == "On air" && vm.Dan.Stavke[0].VrstaNaziv == "Song" &&
                vm.Dan.NatpisStanja == "The day is not running", "promena jezika nije osvežila ekran U etru");
            vm.Plejer.StatusEmitovanja = Rec.T("Povezan na server");
            vm.Plejer.KarticaSledi = "Rush - Animate";
            vm.Plejer.KarticaSlediVreme = Rec.T("Sledi u {0}", DateTime.Now.AddSeconds(172).ToString("HH:mm:ss"));
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Slika("bronxamp-on-air-en");
            Rec.Jezik = "sr";
            vm.Plejer.StatusEmitovanja = Rec.T("Povezan na server");

            var tisina = ZvukTestovi.NapisiWav(folder, "tisina.wav", 440, 0, 44100, jacina: 0);
            ((Button)etar.FindName("ProveriZvuk")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await StreamTest.PosluziUzorak(listener, File.ReadAllBytes(tisina), rok.Token);
            await Cekaj(() => Polje("StanjeZvuka").Text == "Na strimu je izmerena tišina.");
            Spisak.Tvrdi(Polje("StanjeServera").Text == "Povezan na server", "tišina je pogrešno promenila status veze");
            Rec.Jezik = "en";
            await Cekaj(() => Polje("StanjeZvuka").Text == "Silence detected on the stream.");
            vm.Podesavanja.ProfiliEmitovanja.Add(new("drugi", "Drugi kanal"));
            vm.Podesavanja.AktivniProfilId = "drugi";
            await Cekaj(() => Polje("StanjeZvuka").Text == "No listener URL is configured.");
            return;
        }
        if (scenario == "pomoc-pretraga")
        {
            Rec.Jezik = "sr";
            var prozorPomoci = new PomocProzor { Owner = prozor };
            prozorPomoci.Show();
            prozorPomoci.UpdateLayout();
            var poljePomoci = Svi<TextBox>(prozorPomoci).Single(t => t.Name == "PretragaPomoci");
            poljePomoci.Text = "ne cujem slusalice";
            prozorPomoci.UpdateLayout();
            Spisak.Tvrdi(Svi<TextBlock>(prozorPomoci).Any(t => t.Text.StartsWith("Ne čujem slušalice")), "pomoć nije prikazala rešenje");
            poljePomoci.Text = "zzxxzz";
            prozorPomoci.UpdateLayout();
            Spisak.Tvrdi(Svi<TextBlock>(prozorPomoci).Any(t => t.Text.StartsWith("Nema rezultata")), "nedostaje stanje bez rezultata");
            prozorPomoci.Close();
            return;
        }
        if (scenario == "beta-raspored")
        {
            vm.OtvoriSastaviDan();
            var dan = vm.Dan;
            var prvi = dan.Datumi[0];
            var drugi = dan.Datumi[1];
            var sema = Path.Combine(folder, "sema");
            var izvor = Directory.CreateDirectory(Path.Combine(sema, "Emisija A")).FullName;
            var folderJinglova = Directory.CreateDirectory(Path.Combine(folder, "jinglovi-emisija")).FullName;
            var fokusJingl = Path.Combine(folderJinglova, "Jingle - Fokus - jingle.mp3");
            var drugiJingl = Path.Combine(folderJinglova, "Jingle - Koncertacija - jingle.mp3");
            File.WriteAllBytes(fokusJingl, []);
            File.WriteAllBytes(drugiJingl, []);
            dan.PostaviFolderJinglovi(folderJinglova);
            dan.PostaviFolderSema(sema);
            dan.IzabranDan = prvi;
            var termin = new GoogleTermin("Fokus by Liman Crew: Epizoda 1", prvi.Datum.AddHours(14), prvi.Datum.AddHours(15));
            Spisak.Tvrdi(dan.DodajTermineKalendara(prvi.Datum, [(termin, izvor)]) == 1, "uvoz ne dodaje termin");
            Spisak.Tvrdi(dan.DodajTermineKalendara(prvi.Datum, [(termin, izvor)]) == 0, "uvoz duplira termin");
            var fokus = dan.Emisije.Single(e => e.VezanaZaDatum);
            Spisak.Tvrdi(fokus.Jingl?.Putanja == fokusJingl, "Fokus nije dobio jednoznačan predlog");
            fokus.Jingl = dan.JingloviEmisija.Single(j => j.Putanja == drugiJingl);
            dan.IzabranDan = drugi;
            Spisak.Tvrdi(dan.Emisije.All(e => !e.VezanaZaDatum), "termin ostaje na drugom datumu");
            var epizoda = new GoogleTermin("Fokus: Epizoda 2", drugi.Datum.AddHours(15), drugi.Datum.AddHours(16));
            Spisak.Tvrdi(dan.DodajTermineKalendara(drugi.Datum, [(epizoda, izvor)]) == 1
                && dan.Emisije.Single(e => e.VezanaZaDatum).Jingl?.Putanja == drugiJingl, "nova epizoda nije dobila zapamćen jingl");
            dan.Emisije.Single(e => e.VezanaZaDatum).Jingl = dan.JingloviEmisija.Single(j => j.Putanja == null);
            dan.IzabranDan = prvi;
            Spisak.Tvrdi(dan.Emisije.Single(e => e.VezanaZaDatum).Jingl?.Putanja == drugiJingl, "prvi termin je izgubio ručni izbor");
            dan.IzabranDan = drugi;
            Spisak.Tvrdi(dan.Emisije.Single(e => e.VezanaZaDatum).Jingl?.Putanja == null, "izbor bez jingla nije sačuvan");
            dan.IzabranDan = prvi;

            Rec.Jezik = "en";
            var vesti = new VestiProzor(dan) { Owner = prozor };
            var od9 = (RadioButton)vesti.FindName("Od9");
            var od10 = (RadioButton)vesti.FindName("Od10");
            od9.IsChecked = true;
            od10.IsChecked = true;
            Spisak.Tvrdi(od9.IsChecked == false && od9.Content is "From 9:00, before the hit of the day: 9, 11, 13 and 15", "dva izbora za vesti");
            vesti.Show();
            vesti.UpdateLayout();
            Slikaj((FrameworkElement)vesti.Content, Path.Combine(folder, "vesti.png"));
            vesti.Hide();
            foreach (var (sati, preHita) in new[] { (VestiProzor.SatiOd9, true), (VestiProzor.SatiOd10, false) })
                Spisak.Tvrdi(dan.ZakaziVesti(new VestiZaDan(drugiJingl, sati, preHita)) && dan.VestiZaDatum?.Sati == sati, "vesti nisu sačuvane: " + sati);
            dan.ZakaziVesti(null);
            prozor.UpdateLayout();
            await Cekaj(() => Nadji<DanPrikaz>(prozor)?.FindName("UveziGoogleKalendar") is Button);
            var priprema = Nadji<DanPrikaz>(prozor)!;
            Klikni((Button)priprema.FindName("UveziGoogleKalendar"));
            prozor.UpdateLayout();
            var google = (GoogleKalendarPrikaz)((ContentControl)priprema.FindName("KalendarRadnogRasporeda")).Content;
            var terminZaPrikaz = new RedGoogleKalendara(termin, izvor);
            var listaKalendara = (ListBox)google.FindName("Lista");
            listaKalendara.ItemsSource = new[] { terminZaPrikaz, new RedGoogleKalendara(epizoda with
            {
                Naziv = "Post-Punk, Darkwave and Coldwave – extended programme",
            }, null) };
            prozor.UpdateLayout();
            var podesavanjaKalendara = new PodesavanjaProzor { Owner = prozor };
            Spisak.Tvrdi(vesti.Title == "Schedule news" && ((TextBlock)google.FindName("Naslov")).Text == "Import from Google Calendar"
                && Window.GetWindow(google) == prozor && ((ListView)priprema.FindName("RadnaLista")).IsVisible
                && podesavanjaKalendara.FindName("IcalAdresa") is PasswordBox && google.FindName("IcalAdresa") == null, "dijalozi ili engleski prevod nisu dostupni");
            Spisak.Tvrdi(Svi<Button>(listaKalendara).Any(b => b.ToolTip is string put && put == izvor
                && b.Content is TextBlock t && t.Text == "Emisija A"), "folder nije vidljiv uz termin");
            var redKalendara = (ListBoxItem)listaKalendara.ItemContainerGenerator.ContainerFromItem(terminZaPrikaz);
            Spisak.Tvrdi(redKalendara.ActualHeight <= 44 && Svi<TextBlock>(redKalendara).Any(t => t.Text == "14:00–15:00")
                && Svi<Button>(redKalendara).Any(b => Equals(b.ToolTip, Rec.T("Izaberi audio fajl")) && b.Focusable),
                "red nije kompaktan ili nedostaje akcija za audio fajl");
            Spisak.Tvrdi(Svi<TextBlock>(google).Any(t => t.Text == "Slot selection"), "nedostaje engleski naslov kolone");
            ((Button)google.FindName("Primeni")).IsEnabled = true;
            ((TextBlock)google.FindName("Stanje")).Text = Rec.T("Proveri ponuđene foldere i označi termine koje želiš u šemi.");
            Slikaj(google, Path.Combine(folder, "kalendar-en.png"));
            Rec.Jezik = "sr";
            ((TextBlock)google.FindName("Stanje")).Text = Rec.T("Proveri ponuđene foldere i označi termine koje želiš u šemi.");
            prozor.UpdateLayout();
            Spisak.Tvrdi(Svi<TextBlock>(listaKalendara).Any(t => t.Text == "Izaberi folder")
                && Svi<TextBlock>(google).Any(t => t.Text == "Izbor za termin"), "izbor foldera ili naslov kolone nije prešao na srpski");
            Slikaj(google, Path.Combine(folder, "kalendar-sr.png"));
            Rec.Jezik = "en";
            Spisak.Tvrdi(Rec.ProblemDana("Hit dana u 15:00 pada u emisiju, pa ide posle nje, u 16:12.")
                == "The hit scheduled for 15:00 follows the show at 16:12.", "upozorenje nije prevedeno");
            podesavanjaKalendara.Close();
            vesti.Close();
            Klikni((Button)priprema.FindName("DugmeNazadIzIzvora"));
            return;
        }
#if PRIVATNI_TESTOVI
        if (scenario == "nadzor") { await PrivatniEkran(folder, scenario); return; }
#endif
        if (scenario is "telefoni" or "proba-nadzora")
        {
            using var baza = new Bronxamp.Server.Baza(Path.Combine(folder, "server"));
            var token = baza.NoviHost("studio");
            var server = Bronxamp.Server.Program.Napravi(baza, false, "--urls=http://127.0.0.1:0");
            await server.StartAsync();
            var adresa = new Uri(server.Urls.First() + "/");
            using var program = new Bronxamp.Sistem.ServerTelefona(adresa, token);
            await program.SacuvajNalog("urednik@primer.rs", "lozinka-123", "editor");
            await program.SacuvajNalog("kolega@primer.rs", "lozinka-123", "viewer");
            var zetoni = baza.Prijavi("urednik@primer.rs", "lozinka-123", "samsung SM-A546B", "203.0.113.7")!;

            // The settings save the connection; with a broadcast on (here pretended) the program connects and sends by itself.
            vm.TelefonProba = true;
            vm.TelefonRep = TimeSpan.FromSeconds(1);
            var p = new PodesavanjaProzor { Owner = prozor };
            p.Show();
            var zaUvoz = Path.Combine(folder, "za-uvoz.txt");
            File.WriteAllText(zaUvoz, "https://primer.rs\r\n" + token);
            p.UveziTelefon(zaUvoz);
            Spisak.Tvrdi(((CheckBox)p.FindName("TelefonPolje")).IsChecked == true && ((TextBox)p.FindName("TelefonServer")).Text == "https://primer.rs"
                && ((PasswordBox)p.FindName("TelefonKljucPolje")).Password == token, "uvoz iz fajla nije popunio polja");
            ((TabControl)p.FindName("Kartice")).SelectedIndex = 4;
            p.UpdateLayout();
            await Task.Delay(300);
            Slikaj((FrameworkElement)p.Content, Path.Combine(folder, "uvoz-telefona.png"));
            ((TextBox)p.FindName("TelefonServer")).Text = adresa.ToString();
            ((PasswordBox)p.FindName("TelefonKljucPolje")).Password = token;
            Klikni((Button)p.FindName("DugmeSacuvaj"));
            var sacuvano = Podesavanja.Ucitaj();
            Spisak.Tvrdi(sacuvano.Telefon && sacuvano.TelefonKljuc.Length > 0 && !sacuvano.TelefonKljuc.Contains(token), "token nije sačuvan šifrovano");
            Spisak.Tvrdi(!sacuvano.TelefonKomande, "komande moraju biti isključene dok se ne uključe");
            p.Close();

            var t = new TelefoniProzor(program, vm.Podesavanja) { Owner = prozor };
            t.Show();
            await Task.Delay(1500);
            var sadrzajProzora = (FrameworkElement)t.Content;
            var slika = new RenderTargetBitmap((int)sadrzajProzora.ActualWidth + 48, (int)sadrzajProzora.ActualHeight + 48, 96, 96, PixelFormats.Pbgra32);
            var crtez = new DrawingVisual();
            using (var dc = crtez.RenderOpen())
            {
                dc.DrawRectangle((Brush)Application.Current.FindResource("Panel"), null, new Rect(0, 0, slika.Width, slika.Height));
                dc.DrawRectangle(new VisualBrush(sadrzajProzora) { Stretch = Stretch.None }, null, new Rect(24, 24, sadrzajProzora.ActualWidth, sadrzajProzora.ActualHeight));
            }
            slika.Render(crtez);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(slika));
            using (var izlaz = File.Create(Path.Combine(folder, "telefoni.png"))) png.Save(izlaz);
            t.Close();

            using var telefon = new System.Net.WebSockets.ClientWebSocket();
            using var rok = new CancellationTokenSource(TimeSpan.FromSeconds(scenario == "proba-nadzora" ? 165 : 30));
            await telefon.ConnectAsync(new Uri($"ws://{adresa.Authority}/api/v1/ws"), rok.Token);
            Task Posalji(System.Text.Json.Nodes.JsonObject o) => telefon.SendAsync(System.Text.Encoding.UTF8.GetBytes(o.ToJsonString()),
                System.Net.WebSockets.WebSocketMessageType.Text, true, rok.Token);
            async Task<System.Text.Json.Nodes.JsonObject> Cekaj(Func<System.Text.Json.Nodes.JsonObject, bool> uslov)
            {
                var deo = new byte[16 * 1024];
                while (true)
                {
                    int duzina = 0;
                    System.Net.WebSockets.ValueWebSocketReceiveResult r;
                    do duzina += (r = await telefon.ReceiveAsync(deo.AsMemory(duzina), rok.Token)).Count;
                    while (!r.EndOfMessage);
                    var o = (System.Text.Json.Nodes.JsonObject)System.Text.Json.Nodes.JsonNode.Parse(deo.AsSpan(0, duzina))!;
                    if (uslov(o)) return o;
                }
            }
            await Posalji(new() { ["type"] = "auth", ["token"] = zetoni.AccessToken });
            var prvo = await Cekaj(o => o["type"]?.ToString() == "state.snapshot" && o["player"] != null);
            Spisak.Tvrdi(prvo["remoteEnabled"]!.ToString() == "false" && prvo["allowedActions"]!.AsArray().Count == 0, "telefon mora samo da gleda: " + prvo.ToJsonString());

            if (scenario == "proba-nadzora")
            {
                var opcije = new PodesavanjaProzor { Owner = prozor };
                opcije.Show();
                ((TabControl)opcije.FindName("Kartice")).SelectedIndex = 4;
                var dugme = (Button)opcije.FindName("DugmeProbaNadzora");
                Klikni(dugme);
                Spisak.Tvrdi(vm.ProbaNadzora, "dugme nije pokrenulo probu");
                var test = await Cekaj(o => o["test"] != null);
                var cilj = (long)test["startAt"]!;
                Spisak.Tvrdi(cilj - (long)test["sentAtMs"]! is >= 119000 and <= 120000 && !(bool)test["dan"]!, "trajanje probe");
                await Task.Delay(500);
                Slikaj((FrameworkElement)opcije.Content, Path.Combine(folder, "proba.png"));
                Klikni(dugme);
                Spisak.Tvrdi(!vm.ProbaNadzora, "prekid nije uspeo");
                await Cekaj(o => o["type"]?.ToString()=="state.snapshot" && o["test"] == null);
                Klikni(dugme);
                opcije.Close();
                var nova = await Cekaj(o => o["test"] != null);
                cilj = (long)nova["startAt"]!;
                var potvrda = await Cekaj(o => o["test"] != null && (bool)o["dan"]!);
                Spisak.Tvrdi((long)potvrda["sentAtMs"]! - cilj is >= 0 and < 1500 && potvrda["startAt"] == null &&
                    !(bool)potvrda["etar"]! && potvrda["allowedActions"]!.AsArray().Count == 0 && !vm.Plejer.EmitovanjeUToku && !vm.Dan.DanTraje, "neispravna potvrda");
                await Cekaj(o => o["type"]?.ToString()=="state.snapshot" && o["test"] == null);
                Console.WriteLine("OK 120 s, prekid, potvrda i povratak");
                await server.DisposeAsync();
                return;
            }
            // A real song in the real player, then a pause from the phone.
            var pesma = ZvukTestovi.Wav(folder);
            await vm.DodajMuzikuAsync([pesma]);
            await Task.Delay(1500);
            if (vm.Plejer.StanjeZvuka != Zvuk.ZvukStanje.Svira) vm.Plejer.PustiPauza();
            await Task.Delay(1500);
            Console.WriteLine($"plejer: {vm.Plejer.StanjeZvuka}, dozvoljeno: {string.Join(",", vm.DozvoljeneKomande())}");
            vm.Podesavanja.TelefonKomande = true;
            var svira = await Cekaj(o => o["type"]?.ToString() == "state.snapshot" && o["allowedActions"]!.AsArray().Any(a => a!.ToString() == "PAUSE"));
            var merenje = System.Diagnostics.Stopwatch.StartNew();
            await Posalji(new()
            {
                ["type"] = "command.request", ["commandId"] = Guid.NewGuid().ToString(), ["action"] = "PAUSE",
                ["hostSessionId"] = svira["hostSessionId"]!.ToString(), ["expectedControlRevision"] = (long)svira["controlRevision"]!,
                ["expectedPlaybackId"] = svira["player"]!["playbackId"]!.ToString(), ["issuedAt"] = DateTimeOffset.UtcNow,
            });
            var ishod = await Cekaj(o => o["type"]?.ToString() == "command.result");
            Console.WriteLine($"komanda sa telefona: {ishod["status"]} {ishod["reason"]} za {merenje.ElapsedMilliseconds} ms");
            Spisak.Tvrdi(ishod["status"]!.ToString() == "succeeded" && vm.Plejer.StanjeZvuka == Zvuk.ZvukStanje.Pauza, "plejer nije pauziran: " + ishod.ToJsonString());
            vm.Plejer.Stop();

            // The broadcast is over: the program says so and leaves, and the server tells the phones it is gone.
            vm.TelefonProba = false;
            var kraj = await Cekaj(o => o["type"]?.ToString() == "state.snapshot" && o["kraj"] != null);
            Spisak.Tvrdi(kraj["kraj"]!.ToString() == "true" && kraj["allowedActions"]!.AsArray().Count == 0, "poslednje stanje nije označeno kao kraj");
            await Cekaj(o => o["type"]?.ToString() == "host.status" && o["online"]!.ToString() == "false");
            vm.TelefonProba = null;
            var terminNajave = DateTime.Today.AddDays(1).AddHours(9);
            vm.Dan.Prikazi(new SlozenDan { Pocetak = terminNajave, Kraj = terminNajave.AddHours(1), Stavke = [new StavkaDana { Pocetak = terminNajave, Fajl = new(pesma, "", "Test", 60) }] });
            await vm.Dan.Pokreni();
            var najavaNaServeru = await Cekaj(o => o["kraj"] != null && o["startAt"] != null);
            Spisak.Tvrdi((long)najavaNaServeru["startAt"]! == new DateTimeOffset(terminNajave).ToUnixTimeMilliseconds()
                && !(bool)najavaNaServeru["dan"]!, "server nije dobio najavu pre odjave");
            await Cekaj(o => o["type"]?.ToString() == "host.status" && o["online"]!.ToString() == "false");
            vm.Dan.Zaustavi();
            await Cekaj(o => o["kraj"] != null && o["startAt"] == null);
            await Cekaj(o => o["type"]?.ToString() == "host.status" && o["online"]!.ToString() == "false");
            // An idle program that just starts (here: the settings changed) shows itself once and says goodbye.
            vm.Podesavanja.TelefonRacunar = "drugi";
            vm.OsveziTelefon();
            await Cekaj(o => o["type"]?.ToString() == "host.status" && o["online"]!.ToString() == "true");
            await Cekaj(o => o["type"]?.ToString() == "state.snapshot" && o["kraj"] != null);
            await Cekaj(o => o["type"]?.ToString() == "host.status" && o["online"]!.ToString() == "false");
            Spisak.Tvrdi(Bronxamp.Vm.GlavniVm.TelefonTreba(TimeSpan.FromSeconds(60), true, true) && !Bronxamp.Vm.GlavniVm.TelefonTreba(TimeSpan.FromSeconds(61), true, true)
                && Bronxamp.Vm.GlavniVm.TelefonTreba(null, true, false) && Bronxamp.Vm.GlavniVm.TelefonTreba(null, false, true)
                && !Bronxamp.Vm.GlavniVm.TelefonTreba(null, false, false), "pogrešno kada se računar javlja telefonima");
            await server.DisposeAsync();
            return;
        }

        if (scenario == "meni-google")
        {
            vm.OtvoriSastaviDan();
            prozor.UpdateLayout();
            var dugmeMenija = (Button)prozor.FindName("DugmeMenija");
            var kolona = (ColumnDefinition)prozor.FindName("KolonaMenija");
            var znakMenija = (FrameworkElement)prozor.FindName("IkonaMenija");
            var natpisMenija = (TextBlock)prozor.FindName("NatpisMenija");
            Spisak.Tvrdi(znakMenija.ActualWidth >= 18 && natpisMenija.IsVisible, "ikona ili natpis nisu vidljivi");
            Rec.Jezik = "en";
            Spisak.Tvrdi(kolona.Width.Value == 230 && Equals(dugmeMenija.ToolTip, "Collapse sidebar"), "široki meni nije preveden");
            Klikni(dugmeMenija);
            prozor.UpdateLayout();
            Spisak.Tvrdi(znakMenija.ActualWidth >= 18 && !natpisMenija.IsVisible, "skupljeni meni ne prikazuje ikonu");
            Spisak.Tvrdi(kolona.Width.Value == 56 && vm.Podesavanja.UzakMeni && Equals(dugmeMenija.ToolTip, "Expand sidebar"), "meni se nije sklopio");
            Rec.Jezik = "sr";
            Spisak.Tvrdi(Equals(dugmeMenija.ToolTip, "Proširi bočni meni"), "jezik dugmeta se nije osvežio");
            Spisak.Tvrdi(Podesavanja.Ucitaj().UzakMeni, "širina menija nije upisana u profil");
            Klikni(dugmeMenija);
            Spisak.Tvrdi(kolona.Width.Value == 230 && !Podesavanja.Ucitaj().UzakMeni, "meni se nije proširio");

            const string adresa = "https://calendar.google.com/calendar/ical/test/private-test/basic.ics";
            GoogleIcal.SacuvajAdresu(adresa);
            Spisak.Tvrdi(GoogleIcal.UcitajAdresu() == adresa
                && !File.ReadAllText(Path.Combine(Putanje.Podaci, "google-ical.dat")).Contains(adresa), "iCal adresa nije sačuvana šifrovano");
            var p = new PodesavanjaProzor { Owner = prozor };
            Spisak.Tvrdi(((PasswordBox)p.FindName("IcalAdresa")).Password == adresa, "postojeća adresa nije vidljiva u podešavanjima");
            p.Show();
            var izborJezika = (ComboBox)p.FindName("Jezik");
            foreach (var (jezik, prevod) in new[] { ("en", "Settings"), ("sr", "Podešavanja") })
            {
                var promena = Stopwatch.StartNew();
                izborJezika.SelectedItem = izborJezika.Items.Cast<ComboBoxItem>().Single(i => Equals(i.Tag, jezik));
                p.UpdateLayout();
                Console.WriteLine($"promena jezika {jezik}: {promena.ElapsedMilliseconds} ms");
                Spisak.Tvrdi(Rec.Jezik == jezik && p.Title == prevod, "jezik podešavanja se nije promenio");
                Spisak.Tvrdi(promena.Elapsed < TimeSpan.FromSeconds(3), "promena jezika zadržava prozor");
            }
            p.Close();
            GoogleIcal.SacuvajAdresu("");
            Spisak.Tvrdi(GoogleIcal.UcitajAdresu() == "", "iCal adresa se ne uklanja");
            Spisak.Tvrdi(Nadji<DanPrikaz>(prozor)?.FindName("UveziGoogleKalendar") is Button, "nije dostupno dugme za uvoz");
            return;
        }
        if (scenario == "izvori-dana")
        {
            vm.OtvoriSastaviDan();
            var dan = vm.Dan;
            var prvi = dan.Datumi[0];
            var drugi = dan.Datumi[1];
            var sema = Directory.CreateDirectory(Path.Combine(folder, "sema")).FullName;
            var muzika = Directory.CreateDirectory(Path.Combine(sema, "Post-Punk")).FullName;
            var prviFajl = Path.Combine(muzika, "01 Prva.mp3");
            var drugiFajl = Path.Combine(muzika, "02 Druga.mp3");
            File.WriteAllBytes(prviFajl, []);
            File.WriteAllBytes(drugiFajl, []);
            dan.PostaviFolderSema(sema);
            dan.IzabranDan = prvi;
            Spisak.Tvrdi(dan.DodajIzvorSaDiska("Izabrani blok", muzika, TimeSpan.FromHours(15),
                TimeSpan.FromHours(17), false, [drugiFajl]), "izabrane pesme nisu dodate");
            var termin = new GoogleTermin("Emisija", prvi.Datum.AddHours(18), prvi.Datum.AddHours(19));
            Spisak.Tvrdi(dan.DodajTermineKalendara(prvi.Datum, [(termin, prviFajl, true)]) == 1, "uvoz ne prihvata audio emisiju");
            dan.IzabranDan = drugi;
            Spisak.Tvrdi(dan.Emisije.All(e => !e.VezanaZaDatum), "izvori su se preneli na pogrešan datum");
            dan.IzabranDan = prvi;
            Spisak.Tvrdi(dan.Emisije.Single(e => e.Naziv == "Izabrani blok").IzabraniFajlovi!.SequenceEqual([drugiFajl]),
                "izbor pojedinačnih pesama nije sačuvan");
            Spisak.Tvrdi(dan.Emisije.Single(e => e.Naziv == "Emisija").Cela, "audio emisija se ne čuva kao celina");

            Rec.Jezik = "en";
            prozor.UpdateLayout();
            await Cekaj(() => Nadji<DanPrikaz>(prozor)?.FindName("DugmeIzvoriDana") is Button);
            var priprema = Nadji<DanPrikaz>(prozor)!;
            Klikni((Button)priprema.FindName("DugmeIzvoriDana"));
            prozor.UpdateLayout();
            var izvori = (IzvoriDanaPrikaz)((ContentControl)priprema.FindName("IzvoriRadnogRasporeda")).Content;
            Spisak.Tvrdi(Window.GetWindow(izvori) == prozor && priprema.FindName("RadnaLista") is ListView,
                "izvori i šema nisu na istom prozoru");
            var stablo = (TreeView)izvori.FindName("Folderi");
            await Cekaj(() => stablo.Items.Count > 0);
            var korenIzvora = (TreeViewItem)stablo.Items[0];
            ((TreeViewItem)korenIzvora.Items[0]).IsSelected = true;
            var listaIzvora = (ListView)izvori.FindName("Pesme");
            for (int i = 0; i < 30 && listaIzvora.Items.Count < 2; i++) await Task.Delay(50);
            Spisak.Tvrdi(listaIzvora.Items.Count == 2, "folder ne prikazuje dve pesme");
            await dan.Slozi();
            var sidro = new FajlDana(prviFajl, "", "Prva", 180);
            dan.Prikazi(new SlozenDan
            {
                Pocetak = prvi.Datum.AddHours(9), Kraj = prvi.Datum.AddDays(1),
                Stavke = [new StavkaDana { Fajl = sidro, Vrsta = VrstaStavke.Pesma, Pocetak = prvi.Datum.AddHours(9) }],
            });
            var oslonac = dan.Stavke.First();
            listaIzvora.UpdateLayout();
            var kontejnerIzvora = (ListViewItem)listaIzvora.ItemContainerGenerator.ContainerFromIndex(1);
            var oznakaIzvora = Nadji<CheckBox>(kontejnerIzvora)!;
            oznakaIzvora.IsChecked = true;
            oznakaIzvora.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, oznakaIzvora));
            ((ListView)priprema.FindName("RadnaLista")).SelectedItem = oslonac;
            Klikni((Button)priprema.FindName("UbaciPosle"));
            Spisak.Tvrdi(dan.Stavke.Count == 2 && dan.Stavke[1].Stavka.Fajl.Putanja == drugiFajl,
                "označena pesma nije ubačena posle izabranog reda");
            Slika("izvori-i-sema");

            var dopuna = ZvukTestovi.NapisiWav(muzika, "Dopuna.wav", 440, 0, 44100 * 4);
            var vesti = prvi.Datum.AddHours(15).AddSeconds(14);
            var najava = new FajlDana(prviFajl, "", "Vesti", 20);
            var pocetak = vesti.AddSeconds(-14);
            dan.Prikazi(new SlozenDan
            {
                Pocetak = pocetak, Kraj = vesti.AddSeconds(20), Tolerancija = 0,
                Stavke = [
                    new() { Fajl = sidro with { Trajanje = 10 }, Vrsta = VrstaStavke.Pesma, Pocetak = pocetak,
                        Zadato = pocetak, Blok = "Izabrani blok" },
                    new() { Fajl = najava, Vrsta = VrstaStavke.Vesti, Pocetak = vesti, Zadato = vesti },
                ],
            });
            var rupa = dan.RadneStavke.OfType<RupaRed>().Single();
            Spisak.Tvrdi(rupa.Folder == muzika && !dan.DopuniRupu(rupa, [sidro]), "pogrešan folder ili preduga pesma prihvaćena");
            var radna = (ListView)priprema.FindName("RadnaLista");
            radna.ScrollIntoView(rupa);
            prozor.UpdateLayout();
            var redRupe = (ListViewItem)radna.ItemContainerGenerator.ContainerFromItem(rupa);
            Klikni(Svi<Button>(redRupe).Single(b => Equals(b.Content, rupa.DodajIzFoldera)));
            await Cekaj(() => listaIzvora.Items.Count == 3);
            var redDopune = listaIzvora.Items.Cast<object>().Single(r =>
                r.GetType().GetProperty("Fajl")!.GetValue(r) is FajlDana f && f.Putanja == dopuna);
            listaIzvora.ScrollIntoView(redDopune);
            prozor.UpdateLayout();
            var oznakaDopune = Nadji<CheckBox>((ListViewItem)listaIzvora.ItemContainerGenerator.ContainerFromItem(redDopune))!;
            oznakaDopune.IsChecked = true;
            oznakaDopune.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, oznakaDopune));
            Klikni((Button)priprema.FindName("Dopuni"));
            Spisak.Tvrdi(dan.Stavke[1].Stavka.Fajl.Putanja == dopuna && dan.Stavke[1].Stavka.Blok == "Izabrani blok"
                && dan.Stavke[2].Stavka.Pocetak == vesti && !dan.RadneStavke.OfType<RupaRed>().Any(),
                "dopuna nije ostala u bloku, razmak se nije popunio ili su vesti pomerene");
            Spisak.Tvrdi(!dan.DopuniRupu(rupa, [dan.Stavke[1].Stavka.Fajl]), "staro upozorenje može da se dopuni ponovo");
            return;
        }
        if (scenario == "priprema")
        {
            // Build the day with a realistic amount in it, at the width of a full HD screen.
            var semaDana = Directory.CreateDirectory(Path.Combine(folder, "Shema")).FullName;
            foreach (var (ime, broj) in new[] { ("Art Rock", 9), ("Domaći singlovi", 14), ("Post-Punk", 11), ("Alternative", 12) })
            {
                var plejlista = Directory.CreateDirectory(Path.Combine(semaDana, ime)).FullName;
                for (int i = 1; i <= broj; i++) NapraviTon(Path.Combine(plejlista, $"{i:00}. Izvođač {i} - Pesma {i}.wav"), 3);
            }
            Directory.CreateDirectory(Path.Combine(semaDana, "20.00 Koncertacija"));
            NapraviTon(Path.Combine(semaDana, "20.00 Koncertacija", "01. Koncert.wav"), 4);
            foreach (var ime in new[] { "Hit - Golden Hour", "Metronomcuka", "Intervju nedelje" }) NapraviTon(Path.Combine(semaDana, ime + ".wav"), 3);
            var folderJ = Directory.CreateDirectory(Path.Combine(folder, "Jinglovi")).FullName;
            foreach (var ime in new[] { "Jingle - Početak programa", "Jingle - Hit dana 1", "Jingle - Hit dana 2", "Jingle - Glas grada", "Jingle - Dobro jutro" })
                NapraviTon(Path.Combine(folderJ, ime + ".wav"), 2);
            double sirinaPre = prozor.Width, visinaPre = prozor.Height;
            vm.OtvoriSastaviDan();
            vm.Dan.PostaviFolderJinglovi(folderJ);
            vm.Dan.PostaviFolderSema(semaDana);
            await Cekaj(() => vm.Dan.SviJinglovi.Count >= 5 && vm.Dan.Hitovi.Count > 0);
            vm.Dan.IzabranHit = vm.Dan.Hitovi.First(h => h.Naziv.Contains("Golden"));
            await Task.Delay(1200);
            await Cekaj(() => !vm.Dan.Radi, 20000);

            // What was chosen for a day is still there after going elsewhere and back, as after a restart.
            var spremljen = vm.Dan.IzabranDan!;
            vm.Dan.Plejliste.First(x => x.Naziv == "Alternative").Ukljucena = false;
            await Task.Delay(1200);
            await Cekaj(() => !vm.Dan.Radi, 20000);
            vm.Dan.IzabranDan = vm.Dan.Datumi.First(d => d.Datum == spremljen.Datum.AddDays(1));
            await Cekaj(() => !vm.Dan.Radi, 20000);
            vm.Dan.Plejliste.First(x => x.Naziv == "Alternative").Ukljucena = true;
            vm.Dan.IzabranHit = vm.Dan.Hitovi.First(h => h.Naziv == "Metronomcuka");
            await Task.Delay(1200);
            await Cekaj(() => !vm.Dan.Radi, 20000);
            vm.Dan.IzabranDan = spremljen;
            await Cekaj(() => !vm.Dan.Radi, 20000);
            Spisak.Tvrdi(vm.Dan.IzabranHit?.Naziv.Contains("Golden") == true && !vm.Dan.Plejliste.First(x => x.Naziv == "Alternative").Ukljucena,
                "izbor hita i isključena plejlista nisu zapamćeni za dan");
            vm.Dan.Plejliste.First(x => x.Naziv == "Alternative").Ukljucena = true;
            await Task.Delay(1200);
            await Cekaj(() => !vm.Dan.Radi, 20000);
            vm.Dan.NaprednoOtvoreno = true;
            var strana = Svi<DanPrikaz>(sadrzaj).First(p => p.IsVisible);
            var skrolPripreme = (ScrollViewer)strana.FindName("Priprema");
            foreach (var (g, st, k, ime) in new[] { (false, false, false, "classic"), (true, false, false, "graphite"), (false, true, false, "studio"), (false, false, true, "console"), (false, false, false, "magnetofon") })
            {
                vm.PrimeniTemu(g, st, k, ime == "magnetofon");
                foreach (var (s, v, sir) in new[] { (1914.0, 1010.0, "siroko"), (prozor.MinWidth, 760.0, "usko") })
                {
                    prozor.Width = s;
                    prozor.Height = v;
                    skrolPripreme.ScrollToTop();
                    await Task.Delay(150);
                    var levi = (FrameworkElement)strana.FindName("LeviKoraci");
                    var desni = (FrameworkElement)strana.FindName("DesniKoraci");
                    var pokreni = (FrameworkElement)strana.FindName("DugmePokreniDan");
                    var razmak = desni.TranslatePoint(new Point(0, 0), levi);
                    Spisak.Tvrdi(sir == "siroko" ? razmak.X >= levi.ActualWidth - 1 && razmak.Y < 1 : razmak.X < 1 && razmak.Y >= levi.ActualHeight - 1,
                        $"raspored pripreme nije dobar ({sir}: {razmak})");
                    Spisak.Tvrdi(sir != "siroko" || pokreni.TranslatePoint(new Point(0, pokreni.ActualHeight), skrolPripreme).Y < skrolPripreme.ViewportHeight,
                        "Pokreni dan se na širokom ekranu ne vidi bez skrolovanja");
                    Spisak.Tvrdi(!((FrameworkElement)prozor.FindName("TrakaBiblioteke")).IsVisible && !((FrameworkElement)prozor.FindName("PanelPesme")).IsVisible,
                        "prazna traka zauzima mesto u pripremi");
                    Spisak.Tvrdi(Svi<TextBlock>(strana).Count(b => b.IsVisible && b.Text == Rec.T("Nije izabrano")) == 1, "prazno polje za špicu nije označeno");
                    Spisak.Tvrdi(((ComboBox)strana.FindName("IzborSpiceZaKraj")).SelectedItem is IzborFajla { Putanja: null }, "špica za kraj nije na „bez špice“");
                    Slika($"priprema-{ime}-{sir}");
                    skrolPripreme.ScrollToEnd();
                    await Task.Delay(100);
                    Slika($"priprema-{ime}-{sir}-dole");
                }
            }
            vm.Dan.Spica = vm.Dan.SviJinglovi.First(j => j.Naziv.Contains("Početak"));
            vm.Dan.SpicaKraj = vm.Dan.ZavrsneSpice.First(j => j.Naziv.Contains("Dobro jutro"));
            await Task.Delay(1200);
            await Cekaj(() => !vm.Dan.Radi, 20000);
            Spisak.Tvrdi(vm.Dan.Stavke[^1].Vrsta == VrstaStavke.ZavrsnaSpica && vm.Dan.Stavke[0].Vrsta == VrstaStavke.Spica, "izabrane špice nisu na početku i kraju dana");
            Spisak.Tvrdi(vm.Dan.Blokovi[^2] is { JeEmisija: false } zavrsni && zavrsni.Naziv == Rec.T("Završna špica"), "završna špica nije u danu po satima");
            vm.OtvoriAlbume();
            await Task.Delay(300);
            vm.OtvoriSastaviDan();
            await Task.Delay(500);
            Spisak.Tvrdi(vm.Dan.SpicaKraj?.Naziv.Contains("Dobro jutro") == true, "špica za kraj se izgubila posle povratka na stranu");
            // The tape recorder theme on the On air screen, with the day and a song in the top bar.
            vm.PrimeniTemu(false, false, false, true);
            vm.OtvoriDan(TabDana.Dan);
            vm.Plejer.NaEtruPesma = "Guardian";
            vm.Plejer.NaEtruIzvodjac = "Fates Warning";
            vm.Plejer.PreostaloTekst = "02:13";
            vm.Plejer.Odnos = 0.35;
            vm.Plejer.KarticaSledi = "Rush - Animate";
            vm.Plejer.KarticaSlediVreme = Rec.T("Sledi u {0}", "17:34:15");
            var trakaMagnetofon = (MagnetofonTraka)prozor.FindName("TrakaMagnetofon");
            foreach (var (s, v, ime) in new[] { (1914.0, 1010.0, "siroko"), (1440.0, 860.0, "srednje"), (prozor.MinWidth, 760.0, "usko") })
            {
                prozor.Width = s;
                prozor.Height = v;
                await Task.Delay(300);
                trakaMagnetofon.VuLevo.PostaviOtklon(0.74);
                trakaMagnetofon.VuDesno.PostaviOtklon(0.62);
                Spisak.Tvrdi(trakaMagnetofon.IsVisible && vm.Tema == "Magnetofon", "Magnetofon nema svoju traku");
                Slika("magnetofon-" + ime);
            }
            vm.PrimeniTemu(true, false, false);
            prozor.Width = 1914;
            prozor.Height = 1010;
            vm.Dan.NaprednoOtvoreno = true;
            await Task.Delay(500);
            ((ScrollViewer)Svi<DanPrikaz>(sadrzaj).First(p => p.IsVisible).FindName("Priprema")).ScrollToEnd();
            await Task.Delay(300);
            Slika("priprema-spice-izabrane");
            prozor.Width = sirinaPre;
            prozor.Height = visinaPre;
            return;
        }
        if (scenario == "celodnevna-sema")
        {
            var dan = vm.Dan;
            var datum = dan.IzabranDan?.Datum.Date ?? DateTime.Today;
            var koncert = datum.AddHours(18);
            var intervju = datum.AddHours(20);
            var stavke = new List<StavkaDana>
            {
                new() { Vrsta = VrstaStavke.Emisija, Zadato = koncert, NazivZadatog = "Koncert",
                    Fajl = new("koncert.mp3", "", "Koncert", 72 * 60) },
                new() { Vrsta = VrstaStavke.Pesma, Zadato = datum.AddHours(19), NazivZadatog = "Post-Punk", Blok = "Post-Punk",
                    Fajl = new("postpunk.mp3", "", "Post-Punk", 42 * 60) },
                new() { Vrsta = VrstaStavke.Emisija, Zadato = intervju, NazivZadatog = "Intervju",
                    Fajl = new("intervju.mp3", "", "Intervju", 60 * 60) },
            };
            TokDana.Preracunaj(stavke, 0, koncert, 0);
            dan.Prikazi(new SlozenDan { Pocetak = koncert, Kraj = intervju.AddHours(1), Stavke = stavke });

            var termini = dan.CelodnevniPregled();
            var blok = termini.Single(t => t.Naziv == "Post-Punk");
            Spisak.Tvrdi(termini[0].Pocetak == datum && termini[^1].Kraj == datum.AddDays(1), "pregled ne obuhvata ceo dan");
            Spisak.Tvrdi(blok.Pocetak == datum.AddHours(19).AddMinutes(12) && blok.Granica == intervju && blok.Rupa == 360,
                "produženi koncert je poremetio kraj narednog termina ili procenu rupe");

            var pregled = new CelodnevnaSemaProzor(dan) { Owner = prozor };
            pregled.Show();
            ((ListBox)pregled.FindName("Termini")).SelectedIndex = termini.IndexOf(blok);
            Slikaj((FrameworkElement)pregled.Content, Path.Combine(folder, "celodnevna-sema.png"));

            var predlog = dan.PredloziDopunu(blok, [
                new("a.mp3", "", "A", 330), new("b.mp3", "", "B", 190),
                new("c.mp3", "", "C", 170), new("b.mp3", "", "B", 190)
            ]);
            Spisak.Tvrdi(predlog.Count == 2 && predlog.Sum(p => p.Trajanje) == 360, "dopuna nije izabrala dve pesme koje staju");
            var tekuci = dan.CelodnevniPregled().FirstOrDefault(t => t.Poslednji == blok.Poslednji);
            Spisak.Tvrdi(tekuci == blok, $"blok se promenio tokom pregleda: {tekuci}, očekivano {blok}");
            Spisak.Tvrdi(dan.PrimeniDopunu(blok, predlog), "primena dopune je odbijena");
            Spisak.Tvrdi(dan.Stavke.Last().Stavka.Pocetak == intervju,
                $"primena dopune je pomerila intervju na {dan.Stavke.Last().Stavka.Pocetak:HH:mm:ss.fff}");
            Spisak.Tvrdi(!dan.PrimeniDopunu(blok, predlog), "stari predlog može da se primeni više puta");
            pregled.Close();
            return;
        }
        if (scenario == "estetika")
        {
            await SnimiEstetiku(vm, prozor, folder);
            return;
        }
        if (scenario is "proba" or "proba-bez-icecasta")
        {
            var ulaz = (Button)prozor.FindName("DugmeVodic");
            Spisak.Tvrdi(ulaz.IsVisible && ulaz.IsEnabled, "vodič nije dostupan iz glavnog prozora");
            bool otvoren = false;
            _ = prozor.Dispatcher.BeginInvoke(() =>
            {
                if (prozor.OwnedWindows.OfType<PrvoPokretanjeProzor>().FirstOrDefault() is not { } vodic) return;
                otvoren = vodic.IsVisible;
                vodic.Close();
            });
            Klikni(ulaz);
            Spisak.Tvrdi(otvoren, "dugme u glavnom prozoru nije otvorilo vodič");
            foreach (var (proba, slika) in new (Window, string)[]
                     {
                         (new PrvoPokretanjeProzor(vm), "prvo-pokretanje.png"),
                         (new ProveraStrimaProzor(vm.Podesavanja.AktivniProfil!), "provera-strima.png"),
                     })
            {
                proba.Owner = prozor;
                proba.Show();
                await Task.Delay(200);
                Slikaj((FrameworkElement)proba.Content, Path.Combine(folder, slika));
                if (proba is PrvoPokretanjeProzor)
                {
                    ((TabControl)proba.FindName("Koraci")).SelectedIndex = 3;
                    Spisak.Tvrdi(!((Button)proba.FindName("Dalje")).IsEnabled, "Dalje je aktivno na poslednjem koraku");
                    if (scenario == "proba-bez-icecasta")
                    {
                        var dugme = (Button)proba.FindName("ProveriIcecast");
                        Klikni(dugme);
                        await Cekaj(() => dugme.IsEnabled, 3000);
                        var rezultat = (TextBlock)proba.FindName("Rezultat");
                        Spisak.Tvrdi(rezultat.Text.Contains("nema dostupnog probnog servera"), rezultat.Text);
                    }
                    await Task.Delay(150);
                    Slikaj((FrameworkElement)proba.Content, Path.Combine(folder, "probni-icecast.png"));
                }
                proba.Close();
            }
            return;
        }
        if (scenario == "readme")
        {
            await SnimiReadme(vm, prozor, folder);
            return;
        }
        if (scenario == "testton")
        {
            await ProveriTestTon(vm, prozor, folder);
            return;
        }
        if (scenario == "dodavanje")
        {
            await ProveriDodavanje(vm, prozor, folder);
            return;
        }
        await Cekaj(() => vm.Katalog.Albumi.Count > 0, 60000);
        Console.WriteLine($"biblioteka učitana za {sat.ElapsedMilliseconds} ms: {vm.Katalog.Albumi.Count} albuma, {vm.Katalog.Pesme.Count} pesama");
        if (scenario == "dan")
        {
            await ProveriDan(vm, prozor, folder);
            return;
        }
        if (scenario == "lista")
        {
            await ProveriListu(vm, prozor, folder);
            return;
        }
        if (scenario == "dugmad")
        {
            await ProveriDugmad(vm, prozor, folder);
            return;
        }
        if (scenario == "omoti")
        {
            await ProveriOmote(vm, prozor, folder);
            return;
        }
        if (scenario == "veliko")
        {
            await Veliko(vm, prozor, folder);
            return;
        }
        await Task.Delay(1500);
        Slika("01_omoti");

        // Play right after start, with an empty queue, plays what is on screen: the first album on the wall...
        Spisak.Tvrdi(vm.Plejer.Red.Ukupno == 0, "red nije prazan na početku");
        ((Button)prozor.FindName("DugmePusti")).Command.Execute(null);
        await Cekaj(() => vm.Plejer.Svira);
        Console.WriteLine($"Pusti sa praznim redom (zid): {vm.Plejer.Red.Naziv}");
        // ...and on the song list, the song picked with a click (not the first one).
        vm.Plejer.Stop();
        vm.Plejer.IsprazniRed();
        vm.Prikaz = PrikazBiblioteke.Lista;
        await Cekaj(() => vm.Strana is PesmeStrana { Stavke.Count: > 5 });
        var lista = (PesmeStrana)vm.Strana!;
        vm.Izabrana.Izaberi(lista.Stavke[4].Pesma);
        ((Button)prozor.FindName("DugmePusti")).Command.Execute(null);
        await Cekaj(() => vm.Plejer.Svira);
        Spisak.Tvrdi(vm.Plejer.Red.Tekuca?.Id == lista.Stavke[4].Pesma.Id, "Pusti nije krenuo od izabrane pesme");
        Console.WriteLine($"Pusti sa praznim redom (lista): {vm.Plejer.Red.Tekuca?.Naslov}, u redu {vm.Plejer.Red.Ukupno}");
        vm.Izabrana.Izaberi(null);
        vm.Prikaz = PrikazBiblioteke.Omoti;
        await Task.Delay(800);

        vm.PustiAlbum(vm.Katalog.Albumi[0]);
        await Cekaj(() => vm.Plejer.Svira);
        await Task.Delay(2500);
        Console.WriteLine($"svira: {vm.Plejer.Naslov} ({vm.Plejer.VremeTekst}), kraj {vm.Plejer.KrajSat}, {vm.Plejer.KrajOpis}");
        Slika("02_svira_album");

        vm.Upit = "love";
        await Task.Delay(1200);
        Slika("03_pretraga");
        vm.Upit = "";
        await Task.Delay(500);

        vm.Prikaz = PrikazBiblioteke.Lista;
        await Task.Delay(1200);
        Slika("04_lista");

        vm.Prikaz = PrikazBiblioteke.AS;
        await Task.Delay(1200);
        Slika("05_as");

        vm.Prikaz = PrikazBiblioteke.Godina;
        await Task.Delay(1200);
        Slika("06_godina");
        vm.Prikaz = PrikazBiblioteke.Omoti;

        vm.OtvoriAlbum(vm.Katalog.Albumi[1]);
        await Task.Delay(800);
        Slika("07_album");

        Spisak.Tvrdi(vm.NemaEmisija, "emisije ne smeju biti unapred upisane");
        vm.NovaEmisija("Probna", "#6C5CE7");
        var emisija = vm.NavEmisije[0].Emisija!;
        var pesme = vm.Katalog.Pesme.Take(14).ToList();
        vm.Baza.ZabeleziPustanje(pesme[2].Id, emisija.Id, DateTime.Now.AddDays(-20));
        vm.DodajUEmisiju(emisija, pesme);
        vm.OtvoriEmisiju(emisija);
        await Task.Delay(600);
        Slika("08_emisija");

        // The list of shows is a pill now, and the back arrow on a show leads to it.
        Spisak.Tvrdi(vm.Pilule == vm.PiluleBiblioteke && vm.PiluleBiblioteke[4].Aktivna && vm.NavMuzika[0].Aktivna, "emisija nije pod Bibliotekom");
        vm.NazadCommand.Execute(null);
        await Task.Delay(300);
        Spisak.Tvrdi(vm.Strana is EmisijeStrana, "strelica sa emisije ne vodi na spisak emisija");
        Slika("08a_emisije");

        vm.PustiEmisiju(emisija);
        await Task.Delay(2500);
        Console.WriteLine($"emisija: {vm.Plejer.SlediNaslov}; kraj {vm.Plejer.KrajSat}; {vm.Plejer.KrajOpis}");
        Slika("09_emisija_svira");

        vm.NavIzvestaj[1].OtvoriCommand.Execute(null);
        await Task.Delay(600);
        Slika("10_najslusanije");
        Spisak.Tvrdi(vm.Pilule == vm.PiluleStatistike && vm.PiluleStatistike[0].Aktivna && !vm.PiluleBiblioteke[4].Aktivna, "statistika nema svoje pilule");

        vm.PiluleStatistike[1].OtvoriCommand.Execute(null);
        await Task.Delay(1200);
        Slika("11_nije_pustano");

        vm.PiluleBiblioteke[1].OtvoriCommand.Execute(null);
        await Task.Delay(600);
        Slika("12_izvodjaci");

        vm.PiluleBiblioteke[2].OtvoriCommand.Execute(null);
        await Task.Delay(1000);
        Slika("13_nedavno");

        // Walls without a title must not stay when the albums come back.
        vm.PiluleStatistike[1].OtvoriCommand.Execute(null);
        await Task.Delay(300);
        vm.NavMuzika[0].OtvoriCommand.Execute(null);
        await Task.Delay(800);
        Spisak.Tvrdi(vm.Strana is ZidStrana { Podnaslov: "" } && vm.PiluleBiblioteke[0].Aktivna, "Albumi su zadržali podnaslov druge strane");

        vm.OtvoriDan(TabDana.Dan);
        await Task.Delay(300);
        Spisak.Tvrdi(vm.Pilule == null, "Na etru ne sme da ima pilule");
        var skrol = (ScrollViewer)prozor.FindName("MeniSkrol");
        Console.WriteLine($"levi meni: visina prozora {prozor.ActualHeight:0}, ostaje za skrolovanje {skrol.ScrollableHeight:0}");
        vm.OtvoriAlbume();

        // Queue: remove from the middle, remove a whole album, keep it as a new show, clear it.
        int uRedu = vm.Plejer.Red.Ukupno;
        vm.Plejer.UkloniIzReda([vm.Plejer.Sledi[3]]);
        Spisak.Tvrdi(vm.Plejer.Red.Ukupno == uRedu - 1 && vm.Plejer.Svira, "brisanje pesme iz reda");
        vm.SacuvajRedKaoEmisiju("Iz reda", "#3FB27F");
        Spisak.Tvrdi(vm.NavEmisije.Count == 2 && vm.PesmeEmisije(vm.NavEmisije[1].Emisija!).Count == uRedu - 1, "red nije sačuvan kao emisija");
        await Task.Delay(300);
        Slika("19_red");

        foreach (var ime in new[] { "uvod", "logo_bronxamp", "logo_bronxsoft" })
            Spisak.Tvrdi(Application.GetResourceStream(new Uri($"pack://application:,,,/Bronxamp;component/assets/{ime}.png")) != null, $"nema slike {ime}");

        var verzije = new VerzijeProzor();
        verzije.Show();
        await Task.Delay(300);
        Slikaj((FrameworkElement)verzije.Content, Path.Combine(folder, "24_sta_je_novo.png"));
        verzije.Close();

        // Help and About: the left-menu buttons really open them, and every topic has text.
        foreach (var (ime, tip) in new[] { ("DugmePomoc", typeof(PomocProzor)), ("DugmeOProgramu", typeof(OProgramuProzor)) })
        {
            Window? otvoren = null;
            _ = prozor.Dispatcher.BeginInvoke(() =>
            {
                otvoren = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.GetType() == tip);
                otvoren?.Close();
            }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            Klikni((Button)prozor.FindName(ime));
            Spisak.Tvrdi(otvoren != null, $"{ime} ne otvara prozor");
        }
        // F1 goes through the same key handler the user presses
        Window? f1 = null;
        _ = prozor.Dispatcher.BeginInvoke(() =>
        {
            f1 = Application.Current.Windows.OfType<PomocProzor>().FirstOrDefault();
            f1?.Close();
        }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        prozor.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, PresentationSource.FromVisual(prozor)!, 0, System.Windows.Input.Key.F1)
        {
            RoutedEvent = System.Windows.Input.Keyboard.PreviewKeyDownEvent,
        });
        Spisak.Tvrdi(f1 != null, "F1 ne otvara pomoć");
        Spisak.Tvrdi(File.Exists(OProgramuProzor.PutanjaLicenci), "Licence.txt nije uz program");
        var licence = File.ReadAllText(OProgramuProzor.PutanjaLicenci);
        foreach (var t in OProgramuProzor.Tehnologije)
            Spisak.Tvrdi(licence.Contains(t.Ime.Split(',')[0].Replace(" i WPF", "").Replace(" fontovi", "")), $"Licence.txt nema {t.Ime}");
        Spisak.Tvrdi(PomocProzor.Teme.All(t => t.Stavke.Length > 0), "prazna tema u pomoći");
        var oProgramu = new OProgramuProzor();
        oProgramu.Show();
        await Task.Delay(300);
        Slikaj(oProgramu, Path.Combine(folder, "27_o_programu.png"));
        oProgramu.Close();
        var pomoc = new PomocProzor();
        pomoc.Show();
        for (int i = 0; i < PomocProzor.Teme.Length; i++)
        {
            pomoc.Prikazi(i);
            await Task.Delay(150);
            Slikaj(pomoc, Path.Combine(folder, $"28_pomoc_{i}.png"));
        }
        pomoc.Close();

        var thumb = prozor.TaskbarItemInfo.ThumbButtonInfos;
        Spisak.Tvrdi(thumb.Count == 3 && thumb.All(t => t.Command != null), "dugmad na sličici nemaju komande");

        var podesavanja = new PodesavanjaProzor();
        podesavanja.Show();
        await Task.Delay(300);
        Slikaj((FrameworkElement)podesavanja.Content, Path.Combine(folder, "16_podesavanja.png"));
        podesavanja.Close();

        var dijalog = new EmisijaDijalog();
        dijalog.Show();
        await Task.Delay(200);
        Slikaj((FrameworkElement)dijalog.Content, Path.Combine(folder, "17_nova_emisija.png"));
        dijalog.Close();

        var album = vm.Katalog.Albumi[2];
        var meni = KontekstMeni.ZaAlbum(album);
        meni.PlacementTarget = prozor;
        meni.IsOpen = true;
        await Task.Delay(300);
        Slikaj(meni, Path.Combine(folder, "18_meni.png"));
        meni.IsOpen = false;

        await ProveriWindows(vm);
        await ProveriKraj(vm, prozor, folder);
    }

    private static IEnumerable<T> Svi<T>(DependencyObject koren) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(koren); i++)
        {
            var dete = VisualTreeHelper.GetChild(koren, i);
            if (dete is T nadjeno) yield return nadjeno;
            foreach (var dublje in Svi<T>(dete)) yield return dublje;
        }
    }

    /// <summary>Starts with an empty library, as the user's was, and adds music the way the buttons do.</summary>
    private static async Task SnimiEstetiku(GlavniVm vm, Window prozor, string folder)
    {
        var jezik = Rec.Jezik;
        try
        {
            Spisak.Tvrdi(vm.Plejer.SlediNaslov == Rec.T("SLEDI"), "početni naslov praznog reda nije preveden");
            Rec.Jezik = "sr";
            await Cekaj(() => vm.Plejer.SlediNaslov == "SLEDI", 2000);
            Rec.Jezik = "en";
            await Cekaj(() => vm.Plejer.SlediNaslov == "UP NEXT", 2000);
            var verzije = new VerzijeProzor { Owner = prozor };
            verzije.Show();
            try
            {
                verzije.UpdateLayout();
                var tekstovi = Svi<TextBlock>(verzije).Select(t => t.Text).ToHashSet();
                Spisak.Tvrdi(tekstovi.Contains("What's new") && tekstovi.Contains("+ New") && tekstovi.Contains("− Improved") &&
                    Verzije.Sve.SelectMany(v => v.Izmene).All(p => tekstovi.Contains(p.Engleski)),
                    "prozor What's new ne prikazuje celu istoriju na engleskom");
                Slikaj((FrameworkElement)verzije.Content, Path.Combine(folder, "whats-new-en.png"));
            }
            finally
            {
                verzije.Close();
            }
            var jinglovi = Directory.CreateDirectory(Path.Combine(folder, "Jinglovi")).FullName;
            NapraviTon(Path.Combine(jinglovi, "Probni jingl.wav"), 1);
            vm.Dan.PostaviFolderJinglovi(jinglovi);
            Spisak.Tvrdi(vm.Dan.Jinglovi.Count == 1, "jingl iz izabranog foldera nije učitan");
            var album = Path.Combine(folder, "Dobar signal - Dugačak naziv albuma za proveru reda (2026)");
            Directory.CreateDirectory(album);
            NapraviTon(Path.Combine(album, "01 - Noćni signal.wav"), 25);
            NapraviTon(Path.Combine(album, "02 - Posle ponoći.wav"), 25);
            await vm.DodajMuzikuAsync([album]);
            await Cekaj(() => vm.Plejer.Svira);
            await Task.Delay(500);

            var naslov = (TextBlock)prozor.FindName("NaslovReda");
            var dugmad = (FrameworkElement)prozor.FindName("DugmadReda");
            var koren = (FrameworkElement)prozor.Content;
            double krajNaslova = naslov.TranslatePoint(new Point(0, naslov.ActualHeight), koren).Y;
            double pocetakDugmadi = dugmad.TranslatePoint(new Point(0, 0), koren).Y;
            Spisak.Tvrdi(dugmad.IsVisible && pocetakDugmadi >= krajNaslova, "naslov i dugmad reda se preklapaju");
            SnimiDeo((Border)prozor.FindName("PanelReda"), "red-bez-preklapanja.png");

            var traka = (Border)prozor.FindName("GornjaTraka");
            var podloge = new[] { "PodlogaSata", "PodlogaProteklo", "PodlogaPreostalo" }
                .Select(ime => (Border)prozor.FindName(ime)).ToArray();
            var neprovidna = (Brush)prozor.FindResource("Lcd");
            var providna = (Brush)prozor.FindResource("LcdTrake");
            foreach (var podloga in podloge) podloga.Background = neprovidna;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            SnimiDeo(traka, "traka-puna.png");
            foreach (var podloga in podloge) podloga.Background = providna;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            SnimiDeo(traka, "traka-providna.png");
            Spisak.Tvrdi(!File.ReadAllBytes(Path.Combine(folder, "traka-puna.png"))
                .SequenceEqual(File.ReadAllBytes(Path.Combine(folder, "traka-providna.png"))), "varijante trake izgledaju isto");

            var podesavanja = new PodesavanjaProzor { Owner = prozor, Height = 440 };
            podesavanja.Show();
            try
            {
                var kartice = (TabControl)podesavanja.FindName("Kartice");
                var sacuvaj = (Button)podesavanja.FindName("DugmeSacuvaj");
                string[] naslovi = ["General", "Library", "Audio", "Broadcasting", "Phones"];
                for (int i = 0; i < naslovi.Length; i++)
                {
                    kartice.SelectedIndex = i;
                    podesavanja.UpdateLayout();
                    Spisak.Tvrdi((string)((TabItem)kartice.SelectedItem).Header == naslovi[i], "kartica nije prevedena");
                    if (i == 1)
                    {
                        Spisak.Tvrdi(((TextBlock)podesavanja.FindName("NaslovFolderaMuzike")).Text == "MUSIC FOLDERS",
                            "naslov foldera muzike nije preveden");
                        Spisak.Tvrdi(((TextBlock)podesavanja.FindName("PutanjaJinglova")).Text == jinglovi,
                            "podešavanja ne prikazuju folder jinglova");
                        Slikaj((FrameworkElement)podesavanja.Content, Path.Combine(folder, "podesavanja-biblioteka-en.png"));
                    }
                    var y = sacuvaj.TranslatePoint(new Point(0, sacuvaj.ActualHeight), podesavanja).Y;
                    Spisak.Tvrdi(sacuvaj.IsVisible && y <= podesavanja.ActualHeight && (string)sacuvaj.Content == "Save",
                        "Save nije stalno vidljiv ili preveden");
                }
                podesavanja.Height = 540;
                podesavanja.UpdateLayout();
                Slikaj((FrameworkElement)podesavanja.Content, Path.Combine(folder, "podesavanja-emitovanje-en.png"));
                kartice.SelectedIndex = 2;
                podesavanja.UpdateLayout();
                var bas = (Slider)podesavanja.FindName("BasGlavnogIzlaza");
                var srednji = (Slider)podesavanja.FindName("SrednjiGlavnogIzlaza");
                var eq = (CheckBox)podesavanja.FindName("EkvilajzerGlavnogIzlaza");
                eq.IsChecked = true;
                bas.Value = 3;
                Spisak.Tvrdi(bas.IsEnabled && srednji.TranslatePoint(new Point(0, 0), podesavanja).Y
                    > bas.TranslatePoint(new Point(0, bas.ActualHeight), podesavanja).Y,
                    "klizači ekvilajzera nemaju razmak");
                Spisak.Tvrdi(vm.Podesavanja.BasGlavnogIzlaza != 3, "proba zvuka prepisuje sačuvana podešavanja");
                Klikni(sacuvaj);
                Spisak.Tvrdi(podesavanja.IsVisible && vm.Podesavanja.BasGlavnogIzlaza == 3
                    && Podesavanja.Ucitaj().BasGlavnogIzlaza == 3, "Save je zatvorio prozor ili nije sačuvao ekvilajzer");
                Slikaj((FrameworkElement)podesavanja.Content, Path.Combine(folder, "podesavanja-zvuk-en.png"));
                var prelazUDanu = (CheckBox)podesavanja.FindName("PrelazUDanu");
                prelazUDanu.IsChecked = true;
                prelazUDanu.BringIntoView();
                podesavanja.UpdateLayout();
                Klikni(sacuvaj);
                Spisak.Tvrdi(Podesavanja.Ucitaj().PrelazUDanu, "prelaz u danu nije sačuvan");
                foreach (var jezikSlike in new[] { "sr", "en" })
                {
                    prelazUDanu.Content = jezikSlike == "sr" ? "Prelaz i dok svira dan: samo iz pesme u pesmu, važi od sledećeg slaganja dana" : Rec.T("Prelaz i dok svira dan: samo iz pesme u pesmu, važi od sledećeg slaganja dana");
                    podesavanja.UpdateLayout();
                    Slikaj((FrameworkElement)podesavanja.Content, Path.Combine(folder, $"podesavanja-prelaz-{jezikSlike}.png"));
                }
                var zatvori = (Button)podesavanja.FindName("DugmeZatvoriProzor");
                var znak = (FrameworkElement)zatvori.Content;
                var centar = znak.TranslatePoint(new Point(znak.ActualWidth / 2, znak.ActualHeight / 2), zatvori);
                Spisak.Tvrdi(zatvori.ActualWidth == zatvori.ActualHeight &&
                    Math.Abs(centar.X - zatvori.ActualWidth / 2) < 1 &&
                    Math.Abs(centar.Y - zatvori.ActualHeight / 2) < 1, "X nije u centru kvadrata");
                bas.Value = 4;
                Klikni((Button)podesavanja.FindName("DugmeUredu"));
                Spisak.Tvrdi(!podesavanja.IsVisible && Podesavanja.Ucitaj().BasGlavnogIzlaza == 4,
                    "OK nije sačuvao podešavanja i zatvorio prozor");
            }
            finally
            {
                if (podesavanja.IsVisible) podesavanja.Close();
            }

            void SnimiDeo(FrameworkElement element, string ime)
            {
                var crtez = new DrawingVisual();
                using (var dc = crtez.RenderOpen())
                    dc.DrawRectangle(new VisualBrush(element), null, new Rect(element.RenderSize));
                var slika = new RenderTargetBitmap((int)element.ActualWidth, (int)element.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                slika.Render(crtez);
                var koder = new PngBitmapEncoder();
                koder.Frames.Add(BitmapFrame.Create(slika));
                using var izlaz = File.Create(Path.Combine(folder, ime));
                koder.Save(izlaz);
            }
        }
        finally
        {
            Rec.Jezik = jezik;
            vm.Plejer.IsprazniRed();
        }
    }

    private static async Task SnimiReadme(GlavniVm vm, Window prozor, string folder)
    {
        var primeri = new (string Izvodjac, string Album, string Naslov)[]
        {
            ("Analogni Talas", "Noćna vožnja", "Pored reke"),
            ("Betonski Vrt", "Posle kiše", "Mokar asfalt"),
            ("Crveni Signal", "Odjek grada", "Na kraju ulice"),
            ("Duboki Prostor", "Plavi sat", "Između stanica"),
            ("Echo Kvartet", "Otvoreni prozori", "Prvi let"),
            ("Frekvencija", "Radio dani", "Svetlo u mraku"),
            ("Grad Bez Sna", "Novi krug", "Povratak"),
            ("Horizont", "Mirna strana", "Nebo nad gradom"),
            ("Između Reči", "Pisma", "Nedelja ujutru"),
            ("Jutarnji Krug", "Mala putovanja", "Voz za sever"),
        };
        var muzika = Path.Combine(folder, "Demo");
        var fajlovi = new List<FajlDana>();
        foreach (var (izvodjac, album, naslov) in primeri)
        {
            var direktorijum = Path.Combine(muzika, $"{izvodjac} - {album} (2026)");
            Directory.CreateDirectory(direktorijum);
            var putanja = Path.Combine(direktorijum, $"01 - {naslov}.wav");
            NapraviTon(putanja, 12);
            fajlovi.Add(new FajlDana(putanja, izvodjac, naslov, 12));
        }

        await vm.DodajMuzikuAsync([muzika]);
        vm.OtvoriAlbume();
        await Cekaj(() => vm.Katalog.Albumi.Count >= primeri.Length && vm.Plejer.Svira);
        await Task.Delay(700);
        var sadrzaj = (FrameworkElement)prozor.Content;
        vm.Poruka = null;
        foreach (var tekst in Svi<TextBlock>(sadrzaj))
        {
            if (tekst.GetBindingExpression(TextBlock.TextProperty)?.ParentBinding.Path?.Path == "Izabrana.Putanja")
                tekst.Visibility = Visibility.Hidden;
        }
        Slikaj(sadrzaj, Path.Combine(folder, Rec.Jezik == "en" ? "biblioteka-en.png" : "biblioteka.png"));

        var pocetak = DateTime.Today.AddHours(9);
        var stavke = fajlovi.Select((f, i) => new StavkaDana
        {
            Pocetak = pocetak.AddMinutes(i * 4),
            Vrsta = i switch
            {
                0 => VrstaStavke.Spica,
                4 => VrstaStavke.HitDana,
                7 => VrstaStavke.Emisija,
                _ => VrstaStavke.Pesma,
            },
            Zadato = i is 4 or 7 ? pocetak.AddMinutes(i * 4) : null,
            Fajl = f with { Trajanje = 240 },
        }).ToList();
        vm.Dan.Prikazi(new SlozenDan { Pocetak = pocetak, Kraj = pocetak.AddMinutes(40), Stavke = stavke });
        vm.OtvoriDan(TabDana.Dan);
        await Task.Delay(350);
        string jezik = Rec.Jezik == "en" ? "-en" : "";
        Slikaj(sadrzaj, Path.Combine(folder, $"raspored{jezik}.png"));
        vm.Plejer.IsprazniRed();

        // Add from disk: demo jingles on the left, the day on the right, one jingle already in it.
        var jinglovi = Directory.CreateDirectory(Path.Combine(folder, "Jinglovi")).FullName;
        var imena = new[] { "Analogni talas", "Dobro jutro", "Glas grada", "Noćna smena", "Ostani uz nas", "Radio dani", "Svetla reke", "Talas petkom", "Ulica zvuka", "Vreme je za muziku" };
        var jingl = imena.Select((ime, i) =>
        {
            var p = Path.Combine(jinglovi, $"Jingle - {ime}.wav");
            NapraviTon(p, 7 + i % 5 * 3);
            return new FajlDana(p, "Jingle", ime, 7 + i % 5 * 3);
        }).ToList();
        vm.OtvoriSastaviDan();
        vm.Dan.PostaviFolderSema(muzika);
        vm.Dan.PostaviFolderJinglovi(jinglovi);
        await Task.Delay(1500);
        await Cekaj(() => !vm.Dan.Radi, 20000);
        var t = DateTime.Today.AddHours(15);
        var dan = new List<StavkaDana>();
        for (int i = 0; i < fajlovi.Count; i++)
        {
            dan.Add(new StavkaDana { Pocetak = t, Vrsta = VrstaStavke.Pesma, Fajl = fajlovi[i] with { Trajanje = 200 + i * 17 } });
            t = t.AddSeconds(200 + i * 17);
            if (i % 3 == 2)
            {
                dan.Add(new StavkaDana { Pocetak = t, Vrsta = VrstaStavke.Jingl, Fajl = jingl[i] });
                t = t.AddSeconds(jingl[i].Trajanje);
            }
        }
        vm.Dan.Prikazi(new SlozenDan { Pocetak = DateTime.Today.AddHours(15), Kraj = t, Stavke = dan });
        prozor.UpdateLayout();
        var danPrikaz = Nadji<DanPrikaz>(prozor)!;
        Klikni((Button)danPrikaz.FindName("DugmeIzvoriDana"));
        prozor.UpdateLayout();
        var izvori = (IzvoriDanaPrikaz)((ContentControl)danPrikaz.FindName("IzvoriRadnogRasporeda")).Content;
        var stablo = (TreeView)izvori.FindName("Folderi");
        await Cekaj(() => stablo.Items.Count > 1);
        ((TreeViewItem)stablo.Items[1]).IsSelected = true;
        await Cekaj(() => ((ListView)izvori.FindName("Pesme")).Items.Count > 0, 20000);
        await Task.Delay(600);
        vm.Poruka = null;
        Slikaj(sadrzaj, Path.Combine(folder, $"dodaj-sa-diska{jezik}.png"));
        Klikni((Button)danPrikaz.FindName("DugmeNazadIzIzvora"));
    }

    private static async Task ProveriDodavanje(GlavniVm vm, Window prozor, string folder)
    {
        await Task.Delay(1200);
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "50_prazno.png"));
        foreach (var ime in new[] { "DugmeDodajAlbum", "DugmeDodajPesme" })
            Spisak.Tvrdi(prozor.FindName(ime) is Button { IsVisible: true }, $"{ime} se ne vidi");

        var d = Path.Combine(folder, "muzika");
        if (Directory.Exists(d)) Directory.Delete(d, true);
        var album = Path.Combine(d, "Izvođač - Album (1999)");
        Directory.CreateDirectory(album);
        var izvor = new byte[44 + 44100 * 4];
        void Wav(string put)
        {
            using var w = new BinaryWriter(File.Create(put));
            w.Write("RIFF"u8.ToArray()); w.Write(36 + 44100 * 4); w.Write("WAVE"u8.ToArray());
            w.Write("fmt "u8.ToArray()); w.Write(16); w.Write((short)1); w.Write((short)2);
            w.Write(44100); w.Write(44100 * 4); w.Write((short)4); w.Write((short)16);
            w.Write("data"u8.ToArray()); w.Write(44100 * 4); w.Write(new byte[44100 * 4 * 5]);
        }
        Wav(Path.Combine(album, "01 - Prva.wav"));
        Wav(Path.Combine(album, "02 - Druga.wav"));
        var sama = Path.Combine(d, "Moby - Sama.wav");
        Wav(sama);

        // A folder on an empty queue: plays right away, as an album.
        await vm.DodajMuzikuAsync([album]);
        await Cekaj(() => vm.Plejer.Svira, 5000);
        Console.WriteLine($"Dodaj album: svira {vm.Plejer.Naslov}, red {vm.Plejer.Red.Ukupno}, album {vm.Plejer.Red.JeAlbum}");
        Spisak.Tvrdi(vm.Plejer.Red.Ukupno == 2 && vm.Plejer.Red.JeAlbum, "album nije pušten");

        // A single song from outside the library goes to the end of the queue.
        await vm.DodajMuzikuAsync([sama, Path.Combine(d, "nije.txt")]);
        await Task.Delay(300);
        Console.WriteLine($"Dodaj pesme: {vm.Poruka}, red {vm.Plejer.Red.Ukupno}");
        Spisak.Tvrdi(vm.Plejer.Red.Ukupno == 3 && vm.Plejer.Red.Preostale.Last().Naslov == "Sama", "pesma nije dodata u red");
        Spisak.Tvrdi(vm.Plejer.Svira, "dodavanje je prekinulo reprodukciju");
        await Task.Delay(800);
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "51_dodato.png"));

        await vm.DodajMuzikuAsync([Path.Combine(d, "nema.txt")]);
        Console.WriteLine($"pogrešan fajl: {vm.Poruka}");
        vm.Plejer.IsprazniRed();
    }

    private static void Klikni(Button dugme) => dugme.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, dugme));

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct Tacka
    {
        public int X, Y;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Tacka tacka);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(Tacka tacka);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern void mouse_event(uint radnja, int x, int y, uint podatak, UIntPtr dodatak);

    /// <summary>
    /// A drag with the real mouse: WPF reads the button state from the device, so posted messages do not start
    /// one. The window goes on top first, and nothing is pressed unless it really is under the pointer.
    /// </summary>
    private static async Task Prevuci(Window prozor, Point od, Point @do)
    {
        const uint Dole = 0x0002, Gore = 0x0004;
        var hwnd = new System.Windows.Interop.WindowInteropHelper(prozor).Handle;
        GetCursorPos(out var bilo);
        prozor.Topmost = true;
        prozor.Activate();
        await Task.Delay(300);

        var a = prozor.PointToScreen(od);
        var b = prozor.PointToScreen(@do);
        bool pritisnuto = false;
        try
        {
            SetCursorPos((int)a.X, (int)a.Y);
            await Task.Delay(120);
            GetCursorPos(out var sada);
            Spisak.Tvrdi(WindowFromPoint(sada) == hwnd, "prozor nije ispod miša, prevlačenje nije probano");

            mouse_event(Dole, 0, 0, 0, UIntPtr.Zero);
            pritisnuto = true;
            await Task.Delay(120);
            for (int i = 1; i <= 16; i++)
            {
                SetCursorPos((int)(a.X + (b.X - a.X) * i / 16), (int)(a.Y + (b.Y - a.Y) * i / 16));
                await Task.Delay(30);
            }
            await Task.Delay(120);
        }
        finally
        {
            if (pritisnuto) mouse_event(Gore, 0, 0, 0, UIntPtr.Zero);
            await Task.Delay(150);
            SetCursorPos(bilo.X, bilo.Y);
            prozor.Topmost = false;
        }
    }

    /// <summary>
    /// The real folders, read only: a day for tomorrow is built from them. Then a short day of generated
    /// sound plays by the real clock, with a crash in the middle.
    /// </summary>
    /// <summary>
    /// Settings with the three targets, and the test tone on the local server. Needs a server on 127.0.0.1:8000
    /// (for example probni_icecast.py); without one the tone plays and the connection reports the failure.
    /// </summary>
    private static async Task ProveriTestTon(GlavniVm vm, Window prozor, string folder)
    {
        var podesavanja = new PodesavanjaProzor();
        podesavanja.Show();
        await Task.Delay(400);
        Slikaj((FrameworkElement)podesavanja.Content, Path.Combine(folder, "80_podesavanja_test.png"));
        ((ComboBox)podesavanja.FindName("Kanali")).SelectedIndex = 0;
        await Task.Delay(300);
        Slikaj((FrameworkElement)podesavanja.Content, Path.Combine(folder, "81_podesavanja_lokalno.png"));
        Spisak.Tvrdi(((TextBox)podesavanja.FindName("StreamServer")).IsReadOnly, "lokalni server se ne menja");
        podesavanja.Close();

        vm.Podesavanja.AktivniProfilId = ProfilEmitovanja.LokalniId;
        vm.Plejer.PosleIzmenePodesavanja(true);
        Spisak.Tvrdi(vm.Plejer.OznakaCilja == Rec.T("Lokalni probni server"), $"oznaka cilja: {vm.Plejer.OznakaCilja}");

        var (uspelo, poruka) = await vm.Plejer.PosaljiTestTon(vm.Podesavanja.AktivniProfil!);
        Console.WriteLine($"test ton: {uspelo} - {poruka}");
        await Cekaj(() => vm.Plejer.StatusEmitovanja is "Povezan na server" or "Connected to server", 15000);
        Console.WriteLine($"traka: {vm.Plejer.OznakaCilja} | {vm.Plejer.StatusEmitovanja} | svira: {vm.Plejer.Tekuca?.Izvodjac} - {vm.Plejer.Tekuca?.Naslov}");
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "82_test_ton.png"));

        // On air, X only minimizes: a stray click must not take the station off air.
        prozor.Close();
        await Task.Delay(300);
        Spisak.Tvrdi(prozor.IsVisible && prozor.WindowState == WindowState.Minimized && vm.Plejer.EmitovanjeUToku, "X za vreme etra mora samo da umanji prozor");
        Console.WriteLine($"X za vreme etra: prozor {prozor.WindowState}, emitovanje i dalje: {vm.Plejer.EmitovanjeUToku}");
        prozor.WindowState = WindowState.Normal;

        var (drugi, zabrana) = await vm.Plejer.PosaljiTestTon(vm.Podesavanja.AktivniProfil!);
        Spisak.Tvrdi(!drugi, "dok nešto svira, test ton se ne pušta");
        Console.WriteLine($"dok svira: {zabrana}");
        await Task.Delay(36000);
        Console.WriteLine($"posle tona: {vm.Plejer.StatusEmitovanja}, svira: {vm.Plejer.Svira}");
        Spisak.Tvrdi(!vm.Plejer.Svira && vm.Plejer.StatusEmitovanja is "Nije povezan" or "Not connected", "posle tona veza se zatvori");
    }

    /// <summary>The light with an OK per line, the holes as rows of the schedule, and the jingle sources next to it.</summary>
    private static async Task ProveriSemaforIIzvore(Window prozor, string folder, DanStrana dan)
    {
        // Every line of the light has its own OK: a note goes away with it, a shortage only when filled.
        Spisak.Tvrdi(dan.SemaforStavke.Count == dan.Problemi.Count, "semafor ne nabraja sve probleme");
        Spisak.Tvrdi(Rec.Jezik != "sr" || dan.SemaforStavke.All(s => s.JeNapomena == DanStrana.JeNapomena(s.Tekst)), "OK samo uz napomene");
        // A day without a hole gets one for the check: a song before a hit goes out, and comes back at the end.
        DanRed? izbacena = null, posleIzbacene = null;
        if (!dan.RadneStavke.OfType<RupaRed>().Any())
        {
            int i = Enumerable.Range(1, dan.Stavke.Count - 2).FirstOrDefault(k => dan.Stavke[k].Vrsta == VrstaStavke.Pesma
                && dan.Stavke[k + 1].Stavka.Zadato != null && dan.Stavke[k + 1].Vrsta != VrstaStavke.Pesma);
            if (i > 0)
            {
                izbacena = dan.Stavke[i];
                posleIzbacene = dan.Stavke[i + 1];
                dan.UkloniVise([izbacena]);
            }
        }
        var rupe = dan.RadneStavke.OfType<RupaRed>().ToList();

        var danPrikaz = Nadji<DanPrikaz>(prozor)!;
        if (Nadji<Expander>((Border)danPrikaz.FindName("Semafor")) is { } semafor) semafor.IsExpanded = true;
        ((ScrollViewer)danPrikaz.FindName("Priprema")).ScrollToVerticalOffset(0);
        await Task.Delay(400);
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "71a_semafor.png"));
        if (dan.SemaforStavke.FirstOrDefault(s => s.JeNapomena) is { } napomena)
        {
            int pre = dan.SemaforStavke.Count;
            dan.PotvrdiStavkuCommand.Execute(napomena);
            Spisak.Tvrdi(dan.SemaforStavke.Count == pre - 1 && !dan.SemaforStavke.Contains(napomena), "OK ne sklanja napomenu");
        }
        Console.WriteLine($"rupa u šemi: {rupe.Count}, fali u semaforu: {dan.SemaforStavke.Count(s => s.Tekst.StartsWith(Rec.T("Fali pesama").Split('{')[0].Trim()))}");
        Spisak.Tvrdi(Rec.Jezik != "sr" || rupe.Count == dan.Problemi.Count(p => p.StartsWith("Fali pesama")), "svaka rupa ima svoj red u šemi");
        Spisak.Tvrdi(dan.RadneStavke.OfType<DanRed>().SequenceEqual(dan.Stavke), "šema i dan nisu isti");

        // Sources next to the schedule, on the jingles: the ones already in the day are marked.
        Klikni((Button)danPrikaz.FindName("DugmeIzvoriDana"));
        prozor.UpdateLayout();
        var izvoriDana = (IzvoriDanaPrikaz)((ContentControl)danPrikaz.FindName("IzvoriRadnogRasporeda")).Content;
        var stabloIzvora = (TreeView)izvoriDana.FindName("Folderi");
        await Cekaj(() => stabloIzvora.Items.Count > 1);
        ((TreeViewItem)stabloIzvora.Items[1]).IsSelected = true;
        var spisakIzvora = (ListView)izvoriDana.FindName("Pesme");
        await Cekaj(() => spisakIzvora.Items.Count > 0, 20000);
        await Task.Delay(400);
        Console.WriteLine($"jinglova u izvorima: {spisakIzvora.Items.Count}");
        if (rupe.Count > 0) ((ListView)danPrikaz.FindName("RadnaLista")).ScrollIntoView(rupe[0]);
        await Task.Delay(300);
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "71e_izvori_jinglovi.png"));

        // A jingle dragged with the mouse onto the hole row: it lands in front of the row after the hole, the hole
        // shrinks, and taking it out brings it back.
        if (rupe.Count > 0)
        {
            var radna = (ListView)danPrikaz.FindName("RadnaLista");
            radna.ScrollIntoView(rupe[0]);
            await Task.Delay(400);
            var redRupe = (ListViewItem)radna.ItemContainerGenerator.ContainerFromItem(rupe[0]);
            var uDanu = dan.Stavke.Select(r => r.Stavka.Fajl.Putanja).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var redJingla = Svi<ListViewItem>(spisakIzvora).Where(r => r.IsVisible)
                .OrderBy(r => r.TransformToAncestor(prozor).Transform(new Point()).Y)
                .First(r => r.Content.GetType().GetProperty("Fajl")?.GetValue(r.Content) is FajlDana f && !uDanu.Contains(f.Putanja));
            var slobodan = (FajlDana)redJingla.Content.GetType().GetProperty("Fajl")!.GetValue(redJingla.Content)!;
            int bilo = dan.Stavke.Count;
            var odJ = redJingla.TransformToAncestor(prozor).Transform(new Point(90, redJingla.ActualHeight / 2));
            var doJ = redRupe.TransformToAncestor(prozor).Transform(new Point(160, redRupe.ActualHeight / 2));
            await PrevuciUPozadini(prozor, odJ, doJ);
            await Task.Delay(500);
            var ubacen = dan.Stavke.SingleOrDefault(r => r.Stavka.Fajl.Putanja == slobodan.Putanja)
                ?? throw new InvalidOperationException("prevučen jingl nije u šemi");
            var posleRupe = rupe[0].Sledeci;
            Spisak.Tvrdi(posleRupe == null || dan.Stavke.IndexOf(ubacen) == dan.Stavke.IndexOf(posleRupe) - 1,
                "prevučen jingl nije pao u rupu");
            Spisak.Tvrdi(dan.Stavke.Count == bilo + 1 && ubacen.JeJingl, "ubačen jingl nije jingl");
            Spisak.Tvrdi(!dan.RadneStavke.Contains(rupe[0]), "rupa se nije promenila posle jingla");
            await Task.Delay(300);
            Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "71f_jingl_u_rupi.png"));
            dan.UkloniVise([ubacen]);
            Spisak.Tvrdi(dan.Stavke.Count == bilo, "jingl nije izbačen");
        }
        if (izbacena != null)
            Spisak.Tvrdi(dan.UbaciOznacenePesme(posleIzbacene, true, [izbacena.Stavka.Fajl]) && !dan.RadneStavke.OfType<RupaRed>().Any(),
                "vraćena pesma ne zatvara rupu");

        // A show of several files takes a jingle between two of its songs; one of a single file does not.
        var sv = dan.Stavke.Select(r => r.Stavka).ToList();
        var deo = PodelaDana.Podeli(sv).FirstOrDefault(d => d.Vrsta == VrstaDela.Emisija
            && Enumerable.Range(d.Od, d.Do - d.Od).Count(i => sv[i].Vrsta == VrstaStavke.Emisija) >= 3);
        var jingl = dan.Jinglovi.Where(j => File.Exists(j.Putanja) && sv.All(s => s.Fajl.Putanja != j.Putanja))
            .Select(j => new FajlDana(j.Putanja, "", j.Naziv, 20)).FirstOrDefault();
        Console.WriteLine($"      emisija od više fajlova: {(deo != null ? deo.Naziv : "nema")}");
        if (deo != null && jingl != null)
        {
            int druga = Enumerable.Range(deo.Od, deo.Do - deo.Od).Where(i => sv[i].Vrsta == VrstaStavke.Emisija).Skip(1).First();
            int bilo = dan.Stavke.Count;
            Spisak.Tvrdi(dan.UbaciOznacenePesme(dan.Stavke[druga], true, [jingl], VrstaStavke.Jingl), "jingl ne može u emisiju od više fajlova");
            var u = dan.Stavke[druga];
            Spisak.Tvrdi(u.Stavka.Fajl.Putanja == jingl.Putanja && dan.Stavke.Count == bilo + 1, "jingl nije između pesama emisije");
            Spisak.Tvrdi(PodelaDana.Podeli(dan.Stavke.Select(r => r.Stavka).ToList()).Count(d => d.Naziv == deo.Naziv && d.Vrsta == VrstaDela.Emisija) == 1,
                "emisija se raspala posle jingla");
            dan.UkloniVise([u]);
            Spisak.Tvrdi(dan.Stavke.Count == bilo, "jingl iz emisije nije izbačen");
        }
        Klikni((Button)danPrikaz.FindName("DugmeNazadIzIzvora"));
        await Task.Delay(300);
    }

    private static async Task ProveriDan(GlavniVm vm, Window prozor, string folder)
    {
        vm.OtvoriSastaviDan();
        var dan = vm.Dan;
        await Task.Delay(1200);
        Console.WriteLine($"plejlista {dan.Plejliste.Count}, jinglova {dan.Jinglovi.Count}: {dan.OpisJinglova}");
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "70_priprema.png"));

        // The menu follows the work, and the jingles opened from the preparation lead back to it.
        Spisak.Tvrdi(vm.NavProgram.Select(n => n.Kljuc).SequenceEqual(["Sastavi dan", "Jinglovi", "U etru"]), "redosled menija");
        dan.Tab = TabDana.Jinglovi;
        dan.JingloviIzPripreme = true;
        await Task.Delay(300);
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "70c_jinglovi_nazad.png"));
        dan.NazadNaPripremuCommand.Execute(null);
        Spisak.Tvrdi(dan.NaPripremi && !dan.JingloviIzPripreme, "Nazad sa Jinglova ne vraća na Sastavi dan");
        Spisak.Tvrdi(DanStrana.JeNapomena("Hit dana u 11:00 pada u emisiju, pa ide posle nje, u 11:02.")
            && !DanStrana.JeNapomena("Fali pesama za 3 min do 11:00."), "napomena ili manjak");
        await Task.Delay(300);

        // A day that is already in the schedule (every block with its time): the light, the holes and the sources.
        if (dan.Plejliste.Count < 5 && dan.Emisije.Count >= 3)
        {
            await dan.Slozi();
            await Task.Delay(700);
            Console.WriteLine($"složen raspored: {dan.Stavke.Count} stavki, {dan.Semafor} - {dan.NaslovSemafora}");
            foreach (var p in dan.Problemi) Console.WriteLine("  problem: " + p);
            await ProveriSemaforIIzvore(prozor, folder, dan);
        }

        // The user's own folder comes and goes with the days, so this part runs only when a day is prepared there.
        if (dan.Plejliste.Count >= 5)
        {
            dan.IzabranDan = dan.Datumi[1];
            await Task.Delay(800);
            Console.WriteLine($"emisije za {dan.IzabranDan.Naziv}: {string.Join(", ", dan.Emisije.Select(e => e.Naziv))}");
            Console.WriteLine($"u korenu: {string.Join(" | ", dan.Hitovi.Select(h => h.Naziv))}");
            // A show in one file at the top of the folder: it waits below with a box for its time.
            Console.WriteLine($"ostali fajlovi: {string.Join(" | ", dan.OstaliFajlovi.Select(f => f.Naziv))}");
            if (dan.OstaliFajlovi.Count > 0)
            {
                var fajl = dan.OstaliFajlovi.FirstOrDefault(f => f.Naziv.Contains("Metronom")) ?? dan.OstaliFajlovi[^1];
                Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "70b_ostali_fajlovi.png"));
                fajl.Vreme = "19:0";
                Spisak.Tvrdi(dan.OstaliFajlovi.Contains(fajl), "pola vremena ne pomera fajl");
                fajl.Vreme = "19:05";
                Spisak.Tvrdi(!dan.OstaliFajlovi.Contains(fajl) && dan.Emisije.Any(e => e.Izvor == fajl.Folder && e.Vreme == "19:05"),
                    "fajl sa upisanim vremenom postaje emisija");
            }
            // A folder without a time gets one: it becomes a block at that time.
            if (dan.Plejliste.Count > 0)
            {
                var plejlista = dan.Plejliste[^1];
                plejlista.Vreme = "15:00";
                Spisak.Tvrdi(!dan.Plejliste.Contains(plejlista) && dan.Emisije.Any(e => e.Izvor == plejlista.Folder && e.Vreme == "15:00"),
                    "folder sa upisanim vremenom postaje blok");
            }
            if (dan.Hitovi.Count == 2)
            {
                // Of two files at the top, one is a show: once it is taken as one, the other is the hit.
                dan.DodajEmisiju(dan.Hitovi[^1].Putanja!);
                Spisak.Tvrdi(dan.Hitovi.Count == 1 && dan.IzabranHit == dan.Hitovi[0], "preostali fajl treba da postane hit dana");
            }

            // The user's own day from 4. 11., with the same names and times.
            var raspored = new (string Ime, string Vreme)[]
            {
                ("Alternative", "09:05"), ("Focus 054", "17:05"), ("Alter Bridge", "18:00"), ("Balkan Beats", "20:05"),
                ("Tribute to Glam Rock", "22:00"), ("Reggae Tunes", "23:05"),
            };
            foreach (var (ime, _) in raspored)
                if (dan.Plejliste.FirstOrDefault(p => p.Naziv.StartsWith(ime)) is { } p) dan.DodajEmisiju(p.Folder);
            foreach (var e in dan.Emisije.Where(e => e.Vreme.Length == 0))
                e.Vreme = raspored.FirstOrDefault(r => e.Naziv.StartsWith(r.Ime)).Vreme ?? "19:05";
            Spisak.Tvrdi(dan.Spica == null && dan.SpicaKraj?.Putanja == null, "program sam ne bira špice");
            dan.Spica = dan.SviJinglovi.First(j => j.Naziv.Contains("Pocetak programa"));
            dan.SpicaKraj = dan.ZavrsneSpice.First(j => j.Naziv.Contains("Radio sa dusom"));
            if (dan.IzabranHit == null && dan.Plejliste.Count > 0)
            {
                var hit = IzvorDana.Fajlovi(dan.Plejliste[0].Folder)[0];
                dan.IzabranHit = new IzborFajla(hit, Path.GetFileNameWithoutExtension(hit));
            }
            Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "71_priprema_emisija.png"));

            // Leaving the page and coming back must not lose a single choice.
            var izabranJingl = dan.JingloviEmisija.Skip(1).First();
            dan.Emisije[0].Jingl = izabranJingl;
            vm.OtvoriAlbume();
            await Task.Delay(300);
            vm.OtvoriSastaviDan();
            await Task.Delay(500);
            Spisak.Tvrdi(dan.Spica != null && dan.SpicaKraj?.Putanja != null, "izbor špica se izgubio");
            Spisak.Tvrdi(dan.Emisije[0].Jingl == izabranJingl, "jingl emisije se izgubio");

            var sat = Stopwatch.StartNew();
            await dan.Slozi();
            Console.WriteLine($"složeno za {sat.ElapsedMilliseconds} ms: {dan.OpisDana}");
            foreach (var p in dan.Problemi) Console.WriteLine("  problem: " + p);
            await Task.Delay(700);
            Spisak.Tvrdi(dan.Stavke.Count > 50 && dan.NaPripremi, "dan nije složen");
            Spisak.Tvrdi(dan.Blokovi.Count > 8 && dan.Blokovi[^1].JeKraj, "dan po satima");
            Console.WriteLine($"semafor: {dan.Semafor} - {dan.NaslovSemafora}");
            foreach (var b in dan.Blokovi) Console.WriteLine($"  {b.Vreme,-8} {b.Naziv,-34} {b.Opis} {b.Visak} {b.Upozorenje}");
            dan.Blokovi[1].Otvoren = true;
            await Task.Delay(400);
            Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "71b_sastavi_dan.png"));
            var priprema = (ScrollViewer)Nadji<DanPrikaz>(prozor)!.FindName("Priprema");
            priprema.ScrollToVerticalOffset(520);
            await Task.Delay(400);
            Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "71c_dan_po_satima.png"));
            priprema.ScrollToVerticalOffset(2000);
            await Task.Delay(400);
            Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "71d_pokreni.png"));
            priprema.ScrollToVerticalOffset(0);

            await ProveriSemaforIIzvore(prozor, folder, dan);
            dan.Tab = TabDana.Dan;
            await Task.Delay(500);
            var pustenih = dan.Stavke.Where(r => r.Stavka.Vrsta is VrstaStavke.Jingl or VrstaStavke.JinglHit).Select(r => r.Stavka.Fajl.Putanja).ToList();
            Console.WriteLine($"jinglova {pustenih.Count}, različitih {pustenih.Distinct().Count()}");
            Spisak.Tvrdi(pustenih.Distinct().Count() == pustenih.Count, "jingl se ponovio");
            foreach (var r in dan.Stavke.Where(r => r.Stavka.Zadato != null)) Console.WriteLine($"  {r.Zadato} {r.VrstaNaziv,-13} {r.Odstupanje}");
            Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "72_dan.png"));
            Spisak.Tvrdi(Nadji<DanPrikaz>(prozor)!.FindName("DugmeIsprazni") is Button { IsEnabled: true }, "nema dugmeta Isprazni dan");
            Spisak.Tvrdi(dan.Stavke[0].Vrsta == VrstaStavke.Spica, "dan počinje špicom");
            Spisak.Tvrdi(dan.PrikaziOstatak == !vm.Plejer.ImaRed, "složen dan desno, dok ništa drugo nije u redu");
            Spisak.Tvrdi(dan.Stavke.Count(r => r.Vrsta == VrstaStavke.HitDana) == 8, "hit dana nije u svim terminima");
            Spisak.Tvrdi(dan.Stavke.Count(r => r.Vrsta == VrstaStavke.Pesma) > 100, "folderi moraju da budu blokovi");

            // A real drag with the mouse, row 4 up to row 2. The pointer moves on its own thread, because
            // drag and drop holds the window's thread for as long as it lasts.
            var listaDana = (ListView)Nadji<DanPrikaz>(prozor)!.FindName("ListaDana");
            Spisak.Tvrdi(listaDana.SelectionMode == SelectionMode.Extended, "lista dana ne dozvoljava više redova");
            Spisak.Tvrdi(Nadji<DanPrikaz>(prozor)!.FindName("DugmeOpcijeDana") is Button, "nema menija sa opcijama programa");
            listaDana.ScrollIntoView(dan.Stavke[0]);
            await Task.Delay(400);
            var redovi = Svi<ListViewItem>(listaDana).Where(r => r.IsVisible).OrderBy(r => r.TransformToAncestor(prozor).Transform(new Point()).Y).ToList();
            var vucena = (DanRed)redovi[4].DataContext;
            int ciljnoMesto = dan.Stavke.IndexOf((DanRed)redovi[2].DataContext);
            var odR = redovi[4].TransformToAncestor(prozor).Transform(new Point(200, redovi[4].ActualHeight / 2));
            var doR = redovi[2].TransformToAncestor(prozor).Transform(new Point(200, redovi[2].ActualHeight / 2));
            await PrevuciUPozadini(prozor, odR, doR);
            await Task.Delay(400);
            Console.WriteLine($"prevučena stavka je sada na mestu {dan.Stavke.IndexOf(vucena)}");
            Spisak.Tvrdi(dan.Stavke.IndexOf(vucena) == ciljnoMesto, $"prevlačenje mišem: mesto {dan.Stavke.IndexOf(vucena)}, a treba {ciljnoMesto}");
            Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "72b_prevuceno.png"));

            var datum = dan.IzabranDan!.Datum;
            Spisak.Tvrdi(SlozenDan.Ucitaj(Putanje.Dani, datum) != null, "dan nije sačuvan");
            dan.Ocisti();
            await Task.Delay(300);
            Spisak.Tvrdi(dan.Stavke.Count == 0 && dan.Emisije.All(e => !e.JeFolder) && dan.NaPripremi && SlozenDan.Ucitaj(Putanje.Dani, datum) == null, "počni iznova");
            Spisak.Tvrdi(dan.Spica != null, "početak dana ostaje posle čišćenja");
            Spisak.Tvrdi(dan.Plejliste.Count >= 4, $"folderi se vraćaju među plejliste: {dan.Plejliste.Count}");
            dan.Tab = TabDana.Jinglovi;
            await Task.Delay(500);
            Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "73_jinglovi.png"));

        }
        else
        {
            Console.WriteLine("šema dana je prazna, deo sa pravim folderima je preskočen");
        }

        // A short day: ten 3-second files, a fixed item, and a clock that is the real one.
        var radni = Path.Combine(folder, "kratak_dan");
        Directory.CreateDirectory(radni);
        var fajlovi = new List<FajlDana>();
        for (int i = 0; i < 10; i++)
        {
            var put = Path.Combine(radni, $"{i}.wav");
            NapraviTon(put, 3);
            fajlovi.Add(new FajlDana(put, "Izvođač", $"Stavka {i}", 3));
        }
        vm.Podesavanja.Prelaz = 0;
        var pocetak = DateTime.Now.AddSeconds(2);
        var kratak = new SlozenDan
        {
            Pocetak = pocetak,
            Kraj = pocetak.AddSeconds(30),
            Stavke = fajlovi.Select((f, i) => new StavkaDana
            {
                Vrsta = i == 0 ? VrstaStavke.Spica : i == 5 ? VrstaStavke.HitDana : VrstaStavke.Pesma,
                Fajl = f,
                Zadato = i == 5 ? pocetak.AddSeconds(9) : null,
            }).ToList(),
        };
        // Classic playlist editing on the composed day: several rows at once, then "clear".
        if (dan.Stavke.Count > 3)
        {
            int preBrisanja = dan.Stavke.Count;
            dan.UkloniVise(dan.Stavke.Skip(1).Take(2).ToList());
            Spisak.Tvrdi(dan.Stavke.Count == preBrisanja - 2, "brisanje više redova ne radi");
            dan.UkloniSve();
            Spisak.Tvrdi(dan.Stavke.Count == 0, "obriši sve ne prazni listu");
        }

        TokDana.Preracunaj(kratak.Stavke, 0, pocetak, 0);
        dan.Prikazi(kratak);
        dan.Tab = TabDana.Dan;
        await dan.Pokreni();
        Spisak.Tvrdi(dan.Ceka && !dan.Aktivan, "dan treba da čeka početak");
        await Cekaj(() => dan.Aktivan && vm.Plejer.Svira, 5000);
        double kasni = (DateTime.Now - pocetak).TotalSeconds;
        Console.WriteLine($"krenuo {kasni:0.00} s posle zadatog");
        Spisak.Tvrdi(Math.Abs(kasni) < 1, "dan nije krenuo na vreme");

        // Item 5 is due at +9 s, and at 3 s per item the song before it has to go.
        await Cekaj(() => vm.Plejer.Tekuca?.Naslov == "Stavka 5", 15000);
        double hit5 = (DateTime.Now - pocetak).TotalSeconds;
        Console.WriteLine($"zadata stavka krenula u +{hit5:0.0} s, u danu ostalo {dan.Stavke.Count} stavki");
        Spisak.Tvrdi(Math.Abs(hit5 - 9) <= 2, $"zadata stavka je krenula u +{hit5:0.0} s");
        Spisak.Tvrdi(dan.Stavke.Count < 10, "ništa nije preskočeno");
        // Changes while it plays: what comes next follows the list at once.
        var sledeci = dan.Stavke[^1];
        dan.Premesti(sledeci, dan.Stavke.IndexOf(dan.Stavke.First(r => r.Tekuca)) + 1);
        Spisak.Tvrdi(vm.Plejer.Red.Sledeca?.Naslov == sledeci.Naslov, $"posle pomeranja sledi {vm.Plejer.Red.Sledeca?.Naslov}");
        dan.Ukloni(sledeci);
        Spisak.Tvrdi(vm.Plejer.Red.Sledeca?.Naslov != sledeci.Naslov, "obrisana stavka je ostala u redu");
        dan.Ubaci(dan.Stavke.First(r => r.Tekuca), fajlovi[9], VrstaStavke.Jingl);
        Spisak.Tvrdi(vm.Plejer.Red.Sledeca?.Naslov == "Stavka 9", "dodata stavka nije sledeća");
        int odsvirane = dan.Stavke.IndexOf(dan.Stavke.First(r => r.Tekuca));
        int broj = dan.Stavke.Count;
        dan.Ukloni(dan.Stavke[0]);
        Spisak.Tvrdi(dan.Stavke.Count == broj && odsvirane > 0, "odsvirano ne može da se menja");
        await Task.Delay(1200);
        Spisak.Tvrdi(dan.Tab == TabDana.Dan, "dan se gleda na ekranu Na etru");
        vm.OtvoriDan(TabDana.Dan);
        await Task.Delay(500);
        Spisak.Tvrdi(!((FrameworkElement)prozor.FindName("OstatakDana")).IsVisible, "bočni panel zauzima širinu šeme u etru");
        Spisak.Tvrdi(vm.Plejer.KarticaSledi?.Contains("Stavka") == true, $"kartica Sledi: {vm.Plejer.KarticaSledi}");
        Spisak.Tvrdi(vm.Plejer.NaEtruPesma.Contains("Stavka"), $"U etru: {vm.Plejer.NaEtruPesma}");
        Spisak.Tvrdi(vm.Izabrana.Naslov.Length > 0, "panel izabrane pesme je prazan");
        await Task.Delay(400);
        Console.WriteLine($"panel: {vm.Izabrana.Naslov} | {vm.Izabrana.Kvalitet}");
        Spisak.Tvrdi(dan.NatpisStanja == "Dan svira", dan.NatpisStanja);
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "74_dan_svira.png"));

        // Crash: the program comes back knowing only the file and the clock.
        var sacuvan = SlozenDan.Ucitaj(Putanje.Dani, pocetak.Date)!;
        Spisak.Tvrdi(sacuvan.Pokrenut, "dan mora da piše da je pokrenut");
        dan.Zaustavi();
        Spisak.Tvrdi(!vm.Plejer.Svira, "zaustavi");
        sacuvan.Pokrenut = true;
        sacuvan.Sacuvaj(Putanje.Dani);
        await dan.NastaviAkoTreba();
        await Task.Delay(800);
        Console.WriteLine($"posle pada svira: {vm.Plejer.Tekuca?.Naslov}, aktivan {dan.Aktivan}");
        Spisak.Tvrdi(dan.Aktivan && vm.Plejer.Svira, "dan nije nastavljen");

        await Cekaj(() => !dan.Aktivan, 30000);
        Console.WriteLine($"stanje na kraju: {dan.Stanje}");
        await Task.Delay(300);
        Spisak.Tvrdi(!((FrameworkElement)prozor.FindName("OstatakDana")).IsVisible, "ostatak dana ostao posle kraja");

        vm.OtvoriFoldere();
        await Task.Delay(500);
        var folderi = (FolderiStrana)vm.Strana!;
        Console.WriteLine($"koreni: {string.Join(", ", folderi.Koreni.Select(k => k.Naziv))}; u prvom {folderi.Koreni[0].Deca.Count} foldera");
        var saPesmama = folderi.Koreni.SelectMany(k => k.Deca.Prepend(k)).FirstOrDefault(c => IzvorDana.Fajlovi(c.Putanja).Count > 0);
        if (saPesmama != null)
        {
            await folderi.Otvori(saPesmama);
            await Task.Delay(500);
            Console.WriteLine($"u folderu: {folderi.Podnaslov}");
            Spisak.Tvrdi(folderi.Stavke.Count > 0 && !folderi.MozeUklanjanje, "folder nije pročitan");
        }
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "75_folderi.png"));

        vm.OtvoriEmitovano();
        await Task.Delay(500);
        var emitovano = (EmitovanoStrana)vm.Strana!;
        Spisak.Tvrdi(emitovano.Linije.Count > 0, "dnevnik je prazan");
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "76_emitovano.png"));
        var dnevnik = Path.Combine(Putanje.Emitovano, $"{DateTime.Now:yyyy-MM-dd}.txt");
        Spisak.Tvrdi(File.Exists(dnevnik), "nema dnevnika");
        foreach (var l in File.ReadAllLines(dnevnik).TakeLast(8)) Console.WriteLine("  " + l);
    }

    private static void NapraviTon(string put, int sekundi)
    {
        const int Hz = 44100;
        using var w = new BinaryWriter(File.Create(put));
        int bajtova = Hz * sekundi * 2;
        w.Write("RIFF"u8);
        w.Write(36 + bajtova);
        w.Write("WAVEfmt "u8);
        w.Write(16);
        w.Write((short)1);
        w.Write((short)1);
        w.Write(Hz);
        w.Write(Hz * 2);
        w.Write((short)2);
        w.Write((short)16);
        w.Write("data"u8);
        w.Write(bajtova);
        for (int i = 0; i < Hz * sekundi; i++) w.Write((short)(Math.Sin(i * 0.02) * 600));
    }

    private static async Task PrevuciUPozadini(Window prozor, Point od, Point @do)
    {
        const uint Dole = 0x0002, Gore = 0x0004;
        var hwnd = new System.Windows.Interop.WindowInteropHelper(prozor).Handle;
        GetCursorPos(out var bilo);
        prozor.Topmost = true;
        prozor.Activate();
        await Task.Delay(300);
        var a = prozor.PointToScreen(od);
        var b = prozor.PointToScreen(@do);

        await Task.Run(() =>
        {
            bool pritisnuto = false;
            try
            {
                SetCursorPos((int)a.X, (int)a.Y);
                Thread.Sleep(150);
                GetCursorPos(out var sada);
                if (WindowFromPoint(sada) != hwnd) { Console.WriteLine($"prozor nije ispod miša u {sada.X},{sada.Y}"); return; }
                mouse_event(Dole, 0, 0, 0, UIntPtr.Zero);
                pritisnuto = true;
                Thread.Sleep(150);
                for (int i = 1; i <= 20; i++)
                {
                    SetCursorPos((int)(a.X + (b.X - a.X) * i / 20), (int)(a.Y + (b.Y - a.Y) * i / 20));
                    Thread.Sleep(30);
                }
                Thread.Sleep(200);
            }
            finally
            {
                if (pritisnuto) mouse_event(Gore, 0, 0, 0, UIntPtr.Zero);
                Thread.Sleep(200);
                SetCursorPos(bilo.X, bilo.Y);
            }
        });
        prozor.Topmost = false;
    }

    /// <summary>The song list: what it shows by default, the column menu, and removing selected songs.</summary>
    private static async Task ProveriListu(GlavniVm vm, Window prozor, string folder)
    {
        vm.Prikaz = PrikazBiblioteke.Lista;
        await Cekaj(() => vm.Strana is PesmeStrana { Stavke.Count: > 0 });
        await Task.Delay(800);

        var pogled = Nadji<PesmeLista>(prozor)!;
        var lista = Nadji<ListView>(pogled)!;
        var kolone = ((GridView)lista.View).Columns;
        string Redosled() => string.Join(" | ", kolone.Skip(1).SkipLast(1).Select(k => (string)k.Header));
        Spisak.Tvrdi(kolone.Count == 5 && Redosled() == "Izvođač | Naslov | Trajanje", $"podrazumevano: {Redosled()}");
        var red = Svi<ListViewItem>(lista).First();
        Spisak.Tvrdi(red.ActualHeight <= 26, $"red je visok {red.ActualHeight}");
        Spisak.Tvrdi(Svi<GridViewColumnHeader>(lista).Any(h => h.IsVisible && Equals(h.Content, "Izvođač")), "zaglavlje se ne vidi");
        Console.WriteLine($"lista: red {red.ActualHeight} px, širina naslova {kolone[1].ActualWidth:0}, {lista.Items.Count} pesama");
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "60_lista.png"));

        // Column menu: ticking works one by one, and the columns land between the title and the duration.
        var meni = pogled.MeniKolona();
        var stavke = meni.Items.OfType<MenuItem>().ToList();
        Spisak.Tvrdi(stavke.Count == PesmeLista.Izbor.Length + 1, $"meni kolona ima {stavke.Count} stavki");
        foreach (var ime in new[] { "Album", "Godina", "Žanr", "Puštano", "Poslednji put", "Format", "Bitrate", "Frekvencija", "Veličina" })
        {
            var stavka = stavke.Single(s => (string)s.Header == ime);
            stavka.IsChecked = true;
            stavka.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, stavka));
        }
        await Task.Delay(500);
        Spisak.Tvrdi(Redosled() == "Izvođač | Naslov | Trajanje | Album | Godina | Žanr | Puštano | Poslednji put | Format | Bitrate | Frekvencija | Veličina",
            $"nove kolone idu posle trajanja: {Redosled()}");
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "61_kolone.png"));

        // With more columns than room, the header has to follow the rows sideways.
        var skrol = Nadji<ScrollViewer>(lista)!;
        var levo = Svi<GridViewColumnHeader>(lista).First(h => h.IsVisible && Equals(h.Content, "Album"));
        double pre = levo.TransformToAncestor(prozor).Transform(new Point()).X;
        skrol.ScrollToHorizontalOffset(120);
        await Task.Delay(300);
        double posle = levo.TransformToAncestor(prozor).Transform(new Point()).X;
        Spisak.Tvrdi(skrol.HorizontalOffset == 120 && Math.Abs(pre - posle - 120) < 2, $"zaglavlje ne prati skrol: {pre:0} -> {posle:0}");
        skrol.ScrollToHorizontalOffset(0);
        await Task.Delay(200);

        foreach (var ime in new[] { "Godina", "Žanr", "Puštano", "Poslednji put", "Format", "Bitrate", "Frekvencija", "Veličina" })
        {
            var stavka = stavke.Single(s => (string)s.Header == ime);
            stavka.IsChecked = false;
            stavka.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, stavka));
        }
        await Task.Delay(500);

        // A real drag with the mouse: "Album" goes in front of "Izvođač".
        GridViewColumnHeader Zaglavlje(string ime) => Svi<GridViewColumnHeader>(lista).First(h => h.IsVisible && Equals(h.Content, ime));
        var iz = Zaglavlje("Album");
        var u = Zaglavlje("Izvođač");
        var pocetak = iz.TransformToAncestor(prozor).Transform(new Point(iz.ActualWidth / 2, iz.ActualHeight / 2));
        var kraj = u.TransformToAncestor(prozor).Transform(new Point(6, u.ActualHeight / 2));
        await Prevuci(prozor, pocetak, kraj);
        await Task.Delay(400);
        Console.WriteLine($"posle prevlačenja: {Redosled()}");
        Spisak.Tvrdi(Redosled() == "Album | Izvođač | Naslov | Trajanje", $"prevlačenje nije pomerilo kolonu: {Redosled()}");
        Spisak.Tvrdi(string.Join(",", vm.Podesavanja.KoloneSpiska) == "Album,Izvodjac,Naslov,Trajanje", "redosled nije zapamćen");
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "63_pomereno.png"));

        // The arrow column and the buttons do not move, whatever is dropped on them.
        var prvaKolona = kolone[0];
        var poslednja = kolone[^1];
        kolone.Move(2, 0);
        await Task.Delay(200);
        kolone.Move(1, kolone.Count - 1);
        await Task.Delay(300);
        Spisak.Tvrdi(kolone[0] == prvaKolona && kolone[^1] == poslednja, "strelica i dugmad moraju da ostanu na mestu");

        var vrati = stavke.Single(s => (string)s.Header == "Vrati podrazumevano");
        vrati.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent, vrati));
        await Task.Delay(300);
        Spisak.Tvrdi(Redosled() == "Izvođač | Naslov | Trajanje", $"podrazumevane kolone nisu vraćene: {Redosled()}");

        // Everything selected, as in the user's picture: the menu offers removal, and the songs can come back.
        // A copy of an older library is being read again, and a refresh of the list drops the selection.
        await Cekaj(() => string.IsNullOrEmpty(vm.StatusSkeniranja), 120000);
        await Task.Delay(500);
        int pesama = vm.Katalog.Pesme.Count;
        lista.SelectAll();
        await Task.Delay(300);
        var izabrane = lista.SelectedItems.Cast<PesmaRed>().Select(r => r.Pesma).ToList();
        var desni = KontekstMeni.ZaPesme(izabrane, () => { }, saUklanjanjem: true);
        Spisak.Tvrdi(desni.Items.OfType<MenuItem>().Any(s => (string)s.Header == $"Ukloni iz spiska ({izabrane.Count})"), "meni nema uklanjanje");
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "62_sve_izabrano.png"));

        var sat = Stopwatch.StartNew();
        vm.UkloniPesme(izabrane.Take(3).ToList());
        await Task.Delay(500);
        Spisak.Tvrdi(vm.Katalog.Pesme.Count == pesama - 3 && vm.Baza.BrojIskljucenihPesama() >= 3, "tri pesme nisu uklonjene");
        Spisak.Tvrdi(izabrane.Take(3).All(p => File.Exists(p.Putanja)), "fajl na disku mora da ostane");
        vm.PustiPesme(izabrane.Skip(3).Take(5).ToList(), 0, "Lista");
        await Task.Delay(400);
        vm.UkloniPesme(izabrane.Skip(3).ToList());
        await Cekaj(() => vm.Katalog.Pesme.Count == 0 || vm.Strana is PesmeStrana { Stavke.Count: 0 });
        Console.WriteLine($"uklonjeno {izabrane.Count} pesama za {sat.ElapsedMilliseconds} ms");
        Spisak.Tvrdi(!vm.Plejer.ImaRed && vm.Plejer.Tekuca == null, "uklonjene pesme su ostale u redu");
        vm.VratiAlbume();
        await Cekaj(() => vm.Katalog.Pesme.Count >= pesama);
        await Cekaj(() => vm.Strana is PesmeStrana { Stavke.Count: > 0 });
        Console.WriteLine($"vraćeno: {vm.Katalog.Pesme.Count} pesama");
    }

    /// <summary>Shows the hover buttons of a tile or row and presses them with a real click event.</summary>
    private static async Task ProveriDugmad(GlavniVm vm, Window prozor, string folder)
    {
        await Task.Delay(1500);
        var red = vm.Plejer.Red;

        FrameworkElement Alati(int plocica) =>
            Svi<FrameworkElement>(Nadji<ZidPrikaz>(prozor)!).Where(e => e.Name == "Alati").ElementAt(plocica);
        Button Dugme(FrameworkElement alati, string radnja)
        {
            alati.Visibility = Visibility.Visible;
            alati.UpdateLayout();
            return Svi<Button>(alati).Single(b => (string)b.Tag == radnja);
        }

        var plocice = Svi<FrameworkElement>(Nadji<ZidPrikaz>(prozor)!).Where(e => e.Name == "Plocica").ToList();
        AlbumKartica Kartica(int i) => (AlbumKartica)plocice[i].DataContext;

        Klikni(Dugme(Alati(0), "pusti"));
        await Cekaj(() => vm.Plejer.Svira);
        Spisak.Tvrdi(vm.Plejer.Tekuca?.Album.Id == Kartica(0).Album.Id, "Pusti na pločici");
        int prvi = red.Ukupno;

        Klikni(Dugme(Alati(1), "sledece"));
        await Task.Delay(200);
        var drugi = Kartica(1).Album;
        Spisak.Tvrdi(red.Sledeca?.Id == drugi.Pesme[0].Id && red.Ukupno == prvi + drugi.Pesme.Count, "Pusti sledeće na pločici");
        Console.WriteLine($"Pusti sledeće: {vm.Poruka}");

        Klikni(Dugme(Alati(2), "red"));
        await Task.Delay(200);
        var treci = Kartica(2).Album;
        Spisak.Tvrdi(red.Preostale.Last().Id == treci.Pesme[^1].Id, "Dodaj u red na pločici");
        Console.WriteLine($"Dodaj u red: {vm.Poruka}");
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "43_plocica_dugmad.png"));

        // Shuffle: the caption shows it, and an album no longer always starts at its first song.
        var mesanje = (Button)prozor.FindName("DugmeMesanje");
        Spisak.Tvrdi(Equals(mesanje.ToolTip, "Nasumično: isključeno"), $"natpis: {mesanje.ToolTip}");
        var veliki = vm.Katalog.Albumi.First(a => a.Pesme.Count >= 8);
        vm.Plejer.PromeniMesanjeCommand.Execute(null);
        Spisak.Tvrdi(Equals(mesanje.ToolTip, "Nasumično: uključeno"), $"natpis posle klika: {mesanje.ToolTip}");
        var pocetci = new HashSet<long>();
        for (int i = 0; i < 12; i++)
        {
            vm.PustiAlbum(veliki);
            pocetci.Add(red.Tekuca!.Id);
            await Task.Delay(30);
        }
        Console.WriteLine($"nasumično: 12 puštanja, {pocetci.Count} različitih prvih pesama, u redu {red.Ukupno}");
        Spisak.Tvrdi(pocetci.Count > 1 && red.Ukupno == veliki.Pesme.Count, "album uvek kreće od iste pesme");
        vm.PustiAlbum(veliki, 2);
        Spisak.Tvrdi(red.Tekuca!.Id == veliki.Pesme[2].Id, "izabrana pesma mora da krene i kad je nasumično");
        await Task.Delay(300);
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "45_nasumicno.png"));
        vm.Plejer.PromeniMesanjeCommand.Execute(null);
        Klikni(Dugme(Alati(0), "pusti"));
        await Task.Delay(300);
        Klikni(Dugme(Alati(1), "sledece"));
        Klikni(Dugme(Alati(2), "red"));
        await Task.Delay(300);

        // X on a queue row
        var lista = (ListBox)prozor.FindName("ListaSledi");
        int pre = red.Ukupno;
        var naslov = red.Preostale.Skip(1).First().Naslov;
        await Task.Delay(300);
        var x = Svi<Button>(lista).Where(b => b.Name == "DugmeUkloni").ElementAt(2);
        Klikni(x);
        await Task.Delay(200);
        Spisak.Tvrdi(red.Ukupno == pre - 1 && red.Preostale.All(p => p.Naslov != naslov || drugi.Pesme.Count == 0), "X u redu");
        Console.WriteLine($"X u redu: {pre} -> {red.Ukupno} (uklonjena {naslov})");

        // Song rows on the album page
        var cetvrti = Kartica(3).Album.Id;
        Klikni(Dugme(Alati(3), "pesme"));
        await Task.Delay(500);
        var strana = (PesmeStrana)vm.Strana!;
        Spisak.Tvrdi(strana.Album?.Id == cetvrti, "Prikaži pesme na pločici");
        var redovi = Svi<FrameworkElement>(prozor).Where(e => e.Name == "Alati").ToList();
        redovi[1].Visibility = Visibility.Visible;
        redovi[1].UpdateLayout();
        var dugmad = Svi<Button>(redovi[1]).ToList();
        var pesma = strana.Stavke[1].Pesma;
        Klikni(dugmad[0]);
        await Task.Delay(200);
        Spisak.Tvrdi(red.Sledeca?.Id == pesma.Id, "Pusti sledeće na pesmi");
        Klikni(dugmad[1]);
        await Task.Delay(200);
        Spisak.Tvrdi(red.Preostale.Last().Id == pesma.Id, "Dodaj u red na pesmi");
        Console.WriteLine($"pesma: {vm.Poruka}");
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "44_album_dugmad.png"));

        // Removing the album that is playing: it leaves the queue and the wall, the file stays
        var album = vm.Plejer.Tekuca!.Album;
        var fajl = album.Pesme[0].Putanja;
        int albuma = vm.Katalog.Albumi.Count;
        vm.UkloniAlbum(album);
        await Task.Delay(800);
        Spisak.Tvrdi(vm.Katalog.Albumi.Count == albuma - 1 && File.Exists(fajl), "uklanjanje albuma");
        Spisak.Tvrdi(red.SvePesme.All(p => p.AlbumId != album.Id), "uklonjen album je ostao u redu");
        Console.WriteLine($"uklonjen album koji svira, sad svira: {vm.Plejer.Naslov} ({vm.Plejer.Tekuca?.Album.Naziv})");
        vm.VratiAlbume();
        await Task.Delay(300);
        Spisak.Tvrdi(vm.Katalog.Albumi.Count >= albuma, "vraćanje albuma");
        vm.Plejer.IsprazniRed();
    }

    private static async Task ProveriOmote(GlavniVm vm, Window prozor, string folder)
    {
        void Izbroj(string kada)
        {
            prozor.UpdateLayout();
            var plocice = Svi<Border>(Nadji<ZidPrikaz>(prozor)!).Where(b => b.Name == "Slika").ToList();
            int saOmotom = plocice.Count(b => b.Background is ImageBrush { ImageSource: not null });
            int bezSlike = plocice.Count(b => b.DataContext is AlbumKartica k && vm.Omoti.IzKesa(k.Album.Id) != null
                                              && b.Background is not ImageBrush { ImageSource: not null });
            Console.WriteLine($"{kada}: {plocice.Count} pločica, sa omotom {saOmotom}, omot postoji a ne vidi se {bezSlike}");
            Spisak.Tvrdi(bezSlike == 0, "omot postoji, a pločica ga ne prikazuje");
        }

        await Task.Delay(2500);
        Izbroj("posle učitavanja");
        foreach (var sirina in new[] { 1200.0, 1500, 1100, 1440 })
        {
            prozor.Width = sirina;
            await Task.Delay(700);
            Izbroj($"širina {sirina}");
        }
        vm.Prikaz = PrikazBiblioteke.Lista;
        await Task.Delay(500);
        vm.Prikaz = PrikazBiblioteke.Omoti;
        await Task.Delay(900);
        Izbroj("posle promene prikaza");
        vm.Katalog.Ucitaj();
        await Task.Delay(900);
        Izbroj("posle osvežavanja biblioteke");
        prozor.WindowState = WindowState.Maximized;
        await Task.Delay(900);
        Izbroj("uvećan prozor");
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "26_omoti.png"));
    }

    private static T? Nadji<T>(DependencyObject koren) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(koren); i++)
        {
            var dete = VisualTreeHelper.GetChild(koren, i);
            if (dete is T nadjeno) return nadjeno;
            if (Nadji<T>(dete) is { } dublje) return dublje;
        }
        return null;
    }

    /// <summary>Speed with a big library: first paint, typing in search, and scrolling the wall.</summary>
    private static async Task Veliko(GlavniVm vm, Window prozor, string folder)
    {
        await Task.Delay(1500);
        var zid = Nadji<ZidPrikaz>(prozor)!;
        var klizac = Nadji<ScrollViewer>(zid)!;
        Console.WriteLine($"zid: visina sadržaja {klizac.ExtentHeight:N0} px, redova {((ZidStrana)vm.Strana!).Redovi.Count:N0}");
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "20_veliko_omoti.png"));

        // Scrolling: each step waits for layout and render, and the worst step is what the eye notices.
        var okviri = new List<double>();
        double korak = 240;
        for (int i = 0; i < 240; i++)
        {
            var sat = Stopwatch.StartNew();
            klizac.ScrollToVerticalOffset(klizac.VerticalOffset + korak);
            await prozor.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Render);
            await prozor.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Loaded);
            okviri.Add(sat.Elapsed.TotalMilliseconds);
        }
        okviri.Sort();
        Console.WriteLine($"skrol: prosek {okviri.Average():F1} ms po koraku, 95% ispod {okviri[(int)(okviri.Count * 0.95)]:F1} ms, najgori {okviri[^1]:F1} ms; pozicija {klizac.VerticalOffset:N0}");
        await Task.Delay(1500);
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "21_veliko_skrol.png"));

        klizac.ScrollToVerticalOffset(klizac.ExtentHeight / 2);
        await Task.Delay(1000);

        foreach (var upit in new[] { "a", "love 90-e", "metal", "ekv", "" })
        {
            var sat = Stopwatch.StartNew();
            var strana = (ZidStrana)vm.Strana!;
            var pre = strana.Redovi.Count;
            vm.Upit = upit;
            await Task.Delay(190);
            while (sat.ElapsedMilliseconds < 3000 && strana.Redovi.Count == pre) await Task.Delay(5);
            Console.WriteLine($"pretraga \"{upit}\": {strana.Redovi.Count:N0} redova posle {sat.ElapsedMilliseconds - 180} ms");
        }

        var lista = Stopwatch.StartNew();
        vm.Prikaz = PrikazBiblioteke.Lista;
        var pesme = (PesmeStrana)vm.Strana!;
        while (pesme.Stavke.Count == 0 && lista.ElapsedMilliseconds < 8000) await Task.Delay(10);
        Console.WriteLine($"lista: {pesme.Stavke.Count:N0} pesama za {lista.ElapsedMilliseconds} ms");
        await Task.Delay(800);
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "22_veliko_lista.png"));

        vm.Prikaz = PrikazBiblioteke.AS;
        await Task.Delay(1500);
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "23_veliko_as.png"));
        vm.Prikaz = PrikazBiblioteke.Omoti;
        Console.WriteLine($"memorija: {Process.GetCurrentProcess().WorkingSet64 / 1024 / 1024} MB");
    }

    private static async Task ProveriWindows(GlavniVm vm)
    {
        var upravnik = await Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        var sesije = upravnik.GetSessions();
        var nasa = sesije.FirstOrDefault(s => s.SourceAppUserModelId.Contains("Testovi", StringComparison.OrdinalIgnoreCase));
        Console.WriteLine($"SMTC sesije: {string.Join(", ", sesije.Select(s => s.SourceAppUserModelId))}");
        Spisak.Tvrdi(nasa != null, "plejer nije u kontrolama Windowsa");

        await Task.Delay(800);
        var podaci = await nasa!.TryGetMediaPropertiesAsync();
        Console.WriteLine($"Windows vidi: {podaci.Title} / {podaci.Artist} / {podaci.AlbumTitle}, omot: {podaci.Thumbnail != null}");
        Spisak.Tvrdi(podaci.Title == vm.Plejer.Naslov, $"Windows vidi naslov \"{podaci.Title}\", a svira \"{vm.Plejer.Naslov}\"");

        Spisak.Tvrdi(vm.Plejer.Svira, "pre pauze treba da svira");
        await nasa.TryPauseAsync();
        await Cekaj(() => !vm.Plejer.Svira, 3000);
        Console.WriteLine("Pauza iz Windowsa radi");
        await nasa.TryPlayAsync();
        await Cekaj(() => vm.Plejer.Svira, 3000);
        var prethodna = vm.Plejer.Naslov;
        await nasa.TrySkipNextAsync();
        await Cekaj(() => vm.Plejer.Naslov != prethodna, 3000);
        Console.WriteLine($"Sledeća iz Windowsa radi: {vm.Plejer.Naslov}");
    }

    private static async Task ProveriKraj(GlavniVm vm, Window prozor, string folder)
    {
        prozor.WindowState = WindowState.Minimized;
        await Task.Delay(800);
        Spisak.Tvrdi(Application.Current.Windows.OfType<Window>().Count(w => w.IsVisible && w != prozor) == 0, "umanjen program ne sme da otvara drugi prozor");
        prozor.WindowState = WindowState.Normal;
        await Task.Delay(500);

        vm.Plejer.IsprazniRed();
        await Task.Delay(300);
        Spisak.Tvrdi(!vm.Plejer.Svira && !vm.Plejer.ImaRed && vm.Plejer.Tekuca == null, "red nije ispražnjen");
        Slikaj((FrameworkElement)prozor.Content, Path.Combine(folder, "25_prazan_red.png"));
    }
}
