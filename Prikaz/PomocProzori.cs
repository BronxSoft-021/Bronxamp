using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Text.RegularExpressions;
using Bronxamp.Podaci;

namespace Bronxamp.Prikaz;

/// <summary>"O programu": what the program is and everything it is built from.</summary>
public sealed class OProgramuProzor : TamniDijalog
{
    /// <summary>A new library means a new row here and a new block in Licence.txt.</summary>
    public static readonly (string Ime, string Namena, string Licenca)[] Tehnologije =
    [
        (".NET 10 i WPF", "osnova programa i prozori", "MIT"),
        ("BASS, BASSmix", "zvuk, prelazi, spektar", "besplatno za nekomercijalnu upotrebu"),
        ("BASSFLAC, BASSOPUS", "FLAC i Opus fajlovi", "besplatno za nekomercijalnu upotrebu"),
        ("BASSenc", "slanje zvuka na server", "besplatno za nekomercijalnu upotrebu"),
        ("ManagedBass", "veza između programa i BASS-a", "MIT"),
        ("ManagedBass.Enc", "veza između programa i BASSenc-a", "MIT"),
        ("LAME (lame.exe)", "pretvaranje u MP3 za etar", "LGPL 2.1"),
        ("TagLib#", "čitanje tagova i omota", "LGPL 2.1"),
        ("SQLite", "biblioteka, emisije, istorija", "javno vlasništvo"),
        ("Microsoft.Data.Sqlite", "veza između programa i SQLite-a", "MIT"),
        ("SQLitePCLRaw", "veza između programa i SQLite-a", "Apache 2.0"),
        ("CommunityToolkit.Mvvm", "pomoć za izradu prozora", "MIT"),
        ("DSEG fontovi", "LCD cifre", "SIL OFL 1.1"),
    ];

    public static string PutanjaLicenci => Path.Combine(AppContext.BaseDirectory, "Licence.txt");

    public OProgramuProzor() : base(680)
    {
        var logo = new Image
        {
            Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Bronxamp;component/assets/logo_bronxamp.png")),
            Stretch = Stretch.Uniform,
            MaxHeight = 190,
        };
        RenderOptions.SetBitmapScalingMode(logo, BitmapScalingMode.HighQuality);

        var slika = new Grid();
        slika.Children.Add(logo);
        slika.Children.Add(DugmeZatvori());

        var sadrzaj = new StackPanel { Margin = new Thickness(26, 6, 26, 22) };
        sadrzaj.Children.Add(Tekst("BronxSoft Bronxamp", 19, bold: true));
        sadrzaj.Children.Add(Tekst(Rec.T("Verzija {0}", Verzije.Trenutna), 13, "Mutan"));
        var opis = Tekst(Rec.T("Muzički plejer za Windows. Program ništa ne šalje na internet, sve ostaje na ovom računaru."), 13);
        opis.Margin = new Thickness(0, 10, 0, 0);
        sadrzaj.Children.Add(opis);

        var naslov = Tekst(Rec.T("KORIŠĆENE TEHNOLOGIJE"), 12, "Mutan", bold: true);
        naslov.Margin = new Thickness(0, 20, 0, 8);
        sadrzaj.Children.Add(naslov);
        sadrzaj.Children.Add(Tabela());

        var licence = Dugme("Licence", false, (_, _) => OtvoriLicence());
        licence.Margin = new Thickness(0);
        licence.IsEnabled = File.Exists(PutanjaLicenci);
        var dole = new DockPanel { Margin = new Thickness(0, 18, 0, 0) };
        DockPanel.SetDock(licence, Dock.Right);
        dole.Children.Add(licence);
        var potpis = Tekst("BronxSoft 2026", 12, "Mutan");
        potpis.VerticalAlignment = VerticalAlignment.Center;
        dole.Children.Add(potpis);
        sadrzaj.Children.Add(dole);

        var sve = new StackPanel();
        sve.Children.Add(slika);
        sve.Children.Add(sadrzaj);
        Content = sve;
    }

    private static Grid Tabela()
    {
        var tabela = new Grid();
        tabela.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(180) });
        tabela.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(216) });
        tabela.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        foreach (var (ime, namena, licenca) in Tehnologije)
        {
            int red = tabela.RowDefinitions.Count;
            tabela.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Celija(tabela, Tekst(ime, 13), red, 0);
            Celija(tabela, Tekst(Rec.T(namena), 13, "Mutan"), red, 1);
            Celija(tabela, Tekst(Rec.T(licenca), 12, "Mutan"), red, 2);
        }
        return tabela;
    }

    private static void Celija(Grid tabela, TextBlock tekst, int red, int kolona)
    {
        tekst.Margin = new Thickness(0, 0, 10, 5);
        Grid.SetRow(tekst, red);
        Grid.SetColumn(tekst, kolona);
        tabela.Children.Add(tekst);
    }

    private static void OtvoriLicence()
    {
        try
        {
            Process.Start(new ProcessStartInfo(PutanjaLicenci) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Dnevnik.Greska("otvaranje licenci", ex);
        }
    }
}

/// <summary>"Pomoć": a short manual, one topic at a time.</summary>
public sealed class PomocProzor : TamniDijalog
{
    /// <summary>Update this topic list and PomocEngleski.Teme together for every user-facing change.</summary>
    public static readonly (string Naslov, string[] Stavke)[] TemeSr =
    [
        ("Sastavi dan",
        [
            "U istom prozoru otvori Sastavi dan → Dodaj sa diska. Levo biraš folder, jinglove, hit dana ili emisije. Desno je programska šema. Bez Google naloga sve možeš da sastaviš ručno.",
            "Najlakše je prevlačenjem: uhvati pesmu ili jingl levo i spusti ga u šemu desno; narandžasta linija pokazuje gde će pasti. Može i ovako: označi levo, izaberi red desno i klikni Ubaci pre izabranog ili Ubaci posle izabranog. Dodaj na kraj radi i kad je šema prazna.",
            "Kod jinglova polje gore bira koje vrste vidiš (na primer Nasumičan). Jinglovi i pesme koji su već u današnjoj šemi su bledi, sa vremenom u koloni „U šemi“; „Sakrij iskorišćene“ ih sklanja. Ručno smeju opet. ▶ preslušava na slušalicama, a isto dugme (■) zaustavlja.",
            "Gde fali muzike, u šemi stoji žuti red „— fali 1:40 do 15:00 —“. Prevuci jingl ili pesmu baš na taj red; za kratku rupu red kaže i koji jinglovi staju. Kad se rupa popuni, red nestane, a sa njim i upozorenje u semaforu. Ako rupa ostane, sledeća zakazana stavka čeka svoj termin.",
            "Pregradu između izvora i šeme možeš da pomeraš. Skupi izvore daje šemi više prostora. Nazad na pripremu vraća pregled dana. Bočni meni se sklapa zasebnim dugmetom na vrhu i pamti svoj položaj.",
            "Folder emisija biraš u panelu Izvori. Snimljenu emisiju zakaži tako što označiš njene fajlove, uneseš početak i potvrdiš Dodaj kao emisiju. Pusti celo čuva album ili koncert u komadu: pesme se ne izostavljaju, a program ubaci jingl na svakih 5 ili 6 pesama (10 pesama jedan na sredini, do 8 pesama bez jingla). Možeš i sam da prevučeš jingl između dve pesme takve emisije; emisija od jednog fajla se ne seče.",
            "Tri koraka, odozgo nadole: 1. hit dana, 2. šta ide danas, 3. Pokreni dan. Dan se slaže sam čim nešto promeniš, nema dugmeta „Složi“.",
            "Izaberi datum, hit dana i gotovu govornu emisiju. Hit dana iz drugog foldera ostaje izabran i posle restarta. Ako fajl nije dostupan, vrati ga ili izaberi drugi pre novog slaganja. Ručno dodate emisije ostaju uz izabrani datum, uključujući emisije posle ponoći. Program i dalje prepoznaje termine u imenima fajlova i foldera u šemi. Pri prvom povezivanju unesi privatnu iCal adresu u Podešavanja → Opšte i sačuvaj. Klikni Uvoz iz Google kalendara pored datuma da odmah učitaš termine za taj dan.",
            "Kalendar se otvara levo od programske šeme. Vreme i naziv imaju odvojene kolone. U koloni Izbor za termin proveri ili promeni izvor. Za pojedinačni snimak koristi dugme s notom (Izaberi audio fajl). Označi termine, pa klikni Dodaj označene termine. Izbor važi za izabrani datum. Uvoz preskače zauzete početke. Termini posle ponoći nude se uz prethodno veče: emisija od 6. 9. u 00:00 je u uvozu za 5. 9.",
            "Uvoz iz Google kalendara može predložiti folder Dark Metal za termin Dark & Heavy Metal, čak i uz sitne greške u kucanju ili drugačiji redosled reči. Tačan naziv ima prednost. Kad su predlozi jednako dobri, izaberi folder ručno u pregledu uvoza.",
            "Pored emisije u Sastavi dan izaberi Jingl emisije. Ručni izbor se pamti za taj termin, a buduće epizode iste serije ga dobijaju kao predlog. Uvek možeš da promeniš izbor za pojedinačni termin.",
            "Za album ili koncert iz foldera uključi Pusti celo. Vesti i hit koji dospeju tokom tog sadržaja čekaju kraj. Kad čekaju oba, idu prvo vesti pa hit.",
            "Za emisiju posle ponoći u Sastavi dan izaberi datum prethodne večeri. Klikni + Dodaj folder ili emisiju, izaberi snimak i u polje za početak upiši 00:04. Vremena pre početka programa (08:59:45) pripadaju narednom kalendarskom jutru. Ako je emisija u folderu, uključi Pusti celo. Emisija čeka da se prethodna završi i ide cela.",
            "Ako je program već pokrenut, otvori Sastavi dan i u Vreme noćne emisije upiši 00:04. Klikni Dodaj noćnu emisiju i izaberi snimak. Emisija ide posle poslednje stavke u aktivnoj šemi, pa prikazani početak može biti kasniji od upisanog vremena. Ako je ponoć tek prošla, a program još svira, možeš da upišeš i 00:00: emisija ide odmah posle poslednje stavke.",
            "U delu Podesi vesti izaberi snimak za taj dan. Vesti idu četiri puta dnevno, a ti biraš kada kreću: od 9h pre hita dana (9, 11, 13 i 15h, tada idu vesti pa hit, a u 9h špica, vesti, jingl, hit) ili od 10h (10, 12, 14 i 16h). Upisuju se za svaki datum posebno.",
            "U Sastavi dan klikni Ručno dodaj pesme pored upozorenja. U programskoj šemi dugme Dodaj pesme iz prikazuje ime foldera tog bloka. Za drugi izvor klikni Izaberi drugi folder. Označi pesme levo, proveri zbir trajanja i klikni Ubaci označene pesme ovde. Izabrane pesme moraju da stanu pre sledećeg termina.",
            "Semafor na vrhu: zeleno znači da je sve spremno, a žuto nabraja šta treba srediti, svaku stvar u svom redu. Napomena (hit ide posle emisije, emisija kreće malo kasnije) ima svoje OK koje je sklanja. Kod „Fali pesama“ OK je sivo: red nestaje sam kad dopuniš. Kad nestanu svi redovi, semafor pozeleni. Upozorenja su samo ovde, ne i u U etru.",
            "U meniju idu redom kako se radi: Sastavi dan, Jinglovi, pa U etru. „Otvori“ kod oznaka jinglova vodi na Jinglove, a „← Nazad na Sastavi dan“ vraća tamo gde si bio.",
            "Vreme može da stoji u imenu foldera ili fajla: „20.00 Koncertacija“, „9:05 Alternative“ ili „23h Laku noć“. Program ga upiše sam. Folder sa datumom („14-11-2026 20.00 Koncertacija“) ide samo tog dana.",
            "Ako je u korenu foldera sa šemom jedan mp3 bez vremena u imenu, on je hit dana. Folder ili fajl se dodaje i prevlačenjem iz Explorer-a na Sastavi dan.",
            "Pored svakog foldera bez vremena su polja za početak i kraj (--:-- – --:--). Upiši početak (09:00), po želji i kraj (11:00), i folder postaje blok. Vreme je okvirno i ravna se po hitu dana: 09:00 – 11:00 znači od hita u 08:59:45 do hita u 10:59:45. Govorne i snimljene emisije (jedan fajl u folderu šeme) imaju svoj spisak sa istim poljem: upiši vreme i emisija ide cela, oko tog vremena, bez jinglova i bez hita preko nje; upisano vreme program zapamti za sledeći put.",
            "Blok traje 2 sata od početka (jedan termin između dva hita), osim ako mu ne upišeš drugi kraj. Plejlista bez vremena je takođe jedan segment: ide do sledećeg hita, pa kreće sledeća plejlista. Program gleda minutažu svih pesama u folderu i sam računa koje da izostavi da bi termin bio pogođen, a redosled ostalih ne menja. Zato u folder stavi bar dve ili tri pesme viška. U danu po satima svaki red ima ime, početak i kraj.",
            "Kad emisija upadne usred segmenta (na primer razgovor u 18:00), segment se tu završava; posle emisije kreće sledeći segment, a ne ostatak prekinutog.",
            "Dan po satima: svaki blok, hit i emisija su jedan red. Klik na red pokazuje pesme i jinglove u njemu i pesme koje ne staju. Višak nije greška, semafor zbog njega ostaje zelen.",
            "U delu Napredno su špica za početak i špica za kraj, folderi i odstupanje. Špice biraš ti, jednom, a program ih pamti. Dan počinje u 08:59:45 špicom, pa idu jingl za hit dana, hit dana, jingl i zatim pesme. Te jinglove program bira sam, svaki dan druge. Špica za kraj nije obavezna: ide poslednja, posle poslednje pesme, a ako pesama zafali, pusti se tako da se završi u ponoć.",
            "Program iz jednog bloka ne uzima za drugi. Unutar bloka sme da pomeri pesme pred kraj, da ne štrče. Ako pesama zafali, kaže koliko, a ti ih dodaš.",
            "U raspored ide sve što ima svoje vreme. Folder sa pesmama je blok: unutra idu jinglovi, a hit dana ga prekine u svom terminu i blok nastavi. Gotov fajl se ne dira. Ako blok ne stane do sledećeg, program kaže koje pesme je izostavio.",
            "U etru u temama Classic, Graphite i Studio daje celu širinu programskoj šemi. U temi Console desno je Sledi, a dole Mikser emitovanja. Zadata vremena izdvaja zakazane stavke. Klik na naslov Mikser emitovanja oslobađa dodatni prostor za šemu ili vraća mikser.",
            "Podaci kanala su u Podešavanja → Emitovanje. Dugme Prikaži otkriva lozinku.",
            "„Složi iznova“ briše ručne izmene u listi i slaže dan iz foldera iznova, a muzika na disku ostaje.",
            "„Isprazni dan“ briše sve iz dana (emisije, plejliste i hit) i ostavlja prazan spisak, pa sastavljaš iznova. Muzika na disku ostaje.",
            "Na ekranu U etru vidiš svaku stavku sa vremenom, a kod hita i emisija odstupanje od zadatog vremena. Stavke se pomeraju levim dugmetom miša, prevlačenjem. Desni klik nudi preslušavanje, brisanje i dodavanje jingla ili pesme. To radi i dok dan traje, za sve što još nije puštano.",
            "Pregled U etru prikazuje šta svira, šta sledi i koliko je ostalo. Klikni „Podesi adresu“ i unesi direktnu adresu preko koje slušaoci dobijaju zvuk. Dok je ekran otvoren i veza sa serverom radi, Bronxamp uzorkuje tu adresu približno svakih 30 sekundi. „Proveri zvuk“ radi na zahtev, a vreme uz rezultat pokazuje kada je uzorak proveren.",
            "„Pokreni dan“ prvo proverava fajlove. Ako neki fajl nedostaje ili ne može da se otvori, dan ostaje zaustavljen, a problem se označi u Sastavi dan. Klikni na označeni fajl da vidiš stavku, zameni je ili ukloni, pa ponovi proveru dugmetom „Proveri fajlove“.",
            "Kad provera prođe, „Pokreni dan“ čeka zakazani početak (na primer 08:59:45). Dok čeka, gornja traka odbrojava do sledeće stavke. Ako je vreme početka već prošlo, dan kreće od stavke koja treba da svira po satu.",
            "Dok dan svira, gornja traka odbrojava do očekivanog početka sledećeg zakazanog bloka. Ako trenutna stavka traje duže od procene, traka prikazuje da blok čeka njen kraj.",
            "Dok dan svira, dole levo piše koji segment ide, koliko još traje i do kada. Hit dana i vesti ne prekidaju segment. Dole desno je sledeća zakazana stavka, na primer „Vesti u 13:00 · za 0:30:26“.",
            "Izmeri kašnjenje na ekranu U etru kaže za koliko sekundi slušalac čuje ono što ide iz studija. Uključi emitovanje, pusti muziku i sačekaj oko 75 sekundi. U emitovanje se ništa ne dodaje: program poredi ono što šalje sa onim što čuje na adresi za slušanje. Plejer na sajtu može da doda još koju sekundu.",
            "U etru ima jedan red za vezu sa serverom i zvuk kod slušaoca. Klikni Proveri zvuk za novu proveru, a za vreme poslednje provere zadrži miš nad rezultatom. Meni ⋯ pored Pokreni dan ili Zaustavi sadrži dodavanje muzike i Obriši sve.",
            "Izveštaj → Dnevnik rada u levom meniju prikazuje šta je program radio i svaku grešku, crvenim slovima. Otvara ga i dugme Dnevnik rada na ekranu U etru. Crveni broj pored stavke pokazuje koliko ima novih grešaka, a nestaje kad ih pogledaš. U skupljenom meniju umesto broja stoji crvena tačka.",
            "Dnevnik rada se čuva na računaru 30 dana, pa ga vidiš i posle ponovnog pokretanja programa. Dan biraš gore levo. Samo greške sklanja ostale zapise. Uključi Detaljno da vidiš puštene pesme, uspešna slanja naslova, preskočene stavke i pokušaje povezivanja. Zabeleži trenutak upisuje oznaku sa vremenom. Kopiraj poslednjih 10 minuta kopira sve zapise iz tog perioda, a za ranije dane Kopiraj prikazano kopira ono što je na ekranu.",
            "Blok hita kreće 15 sekundi pre termina (10:59:45 za 11h), kao i špica u 08:59:45. Pred hit Bronxamp može da presloži neiskorišćene pesme iz istog foldera običnog muzičkog bloka. Ako ništa ne staje, upozorenje Fali pesama vodi do ručne dopune. Emisije uz Pusti celo zadržavaju redosled.",
            "Hit dana se drži sata na nekoliko sekundi. Blok i emisija kreću okvirno u svoje vreme (do pola minuta), a upisani na termin hita kreću odmah posle hita; ništa se ne seče. Odmah posle hita kreću bez ikakvog dodavanja, koliko god hit trajao. Poslednje pesme dana smeju da odu malo posle ponoći.",
            "Stavka sa zadatim vremenom čeka kraj pesme koja svira. Ako dan kasni, program preskače pesme i jinglove pre nje, a to upisuje u dnevnik.",
            "Ako program pukne dok dan traje, sam se ponovo pokrene i nastavi od mesta na kome treba da bude po satu. U dnevniku rada ostaje greška o tome. Zato u Upravitelju zadataka tokom dana vidiš dva Bronxampa: drugi je čuvar, bez prozora i zvuka. Kad sam zatvoriš program ili zaustaviš dan, ne pokreće se ponovo.",
            "Ako se računar restartuje, otvori Bronxamp. Dan se sam nastavlja po satu. Ako si kliknuo Prekini emitovanje, strim ostaje ugašen i kad se podešavanja vrate iz rezervne kopije.",
            "Jinglovi: program sam podeli fajlove po imenu, a ti to proveriš i ispraviš. Nasumične ubacuje sam, na svake tri pesme, a samo izuzetno na dve. Nikad ne dodaje jingl mimo toga, i nijedan se u toku dana ne ponavlja. Oznaka „Ručno“ znači da ih program nikad ne pušta sam.",
            "Stvarno emitovane stavke vidiš u Emitovano, po danima. Nova puštanja iz šeme ulaze i u Statistika → Najslušanije, uključujući fajlove ubačene direktno sa diska. Raniji tekstualni dnevnici ostaju dostupni u folderu emitovano.",
        ]),
        ("Emitovanje",
        [
            "Dugme „Uključi emitovanje“ u traci statusa šalje glavni miks na izabrani kanal.",
            "Isto radi i dugme U ETRU u levom uglu gornje trake, u svakoj temi. Sivo znači da je emitovanje ugašeno, žuto da se program povezuje, a zeleno da je povezan na server. Klik dok je emitovanje uključeno odmah ga gasi, bez pitanja. Na kraju dana ne moraš da ga gasiš, program to uradi sam.",
            "Zelena tačka i „Povezan na server“ potvrđuju vezu enkodera. Da proveriš da li se zvuk stvarno čuje, u U etru pogledaj „Zvuk na adresi slušaoca“ i vreme poslednje provere.",
            "Kad klikneš „Pokreni dan“, a emitovanje je isključeno, program pita da li da ga uključi i na koji kanal. Ako je dan za sutra, emitovanje se uključuje samo kad dan krene.",
            "Ako veza ne radi duže od 10 sekundi, a Bronxamp nije ispred ostalih prozora, stiže Windows obaveštenje. Stiže i kad se veza vrati. Windows ga ne prikazuje dok je uključeno „Ne uznemiravaj“.",
            "Kad program u danu čeka zadati termin, a do sledeće stavke ima najviše 60 sekundi, veza ostaje otvorena i slušaoci čuju kratku tišinu. Kod duže pauze veza se prekida dok muzika ne krene, pa na serveru može da preuzme Auto DJ.",
            "Ako veza pukne, program piše „Veza pukla — vraćam se…“ i sam pokušava ponovo, bez tvog klika.",
            "Kad predješ mišem preko trake, vidiš adresu servera, a i razlog ako nešto nije u redu.",
            "Bronxamp šalje izvođača i naslov kada pesma krene, uključujući ručni izbor i dugme Sledeća. Kada će se naziv pojaviti kod slušaoca zavisi od servisa.",
            "U Podešavanja → Emitovanje klikni „Dodaj kanal“ i unesi podatke spoljnog enkodera koje daje servis. U polje „Adresa za slušanje“ unesi direktnu adresu strima za slušaoce. Možeš sačuvati više kanala. Izaberi koji koristiš i klikni „Sačuvaj“ ili „OK“. Naziv aktivnog kanala vidiš u traci statusa.",
            "„Pošalji test ton“ šalje 30 sekundi tihog tona na izabrani server. Pusti ga kad je plejer zaustavljen i emitovanje isključeno. Slušaoci priključeni na taj kanal mogu da ga čuju.",
            "„Test veze“ kratko proverava prijavu enkodera. „Provera zvuka kod slušaoca“ proverava signal na adresi za slušanje i javlja da li ima zvuka, tišine ili adresa ne vraća audio.",
            "Isto dugme prekida slanje: tada piše „Prekini emitovanje“.",
            "Dok dan traje ili je emitovanje uključeno, X sakrije prozor u ikonice pored sata, a program nastavlja da radi. Klikni na ikonicu Bronxampa da vratiš prozor. Okvir ikonice pokazuje vezu: zelen je povezan, žut se povezuje, crven znači da je veza pukla, siv čeka muziku, a bez okvira je emitovanje isključeno. Kad staneš mišem na ikonicu, piše šta svira i stanje emitovanja. Ako je ne vidiš, otvori skrivene ikonice pored sata. Za izlaz zaustavi dan i prekini emitovanje, pa klikni X.",
            "Bronxamp obično prekida vezu kad se završi reprodukcija posle ponoći. Kad šema ima noćnu emisiju, emitovanje ostaje uključeno tokom čekanja njenog početka i do njenog kraja. Kad Bronxamp završi program, na serveru može da preuzme Auto DJ, ako je podešen.",
            "Lozinka kanala je šifrovana za tvoj Windows nalog i ne vidi se u fajlovima programa.",
        ]),
        ("Rešavanje problema",
        [
            "Google kalendar se ne učitava. U Podešavanja → Opšte proveri privatnu iCal adresu, klikni Test veze i sačuvaj. Zatim proveri datum pored dugmeta Uvoz iz Google kalendara. Ako se naziv ne poklapa sa folderom, ručno izaberi izvor u pregledu uvoza.",
            "Ne čujem slušalice ili preslušavanje ide na zvučnike. U Podešavanja → Zvuk izaberi zaseban izlaz za preslušavanje, pa proveri na koju su fizičku utičnicu povezane slušalice. Dugme za preslušavanje u Izvorima ostavlja glavni izlaz da svira.",
            "Nema zvuka na zvučnicima. Proveri glavni izlaz u Podešavanja → Zvuk, jačinu plejera i da li je pesma pauzirana. Ako čuješ samo na slušalicama, proveri koji je uređaj izabran za glavni izlaz.",
            "Fali muzike u šemi. Klikni Ručno dodaj pesme pored upozorenja, označi pesme iz foldera bloka ili klikni Izaberi drugi folder. Zatim klikni Ubaci označene pesme ovde.",
            "Vesti ili hit kasne. Ako album, koncert ili emisija ide u celosti, čekaju kraj. Kad čekaju oba, prvo idu vesti. Zakazane sate vesti proveri pod Podesi vesti za izabrani datum.",
            "Strim nema zvuk. U Podešavanja → Emitovanje upotrebi Test veze, pa proveri javnu adresu strima opcijom za proveru zvuka kod slušaoca. Veza sa serverom i zvuk na adresi slušaoca proveravaju se odvojeno.",
            "Nestali su folderi ili su podešavanja prazna. Proveri da li si otvorio Bronxamp Proba ili redovan Bronxamp. Oni koriste odvojene profile. Ako je folder na spoljašnjem disku, proveri da li je disk povezan.",
        ]),
        ("Prvi koraci",
        [
            "U Biblioteci koristi dugmad na vrhu. Klikni „+ Dodaj album“ i izaberi folder sa muzikom ili „+ Dodaj pesme“ i izaberi jednu ili više pesama.",
            "Muzika može i da se prevuče iz Explorer-a u prozor plejera.",
            "Dodato odmah ide u red. Ako je red bio prazan, a dodat je ceo album, album kreće da svira.",
            "Folder koji dodaš postaje folder biblioteke: plejer ga prati, pa se nove pesme same pojavljuju.",
            "Fajlovi se nikad ne menjaju i ne brišu. Plejer ih samo čita.",
        ]),
        ("Podešavanja",
        [
            "Otvori Podešavanja → Opšte → Tema aplikacije. Izbor Classic, Graphite, Studio ili Console odmah menja izgled celog Bronxampa dok muzika svira. Klikni Sačuvaj ili OK da zadržiš izbor. Otkaži ili zatvori Podešavanja da vratiš poslednju sačuvanu temu.",
            "Svaka tema ima svoju gornju traku. Classic ima poznatu tamnu pozadinu, boju omota i naslov u sredini talasa. Graphite liči na prednju ploču uređaja, sa jantarnim ekranima. Studio ima plavo-crne panele, sat sa sekundama i veliko odbrojavanje do kraja pesme. Console ima tamne panele sa narandžastim detaljima, veliki sat, spisak Sledi i Mikser emitovanja sa mikrofonom. Magnetofon je od drveta i metala: dva koluta trake se okreću dok svira (levi se prazni, desni puni, pa se vidi koliko je pesme ostalo), dve VU igle prate zvuk, a crvena lampa U ETRU svetli dok si na serveru; klik na nju uključuje i gasi emitovanje. Na užem prozoru se VU igle sklanjaju. Tema važi u bočnom meniju, U etru, Sastavi dan, Biblioteci i Podešavanjima.",
            "Otvori Podešavanja preko zupčanika levo dole. „Sačuvaj“ primenjuje izmene i ostavlja prozor otvoren. „OK“ sačuva i zatvori, a „Otkaži“ zatvara bez čuvanja izmena od poslednjeg čuvanja.",
            "Jezik: srpski ili engleski. Menja se odmah, bez pokretanja programa iznova.",
            "Folderi sa muzikom: „Dodaj folder“ i „Ukloni“; fajlovi na disku ostaju. „Skeniraj ponovo“ ponovo čita sve, a „Vrati uklonjeno“ vraća albume i pesme koje si sklonio iz biblioteke.",
            "Prelaz između pesama: od 0 do 12 sekundi. „Prelaz i kad svira album“ uključuje prelaz i unutar albuma; bez toga album ide bez prekida, kao na ploči. „Prelaz i dok svira dan“ važi za složen dan, od sledećeg slaganja: preklapaju se samo dve pesme zaredom, a jinglovi, hit dana, vesti i emisije ne. Bez te kvačice dan ide bez prelaza.",
            "Emisije: koliko nedelja unazad program upozorava da je pesma već bila u istoj emisiji. Podrazumevano je 8 nedelja.",
            "Zvuk: izlazni uređaj i uređaj za slušalice, na kome ide preslušavanje.",
            "Limiter: vrhovi iznad −1,5 dB se prigušuju, pa glasna pesma i jingl ne mogu da klipuju strim. Ne menja dužinu pesme, a uključuje se i isključuje odmah, bez pokretanja iznova.",
            "Normalizacija glasnoće približava izmerene pesme cilju, podrazumevano −14 LUFS. Prag od 1 dB ostavlja pesme koje su već blizu cilja na postojećoj glasnoći. Cilj i prag mogu da se promene.",
            "Glasnoća se uzima iz ReplayGain taga ako ga fajl ima, a ako ga nema program pesmu izmeri. Merenje ide u pozadini, i dok muzika svira, pa plejer ne staje.",
            "„Izmeri pesme i jinglove“ ponovo meri celu biblioteku, jinglove i pesme složenog dana, i pokazuje progres i brojač. Normalizacija menja samo jačinu, nikad dužinu pesme, pa raspored dana ostaje tačan.",
            "Za Icecast izaberi SOURCE ili PUT prema uputstvu servisa i unesi adresu servera, port, mount, korisnika i lozinku izvora. Za SHOUTcast koristi adresu, port i lozinku, a ID strima i korisnika popuni samo ako ih servis daje. Za slanje zvuka koristi TCP ulaz bez obaveznog TLS-a. Adresa za slušanje može da koristi HTTP ili HTTPS.",
        ]),
        ("Biblioteka",
        [
            "Albumi se mogu gledati na četiri načina: Omoti, Lista, A-Š i Godina. Izbor je gore desno.",
            "Izvođači, Nedavno, Omiljeno i Emisije su pilule iznad Biblioteke.",
            "Klik na album ga pušta od prve pesme.",
            "„Dodaj u omiljeno“ u desnom kliku na album ili pesmu puni pilulu Omiljeno; isti meni nudi i „Ukloni iz omiljenog“.",
            "Kad miš stane na album ili pesmu, pojave se dugmad: pusti, pusti sledeće, dodaj u red, pesme albuma i ukloni. Isto je i na desni klik.",
            "Spisak pesama pokazuje izvođača, naslov i trajanje. Desni klik na zaglavlje spiska, ili dugme sa zupčanikom desno gore, bira šta se još vidi: album, godina, žanr, puštano, poslednji put, format, bitrate, frekvencija, veličina, folder... Nova kolona se pojavi na kraju.",
            "Kolona se pomera tako što njen naziv u zaglavlju prevučeš na drugo mesto, a širina se menja prevlačenjem ivice. Plejer pamti raspored.",
            "„Ukloni iz biblioteke“ sklanja album iz plejera, a „Ukloni iz spiska“ izabrane pesme (Ctrl+A bira sve, Delete uklanja). Fajlovi ostaju na disku, a sve se vraća u Podešavanjima, dugmetom „Vrati uklonjeno“.",
            "Ako pesme nema na disku, na primer kad je disk isključen, ona i njena istorija ostaju sačuvane dok se disk ne vrati.",
        ]),
        ("Pretraga",
        [
            "Polje za pretragu traži dok kucaš, po izvođaču, albumu, pesmi, godini i žanru. Ctrl+F te odmah vodi u polje, a Esc ga briše.",
            "Svaka reč može biti u drugom polju: „ekv 1983“ nalazi Ekatarinu Veliku iz 1983.",
            "Decenija se piše ovako: „metal 90-e“ traži metal od 1990. do 1999.",
            "Kvačice nisu potrebne, a ćirilica i latinica su isto.",
        ]),
        ("Puštanje",
        [
            "Gore su sat, U etru i Sledi, a dugmad i jačina su dole, ispod liste. Traka u polju U etru pokazuje napredak. Desni klik skače na to mesto u pesmi. Levi klik i prevlačenje rade isto, osim dok dan traje, da se pesma ne pomeri slučajno.",
            "Razmak pušta i pauzira, osim dok se kuca u nekom polju.",
            "„Nasumično“ pušta pesme nasumičnim redom. Uključeno dugme je narandžasto.",
            "„Ponavljanje“ se menja klikom: bez ponavljanja, ponovi sve, ponovi pesmu.",
            "Boja gornje trake se uzima sa omota pesme koja svira.",
        ]),
        ("Red i „Sledi“",
        [
            "Desni panel pokazuje šta sledi i koliko to ukupno traje.",
            "„Pusti sledeće“ stavlja pesmu odmah posle tekuće, a „Dodaj u red“ na kraj reda.",
            "Dupli klik na pesmu u redu je pušta.",
            "X na redu ili taster Delete uklanja pesmu, a „Isprazni“ ceo red.",
            "„Sačuvaj kao emisiju“ pravi emisiju od svega što je u redu.",
            "„KRAJ PLEJLISTE“ dole pokazuje u koliko sati se red završava i koliko je još ostalo, računajući i prelaze.",
            "Red je udubljen kao ležište, sa tankim linijama koje pokazuju mesta za pesme; kad prevlačiš muziku u prozor, ivica se oboji narandžasto — tu pesme upadaju.",
        ]),
        ("Emisije",
        [
            "Biblioteka, pa Emisije: „Nova emisija“ pravi emisiju sa imenom i bojom.",
            "Pesme se dodaju desnim klikom na album ili pesmu, pa „Dodaj u emisiju“.",
            "Redosled se menja prevlačenjem pesama u emisiji.",
            "„Pusti emisiju“ je pušta od početka. Ono što odsvira upisuje se u karticu „Istorija“.",
            "Ako je pesma već puštana u istoj emisiji, plejer upozorava. Period je u Podešavanjima, podrazumevano 8 nedelja.",
            "„Izmeni“ menja ime i boju, a „Obriši emisiju“ briše emisiju, ne i pesme.",
        ]),
        ("Zvuk i prelazi",
        [
            "U etru otvori Mikser emitovanja. Kanali Muzika, Mikrofon i Master imaju odvojene klizače jačine i stereo VU merače. Master utiče na ceo miks. Dugme sa zvučnikom utišava Muziku ili Master i ponovnim klikom vraća prethodnu jačinu. Klikni na naslov miksera da ga sklopiš i oslobodiš prostor za šemu. Mikser postoji samo u temi Console. U ostalim temama muzika ide punom jačinom, a mikrofon radi preko dugmeta pored U ETRU i tastera F9. Utišan kanal se ne pamti posle ponovnog pokretanja.",
            "Dugme sa mikrofonom stoji pored U ETRU u svakoj temi, a služi i taster F9. Klik na dugme uključuje mikrofon, a sledeći klik ga isključuje. F9 za par sekundi drži dok govoriš; za par minuta ga pritisni kratko i mikrofon ostaje uključen. Uključen mikrofon je crven i broji vreme, a posle 5 minuta trepće; program ga ne gasi sam.",
            "U etru, kraj liste pokazuje Segment (folder iz koga je stavka), Jačinu u dB (koliko je normalizacija menja), kad je poslednji put išla i kad se završava. Na užem prozoru se neke kolone sakriju. Kolonu pomeraš prevlačenjem naziva, a širinu povlačenjem njene ivice; program to pamti, u U etru i u programskoj šemi. Desni klik na zaglavlje otvara spisak kolona sa kvačicama (naslov uvek ostaje), a na dnu vraća podrazumevane.",
            "Isti meni otvara i dugme „Kolone“ pored „Pokreni dan“. U njemu su i brzi izbori „Samo osnovne kolone“ i „Sve kolone“, zatim „Sakrij odsvirano“ (odsvirane stavke se ne vide u listi, ali ostaju u danu) i „Zbijeni redovi“ (niži redovi, stane ih više).",
            "Jingl paleta je ispod liste u U etru: sedam dugmadi, tasteri F2 do F8. Klik ili taster pušta jingl preko muzike, a muzika se utiša; isti taster ili Esc ga zaustavlja. Prazno dugme (+ dodaj) bira jingl, a kvačica Uredi menja postojeći. Sakrij sklanja dugmad, tasteri i dalje rade.",
            "Dva računara. U Podešavanja → Telefoni upiši isti server, a za svaki računar njegov token. Na starom serveru koristi dva različita ključa registrovana pod različitim imenima. Ako oba koriste jedan token, druga prijava može da zameni prvu. Dok jedan emituje, na drugom možeš da pripremaš šemu. Za zamenu zaustavi emitovanje na prvom i uključi ga na drugom. Nadzor prelazi automatski. Dnevnik rada beleži pripravnost i preuzimanje. Ažuriraj oba računara i server za telefone da bi aktivno emitovanje zadržalo prednost i ako oba računara istovremeno traže nadzor. Dok oba emituju, ažurirani server zadržava prvi aktivan računar.",
            "Prekid emitovanja. Jedno obaveštenje na telefonu prikazuje stanje i upozorenja. Glas se čuje pri prekidu ako je zvuk obaveštenja uključen. Android javlja prekid posle 25 sekundi bez veze ako je strim prethodno bio povezan, čak i pri ručnom emitovanju. Kada se veza vrati, stiže obaveštenje. Prekini emitovanje ne pokreće alarm za prekid, a ni pauza i stop pri ručnom emitovanju, kad nema pokrenutog dana.",
            "Proba nadzora · 2 min. U Podešavanja → Telefoni uključi Šalji stanje na telefone i klikni Sačuvaj. Dok dan i emitovanje miruju, klikni Proba nadzora · 2 min. Svi povezani uređaji dobijaju simulaciju. Uključi Obaveštenja na telefonu za najavu minut ranije i poruku „Dan je krenuo“ na kraju odbrojavanja. Za proveru alarma pre probe označi Simuliraj neuspešan početak i sačekaj još 5 sekundi. Dok drugi računar emituje, uz uključena Obaveštenja na Androidu dodirni Proba prekida na telefonu · 2 min. Samo taj telefon simulira alarm, a stvarni prekid zaustavlja probu. Za glasovno upozorenje sa računara izaberi Simuliraj prekid strima umesto probe početka. Prekid počinje posle 15 sekundi. Uz uključen zvuk obaveštenja glas se čuje oko 40. sekunde, a veza se vraća oko 75. sekunde. Telefon sve prikazuje u jednom obaveštenju. Prekini probu zaustavlja simulaciju. Zatvaranje podešavanja je ne prekida. Proba ne menja šemu, ne pušta muziku i ne uključuje emitovanje.",
            "Telefoni: u Podešavanja → Telefoni uključi Šalji stanje na telefone, upiši adresu servera (https), token računara (daje ga onaj ko drži server) i naziv računara, pa sačuvaj. Klikni Pokreni dan za odbrojavanje na telefonu od trenutka zakazivanja. Računar šalje termin i ponovo se javlja minut pre početka. Uključi Obaveštenja na telefonu za najavu minut ranije i potvrdu kada program zasvira. Ako se računar ne javi 35 sekundi pre termina ili početak nije potvrđen 5 sekundi posle termina, stiže upozorenje. Poslednjih 10 sekundi vidiš završno odbrojavanje. Zvučni signali poslednjih 5 sekundi rade dok je aplikacija otvorena ako ih uključiš. Zaustavi prekida čekanje. Dugme Telefoni… pravi naloge (email, lozinka, uloga), pokazuje ko je prijavljen i izbacuje uređaje. Na Android telefonu instaliraj Bronxamp aplikaciju i prijavi se. Zeleno znači da je sve u redu, a crveno blinka kad računar ćuti, telefon nema vezu ili je pukla veza sa radio serverom. Dok dan čeka početak, telefon odbrojava do njega. Telefon samo gleda dok u prozoru Telefoni ne uključiš Dozvoli komande sa telefona; tada admin i urednik imaju Play, Pauza i Stop, uz potvrdu. Stop dok traje dan zaustavlja ceo dan i sa telefona se ne može ponovo pokrenuti. Nema preskakanja ni jačine. Server se postavlja po uputstvu u folderu Server. Na tuđem računaru ne mora ništa da se kuca: Uvezi iz fajla… čita tekst fajl sa adresom servera u jednom redu i tokenom u drugom, pa samo Sačuvaj i obriši fajl.",
            "Mikrofon ide samo u emitovanje, ne na zvučnike računara, pa ne može da zapišti. Da čuješ sebe, koristi monitor na slušalicama. Ako emitovanje nije uključeno, program odmah javi da te slušaoci ne čuju. Mikrofon biraš u Podešavanja → Zvuk. Dok je uključen klikom, muzika se vraća tek posle oko 2 sekunde tišine.",
            "Temu aplikacije menjaš dugmetom sa paletom dole desno, pored jačine zvuka. Uključen mikrofon i emitovanje ostaju kako jesu.",
            "U kanalu Mikrofon izaberi ulazni uređaj, pa klikni dugme MIC OFF. Kad postane narandžasto i na njemu piše MIC ON, mikrofon je uključen i govor ide uživo. Ponovni klik ga isključuje. Dok je uključen, crveno MIC ON stoji u vrhu prozora na svakom ekranu. Ako uređaja nema na listi, klikni Osveži mikrofone. Mikrofon je isključen svaki put kada pokreneš Bronxamp.",
            "Talkover automatski utišava muziku dok govoriš u mikrofon i postepeno vraća njenu jačinu kad prestaneš. Na kanalu Master možeš da uključiš Limiter, da zaštitiš završni miks od prevelikih vrhova. Talkover ne menja trajanje pesama ni satnicu.",
            "Monitor mikrofona šalje lokalni signal mikrofona na zaseban izlaz za slušalice. Izaberi ga u Podešavanja → Zvuk, pa klikni Uključi monitor. Isključi monitor prekida preslušavanje mikrofona. Mikrofon ide na izabrani strim kad je emitovanje uključeno, a na glavnom izlazu se čuje samo muzika. Za dobar monitoring koristi slušalice.",
            "Album ide bez prekida, kao na ploči: između pesama nema tišine ni skoka.",
            "Prelaz između pesama se podešava od 0 do 12 sekundi, u Podešavanjima. Za albume važi samo ako je uključeno „Prelaz i kad svira album“. Sastavljen dan ide bez prelaza, osim ako uključiš „Prelaz i dok svira dan“ i složiš dan ponovo. Tada se preklapaju samo dve pesme zaredom, a program to uračuna u satnicu, pa hit dana ostaje u svom terminu.",
            "Limiter (Podešavanja, Obrada zvuka): vrhovi iznad −1,5 dB se prigušuju, pa glasna pesma i jingl ne mogu da klipuju strim. Ne menja dužinu pesme i uključuje se odmah.",
            "Normalizacija glasnoće važi i za jinglove i pesme složenog dana, i kad nisu u biblioteci. Program ih izmeri sam, u pozadini, i pamti merenje dok se fajl ne promeni. Tihi jingl koji ima jake vrhove pojačava samo koliko vrhovi dozvole. Snimljene emisije i vesti koje nisu u biblioteci zadržavaju svoju glasnoću. Trajanje i satnica ostaju isti.",
            "Kad je normalizacija uključena, nove pesme i jinglove program izmeri sam u pozadini; „Izmeri pesme i jinglove“ meri sve ponovo, sa progresom i brojačem.",
            "Izlaz zvuka se bira u Podešavanjima.",
            "Preslušavanje: u Podešavanjima izaberi drugi uređaj kod „Slušalice“, pa na desni klik na pesmu izaberi „Preslušaj na slušalicama“. Glavni izlaz svira dalje, a „Zaustavi“ prekida preslušavanje.",
        ]),
        ("Podkasti",
        [
            "Muzika → Podkasti u levom meniju. Klikni „+ Dodaj podkast“, nalepi RSS adresu, pa „Proveri“ i „Dodaj“. Program ne donosi nijedan podkast sam. ✕ pored imena uklanja podkast sa spiska.",
            "Spisak se čita sa interneta kad otvoriš stranu (ne češće od 15 minuta) ili na „Osveži“, a ranije pročitan se vidi i bez interneta. Epizode se menjaju na servisu na kome je podkast, ne u programu.",
            "▶ pušta epizodu samo za tebe, nikad u etar: na slušalice ako ih imaš izabrane, a inače tek kad ništa ne svira. Pri dnu prozora se tada vidi traka sa vremenom: −30 s, pauza, +30 s, klizač i „Zaustavi“.",
            "Nazive epizoda iste emisije program piše na jedan način: „Ime emisije #001 – Naslov“, i kad su na servisu otkucani različito. Brojevi ostaju upisani; ako ih većina epizoda nema, idu po datumu. Kad izabereš emisiju, poređane su od najvećeg broja. Na servisu se ništa ne menja.",
            "„U program“: upiši dan i vreme, pa „Skini i dodaj“. Epizoda se prvo skine na računar, pa ide kao snimljena emisija i ne zavisi od interneta. Dok dan ide u etar ili čeka početak, šema se ne menja: zaustavi dan, dodaj epizodu i pokreni ga ponovo. Iz šeme je uklanjaš kao svaku emisiju.",
            "Dugme „Prikaz“ bira koje se emisije vide (isključena nestaje i iz dugmadi i iz „Sve“), da li uz epizodu piše opis, datum i trajanje, i „Samo skinute“. Program to pamti.",
        ]),
        ("Statistika",
        [
            "„Najslušanije“ pokazuje šta je najviše puštano ove nedelje ili ovog meseca.",
            "„Nije puštano godinu dana“ podseća na muziku koja je stala u zapećak.",
        ]),
        ("Windows",
        [
            "Medijski tasteri na tastaturi rade i kad plejer nije izabran.",
            "Windows prikazuje pesmu i kontrole na zaključanom ekranu i u prozoru za jačinu.",
            "Na sličici plejera na taskbaru su dugmad za prethodnu pesmu, puštanje i sledeću pesmu.",
            "Desni klik na ikonicu na taskbaru nudi nedavne albume.",
            "Klik na broj verzije levo dole otvara „Šta je novo“: šta je u kojoj verziji dodato i popravljeno. Znak + stoji ispred novog, a − ispred ispravke.",
        ]),
        ("Tasteri",
        [
            "F1 - ova pomoć",
            "Razmak - pusti ili pauziraj",
            "F9 - mikrofon: drži dok govoriš, ili pritisni kratko da ostane uključen",
            "F2 do F8 - jingl sa palete; Esc ga zaustavlja",
            "Ctrl+F - idi u pretragu",
            "Esc - obriši pretragu, zatvori prozor",
            "Enter - pusti izabranu pesmu",
            "Ctrl+A - izaberi sve pesme u spisku",
            "Delete - ukloni izabrano iz spiska, reda ili emisije",
            "U etru: Ctrl+A bira ceo dan, Delete briše izabrano, a desni klik i dugme „Obriši sve“ brišu sve (dok dan traje, pesma koja svira i odsvirano ostaju).",
        ]),
    ];

    /// <summary>The help in the chosen language.</summary>
    public static (string Naslov, string[] Stavke)[] Teme => Rec.EngleskiJezik ? PomocEngleski.Teme : TemeSr;

    private readonly List<Button> _dugmad = [];
    private readonly TextBox _pretraga = new() { Name = "PretragaPomoci", Margin = new Thickness(10, 0, 8, 12), Padding = new Thickness(8, 6, 8, 6) };
    private int _aktivnaTema;
    private readonly StackPanel _tekst = new() { Margin = new Thickness(24, 20, 24, 20) };
    private readonly ScrollViewer _klizac = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

    public PomocProzor() : base(860)
    {
        var meni = new StackPanel { Margin = new Thickness(14, 16, 14, 14) };
        var naslov = Tekst("Pomoć", 19, bold: true);
        naslov.Margin = new Thickness(10, 0, 0, 12);
        meni.Children.Add(naslov);
        var oznakaPretrage = Tekst(Rec.T("Pretraži pomoć"), 13);
        oznakaPretrage.Margin = new Thickness(10, 0, 8, 5);
        meni.Children.Add(oznakaPretrage);
        _pretraga.Style = (Style)Application.Current.FindResource("PoljeZaUnos");
        System.Windows.Automation.AutomationProperties.SetName(_pretraga, Rec.T("Pretraži pomoć"));
        _pretraga.TextChanged += (_, _) => PrikaziRezultate();
        meni.Children.Add(_pretraga);
        PreviewKeyDown += NaPrecicuPomoci;
        for (int i = 0; i < Teme.Length; i++)
        {
            int tema = i;
            var dugme = new Button { Content = Teme[i].Naslov, Style = (Style)Application.Current.FindResource("StavkaMenija") };
            dugme.Click += (_, _) => Prikazi(tema);
            _dugmad.Add(dugme);
            meni.Children.Add(dugme);
        }

        var levo = new Border
        {
            Background = (Brush)Application.Current.FindResource("Pozadina"),
            Child = new ScrollViewer { Content = meni, VerticalScrollBarVisibility = ScrollBarVisibility.Auto },
        };

        _klizac.Content = _tekst;
        Grid.SetColumn(_klizac, 1);
        var zatvori = DugmeZatvori();
        Grid.SetColumn(zatvori, 1);

        var sve = new Grid { Height = Math.Clamp(SystemParameters.WorkArea.Height - 40, 300, 560) };
        sve.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(240) });
        sve.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        sve.Children.Add(levo);
        sve.Children.Add(_klizac);
        sve.Children.Add(zatvori);
        Content = sve;

        Prikazi(0);
    }

    private static readonly HashSet<string> CesteReci = new(StringComparer.Ordinal)
    {
        "a", "da", "i", "je", "kako", "mi", "ne", "se", "sta", "u", "za", "zasto",
        "can", "do", "does", "how", "in", "is", "my", "not", "the", "to", "why",
    };

    private static string[] ReciUpita(string tekst) => Regex.Matches(Pretraga.Skini(tekst), "[a-z0-9]+")
        .Select(m => m.Value).ToArray();

    public static IReadOnlyList<(int Tema, string Odlomak)> Pronadji(string upit)
    {
        var reci = ReciUpita(upit).Where(r => !CesteReci.Contains(r)).Distinct().ToList();
        if (reci.Count == 0) return [];
        string? fraza = reci.Count > 1 ? $" {string.Join(' ', reci)} " : null;
        var pogodci = new List<(int Tema, string Odlomak, int Ocena)>();

        for (int i = 0; i < Teme.Length; i++)
        {
            var (naslov, stavke) = Teme[i];
            int naslovOcena = Oceni(ReciUpita(naslov), reci, fraza) * 2;
            var najbolji = stavke.Select(tekst => (Tekst: tekst, Ocena: Oceni(ReciUpita(tekst), reci, fraza)))
                .OrderByDescending(r => r.Ocena).First();
            int ukupno = naslovOcena + najbolji.Ocena;
            if (ukupno > 0) pogodci.Add((i, najbolji.Tekst, ukupno));
        }
        return pogodci.OrderByDescending(p => p.Ocena).Take(8).Select(p => (p.Tema, p.Odlomak)).ToList();
    }

    private static int Oceni(string[] tekst, IReadOnlyList<string> upit, string? fraza)
    {
        int ocena = upit.Sum(trazeno => tekst.Contains(trazeno, StringComparer.Ordinal) ? 4
            : trazeno.Length >= 4 && tekst.Any(rec => rec.StartsWith(trazeno, StringComparison.Ordinal)) ? 2 : 0);
        return fraza != null && $" {string.Join(' ', tekst)} ".Contains(fraza, StringComparison.Ordinal) ? ocena + 8 : ocena;
    }

    private void NaPrecicuPomoci(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            _pretraga.Focus();
            _pretraga.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && _pretraga.Text.Length > 0)
        {
            _pretraga.Clear();
            e.Handled = true;
        }
    }

    private void PrikaziRezultate()
    {
        if (string.IsNullOrWhiteSpace(_pretraga.Text))
        {
            Prikazi(_aktivnaTema);
            return;
        }

        _tekst.Children.Clear();
        var naslov = Tekst(Rec.T("Rezultati pretrage pomoći"), 19, bold: true);
        naslov.Margin = new Thickness(0, 0, 32, 12);
        _tekst.Children.Add(naslov);
        var pogodci = Pronadji(_pretraga.Text);
        if (pogodci.Count == 0)
            _tekst.Children.Add(Tekst(Rec.T("Nema rezultata. Probaj kraći upit ili izaberi temu levo."), 14));
        foreach (var (tema, odlomak) in pogodci)
        {
            var dugme = new Button
            {
                Content = Teme[tema].Naslov,
                Style = (Style)Application.Current.FindResource("Dugme"),
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            dugme.Click += (_, _) => Prikazi(tema);
            _tekst.Children.Add(dugme);
            var opis = Tekst(odlomak, 14);
            opis.Margin = new Thickness(0, 5, 0, 13);
            _tekst.Children.Add(opis);
        }
        _klizac.ScrollToTop();
    }

    public void Prikazi(int tema)
    {
        _aktivnaTema = tema;
        if (_pretraga.Text.Length > 0) _pretraga.Clear();
        for (int i = 0; i < _dugmad.Count; i++)
        {
            if (i == tema) _dugmad[i].Background = (Brush)Application.Current.FindResource("Povrsina");
            else _dugmad[i].ClearValue(BackgroundProperty);
        }

        _tekst.Children.Clear();
        var naslov = Tekst(Teme[tema].Naslov, 19, bold: true);
        naslov.Margin = new Thickness(0, 0, 30, 14);
        _tekst.Children.Add(naslov);
        foreach (var stavka in Teme[tema].Stavke)
        {
            var red = Tekst("•  " + stavka, 14);
            red.Margin = new Thickness(0, 0, 0, 9);
            _tekst.Children.Add(red);
        }
        _klizac.ScrollToTop();
    }
}
