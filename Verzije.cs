using System.Reflection;

namespace Bronxamp;

public sealed record PromenaVerzije(string Srpski, string Engleski);

public sealed record Verzija(string Faza, string Datum, PromenaVerzije[] Nove, PromenaVerzije[] Dorade)
{
    /// <summary>Counted from the history, never written by hand. See <see cref="Verzije"/>.</summary>
    public string Broj { get; internal set; } = "";
    public string? ObjavljenaOznaka { get; init; }
    public int? PocetakRazvojneFaze { get; init; }
    public int RazvojnaFaza { get; internal set; }

    public IEnumerable<PromenaVerzije> Izmene => Nove.Concat(Dorade);

    public IEnumerable<string> Vrste
    {
        get
        {
            if (Nove.Length > 0) yield return "Novo";
            if (Dorade.Length > 0) yield return "Dorada";
        }
    }

    public string Oznaka => Faza.Length > 0 ? $"{Broj} {Faza}" : Broj;
}

/// <summary>
/// What the "Šta je novo" window shows, newest first. Current editions use 1.F.Y.Z.
/// F is the development phase. Y counts features and Z counts fixes across all phases.
/// Historic editions keep their published identifiers.
/// </summary>
public static class Verzije
{
    public static readonly Verzija[] Sve = Numerisi(
    [
        new("", "30. 12. 2026.",
        [
            new("Mali Windows Nadzor prekid veze javlja snimljenim glasom i ima probu prekida.",
                "The small Windows monitor announces a lost connection with the recorded voice and has an interruption test."),
        ],
        [
            new("Dodir na obaveštenje na telefonu ne otvara više primeraka aplikacije.",
                "Tapping a notification on the phone no longer opens several copies of the app."),
        ]),
        new("", "30. 12. 2026.", [],
        [
            new("Proba prekida na telefonu radi i kada drugi računar emituje.", "Test interruption on phone works while the other computer broadcasts."),
        ]),
        new("", "30. 12. 2026.",
        [
            new("Proba nadzora na telefonu sada simulira prekid i povratak strima uz glasovno upozorenje.", "The phone monitoring test now simulates stream loss and recovery with a voice alert."),
        ], []),
        new("", "30. 12. 2026.", [],
        [
            new("Android prikazuje stanje i upozorenja u jednom obaveštenju uz glas pri prekidu.", "Android uses one notification for status and alerts, with spoken interruption warnings."),
        ]),
        new("", "30. 12. 2026.", [],
        [
            new("Telefon razlikuje prekid ručnog emitovanja od namernog gašenja.", "The phone distinguishes an interrupted manual broadcast from an intentional stop."),
            new("Zakazivanje ne traži prednost na starom serveru. Brža predaja nadzora između dva računara sa zasebnim ključevima.", "Scheduling no longer claims busy status on legacy servers. Faster monitoring handover between computers with distinct keys."),
            new("Merenje kašnjenja oslobađa memoriju i pri grešci sa privremenim fajlom.", "Delay measurement releases resources even if temporary file creation fails."),
            new("Provera zvukova za odbrojavanje i prekid pri izradi APK-a.", "APK builds check the countdown and interruption recordings."),
        ]),
        new("", "30. 12. 2026.",
        [
            new("Telefon prekid veze javlja snimljenim glasom.",
                "The phone announces a lost connection with a recorded voice."),
        ], []),
        new("", "30. 12. 2026.",
        [
            new("U etru: „Izmeri kašnjenje“ kaže za koliko sekundi slušalac čuje ono što ide iz studija.",
                "On air: \"Measure delay\" tells how many seconds pass before a listener hears the desk."),
        ],
        [
            new("Dugme za mikrofon samo uključuje i isključuje na klik; držanje radi na F9.",
                "The microphone button just turns it on and off with a click; holding works on F9."),
            new("Mikrofon priključen na drugi (desni) ulaz zvučne kartice sada se čuje u emitovanju.",
                "A microphone plugged into the second (right) input of the sound card is now heard on air."),
            new("Kratak pritisak na F9 ostavlja mikrofon uključenim i kada se ulaz sporo otvara.",
                "A short press of F9 leaves the microphone on even when the input is slow to open."),
        ]),
        new("", "29. 12. 2026.", [],
        [
            new("Telefon: poslednji udarac muzike za odbrojavanje pada tačno na početak programa.",
                "Phone: the last strike of the countdown music lands exactly on the start of the programme."),
            new("Telefon: odjava sa servera.", "Phone: signing out."),
        ]),
        new("", "28. 12. 2026.",
        [
            new("U etru: dugme „Kolone“ pored „Pokreni dan“, sa brzim izborom „Samo osnovne“ i „Sve kolone“.",
                "On air: a \"Columns\" button next to \"Start the day\", with the quick choices \"basic\" and \"all columns\"."),
            new("U etru: „Sakrij odsvirano“ i „Zbijeni redovi“ u istom meniju.",
                "On air: \"Hide played\" and \"Compact rows\" in the same menu."),
            new("Podkasti: dugme „Prikaz“ bira koje emisije se vide, šta piše uz epizodu i samo skinute.",
                "Podcasts: a \"View\" button chooses which shows are listed, what shows next to an episode, and downloaded only."),
        ],
        [
            new("Desni klik na zaglavlje kolona sada stvarno otvara spisak kolona.",
                "Right click on a column header now really opens the list of columns."),
        ]),
        new("", "28. 12. 2026.",
        [
            new("Podkasti: nazivi epizoda iste emisije su ujednačeni („Ime #001 – Naslov“) i poređani po broju.",
                "Podcasts: episode titles of one show are written the same way (\"Show #001 – Title\") and listed by number."),
            new("Traka za slušanje epizode: vreme, −30 s, pauza, +30 s, klizač i Zaustavi.",
                "A bar for listening to an episode: time, −30 s, pause, +30 s, a slider and Stop."),
            new("Desni klik na zaglavlje u U etru i programskoj šemi bira koje se kolone vide.",
                "Right click the header on the On air page or in the programme schedule to choose which columns show."),
        ],
        [
            new("Instalacija koja traži administratorska prava više ne pokreće program kao administrator, pa ikonica opet otvara pokrenut program.",
                "Setup that asks for admin rights no longer starts the program as administrator, so its icon opens the running program again."),
            new("Epizoda sa interneta više ne ostaje da svira bez dugmeta za zaustavljanje.",
                "An episode from the internet no longer keeps playing with no button to stop it."),
            new("Podkasti: ista emisija napisana na više načina (kvačice, velika slova, zagrada) ima jedno dugme.",
                "Podcasts: one show written in several ways (accents, capitals, brackets) has one button."),
        ]),
        new("", "28. 12. 2026.",
        [
            new("Nova strana Podkasti: dodaj RSS adresu, slušaj epizode i ubaci ih u programsku šemu u vreme koje izabereš.",
                "New Podcasts page: add an RSS address, listen to episodes and put them in the schedule at a time you choose."),
        ], []),
        new("", "28. 12. 2026.",
        [
            new("U U etru i u programskoj šemi kolone se premeštaju prevlačenjem naziva. Desni klik na zaglavlje vraća podrazumevane.",
                "Columns on the On air page and in the programme schedule can be moved by dragging their names. Right click the header to restore the defaults."),
        ],
        [
            new("Širine i redosled tih kolona ostaju kako ih namestiš, i posle ponovnog pokretanja.",
                "Widths and order of those columns stay as you set them, also after a restart."),
        ]),
        new("", "26. 12. 2026.", [],
        [
            new("Kod naizmeničnog emitovanja sa dva računara nadzor prelazi na računar koji emituje. Otvaranje programa za pripremu više ne prekida aktivnu vezu.",
                "When two computers take turns broadcasting, monitoring follows the live computer. Opening the other computer for preparation leaves the active session in place."),
        ]),
        new("", "26. 12. 2026.",
        [
            new("Podešavanja → Telefoni imaju dvominutnu probu odbrojavanja i upozorenja bez puštanja zvuka.",
                "Settings → Phones now includes a two-minute countdown and alert test without audio playback."),
        ], []),
        new("", "26. 12. 2026.",
        [
            new("Telefon odbrojava od zakazivanja, najavljuje poslednji minut i potvrđuje početak kada zasvira program.",
                "The phone counts down from scheduling, announces the last minute and confirms the start when playback begins."),
        ],
        [
            new("Hit dana iz drugog foldera ostaje izabran posle ponovnog pokretanja.", "A hit from another folder stays selected after a restart."),
            new("Ručno dodate emisije ostaju uz odabrani programski dan.", "Manually added shows stay on the selected programme day."),
            new("Okvir upozorenja na Androidu koristi razmake sistemskih traka.", "The Android alert frame respects system bar insets."),
        ]),
        new("", "26. 12. 2026.",
        [
        ],
        [
            new("Posle ažuriranja ili ponovnog pokretanja ostaje sve što je spremljeno za dan: izabrani hit, isključene plejliste, dodate emisije i dan pokrenut za sutra, zajedno sa emitovanjem.",
                "After an update or a restart everything prepared for a day stays: the chosen hit, switched-off playlists, added shows and a day started for tomorrow, with its broadcast."),
        ]),
        new("", "26. 12. 2026.",
        [
            new("Aplikacija na telefonu pokazuje svoju verziju i šta je novo (dodir na verziju na dnu ekrana).",
                "The phone app shows its version and what is new (tap the version at the bottom of the screen)."),
        ],
        [
            new("Telefon više ne javlja problem posle pokretanja programa koji ne emituje: program se jednom javi i odjavi.",
                "The phone no longer reports a problem after the program is started without broadcasting: the program reports once and leaves."),
        ]),
        new("", "26. 12. 2026.",
        [
        ],
        [
            new("Telefoni se javljaju samo oko emitovanja: program se povezuje minut pre početka, a odjavljuje 30 s posle kraja; na telefonu tada piše NE EMITUJE, bez uzbune.",
                "Phones follow the broadcast only: the program connects a minute before it starts and leaves 30 s after it ends; the phone then says OFF AIR, with no alarm."),
        ]),
        new("", "25. 12. 2026.",
        [
            new("Android aplikacija odbrojava do početka programa; poslednji minut trepće, a poslednjih deset sekundi su velike cifre.",
                "The Android app counts down to the start of the programme; the last minute blinks and the last ten seconds are large digits."),
            new("Podešavanja → Telefon → Uvezi iz fajla…: adresa i token se popune sami, bez kucanja.",
                "Settings → Phone → Import from a file…: the address and token are filled in without typing."),
            new("U etru lista ima kolone Segment, Jačina dB, Puštano i Kraj.",
                "The On air list has Segment, Gain dB, Last played and End columns."),
            new("Nova tema Magnetofon: drvo i metal, dva koluta trake koja se okreću, dve VU igle i crvena lampa U ETRU.",
                "A new Magnetofon (tape recorder) theme: walnut and metal, two turning reels, two VU needles and a red ON AIR lamp."),
            new("Jingl paleta na F2 do F8: jingl ide preko muzike, koja se utiša.",
                "A jingle palette on F2 to F8: the jingle plays over the music, which is turned down."),
            new("Android aplikacija preko vašeg servera: prijava, šta svira, zeleno/crveno i obaveštenja; nalozi u programu; Play, Pauza i Stop ako ih uključite.",
                "An Android app through your own server: sign-in, what is playing, green/red and notifications; accounts in the program; Play, Pause and Stop if you turn them on."),
        ],
        [
            new("Vesti mogu ponovo da se sačuvaju: „Sačuvaj“ u prozoru Podesi vesti nije prolazilo.",
                "News can be saved again: Save in the Schedule news window did not work."),
            new("Telefoni imaju svoju karticu u Podešavanjima.",
                "Phone settings have their own Phones tab in Settings."),
            new("U temi Studio sekunde su ispisane kao sati i minuti, bez okruglog brojčanika.",
                "In the Studio theme the seconds are written like the hours and minutes, without the round dial."),
        ]),
        new("", "24. 12. 2026.",
        [
            new("U „Podesi vesti“ samo biraš: od 9h pre hita dana (9, 11, 13, 15) ili od 10h (10, 12, 14, 16). U 9h idu špica, vesti, pa hit.",
                "In Schedule news you just choose: from 9:00 before the hit of the day (9, 11, 13, 15) or from 10:00 (10, 12, 14, 16). At 9 the opening, the news, then the hit play."),
            new("Dugme za mikrofon pored U ETRU, u svakoj temi, i taster F9: drži dok govoriš, ili klikni kratko da ostane uključen. Uključen mikrofon broji vreme.",
                "A microphone button next to ON AIR in every theme, and the F9 key: hold while you speak, or click briefly to leave it on. An open microphone counts the time."),
            new("Dugme za temu dole desno: Classic, Graphite, Studio i Console jednim klikom, bez otvaranja Podešavanja.",
                "A theme button at the bottom right: Classic, Graphite, Studio and Console in one click, without opening Settings."),
            new("Špica za kraj dana: izabereš je jednom u delu Napredno i ona svakog dana ide poslednja. Nije obavezna.",
                "A closing for the day: choose it once under Advanced and it plays last every day. It is optional."),
            new("Faza 2: nova tema Console, pored tema Classic, Graphite i Studio. Ima tamne panele sa narandžastim detaljima, veliki sat, spisak Sledi i preglednu šemu na ekranu U etru. Sklopivi mikser prikazuje odvojene kanale muzike, mikrofona i mastera sa meračima nivoa.",
                "Phase 2: the new Console theme joins Classic, Graphite and Studio. It has dark panels with orange details, a large clock, the Next list and a clear On air schedule. The collapsible mixer provides separate music, microphone and master channels with level meters."),
            new("Izaberi mikrofon i uključi ga za govor uživo uz muziku. Talkover automatski utišava muziku tokom govora, a zatim vraća njen nivo. Limiter mastera može odmah da se uključi ili isključi. Mikrofon je isključen pri pokretanju programa.",
                "Choose a microphone and turn it on for live speech over music. Talkover automatically lowers the music during speech and restores its level afterwards. The master limiter can be switched on or off immediately. The microphone starts off when the application opens."),
            new("Dugme U ETRU je u levom uglu gornje trake u svakoj temi i pozeleni kad se program poveže na server. Klikom se emitovanje uključuje i gasi.",
                "The ON AIR button is in the left corner of the top bar in every theme and turns green once Bronxamp is connected to the server. Click it to start or stop broadcasting."),
        ],
        [
            new("Teme Classic, Graphite i Studio imaju svaka svoju, preglednu gornju traku. Naslov i vremena više ne stoje preko talasa, a u temi Studio hit dana se jasno razlikuje od jingla.",
                "Classic, Graphite and Studio each have their own clear top bar. The title and times no longer sit on top of the spectrum, and in Studio the hit of the day stands out from the jingles."),
            new("Mikrofon ide samo u emitovanje, a ne na zvučnike računara, pa ne može da zapišti. Bira se i u Podešavanja → Zvuk.",
                "The microphone goes only into the broadcast, not to this computer's speakers, so it cannot feed back. It can also be chosen in Settings → Audio."),
            new("Dugme U ETRU gasi emitovanje odmah, bez pitanja.",
                "The ON AIR button stops the broadcast at once, without asking."),
            new("Jinglove uz hit dana na početku dana program sada bira sam, svaki dan druge. Ti biraš samo špicu.",
                "The program now picks the jingles around the hit at the start of the day by itself, different ones every day. You only choose the opening."),
            new("Sastavi dan koristi ceo ekran: levo je šta ide danas, desno Pokreni dan i dan po satima. Polja i dugmad se jasno vide, prazna polja za početak dana imaju oznaku „Nije izabrano“, a prazne trake su sklonjene.",
                "Build the day uses the whole screen: what goes on today on the left, starting the day and the day by the hours on the right. Fields and buttons stand out, empty fields for the start of the day say \"Not chosen\", and empty strips are gone."),
        ]) { PocetakRazvojneFaze = 2 },
        new("", "21. 12. 2026.",
        [
            new("Classic, Graphite i Studio sada važe za ceo Bronxamp. Izaberi temu u Podešavanja → Opšte → Tema aplikacije i odmah je vidi dok muzika svira.",
                "Classic, Graphite and Studio now apply throughout Bronxamp. Choose a theme in Settings → General → App theme to preview it while music plays."),
        ],
        [
            new("Ručno ugašeno emitovanje ostaje ugašeno i kada se podešavanja vrate iz rezervne kopije.",
                "Broadcasting that you stopped manually stays off when settings are restored from a backup."),
        ]),
        new("", "21. 12. 2026.",
        [],
        [
            new("Dan koji si zaustavio ostaje zaustavljen i kad se njegov fajl ošteti. Ranije je rezervna kopija mogla da ga vrati kao dan koji traje, pa bi program sam krenuo.",
                "A day you stopped stays stopped even if its file is damaged. Before, the backup could bring it back as a running day, and the program would start by itself."),
            new("Ako nestanak struje prekine čuvanje baš kad se fajl menja, podešavanja i dan se vraćaju iz kopije pored njega, a ne nestaju.",
                "If a power cut interrupts saving just as the file is being swapped, the settings and the day are restored from the copy beside it instead of disappearing."),
            new("Dnevnik rada pokazuje i broji sve greške dana, i kad zapisa ima više od 5.000.",
                "The activity log shows and counts every error of the day, also when there are more than 5,000 entries."),
            new("Uključivanje emitovanja više ne zaustavlja prozor dok server odgovara. Veza se otvara u pozadini, a traka dole pokazuje kako ide.",
                "Turning broadcasting on no longer freezes the window while the server answers. The connection opens in the background and the bar at the bottom shows how it goes."),
            new("Kad ugasiš pa ponovo uključiš emitovanje, program više ne čeka pauzu zaostalu od ranijeg neuspelog pokušaja.",
                "When you turn broadcasting off and on again, the program no longer waits out a pause left from an earlier failed attempt."),
            new("Kad server ne odgovara, program pokušava ponovo najkasnije na 15 sekundi umesto na 30.",
                "When the server does not answer, the program tries again at least every 15 seconds instead of every 30."),
        ]),
        new("", "20. 12. 2026.",
        [
            new("Ako program pukne dok dan traje, sam se ponovo pokrene i nastavi po satu, a greška ostaje u dnevniku rada. Kad ga sam zatvoriš ili zaustaviš dan, ne pokreće se ponovo.",
                "If the program crashes while a day is running, it starts again by itself and continues by the clock, and the error stays in the activity log. When you close it or stop the day yourself, it does not start again."),
        ],
        [
            new("Nestanak struje više ne može da obriše podešavanja ni da zaustavi nastavak dana. Ako se fajl ošteti, program ga sam vrati iz rezervne kopije i to upiše u dnevnik rada.",
                "A power cut can no longer wipe the settings or stop the day from carrying on. If a file is damaged, the program restores it from a backup by itself and notes it in the activity log."),
            new("Kad se Windows ugasi ili restartuje usred dana, dan više ne ostaje zaustavljen. Otvori Bronxamp i program se nastavlja po satu.",
                "When Windows shuts down or restarts in the middle of a day, the day is no longer left stopped. Open Bronxamp and the programme continues by the clock."),
        ]),
        new("", "20. 12. 2026.",
        [
            new("Dnevnik rada je stavka u levom meniju. Greške su crvene i uvek se vide, a crveni broj pored stavke pokazuje koliko ima novih. Zapisi se čuvaju 30 dana, po danima, i ostaju posle ponovnog pokretanja.",
                "The activity log is an entry in the left menu. Errors are red and always visible, and a red number next to the entry counts the new ones. Entries are kept for 30 days, by day, and survive a restart."),
        ],
        [
            new("Kratka pauza pred zadati termin više ne prekida vezu sa serverom. Ako do sledeće stavke ima najviše 60 sekundi, veza ostaje otvorena i slušaoci čuju tišinu. Kod duže pauze veza se prekida kao i ranije.",
                "A short pause before a fixed time no longer drops the server connection. When the next item is at most 60 seconds away, the connection stays open and listeners hear silence. In a longer pause it closes as before."),
        ]),
        new("", "19. 12. 2026.",
        [
            new("Prelaz između pesama može da radi i dok svira složen dan: Podešavanja, „Prelaz i dok svira dan“. Preklapaju se samo dve pesme zaredom, a jinglovi, hit dana, vesti i emisije ne. Program prelaze uračuna u satnicu. Važi od sledećeg slaganja dana.",
                "The crossfade between songs can now work while a built day plays: Settings, \"Crossfade while the day plays too\". Only two songs in a row overlap, never jingles, the hit of the day, news or shows. The schedule takes the crossfades into account. It applies from the next time the day is built."),
            new("Normalizacija sada ujednačava i jinglove, kao i pesme i hit dana koji nisu u biblioteci. Program ih izmeri sam, u pozadini. Snimljene emisije i vesti zadržavaju svoju glasnoću.",
                "Normalization now evens out the jingles too, and songs and hits of the day that are not in the library. The program measures them by itself in the background. Recorded shows and news keep their own level."),
        ],
        []),
        new("", "19. 12. 2026.",
        [
            new("Ikonica kod sata ima okvir u boji veze: zelen kad je program povezan na server, žut dok se povezuje, crven kad veza pukne i siv dok čeka muziku. Bez okvira je emitovanje isključeno.",
                "The icon next to the clock has a frame in the colour of the connection: green when connected to the server, yellow while connecting, red when the connection drops and grey while waiting for music. No frame means broadcasting is off."),
            new("Kad pokreneš dan, a emitovanje je isključeno, program pita da li da ga uključi i na koji kanal. Ako je dan za sutra, emitovanje se uključuje samo kad dan krene.",
                "When you start the day with broadcasting off, the program asks whether to turn it on and names the channel. If the day is for tomorrow, broadcasting turns on by itself when the day starts."),
            new("Kad veza sa serverom ne radi duže od 10 sekundi, a Bronxamp nije ispred ostalih prozora, stiže Windows obaveštenje. Stiže i kad se veza vrati.",
                "When the server connection is down for more than 10 seconds and Bronxamp is not the window in front, Windows shows a notification. Another one tells you when the connection is back."),
        ],
        [
            new("Kad staneš mišem na ikonicu kod sata, piše pesma koja sada svira i stanje emitovanja. Ranije je ostajala pesma od trenutka kad je prozor sakriven.",
                "Hovering over the icon next to the clock shows the current track and the state of the broadcast. It used to keep the track from the moment the window was hidden."),
            new("Blok se sastavlja po minutaži svih pesama iz foldera, a ne samo poslednjih nekoliko. Uz dve ili tri pesme viška program izračuna koje da izostavi, pa sledeći termin pogađa u sekundu ili dve. Redosled ostalih pesama ne menja.",
                "A block is put together from the lengths of all the songs in the folder, not just the last few. With two or three spare songs the program works out which to leave out, so the next slot is met within a second or two. The other songs keep their order."),
            new("Dok dan svira, donja traka odbrojava do kraja segmenta, a desno piše sledeća zakazana stavka i za koliko kreće. Ranije je sabirala i ono što je već odsvirano, a kraj je računala do prve rupe u šemi.",
                "While the day plays, the bottom bar counts down to the end of the segment, and on the right it names the next scheduled item and when it starts. It used to add up what had already played, and its end was the first gap in the schedule."),
            new("U spisku verzija + stoji ispred svake nove stvari, a − ispred svake ispravke.",
                "In the version list, a + marks each new feature and a − marks each fix."),
        ]),
        new("", "19. 12. 2026.",
        [
            new("U Sastavi dan možeš da dodaš noćnu emisiju dok program traje. Izaberi snimak i vreme, a Bronxamp dodaje emisiju na kraj aktivne šeme i prikazuje očekivani početak.",
                "In Build the day, you can add a late-night show while the programme is running. Choose a recording and a time, and Bronxamp appends the show to the active schedule and displays its expected start."),
        ],
        [
            new("Termin posle ponoći pripada programskoj šemi prethodne večeri. Tako je nudi i uvoz iz Google kalendara. Emitovanje ostaje uključeno dok noćna emisija čeka početak i dok se reprodukuje, a vraća se i ako se program ponovo pokrene posle ponoći.",
                "A slot after midnight belongs to the previous evening's schedule. Google Calendar import offers it the same way. Broadcasting stays enabled while the late-night show waits to start and while it plays, and resumes if the program restarts after midnight."),
        ]),
        new("", "19. 12. 2026.",
        [],
        [
            new("Pred hit dana običan muzički blok može da izabere druge pesme iz svog foldera i kraće ili duže najavne džinglove da bi se bolje uklopio u satnicu. Emisije koje se puštaju cele zadržavaju redosled.",
                "Before the hit of the day, a music block can choose other tracks from its own folder and select intro jingles that bring the hit closer to its scheduled time. Shows set to play in full keep their order."),
        ]),
        new("", "18. 12. 2026.",
        [],
        [
            new("Pregled uvoza iz Google kalendara ima jedan red po terminu, odvojeno vreme i naziv, i kolonu Izbor za termin za foldere i snimke.",
                "The Google Calendar import preview uses one row per slot, separate time and title columns, and a Slot selection column for folders and recordings."),
        ]),
        new("", "18. 12. 2026.",
        [
            new("Uvoz iz Google kalendara i programska šema su u istom prozoru. Za svaki termin vidiš njegov folder. Kad fali muzike, otvori folder tog bloka ili izaberi drugi i označi pesme za dopunu.",
                "Google Calendar import and the programme schedule share one window. Each slot shows its folder. To fill a shortage, open the block folder or choose another and select the songs to add."),
            new("Dnevnik rada ima filter Samo greške. Detaljan prikaz pokazuje ishod slanja naslova na strim.",
                "The Activity log has an Errors only filter. Detailed mode shows the outcome of sending track titles to the stream."),
        ],
        [
            new("Uvoz prepoznaje i manje razlike u pisanju i redosledu reči. Kada su predlozi jednako dobri, folder biraš ručno.",
                "Import handles minor typos and a different word order. If suggestions are equally close, choose the folder manually."),
            new("Izvođač i naslov šalju se i kada ručno promeniš pesmu ili nastaviš reprodukciju.",
                "Artist and track title are sent when you change tracks manually or resume playback."),
        ]),
        new("", "17. 12. 2026.",
        [
            new("Eksperimentalni Dnevnik rada u ekranu U etru prikazuje događaje i greške uživo. Možeš da označiš trenutak i kopiraš poslednjih 10 minuta.",
                "The experimental Activity log on the On air screen shows live events and errors. You can mark a moment and copy the last 10 minutes."),
        ],
        [
            new("Kompaktniji ekran U etru prikazuje status strima u jednom redu i daje programskoj šemi celu širinu radnog prostora.",
                "The compact On air screen shows stream status on one line and gives the programme schedule the full workspace width."),
            new("Tokom reprodukcije gornja traka odbrojava do očekivanog početka sledećeg zakazanog bloka.",
                "During playback, the top bar counts down to the expected start of the next scheduled block."),
        ]),
        new("", "17. 12. 2026.",
        [],
        [
            new("Gornja traka odbrojava do sledeće stavke i dok Bronxamp čeka zakazani početak.",
                "The top bar counts down to the next item while Bronxamp waits for the scheduled start."),
            new("Dok program dana traje ili je emitovanje uključeno, X sklanja prozor među ikonice pored sata. Klik na ikonicu vraća prozor.",
                "While the day is running or broadcasting is on, X hides the window in the system tray. Click the icon to restore it."),
        ]),
        new("", "15. 12. 2026.",
        [],
        [
            new("Oznaka verzije je kraća: 1.F.Y.Z, bez datuma. F je razvojna faza, Y broji nove funkcije, a Z dorade. Datum i dalje piše uz svaku verziju u ovom spisku.",
                "The version number is shorter: 1.F.Y.Z, without the date. F is the development phase, Y counts new features and Z counts fixes. The date is still shown next to each version in this list."),
        ]),
        new Verzija("", "14. 12. 2026.",
        [
            new("Studio izgled ekrana U etru: isti raspored i iste veličine kao Graphite, sa plavo-crnim panelima i ledeno plavim satom, brojevima i spektrom. Bira se u Podešavanjima (Izgled ekrana U etru → Studio).",
                "Studio look of the On air screen: the same layout and sizes as Graphite, with blue-black panels and an ice-blue clock, digits and spectrum. Choose it in Settings (On air appearance → Studio)."),
            new("Graphite izgled ekrana U etru: grafitni paneli, jantarni sat i brojevi, segmentni spektar u gornjoj traci i segmentni stereo metar. Bira se u Podešavanjima (Izgled ekrana U etru → Graphite).",
                "Graphite look of the On air screen: graphite panels, an amber clock and digits, a segmented spectrum in the top bar and a segmented stereo meter. Choose it in Settings (On air appearance → Graphite)."),
        ],
        [
            new("Studio više nije poseban, veći ekran preko liste dana. Sada je koža kao Classic i Graphite: menja samo boje i površine, a raspored i veličine ostaju isti.",
                "Studio is no longer a separate, larger screen over the day list. It is now a skin like Classic and Graphite: only colors and surfaces change, the layout and sizes stay the same."),
            new("Studio prikaz je zbijeniji i ne zauzima ceo ekran. Upozorenje „… kreće za“ i sledeća emisija prikazuju samo ono što tek dolazi, pa učitan a nepokrenut dan uveče više ne piše „Početak programa kreće za 0:00“.",
                "The Studio view is more compact and no longer fills the whole screen. The \"… in\" warning and the next show only show what is still ahead, so a loaded but unstarted day no longer says \"Start of programme in 0:00\" in the evening."),
        ]),
        new("", "14. 12. 2026.",
        [],
        [
            new("Ako ostane rupa u programskoj šemi, sledeća zakazana stavka čeka svoj termin. Upozorenje nestaje kada ručno dopuniš šemu.",
                "If there is a gap in the schedule, the next item waits for its scheduled time. The warning clears when you fill the gap manually."),
            new("Provera zvuka kod slušaoca šalje naziv i verziju Bronxampa, što omogućava proveru i na adresama koje odbijaju zahteve bez identifikacije klijenta.",
                "The listener audio check identifies Bronxamp and its version so it can check streams that reject requests without a client identifier."),
            new("Slanje izvođača i naslova radi u pozadini, pa spor odgovor servera ne zadržava pripremu sledeće pesme.",
                "Artist and track metadata are sent in the background so a slow server response does not delay preparation of the next track."),
            new("Prazna biblioteka upućuje na dugme „+ Dodaj album“ u gornjoj traci. U ekranu Sastavi dan za izvore služi „Dodaj sa diska“.",
                "The empty library points to \"+ Add album\" in the toolbar. Use \"Add from disk\" for sources in Build the day."),
            new("Naziv kanala u donjoj traci je veći i ima više prostora.",
                "The channel label in the status bar is larger and has more room."),
        ]) { ObjavljenaOznaka = "1.1.118.118.14.12.2026" },
        new("", "13. 12. 2026.",
        [],
        [
            new("Pomoć na srpskom i engleskom prati ekran U etru, kanale, proveru fajlova, džinglove emisija, normalizaciju i statistiku.",
                "Serbian and English Help now cover the On air view, channels, file checks, show jingles, normalization and statistics."),
        ]) { ObjavljenaOznaka = "1.1.118.113.13.12.2026" },
        new Verzija("", "13. 12. 2026.",
        [
            new("Pregled U etru prikazuje trenutnu i sledeću pesmu, odbrojavanje, vezu sa serverom i poslednju proveru zvuka na adresi slušaoca.",
                "The On air overview shows the current and next tracks, the countdown, the server connection and the latest listener audio check."),
            new("Možeš da sačuvaš više imenovanih kanala za emitovanje. Svaki ima sopstvene parametre za Icecast ili SHOUTcast i adresu za slušanje.",
                "Save several named broadcast channels. Each has its own Icecast or SHOUTcast settings and listener URL."),
            new("Ručni izbor džingla se pamti za termin i za seriju emisije, pa važi i pri uvozu sledeće epizode.",
                "A manual jingle choice is saved for the slot and the show series, so it is available on the next episode import."),
        ],
        [
            new("Pre ručnog pokretanja dana program proverava fajlove i označava one koji nedostaju ili ne mogu da se otvore.",
                "Before starting a day manually, Bronxamp checks the files and flags missing or unreadable ones."),
            new("Zakazane pesme koriste merenja glasnoće koja već postoje u biblioteci.",
                "Scheduled tracks use the loudness measurements already stored in the library."),
            new("Puštanja iz programske šeme ulaze u statistiku, uključujući fajlove dodate direktno sa diska.",
                "Scheduled plays are included in statistics, including files added directly from disk."),
            new("Satnica starih sačuvanih šema sa preklopom prilagođava se reprodukciji u etru bez preklopa.",
                "Legacy saved schedules with crossfade timings are adjusted for gapless on-air playback."),
            new("Uklonjeni su neaktivni OAuth i JSON uvoz kalendara i AAC izbor koji je slao MP3.",
                "Removed unused OAuth and JSON calendar import code and the AAC option that sent MP3."),
            new("Dodate su automatske provere za Windows na GitHub-u i uklonjena je stara oznaka iz pomoćne instalacione skripte.",
                "Added automated Windows checks for GitHub and removed the stale label from the setup helper."),
            new("Oznaka izdanja sada uključuje broj razvojne faze u formatu 1.F.Y.Z.DD.MM.GGGG.",
                "The release label now includes the development phase in the format 1.F.Y.Z.DD.MM.YYYY."),
        ]) { PocetakRazvojneFaze = 1, ObjavljenaOznaka = "1.1.118.112.13.12.2026" },
        new("", "12. 12. 2026.",
        [],
        [
            new("Ispravljena oznaka izdanja na 1.0.Y.Z.DD.MM.GGGG.",
                "Corrected the release label to 1.0.Y.Z.DD.MM.YYYY."),
        ]) { ObjavljenaOznaka = "1.0.115.105.12.12.2026" },
        new Verzija("", "11. 12. 2026.",
        [
            new("Emisija od više pesama (album, koncert) dobija jingl na svakih 5 ili 6 pesama, ravnomerno: 10 pesama jedan na sredini, 16 pesama posle pete i jedanaeste. Do 8 pesama ide bez jingla, a emisija od jednog fajla ostaje cela.",
                "A show of several songs (an album, a concert) gets a jingle every 5 or 6 songs, spread evenly: one in the middle of 10 songs, after the 5th and 11th of 16. Up to 8 songs run without one, and a show of one file stays whole."),
        ],
        [
            new("U emisiju od više pesama može ručno da se ubaci jingl ili pesma između dve njene pesme, prevlačenjem ili dugmetom; emisija ostaje jedna celina. Instalacija sama traži administratorska prava kad je Bronxamp već instaliran u Program Files. Nova oznaka verzije 1.DDMM.Y.Z: posle jedinice je datum izdanja (1112 = 11. 12.), pa broj novih stvari i dorada.",
                "A jingle or a song can be put by hand between two songs of a show made of several songs, by dragging or with the buttons; the show stays one whole. Setup asks for administrator rights by itself when Bronxamp is already installed in Program Files. New version format 1.DDMM.Y.Z: after the one comes the release date (1112 = 11 December), then the count of new things and fixes."),
        ]) { ObjavljenaOznaka = "1.1112.115.104" },
        new("beta", "11. 12. 2026.",
        [
            new("Semafor nabraja svaku stvar u svom redu. Napomena (hit ide posle emisije, emisija kreće malo kasnije) ima svoje OK; kod „Fali pesama“ OK je sivo, a red nestaje sam kad se dopuni.",
                "The status light lists every item on its own line. A note (the hit goes after a show, a show starts a little late) has its own OK; for \"Not enough songs\" the OK is grey and the line goes away once the gap is filled."),
            new("Jinglovi otvoreni iz Sastavi dan imaju dugme „← Nazad na Sastavi dan“.",
                "Jingles opened from Build the day have a \"← Back to Build the day\" button."),
            new("Dodaj sa diska: jinglovi i pesme se prevlače u programsku šemu, a narandžasta linija pokazuje gde padaju. Jinglovi se sada mogu i ubaciti, ne samo označiti.",
                "Add from disk: jingles and songs are dragged into the schedule, with an orange line showing where they land. Jingles can now be inserted, not only labelled."),
            new("Rupa u šemi ima svoj žuti red „— fali … do … —“ (za kratku i koji jinglovi staju), a jinglovi i pesme koji su već u danu su bledi, sa vremenom u koloni „U šemi“.",
                "A gap in the schedule has its own yellow row \"— … missing until … —\" (for a short one, also which jingles fit), and jingles and songs already in the day are faded, with their time in the \"In schedule\" column."),
        ],
        [
            new("Dodaj sa diska sređen: gore „← Nazad“, datum i tiha dugmad; tamno polje za vrstu jinglova i „Sakrij iskorišćene“; ▶ postaje ■ i zaustavlja; dole jedno glavno dugme.",
                "Add from disk tidied: \"← Back\", the date and quiet buttons on top; a dark box for the jingle kind and \"Hide used\"; ▶ turns into ■ and stops; one main button at the bottom."),
            new("Meni ide redom kako se radi: Sastavi dan, Jinglovi, pa U etru. U etru više nema žutog upozorenja, ono je u Sastavi dan.",
                "The menu follows the work: Build the day, Jingles, then On air. On air no longer shows the yellow warning; it lives in Build the day."),
            new("Uvoz iz Google kalendara ima samo iCal adresu: dugmad „Poveži Google kalendar“ i „Učitaj probni raspored“ su izbačena.",
                "Google Calendar import uses only the iCal address: the \"Connect Google Calendar\" and \"Load test schedule\" buttons are gone."),
        ]),
        new("beta", "11. 12. 2026.",
        [],
        [
            new("Emitovanje ponovo šalje naslov pesme 20 i 45 sekundi posle povezivanja, za servere koji ga pri prijavi još ne prihvataju.",
                "Broadcasting sends the title again 20 and 45 seconds after connecting, for servers that miss the initial update."),
        ]),
        new("beta", "11. 12. 2026.",
        [],
        [
            new("Podešavanja emitovanja: izbor učestanosti ima svoj red ispod kvaliteta, pa se spisak kbps opet vidi.",
                "Broadcast settings: the sample rate choice has its own row below quality, so the kbps list is visible again."),
        ]),
        new("beta", "11. 12. 2026.",
        [
            new("Emitovanje ima izbor učestanosti: 44.1 kHz (podrazumevano), 48, 32 ili 22.05 kHz, ili Auto, kao zvučna kartica. Strim ne mora više da ide na 48 kHz kad kartica radi na 48 kHz.",
                "Broadcasting has a sample rate choice: 44.1 kHz (default), 48, 32 or 22.05 kHz, or Auto, matching the sound card. The stream no longer has to go out at 48 kHz when the sound card runs at 48 kHz."),
        ],
        []),
        new("beta", "10. 12. 2026.",
        [
            new("Izvori i raspored su na istom ekranu. Pesme mogu da se preslušaju i ubace pre ili posle izabranog reda.",
                "Sources and the schedule share a screen. Cue songs and insert them before or after a selected row."),
            new("Pomoć ima pretragu tema i odlomaka na srpskom i engleskom.",
                "Help searches topics and excerpts in Serbian and English."),
        ],
        [
            new("Promena jezika više puta ne prevodi iste elemente i ne učitava ponovo audio uređaje.",
                "Changing language visits each UI element once and reuses the list of audio devices."),
            new("Uputstvo obuhvata ručnu pripremu dana, Google uvoz i rešavanje čestih problema.",
                "Help covers manual day preparation, Google import and common problems."),
        ]),
        new("beta", "10. 12. 2026.",
        [
            new("Bočni meni može da se sklopi u traku sa ikonama i pamti izabranu širinu.",
                "Collapse the sidebar to an icon rail and keep your chosen width."),
        ],
        [
            new("Privatna iCal adresa se podešava u Opšte, a Google uvoz je odmah pored datuma.",
                "Configure the private iCal address in General and import from Google next to the date."),
        ]),
        new("beta", "9. 12. 2026.",
        [
            new("Uvoz termina iz Google kalendara preko privatne iCal adrese, sa predlogom muzičkih foldera.",
                "Import Google Calendar slots from a private iCal address, with music folder suggestions."),
            new("Celodnevni pregled sa upozorenjem o manjku muzike i predlogom pesama za dopunu.",
                "Full-day preview with gap warnings and suggested songs to fill them."),
            new("Vesti u zadate sate ili pre hita, uz opciju da album ili koncert ide u celosti.",
                "News at selected times or before the hit, with an option to play an album or concert in full."),
        ],
        [
            new("Uvezeni termini i ručni izbori foldera vezani su za datum šeme.",
                "Imported slots and manually chosen folders belong to the selected schedule date."),
            new("Dopunjeni prevodi i uputstvo za pripremu dana.",
                "Updated translations and instructions for building the day."),
        ]),
        new("beta", "9. 12. 2026.",
        [
            new("Glavni izlaz i preslušavanje imaju zasebne ekvilajzere.",
                "Main output and cue playback have separate equalizers."),
            new("Trenutna pesma može da se presluša direktno iz Podešavanja.",
                "Cue the current track directly from Settings."),
        ],
        [
            new("Ekvilajzeri, normalizacija i limiter primenjuju se tokom reprodukcije. Limiter ograničava vrhove na glavnom mikseru.",
                "Equalizers, normalization and the limiter take effect during playback. The limiter controls peaks on the main mixer."),
            new("Sačuvaj ostavlja Podešavanja otvorena, OK čuva i zatvara, a X je centriran.",
                "Save keeps Settings open, OK saves and closes, and the close icon is centred."),
            new("Podešavanja prikazuju aktivni izlaz i prijavljuju ako promena uređaja ne uspe.",
                "Settings shows the active output and reports a failed device switch."),
            new("Cela istorija izmena dostupna je na engleskom u prozoru Šta je novo.",
                "The full release history is available in English in What's new."),
        ]),
        new("beta", "7. 12. 2026.",
        [
            new("Vodič pri prvom pokretanju za glavni izlaz, slušalice, muzičku biblioteku i lokalni probni Icecast.",
                "A first-run guide for the main output, headphones, music library and local Icecast test."),
            new("Provera zvuka kod slušaoca uzima uzorak sa javne adrese strima i odvojeno prikazuje stanje Icecast veze.",
                "The listener audio check samples the public stream URL and displays the Icecast connection status separately."),
        ],
        [
            new("Podešavanja imaju četiri kartice i stalno vidljiva dugmad za čuvanje i otkazivanje. Folder sa jinglovima bira se u Biblioteci ili na strani Jinglovi.",
                "Settings now has four tabs with Save and Cancel always visible. Choose the jingle folder in Library or on the Jingles page."),
            new("Dopunjen engleski prevod podešavanja, vodiča, provere strima i naslova praznog reda.",
                "Expanded English translations for Settings, the guide, the stream check and the empty queue heading."),
            new("Naslov reda i dugmad imaju odvojene redove.",
                "The queue heading and its action buttons are on separate rows."),
            new("LCD cifre na gornjoj traci imaju blago providnu podlogu.",
                "The digits in the top bar now have a slightly translucent background."),
            new("Instalater preskače izbor foldera u meniju Start, a vodič objašnjava kada lokalni Icecast nije dostupan.",
                "Setup skips the Start menu folder prompt. The guide explains when the local Icecast server is unavailable."),
        ]),
        new("beta", "6. 12. 2026.",
        [
            new("Windows instalacija dodaje Bronxamp u meni Start i omogućava uklanjanje iz Windows podešavanja.",
                "Windows Setup adds Bronxamp to the Start menu and allows it to be uninstalled from Windows Settings."),
        ],
        []),
        new("beta", "6. 12. 2026.",
        [],
        [
            new("Posle pada programa nastavlja se i prethodno uključeno emitovanje aktivnog dana na istoj stanici.",
                "After a crash, an active schedule resumes its previously enabled broadcast to the same station."),
            new("Test veze proverava Icecast i dok plejer miruje, a tokom emitovanja ostavlja vezu aktivnom.",
                "The connection test checks Icecast while playback is stopped and leaves any active broadcast connected."),
            new("Pokretanje ili nastavak u praznini rasporeda čeka zakazano vreme sledeće stavke.",
                "Starting or resuming during a gap waits until the next scheduled item."),
        ]),
        new("beta", "2. 12. 2026.",
        [
            new("Plejlista bez vremena je segment: ide do sledećeg hita, pa kreće sledeća; kad emisija upadne usred segmenta, posle nje kreće sledeći, a ne ostatak prekinutog.",
                "An untimed playlist runs until the next hit. If a show interrupts it, the following segment starts after the show."),
            new("Pored svake plejliste su polja za početak i kraj (okvirno, na primer 09:00 – 11:00).",
                "Each playlist has approximate start and end fields, such as 09:00–11:00."),
        ],
        [
            new("Vreme bloka je okvirno i ravna se po hitu: kraj oko termina hita (11:00) je sam hit, a blok i emisija kreću do pola minuta od svog vremena.",
                "Block times follow the nearest hit. A block ending around the hit time ends at the hit, and starts are within roughly half a minute of schedule."),
            new("Dan po satima piše ime plejliste umesto „Pesme iz plejlista, nastavak“, i preveden je na engleski.",
                "The hourly view now names the playlist and is available in English."),
        ]),
        new("beta", "2. 12. 2026.",
        [
            new("Blok ima početak i kraj: traje 2 sata (jedan termin između dva hita), osim ako mu upišeš drugi kraj. Šta ne stane izostavlja se, a posle kraja idu plejliste bez vremena.",
                "Blocks run for two hours by default or until the entered end time. Tracks that do not fit are dropped, and untimed playlists follow."),
            new("Govorne i snimljene emisije (jedan fajl) imaju svoj spisak u Sastavi dan: upišeš vreme i emisija ide cela, tačno tada.",
                "Spoken and prerecorded shows have a separate list in Build the day. Enter the start time to play the whole file at that time."),
            new("Dok dan traje ili je emitovanje uključeno, X ne gasi program nego ga spusti na traku zadataka.",
                "While a day or broadcast is active, closing the window minimizes it to the taskbar."),
        ],
        [
            new("Blok i emisija kreću na nekoliko sekundi od svog vremena, kao hit dana (ranije do pola minuta).",
                "Blocks and shows start close to their scheduled time, with up to half a minute of early start allowed."),
            new("U danu po satima svaki red pokazuje početak i kraj, a u rasporedu piše da li je red blok ili emisija.",
                "The hourly view shows each start and end time, and the schedule identifies blocks and shows."),
        ]),
        new("beta", "2. 12. 2026.",
        [
            new("Dodati su test stanica, lokalni probni server i glavna stanica. Svaka stanica čuva svoje podatke.",
                "Added a test station, a local test server and a main station. Each station stores separate settings."),
            new("Dugme „Pošalji test ton“ u Podešavanjima: 30 sekundi tihog tona sa naslovom „Bronxamp - test ton“, da na serveru čuješ i vidiš da sve stiže.",
                "Send test tone plays a quiet 1 kHz tone for 30 seconds with the title “Bronxamp - test tone”, so you can hear and see what reaches the server."),
        ],
        [
            new("Traka veze dole uvek pokazuje kuda ide emitovanje (TEST, LOKALNO ili U ETRU), izbor pravog etra traži potvrdu, a posle nadogradnje program kreće od test stanice.",
                "The status bar identifies the test, local or live destination. Going live requires confirmation, and upgrades start with the test station selected."),
        ]),
        new("beta", "16. 11. 2026.",
        [
        ],
        [
            new("Pomoć: naslov se prevodi („Pomoć“ je na engleskom „Help“), nova tema „Podešavanja“ i opisi limitera i normalizacije glasnoće; prelaz do 12 sekundi i još po koja sitnica u tekstu.",
                "Help now has a translated title, a Settings topic and explanations of the limiter, loudness normalization and crossfades up to 12 seconds."),
            new("Prevedene su i stavke menija na desni klik: dodaj u omiljeno, otvori album, otvori folder, preslušaj na slušalicama, isprazni red.",
                "Context menu actions such as Add to favourites, Open album, Open folder, Cue on headphones and Clear queue are translated."),
        ]),
        new("beta", "16. 11. 2026.",
        [
            new("Normalizacija glasnoće: svaka pesma se pušta na ciljnoj glasnoći (−14 LUFS). Glasnoća se prvo čita iz ReplayGain taga, a gde ga nema fajl se izmeri; jačina se menja sa 50 ms uvodom, dužina pesme ostaje ista. U Podešavanjima je kućica, cilj i prag, i dugme „Izmeri biblioteku“ sa progresom.",
                "Loudness normalization targets −14 LUFS. It uses ReplayGain tags where present and measures other files. A 50 ms ramp applies the gain without changing duration. Settings includes the target, threshold and a library measurement button with progress."),
        ],
        [
        ]),
        new("beta", "16. 11. 2026.",
        [
            new("Limiter na izlazu miksera: vrhovi iznad −1,5 dB se prigušuju, pa glasna pesma i jingl ne mogu da klipuju strim. Ne menja dužinu pesme.",
                "A mixer limiter reduces peaks above −1.5 dB to protect the stream when loud tracks and jingles are mixed. Track length stays the same."),
        ],
        [
        ]),
        new("beta", "16. 11. 2026.",
        [
            new("Prelaz između pesama se podešava do 12 sekundi (ranije 5).",
                "Crossfades can now be set to up to 12 seconds, increased from five."),
        ],
        [
        ]),
        new("beta", "16. 11. 2026.",
        [
        ],
        [
            new("Pomoć, O programu i meniji na desni klik prevedeni su na engleski; rečnik je proširen.",
                "Help, About and the context menus are available in English."),
        ]),
        new("beta", "16. 11. 2026.",
        [
            new("Jezik: srpski ili engleski, bira se u Podešavanjima i menja odmah. Prva faza prevoda: glavni prozor (meni, biblioteka, red, prevoz, status) i Podešavanja.",
                "Switch between Serbian and English in Settings. The main window and Settings were translated in this first pass."),
        ],
        [
        ]),
        new("beta", "14. 11. 2026.",
        [
            new("U etru radi kao klasičan plejer: Ctrl+A bira sve, Delete briše izabrano, desni klik nudi „Obriši izabrano“ i „Obriši sve“, a gore je i dugme „Obriši sve“ (dok dan traje, pesma koja svira i odsvirano ostaju).",
                "On air supports Ctrl+A, Delete and commands to delete selected or all items. While the day is running, the current item and played items are retained."),
        ],
        [
        ]),
        new("beta", "14. 11. 2026.",
        [
            new("Dugme „Isprazni dan“: briše emisije, plejliste i hit iz izabranog dana i ostavlja prazan spisak da ga sastaviš iznova (muzika na disku ostaje).",
                "Clear day empties shows, playlists and the hit for the selected day so you can rebuild it. Music files stay on disk."),
        ],
        [
        ]),
        new("beta", "14. 11. 2026.",
        [
        ],
        [
            new("Red i Ostatak dana su sada samo tih prelaz iz crne u sivu, odozgo nadole — bez linija i sužavanja (korisnik: „skroz bez smisla“).",
                "The queue and Rest of day now use a simple black-to-grey gradient without slot lines or perspective."),
        ]),
        new("beta", "14. 11. 2026.",
        [
            new("Ostatak dana (desni panel dok je dan isplaniran) je isti 3D usek: pod se sužava u dubinu, vide se zidovi i uglovi, a stavke blede ka dnu — dubina se vidi i tamo gde pesme stvarno idu.",
                "The Rest of day panel uses a recessed 3D view with tapered perspective and items fading toward the bottom."),
        ],
        [
            new("Ostatak dana se skroluje kad stavki ima više nego što stane, umesto da izlazi iz panela.",
                "The Rest of day panel scrolls when its items exceed the available space."),
        ]),
        new("beta", "14. 11. 2026.",
        [
            new("Red je sada kutija u perspektivi: pod se sužava u dubinu, vide se gornja ivica i oba boka, a pesme blede i tonu u mrak.",
                "The queue is drawn in perspective, with visible sides and tracks fading into the background."),
        ],
        [
            new("Linije mesta se ne crtaju dok je red prazan, da ne seku tekst obaveštenja.",
                "Slot lines are hidden while the queue is empty so the empty-state text stays readable."),
        ]),
        new("beta", "14. 11. 2026.",
        [
            new("Gornja traka je jedna kartica: sat, šta je u etru i šta sledi, sa tankim pregradama i bojom omota preko cele trake.",
                "The top bar combines the clock, On air and Up next, with subtle separators and a colour drawn from the cover."),
            new("Red u koji idu pesme je dublje udubljen, a tanke linije pokazuju mesta (slotove) gde pesme upadaju — i kad je red prazan.",
                "The queue well is deeper, and thin lines mark drop slots even when the queue is empty."),
            new("Ekran je mirniji: aktivna stavka menija i tabovi više nisu narandžasti, poruka je mala traka sa trouglom, a pločice albuma su zaobljenije.",
                "The active menu item and tabs use less orange, notices are smaller, and album tiles have rounder corners."),
        ],
        [
            new("Oznake frekvencija u traci „U etru“ vide se samo dok muzika svira, da prazna traka ne liči na pokvaren lenjir.",
                "Frequency labels in On air are shown while music is playing."),
        ]),
        new("beta", "14. 11. 2026.",
        [
            new("Red u koji idu pesme je udubljen kao kutija, sa senkom na vrhu i svetlom donjom ivicom, pa se vidi dubina.",
                "The queue well uses a top shadow and a lighter lower edge to show depth."),
        ],
        [
            new("Dok prevlačiš muziku u prozor, ivica reda se oboji narandžasto, da se vidi gde pesme upadaju.",
                "The queue edge turns orange while music is dragged over the window to indicate the drop target."),
        ]),
        new("beta", "14. 11. 2026.",
        [
            new("Pored svakog foldera bez vremena je polje za vreme: upišeš na primer 15:00 i folder postaje blok koji počinje tada.",
                "Enter a time beside an untimed folder to turn it into a scheduled block."),
            new("Fajlovi u folderu šeme pored hita (emisija u jednom fajlu, na primer Metronom) stoje ispod, svaki sa poljem za vreme početka.",
                "Files next to the hit in the schedule folder appear below with a start time field, so a recording such as Metronom can be scheduled as a show."),
            new("Kod svakog foldera, fajla i bloka piše koliko traje.",
                "Each folder, file and block shows its duration."),
        ],
        [
            new("Emisija u jednom fajlu koja je jednom dobila vreme sledeći put se sama vrati u dan sa tim vremenom.",
                "A single-file show with an assigned time is automatically restored to the day with that time."),
            new("Raspored je poređan po vremenu, a polja za vreme se bolje vide.",
                "Schedules are sorted by time, and the time fields are easier to see."),
        ]),
        new("beta", "14. 11. 2026.",
        [
            new("Sastavi dan je jednostavniji: semafor na vrhu (zeleno kad je sve spremno, žuto sa onim što treba srediti), pa tri koraka - hit dana, šta ide danas i Pokreni dan.",
                "Build the day has a readiness indicator and three steps: choose the hit, review what is scheduled, then start the day."),
            new("Dan se slaže sam čim nešto promeniš; dugme Složi dan više ne postoji.",
                "The schedule rebuilds as you edit it, so the Build schedule button has been removed."),
            new("Vreme u imenu foldera ili fajla („20.00 Koncertacija“, „9:05 Alternative“, „23h Laku noć“) program upiše sam.",
                "Bronxamp reads times from file or folder names such as “20.00 Koncertacija”, “9:05 Alternative” and “23h Laku noć”."),
            new("Dan po satima: svaki blok, hit i emisija je jedan red, a klik otvara šta je unutra i koje pesme ne staju.",
                "The hourly view shows one row per block, hit or show. Click to see its contents and tracks that did not fit."),
            new("Folder ili fajl se u dan dodaje i prevlačenjem iz Explorer-a.",
                "Files and folders can be dropped into the day from File Explorer."),
        ],
        [
            new("Višak pesama u bloku više nije upozorenje: semafor ostaje zelen, a red bloka kaže koliko ne staje.",
                "Extra tracks no longer trigger a warning. The block shows how many tracks do not fit."),
            new("Špica, jinglovi za hit, odstupanje i folderi su sklopljeni u delu Napredno; otvori se sam kad nešto od toga fali.",
                "The opener, hit jingles, timing tolerance and folders are under Advanced, which opens when required information is missing."),
        ]),
        new("beta", "8. 11. 2026.",
        [
            new("U ponoć program sam prekine emitovanje: poslednja pesma dana sme da se završi, a onda na serveru nastavlja njegov Auto DJ — kako je i predviđeno za etar.",
                "At midnight the last scheduled song can finish before Bronxamp disconnects and the server resumes with Auto DJ."),
        ],
        [
        ]),
        new("beta", "8. 11. 2026.",
        [
        ],
        [
            new("Pusti odmah po pokretanju, dok je red prazan, pušta ono što je na ekranu: spisak od izabrane pesme (ili od prve), otvoren album ili emisiju, a na zidu prvi album. Ranije se moralo prvo kliknuti na pesmu.",
                "With an empty queue, Play uses what is on screen: the selected or first track, the open album or show, or the first album in Covers."),
        ]),
        new("beta", "8. 11. 2026.",
        [
            new("Spektar u traci U etru radi po hercima kao na ekvilajzeru: 31 stubić od 20 Hz do 20 kHz (po trećina oktave), sa oznakama 50, 100... 1k... 20k ispod.",
                "The On air spectrum shows 31 one-third-octave bands from 20 Hz to 20 kHz, with frequency labels underneath."),
        ],
        [
            new("Traka U etru je viša i više se ništa ne odseca: naslov i izvođač su tačno na sredini, a proteklo i preostalo vreme su veći brojevi levo i desno, na tamnoj podlozi.",
                "The On air bar is taller, with the title and artist centred and larger elapsed and remaining times on dark backgrounds."),
        ]),
        new("beta", "7. 11. 2026.",
        [
        ],
        [
            new("Ako Icecast server ne prihvati naslov preko BASSenc-a, program ga pošalje na /admin/metadata i u dnevnik upiše odgovor servera.",
                "If the server rejects the title sent through BASSenc, Bronxamp tries /admin/metadata and logs the HTTP response."),
        ]),
        new("beta", "7. 11. 2026.",
        [
        ],
        [
            new("Posle ponovnog povezivanja na server, naziv pesme i izvođač se ponovo pošalju — ranije su se slali samo kad se pesma promeni, pa posle rekontekcije server nije imao šta da prikaže.",
                "The title and artist are sent again after reconnecting, so the server does not have to wait for the next track."),
            new("U traci „U etru“ ime pesme i izvođač su sada u dva reda (izvođač ispod naslova), pa se izvođač vidi i kad je naslov dug.",
                "The On air bar puts the title and artist on separate lines so a long title does not hide the artist."),
            new("Brojevi vremena u traci su krupniji (14) i u tamnim kutijicama u uglovima spektra.",
                "The times in the spectrum corners use larger digits on dark backgrounds."),
        ]),
        new("beta", "7. 11. 2026.",
        [
        ],
        [
            new("Naslov u traci „U etru“ je sada po sredini visine, a spektar je kao ekvilajzer: 32 šira stubića sa vrhovima koji slobodno skaču, umesto 96 gusto zbijenih.",
                "The On air title is vertically centred and the spectrum uses 32 wider bars with independent peaks instead of 96 narrow bars."),
            new("Proteklo i preostalo vreme su u uglovima spektra, u tamnim kutijicama, pa ih naslov i stubići više ne prekrivaju.",
                "Elapsed and remaining times sit in dark boxes in the spectrum corners so the title and bars do not cover them."),
        ]),
        new("beta", "7. 11. 2026.",
        [
            new("Traka „U etru“ prerađena po uzoru na RadioBOSS: spektar preko cele širine trake, naslov na sredini, proteklo vreme levo i preostalo vreme desno (LCD brojevi), sitne tačke koje lebde u pozadini — sve staje kad je pauza.",
                "The On air bar has a full-width spectrum, a centred title, LCD timers at both sides and small animated particles. Animation stops on pause."),
        ],
        [
            new("Spektar ima svoje boje (zeleno dole, žuto pri vrhu visokih stubića), pa se ne meša sa bojom teksta i brojeva (beli naslov, narandžasto proteklo, toplo žuto preostalo).",
                "Spectrum colours are distinct from the title and timers: green to yellow for the bars, white for the title, orange for elapsed and warm yellow for remaining."),
        ]),
        new("beta", "7. 11. 2026.",
        [
        ],
        [
            new("Strim više nije usporen: enkoder dobija frekvenciju miksera (zvučne kartice), a ne fiksno 44.100 Hz — uz 48 kHz karticu pesma je u strimu išla oko 9 % sporije i dublje.",
                "The encoder uses the mixer sample rate instead of a fixed 44,100 Hz, fixing slow playback on 48 kHz devices."),
            new("Pri povezivanju se u dnevnik upiše frekvencija miksera i bitrate, pa se vidi šta je poslato lame-u.",
                "The connection log records the mixer sample rate and bitrate passed to LAME."),
        ]),
        new("beta", "7. 11. 2026.",
        [
        ],
        [
            new("Kad muzika stane (kraj reda ili pauza), emitovanje više ne piše „veza pukla“ crvenim: program zatvori vezu i čeka muziku („Čeka muziku“), pa se vrati sam kad muzika krene. Dosad je izgledalo kao da server odbija program.",
                "When music stops or pauses, the stream disconnects and waits for audio. It reconnects when playback resumes without showing a false disconnect error."),
            new("Naziv pesme se šalje serveru samo kad se pesma promeni (dosad se isti naziv slao više puta u sekundi).",
                "Track metadata is sent only when the track changes."),
            new("U dnevnik grešaka se upisuje i tačan razlog prekida (koje je obaveštenje stiglo i da li je enkoder bio aktivan).",
                "The log records the event and encoder state when the stream disconnects."),
        ]),
        new("beta", "7. 11. 2026.",
        [
            new("Spisak pesama ima kolonu „#“ sa rednim brojem svakog reda (i u biblioteci, i u emisijama, i u omiljenom).",
                "Track lists now show row numbers in the library, shows and favourites."),
        ],
        [
            new("Uvezene pesme se više ne ređaju po abecedi: red je po folderu, pa po broju iz imena fajla (01, 02, 03…), pa po imenu — numerisan folder zadrži svoj red.",
                "Imported tracks are sorted by folder, then by the number in the filename, then by name."),
            new("Umesto „Na etru“ svuda piše „U etru“ (meni, traka i pomoć).",
                "Standardized the Serbian wording for On air across the menu, bar and Help."),
        ]),
        new("beta", "7. 11. 2026.",
        [
        ],
        [
            new("Emitovanje više ne otvara vezu dok ništa ne svira: traka piše „Čeka muziku“, a veza se otvori čim muzika krene. Do sada je u tom slučaju server posle 15 sekundi izbacivao izvor (nema zvuka), pa je izgledalo kao da server odbija program.",
                "The stream waits for playback before opening a connection, avoiding the server dropping a silent source after about 15 seconds."),
            new("Kad emitovanje ne uspe ili veza pukne, razlog se upisuje u dnevnik grešaka (uz adresu servera).",
                "The error log records failed connections and disconnects together with the server address."),
        ]),
        new("beta", "7. 11. 2026.",
        [
            new("Horizontalni merač nivoa u donjoj traci (levo i desno): zelena traka do −3 dB, a od −3 do 0 dB blago prelazi u crveno; vrh nivoa se kratko zadrži pa padne.",
                "The bottom bar has a stereo level meter, green up to −3 dB and fading to red toward 0 dB, with a short peak hold."),
        ],
        [
        ]),
        new("beta", "7. 11. 2026.",
        [
        ],
        [
            new("Traka za vezu sa serverom više nije rastegnuta preko celog prozora, a tekstovi su kraći: „Nije povezan“, „Povezan na server“, „Veza pukla — vraćam se…“. Da li je „probno“, piše u opisu kad predješ mišem preko trake.",
                "The server strip no longer spans the whole window. Its status is shorter, and hovering shows whether it is a test connection."),
        ]),

        new("beta", "7. 11. 2026.",
        [
        ],
        [
            new("Donji deo: stanje veze sa serverom je sada jedna traka — tačka, status i dugme „Uključi emitovanje“ / „Prekini emitovanje“ zajedno. Boja trake prati stanje: zelena na etru, žuta dok se povezuje, crvena kad veza pukne.",
                "The server strip combines the indicator, status and start or stop control. Green means on air, yellow means connecting, and red means the connection dropped."),
        ]),
        new("beta", "7. 11. 2026.",
        [
            new("Emitovanje se samo vrati na server: ako veza pukne, program to javi i sam se ponovo poveže, bez tvog klika.",
                "Bronxamp reports a lost connection and reconnects automatically."),
        ],
        [
            new("Stanje je jasnije: „Povezivanje na server…“, „Povezan na server“ (ili „Povezan na server (probno)“) i „Veza pukla — vraćam se na server…“. Detalji se vide kad predješ mišem preko teksta.",
                "Connection states are clearer and include whether the connection is for testing. Hover over the status for details."),
        ]),
        new("beta", "7. 11. 2026.",
        [
            new("Dugme „Uključi emitovanje“ šalje ono što svira na server. Traka prikazuje status veze.",
                "Start broadcasting sends what is playing to the server and displays the connection status."),
            new("U podešavanjima emitovanja dodati su lokalna proba i test veze.",
                "Broadcasting settings add a local test mode and a connection test button."),
        ],
        [
            new("Na etar ide i naziv pesme: pri svakoj promeni pošalje se „Izvođač - Naslov“, pa slušaoci vide šta svira.",
                "Track changes send “Artist - Title” to the broadcast server."),
        ]),
        new("beta", "6. 11. 2026.",
        [
            new("Emisije imaju svoju stranu, sa spiskom i dugmetom Nova emisija: Biblioteka, pa Emisije.",
                "Shows have a dedicated page in Library with a list and a New show button."),
        ],
        [
            new("Levi meni je kraći: Program, Muzika i Izveštaj. Albumi, Izvođači, Nedavno i Omiljeno su pilule iznad Biblioteke, a Najslušanije i Nije puštano iznad Statistike. Podešavanja, Pomoć i O programu su prikovani za dno.",
                "The sidebar has Program, Music and Reports sections. Library and statistics have their own tabs, with Settings, Help and About at the bottom."),
        ]),
        new("beta", "6. 11. 2026.",
        [
            new("Podešavanja emitovanja imaju adresu, port, mount, korisnika, lozinku i kvalitet. Lozinka je šifrovana, a dugme Prikaži je otkriva.",
                "Broadcasting settings include the address, port, mount, user, password and quality. Show reveals the encrypted password."),
        ],
        [
            new("Desno stoji Ostatak dana i kad je dan složen a ništa drugo nije u redu, a ne samo dok traje.",
                "The Rest of day panel is visible when a day is built and the queue is otherwise empty."),
            new("Kad se pušta muzika van dana piše Kraj plejliste, a za dan Kraj programa.",
                "The panel shows End of queue for regular playback and End of programme for a scheduled day."),
            new("Veći razmak u spisku jinglova.",
                "Added spacing to the jingle list."),
        ]),
        new("beta", "5. 11. 2026.",
        [
            new("Panel ispod liste pokazuje izabranu pesmu: omot, putanju, format, bitrate i frekvenciju.",
                "The details panel below the list shows the selected track's cover, path, format, bitrate and sample rate."),
            new("Dole su dugmad Pusti, Sledeća, Pauza, Stop, ponavljanje i nasumično, broj stavki, kraj i jačina.",
                "The bottom controls include playback, repeat, shuffle, item count, end time and volume."),
            new("Statusna traka na dnu, sa stanjem veze i verzijom.",
                "The bottom status bar shows the connection state and version."),
        ],
        [
            new("Gore su sada sat, polje Na etru sa trakom napretka i polje Sledi, kao u RadioBOSS-u.",
                "The top bar now has a clock, an On air progress bar and an Up next panel."),
            new("Mini traka je izbačena: umanjen program je samo ikonica u taskbaru.",
                "The mini bar was removed. Minimizing leaves the taskbar icon."),
        ]),
        new("beta", "5. 11. 2026.",
        [
        ],
        [
            new("Dan ide bez prelaza između pesama: pesma se završi i kreće sledeća, a vremena se prosto sabiraju.",
                "Scheduled tracks play consecutively without crossfades, and their durations are added directly."),
        ]),
        new("beta", "5. 11. 2026.",
        [
        ],
        [
            new("Program više ne dodaje jinglove da popuni vreme. Jingl ide samo po ritmu, na tri pesme, a blok posle hita kreće odmah.",
                "Jingles are no longer used to fill time. One plays every three songs, and the next block starts just after the hit."),
        ]),
        new("beta", "5. 11. 2026.",
        [
        ],
        [
            new("Program pred kraj bloka sme da pomeri pesme unutar tog bloka, da ne štrče. Iz drugog bloka i dalje ne uzima.",
                "Tracks can be reordered within a block to fit its end. Tracks from other blocks are left alone."),
            new("Blok i emisija kreću do 30 sekundi od svog vremena. Veće odstupanje je označeno.",
                "Blocks and shows start within 30 seconds of their scheduled time. Larger deviations are marked."),
        ]),
        new("beta", "5. 11. 2026.",
        [
            new("Na etru: pesme i jinglovi se pomeraju levim dugmetom miša, prevlačenjem.",
                "Drag tracks and jingles with the left mouse button in On air to reorder them."),
            new("Desni klik na stavku: preslušaj na slušalicama, obriši iz plejliste, dodaj jingl ili dodaj pesmu.",
                "Right-click an item to cue it on headphones, remove it, or add a jingle or track."),
            new("Izbor jingla sa pretragom, sa svim jinglovima, i onima koji se ubacuju ručno.",
                "The searchable jingle picker includes manually inserted jingles."),
            new("Lista dana može da se menja i dok dan traje, za sve što još nije puštano.",
                "Items that have not played yet can be edited while the day is running."),
        ],
        [
            new("Program više ne uzima pesme iz sledećeg bloka kad zafali. Kaže koliko minuta fali, a ti dodaš šta hoćeš.",
                "Bronxamp does not borrow tracks from the next block when a block runs short. It reports the missing minutes so you can add what you want."),
            new("Pesme ostaju redom kojim su u folderu. Program samo odlučuje koliko ih staje pre hita, a ostatak uklapa jinglovima.",
                "Tracks keep their folder order. Bronxamp decides how many fit before the hit and uses jingles to fit the remainder."),
            new("Upozorenje da fali pesama nestane čim dodaš dovoljno.",
                "The missing-tracks warning clears once enough tracks have been added."),
        ]),
        new("beta", "5. 11. 2026.",
        [
        ],
        [
            new("Vreme bloka i emisije je okvirno: kreću odmah posle hita ili pesme, bez dopunskih jinglova. Samo hit dana se drži sata.",
                "Blocks and shows can start just after a hit or song without filler jingles. Only the hit follows the exact schedule."),
            new("Poslednje pesme dana smeju da odu do 15 minuta posle ponoći, umesto da se izostave.",
                "The last tracks can play up to 15 minutes past midnight instead of being cut from the schedule."),
            new("Jinglovi su na listi dana druge boje od pesama.",
                "Jingles and songs have different colours in the day list."),
        ]),
        new("beta", "5. 11. 2026.",
        [
            new("Dugme „Počni iznova“ briše raspored i složen dan za izabrani dan.",
                "Start over clears the schedule and the assembled day for the selected date."),
        ],
        [
            new("Ispravka: izbor špice i početnih jinglova se gubio kad se ponovo otvori ekran, pa je dan bio složen bez njih.",
                "Fixed the opening and first jingle selections being lost when reopening the page."),
            new("Ispravka: izabran jingl emisije se brisao na isti način.",
                "Fixed the selected show jingle being lost in the same way."),
            new("Kvačica „Bez prekida“ je uklonjena. Svaki folder u rasporedu dobija jinglove i hit, a gotov fajl se ne dira.",
                "Removed the Keep together checkbox. Each scheduled folder gets its jingles and hit, while complete recordings play intact."),
        ]),
        new("beta", "5. 11. 2026.",
        [
            new("Nov gornji deo: traka koja stalno pokazuje stanje dana, sat i šta svira.",
                "The new top bar continuously shows the day status, clock and current track."),
            new("Kartice Sledi i Zadato: šta ide sledeće i koliko ima do hita ili emisije.",
                "The Up next and Scheduled cards show what follows and the time until the next hit or show."),
            new("Ekran Na etru: dan uživo koji prati pesmu, sa prikazima Ceo dan, Samo pesme i Zadata vremena.",
                "The On air view follows playback and offers Full day, Songs only and Scheduled times views."),
            new("Dok dan traje, desno stoji Ostatak dana sa zadatim vremenima i krajem programa.",
                "During the active day, the right panel shows upcoming scheduled times and the programme end."),
            new("Folderi: muzika onako kako stoji na disku, sa stablom foldera.",
                "Folders displays the music using its on-disk folder tree."),
            new("Emitovano: dnevnik onoga što je stvarno odsvirano, po danima.",
                "Played records what actually went on air, grouped by date."),
            new("Desni klik na traku napretka skače na to mesto u pesmi. Dok dan traje, levi klik ne pomera pesmu.",
                "Right-click the progress bar to seek. Left-click does not seek while a day is on air."),
        ],
        [
            new("Levi meni je podeljen na Program, Muzika i Izveštaj.",
                "The sidebar is divided into Program, Music and Reports."),
            new("Logo više nije u gornjem delu, a veliko vreme pokazuje koliko je još ostalo.",
                "The logo moved out of the header, and the large digits now show the time remaining."),
            new("Gornji deo je niži, pa spisak ima više mesta.",
                "The header is shorter to give the list more space."),
        ]),
        new("beta", "4. 11. 2026.",
        [
            new("Plejlista sa vremenom početka je sada blok: unutra idu jinglovi, a hit dana je prekine u svom terminu i ona nastavi.",
                "A playlist with a start time is a block with jingles. It pauses for a scheduled hit and resumes afterwards."),
            new("Kvačica „Bez prekida“ čuva folder u komadu. Gotov fajl se ne dira.",
                "Keep together plays a folder as a unit. Complete recordings are kept intact."),
            new("Ako blok ne stane do sledećeg, program kaže koje pesme je izostavio. Ako pesama zafali, sledeći blok kreće ranije.",
                "When a block is too long, Bronxamp lists the tracks left out. When it runs short, the next block starts earlier."),
        ],
        [
            new("Jingl pred hit ili emisiju sme da dođe i posle dve pesme, kad drugačije ne može da se uklopi.",
                "A jingle before a hit or a show can follow two songs when needed to fit the schedule."),
        ]),
        new("beta", "4. 11. 2026.",
        [
            new("Početak dana biraš ti: špicu, jingl za hit dana i jingl posle hita. Program ih pamti i sam ništa ne bira.",
                "Choose the opener, the hit jingle and the jingle after the hit. Bronxamp remembers the selections."),
        ],
        [
            new("Jingl ide tačno na svake tri pesme, a nijedan se u toku dana ne ponavlja.",
                "A jingle plays every three songs, without repeating during the day."),
            new("Fajl iz korena foldera sa šemom može da bude i emisija, a ne samo hit dana.",
                "A file in the root of the schedule folder can be a show as well as the hit."),
        ]),
        new("beta", "4. 11. 2026.",
        [
        ],
        [
            new("Blok hita dana kreće 15 sekundi pre termina, pa jingl ide u 10:59:45 za hit u 11h.",
                "The hit block begins 15 seconds early, so the jingle for an 11:00 hit starts at 10:59:45."),
        ]),
        new("beta", "4. 11. 2026.",
        [
            new("Novo: „Sastavi dan“. Ti daš pesme iz foldera sa šemom, hit dana i emisije sa vremenom, a program ubaci jinglove i hit dana i složi ceo dan sa tačnim vremenima.",
                "Build the day assembles the schedule from your music, hit and timed shows, adding jingles and assigning start times."),
            new("Pokrenut dan kreće sam u 08:59:45, svira po satu, preskače pesme ako kasni i sam nastavlja posle pada programa.",
                "A scheduled day starts at 08:59:45, follows the clock, skips tracks if late and resumes after a crash."),
            new("Jinglovi se čitaju iz foldera i sami dele po vrstama, a oznake se mogu ispraviti.",
                "Jingles are loaded from a folder and categorized automatically. You can correct each category."),
            new("Dnevnik: šta je stvarno odsvirano upisuje se za svaki dan.",
                "The daily log records what actually played."),
            new("Dok dan traje računar ne ide u spavanje, a nasumično i ponavljanje su zaključani.",
                "The computer stays awake while the day runs, and shuffle and repeat are locked."),
        ],
        [
        ]),
        new("beta", "4. 11. 2026.",
        [
            new("Nova kolona se pojavi posle trajanja, a prevlačenjem naziva u zaglavlju svaka kolona može da se pomeri gde hoćeš. Raspored se pamti.",
                "New columns appear after Duration. Drag column headings to reorder them, and the layout is remembered."),
        ],
        [
            new("Izvođač i naslov su u spisku pesama dve odvojene kolone.",
                "Artist and Title are separate columns in the track list."),
            new("I izvođač, naslov i trajanje mogu da se isključe.",
                "Artist, Title and Duration can also be hidden."),
        ]),
        new("beta", "4. 11. 2026.",
        [
            new("Desni klik na zaglavlje spiska (ili dugme sa zupčanikom) bira šta se još vidi: album, godina, žanr, broj pesme, puštano, poslednji put, dodato, omiljeno, format, bitrate, frekvencija, veličina, naziv fajla i folder. Širina kolona se menja prevlačenjem.",
                "Right-click the list header or click its gear to choose album, year, genre, track number, plays, last played, date added, favourite, format, bitrate, sample rate, size, filename or folder. Drag to resize columns."),
            new("Izabrane pesme mogu da se uklone iz spiska (desni klik, dugme na redu ili Delete). Fajlovi ostaju na disku, a sve se vraća dugmetom „Vrati uklonjeno“ u Podešavanjima.",
                "Remove selected tracks from the list using the context menu, row button or Delete. Files stay on disk, and Restore removed tracks is in Settings."),
        ],
        [
            new("Spisak pesama je zbijen i pokazuje samo „Izvođač - Naslov“ i trajanje.",
                "The track list is more compact and shows “Artist - Title” and duration."),
            new("Redovi u emisijama su takođe gušći.",
                "Show rows are more compact too."),
            new("Pri prvom pokretanju plejer još jednom pročita sve fajlove da bi saznao bitrate i frekvenciju, pa skeniranje potraje malo duže.",
                "The first scan reads all files again for bitrate and sample rate and can take a little longer."),
        ]),
        new("beta", "4. 11. 2026.",
        [
            new("Novo dugme „Pomoć“ u levom meniju (i taster F1): kratko uputstvo za sve delove programa.",
                "Help is available in the sidebar and via F1, with a quick guide to the app."),
            new("Novo dugme „O programu“: verzija, korišćene tehnologije i njihove licence.",
                "About shows the version, technologies and licences."),
        ],
        [
        ]),
        new("beta", "4. 11. 2026.",
        [
        ],
        [
            new("Logoi su bez crne pozadine.",
                "Removed the black background from the logos."),
            new("Ispod dugmadi za nasumično puštanje i ponavljanje stoji natpis, a uključeno dugme je narandžasto.",
                "Shuffle and repeat have labels, and enabled controls are orange."),
            new("Ispravka: kod nasumičnog puštanja album je uvek kretao od prve pesme, sada kreće od bilo koje.",
                "Fixed shuffle always starting an album with the first track."),
        ]),
        new("beta", "4. 11. 2026.",
        [
        ],
        [
            new("Kad ništa ne svira, u gornjoj traci stoji logo Bronxamp umesto praznog mesta.",
                "The top bar shows the Bronxamp logo while playback is stopped."),
        ]),
        new("beta", "4. 11. 2026.",
        [
            new("Logo Bronxamp: uvodni ekran pri pokretanju i vrh prozora „Šta je novo“.",
                "Added the Bronxamp logo to the startup screen and the What's new window."),
            new("Logo BronxSoft u Podešavanjima.",
                "Added the BronxSoft logo to Settings."),
        ],
        [
            new("Nova ikonica programa, sa crvenim X iz logoa.",
                "A new app icon uses the red X from the logo."),
        ]),
        new("beta", "4. 11. 2026.",
        [
        ],
        [
            new("Naziv se piše BronxSoft, sa velikim S: naslov prozora, prečica i svi tekstovi u programu.",
                "The name BronxSoft uses a capital S in the title bar, the shortcut and the app text."),
        ]),
        new("beta", "4. 11. 2026.",
        [
            new("Dugmad „Dodaj album“ i „Dodaj pesme“ na glavnom ekranu: muzika se bira sa diska, bez odlaska u Podešavanja.",
                "Add album and Add songs on the main screen let you choose music without opening Settings."),
            new("Muzika se može prevući u prozor iz Explorer-a, i fajlovi i folderi.",
                "Drag music files and folders into the window from File Explorer."),
            new("Dodata muzika odmah ide u red, a počinje da svira ako ništa ne svira.",
                "Added music goes into the queue and starts playing if the player is idle."),
            new("Pojedinačne pesme mogu biti bilo gde na disku, ne moraju da budu u folderu biblioteke.",
                "Individual tracks can be outside the library folders."),
        ],
        [
        ]),
        new("beta", "4. 11. 2026.",
        [
            new("Vidljiva dugmad: kad pređeš mišem preko albuma pojave se Pusti, Pusti sledeće, Dodaj u red, Prikaži pesme i Ukloni.",
                "Hover over an album to show Play, Play next, Add to queue, Show songs and Remove."),
            new("Isto na pesmama (Pusti sledeće, Dodaj u red), a u redu i u emisiji X briše pesmu.",
                "Tracks have Play next and Add to queue buttons, and the X removes tracks from the queue or show."),
            new("Album se može ukloniti iz biblioteke. Fajlovi na disku ostaju, a vraća se u Podešavanjima.",
                "Albums can be removed from the library and restored in Settings. Their files stay on disk."),
            new("Plejer javlja šta je dodato u red i šta sledi.",
                "The player reports what was queued and what plays next."),
        ],
        [
            new("Ispravka: omot je znao da nestane sa pločice posle promene veličine prozora.",
                "Fixed cover artwork occasionally disappearing when the window was resized."),
        ]),
        new("beta", "4. 11. 2026.",
        [
            new("Broj verzije prati funkcije, program je u beta fazi. Klik na verziju levo dole otvara ovaj prozor.",
                "The version number tracks features and fixes during beta. Click the version in the status bar to see this window."),
            new("Red pesama: desni panel prikazuje ceo red. Pesme se brišu tasterom Delete ili desnim klikom, može i ceo album. Dupli klik pušta pesmu.",
                "The right panel shows the full queue. Delete or right-click to remove tracks or albums, and double-click to play a track."),
            new("Dugme „Isprazni“ briše red, a „Sačuvaj kao emisiju“ pravi novu emisiju od njega.",
                "Clear empties the queue, and Save as a show creates a show from it."),
            new("U emisiji su dodati „Ukloni izabrano“, „Isprazni“ i „Ukloni ceo album iz emisije“.",
                "Shows now have Remove selected, Clear and Remove entire album actions."),
        ],
        [
            new("Program se sada zove BronxSoft Bronxamp: naslov prozora, prečica na desktopu i folder sa podacima. Biblioteka je preneta sama.",
                "The application name is now BronxSoft Bronxamp. The window, shortcut and data folder use the new name, and the library is migrated automatically."),
            new("Emisije više nisu unapred upisane: praviš samo one koje želiš, dugmetom „Nova emisija“. Prazne početne su uklonjene.",
                "The demo shows were removed. Create the shows you need with New show."),
            new("Ispravka: dugme „Sačuvaj“ u Podešavanjima nije radilo, pa se izlazilo samo preko „Otkaži“. Dodat je i X u uglu.",
                "Fixed Save in Settings and added a close button."),
            new("Ispravka: pauza pritisnuta dok se pesma učitava poništavala se, pa je pesma kretala iz početka.",
                "Fixed a pause requested while a track was loading being lost and causing playback to restart."),
        ]),
        new("beta", "4. 11. 2026.",
        [
            new("Windows integracija: medijski tasteri, kontrole na zaključanom ekranu i u prozoru za jačinu.",
                "Added Windows media keys, lock screen controls and controls in the volume flyout."),
            new("Dugmići na sličici na taskbaru i nedavni albumi u listi na desni klik.",
                "Added taskbar thumbnail controls and recent albums in the taskbar jump list."),
            new("Program se pokreće samo jednom: drugo pokretanje samo vraća prozor.",
                "Starting Bronxamp a second time brings the existing window forward."),
        ],
        [
        ]),
        new("alfa", "4. 11. 2026.",
        [
            new("Mini traka iznad taskbara kad se plejer smanji, sa vremenom, spektrom, napretkom i dugmićima.",
                "When minimized, the player shows a mini bar above the taskbar with timing, spectrum, progress and controls."),
        ],
        [
        ]),
        new("alfa", "4. 11. 2026.",
        [
            new("Statistika: najslušanije ove nedelje i meseca, albumi koji nisu puštani godinu dana.",
                "Statistics show this week's and month's most played music and albums not played in a year."),
            new("Preslušavanje na slušalicama, na drugom izlaznom uređaju, dok glavni svira.",
                "Cue tracks on a second output device while the main player keeps playing."),
            new("Podešavanja: folderi, prelaz, upozorenje, izlazi.",
                "Settings includes folders, crossfade, warnings and output devices."),
        ],
        [
        ]),
        new("alfa", "4. 11. 2026.",
        [
            new("Emisije sa imenom i bojom, spisak pesama i istorija emitovanja.",
                "Shows have a name, colour, track list and broadcast history."),
            new("Upozorenje ako je pesma puštana u istoj emisiji u poslednjih 8 nedelja.",
                "Bronxamp warns if a track was played in the same show during the past eight weeks."),
            new("Desni panel „Sledi“ i „KRAJ EMISIJE“: sat kada se emisija završava i preostalo vreme, sa prelazima.",
                "The right panel shows Up next and the projected end of the show, accounting for crossfades."),
        ],
        [
        ]),
        new("alfa", "4. 11. 2026.",
        [
            new("Gornja traka „sada svira“: omot, naslov, LCD vreme, spektar, dugmići i traka napretka.",
                "The Now playing bar shows cover art, title, LCD time, spectrum, controls and progress."),
            new("Boja trake se uzima sa omota.",
                "The bar takes its colour from the cover art."),
        ],
        [
        ]),
        new("alfa", "4. 11. 2026.",
        [
            new("Zid omota, plus prikazi Lista, A-Š i Godina. Klik na album pušta ga od prve pesme.",
                "A cover wall and List, A–Z and Year views. Clicking an album plays it from the first track."),
            new("Pretraga jednim poljem: „ekv 1983“, „metal 90-e“, bez obzira na kvačice i pismo.",
                "One search box handles queries such as “ekv 1983” and “metal 90-e” regardless of accents or script."),
        ],
        [
        ]),
        new("alfa", "4. 11. 2026.",
        [
            new("Biblioteka: skeniranje foldera u pozadini i praćenje izmena.",
                "The library scans folders in the background and watches for changes."),
            new("Stari tagovi se čitaju ispravno, a bez tagova se imena uzimaju iz foldera i fajla.",
                "Older tags are read correctly. Untagged tracks take their names from the folder and file."),
        ],
        [
        ]),
        new("alfa", "4. 11. 2026.",
        [
            new("Reprodukcija preko BASS-a: bez prekida između pesama i prelaz do 5 sekundi.",
                "BASS playback supports gapless transitions and crossfades up to five seconds."),
        ],
        [
        ]),
        new("alfa", "4. 11. 2026.",
        [
            new("Specifikacija i dizajn, bez koda.",
                "Initial specification and design."),
        ],
        [
        ]),
    ]);

    private static Verzija[] Numerisi(Verzija[] sve)
    {
        int novih = 0, dorada = 0, faza = 0;
        foreach (var v in sve.Reverse())
        {
            novih += v.Nove.Length;
            dorada += v.Dorade.Length;
            faza = v.PocetakRazvojneFaze ?? faza;
            v.RazvojnaFaza = faza;
            v.Broj = v.ObjavljenaOznaka ?? (v.Faza.Length > 0
                ? $"0.{novih}.{dorada}"
                : FormattableString.Invariant($"1.{v.RazvojnaFaza}.{novih}.{dorada}"));
        }
        return sve;
    }

    public static string Trenutna => Sve[0].Oznaka;

    /// <summary>The public release label embedded by the build.</summary>
    public static string BrojPrograma => Assembly.GetExecutingAssembly()
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";

    /// <summary>Y and Z of a preview, historical or stable edition.</summary>
    public static (int Nove, int Dorade) Brojevi(string broj)
    {
        var d = broj.Split('.');
        int y = d.Length == 3 ? 1 : 2;
        return (int.Parse(d[y]), int.Parse(d[y + 1]));
    }
}
