BRONXSOFT BRONXAMP

Muzički plejer za Windows u stilu Winampa/AIMP-a, ali čist i lep, sa programom za puštanje radija i emisijama.

Pokretanje: prečica "BronxSoft Bronxamp" na desktopu (publish\Bronxamp.exe).
Muzika se dodaje dugmadima "Dodaj album" i "Dodaj pesme" ili prevlačenjem iz Explorer-a. Čitanje ide u pozadini i plejer se koristi za to vreme.
Podaci: %APPDATA%\BronxSoft Bronxamp\ (biblioteka, emisije, istorija, omoti, greške).
Tasteri: razmak = pusti/pauza, Ctrl+F = pretraga, Esc u pretrazi = briše upit, Delete = briše iz reda ili emisije.

Šta je u ovom folderu:
- Bronxamp.csproj, Zvuk/, Podaci/, Vm/, Prikaz/, Sistem/   kod programa
- Testovi/                 provere (dotnet run --project Testovi)
- lib/x64/                 BASS DLL-ovi i BASSenc (besplatni za nekomercijalnu upotrebu) + lame.exe za MP3 na etru (LGPL)
- assets/                  ikonica (app.ico) i logoi (logo_bronxamp, logo_bronxsoft, uvod)
- Napravi publish.bat, Napravi precicu.bat, Napravi release.bat (zip + GitHub release)
- dizajn/                  slike ekrana + koncepti skinova
- skins/magnetofon/        spisak delova za prvi skin i opisi za generator slika
- fonts/                   LCD fontovi DSEG (besplatni, licenca OFL)

Kako dalje:
- Uputstvo za korišćenje je u programu (Pomoć) i u README.md, a plan razvoja u ROADMAP.md.
- Za skin: napravi delove po skins/magnetofon/README.md i ubaci ih u taj folder.

Verzije:
Cela istorija je u programu: klik na verziju levo dole (Verzije.cs).
- 1.2.160.176 (30. 12. 2026.): + mali Windows Nadzor prekid javlja glasom i ima probu prekida; − na telefonu se otvara samo jedan primerak aplikacije.
- 1.2.159.175 (30. 12. 2026.): + Proba nadzora simulira prekid strima sa glasom; + proba prekida na samom telefonu; − jedno obaveštenje na telefonu; − alarm i pri ručnom emitovanju, a ne pri pauzi i stopu; − brža predaja nadzora između dva računara; − čišćenje posle merenja kašnjenja i provera zvukova u APK-u.
- 1.2.158.169 (30. 12. 2026.): + Telefon prekid veze javlja snimljenim glasom.
- 1.2.157.169 (30. 12. 2026.): + Izmeri kašnjenje na ekranu U etru; - dugme za mikrofon samo na klik; - kratak F9 ga više ne gasi; - mikrofon na desnom ulazu kartice se sada čuje.
- 1.2.156.166 (29. 12. 2026.): − na telefonu muzika za odbrojavanje udara tačno na početak i odjava sa servera.
- 1.2.156.164 (28. 12. 2026.): + dugme Kolone, sakrij odsvirano i zbijeni redovi; + Prikaz u Podkastima; - desni klik na zaglavlje otvara izbor kolona.
- 1.2.153.163 (28. 12. 2026.): + ujednačeni nazivi epizoda podkasta.
- 1.2.152.163 (28. 12. 2026.): + izbor kolona desnim klikom; + traka za slušanje epizode (pauza, ±30 s, klizač); - epizoda se uvek može zaustaviti; - instalacija ne pokreće program kao administrator.
- 1.2.150.162 (28. 12. 2026.): - ista emisija podkasta ima jedno dugme; izbor kolona desnim klikom.
- 1.2.150.160 (28. 12. 2026.): + strana Podkasti (RSS, slušanje, ubacivanje u šemu).
- 1.2.149.160 (28. 12. 2026.): + kolone liste dana se premeštaju. - Širine i redosled kolona se pamte.
- 1.2.148.158 (26. 12. 2026.): + dvominutna proba nadzora i odbrojavanje na telefonu. Hit i ručno dodate emisije čuvaju se po datumu.
- 1.2.146.155 (26. 12. 2026.): − posle ažuriranja ostaje sve spremljeno za dan (hit, plejliste, emisije, pokrenut dan za sutra).
- 1.2.146.154 (26. 12. 2026.): + aplikacija na telefonu pokazuje verziju i šta je novo; − telefon ne javlja problem posle pokretanja programa koji ne emituje.
- 1.2.145.153 (26. 12. 2026.): − telefoni prate samo emitovanje: od minut pre početka do 30 s posle kraja, pa NE EMITUJE bez uzbune.
- 1.2.145.152 (26. 12. 2026.): + nova tema Magnetofon (koluti, VU igle, crvena lampa); − telefoni imaju svoju karticu u Podešavanjima; + aplikacija na telefonu odbrojava do početka programa; + adresa i token za telefone mogu da se uvezu iz fajla; − vesti mogu ponovo da se sačuvaju; + kolone Segment, Jačina, Puštano i Kraj u U etru; + jingl paleta F2-F8; + Android aplikacija preko vašeg servera (folder Server): zeleno/crveno, obaveštenja, a Play/Pauza/Stop samo ako ih uključite; − u Studiju sekunde kao brojke sata, bez kruga
- 1.2.139.149 (24. 12. 2026.): + tema Console sa mikserom; + mikrofon (dugme i F9) i dugme za teme; + špica za kraj dana; + vesti četiri puta dnevno, od 9h pre hita ili od 10h; − Sastavi dan koristi ceo ekran.
- 1.1.132.144 (21. 12. 2026.): + Classic, Graphite i Studio za ceo Bronxamp; − ručno ugašeno emitovanje ostaje ugašeno posle oporavka podešavanja.
- 1.1.131.143 (21. 12. 2026.): − zaustavljen dan se ne vraća kao pokrenut iz rezervne kopije; − fajl koji nestane pri prekinutom čuvanju vraća se iz kopije; − dnevnik rada broji sve greške i posle 5.000 zapisa; − uključivanje emitovanja ne zaustavlja prozor; − ponovno uključivanje ne čeka zaostalu pauzu; − novi pokušaj povezivanja najkasnije na 15 s.
- 1.1.131.137 (20. 12. 2026.): + ako program pukne usred dana, sam se ponovo pokrene i nastavi po satu; − podešavanja i složen dan imaju rezervnu kopiju, pa nestanak struje ne može da ih obriše; − dan se nastavlja i posle gašenja Windowsa.
- 1.1.130.135 (20. 12. 2026.): + Dnevnik rada u levom meniju, sa brojem novih grešaka i čuvanjem 30 dana; − kratka pauza pred zadati termin (do 60 s) više ne prekida vezu sa serverom.
- 1.1.129.134 (19. 12. 2026.): + prelaz između pesama i dok svira složen dan (kvačica u Podešavanjima, samo iz pesme u pesmu); + normalizacija ujednačava i jinglove.
- 1.1.127.134 (19. 12. 2026.): + noćne emisije, okvir ikonice u boji veze, pitanje za emitovanje pri pokretanju dana, Windows obaveštenja o vezi; − blok se sastavlja po minutaži svih pesama, donja traka odbrojava do kraja segmenta.
- 1.1.120.121 (15. 12. 2026.): oznaka verzije je kraća, 1.F.Y.Z bez datuma.
- 1.1.120.120 (14. 12. 2026.): Studio je koža istog rasporeda kao Classic i Graphite (plavo-crni paneli, ledeno plavi sat i brojevi), a ne poseban veći ekran.
- 1.1.120.119 (14. 12. 2026.): zbijeniji Studio prikaz, upozorenje samo za ono što tek dolazi.
- 1.1.120.118 (14. 12. 2026.): Studio i Graphite izgled (grafitni paneli, jantarni sat, segmentni spektar i metar).
- 1.1.118.113.13.12.2026 (13. 12. 2026.): ažurirana Pomoć na srpskom i engleskom za funkcije prve faze.
- 1.1.118.112.13.12.2026 (13. 12. 2026.): razvojna faza 1, pregled U etru, kanali za Icecast i SHOUTcast, trajni džinglovi emisija i stabilizacija programskog dana.
- 1.0.115.105.12.12.2026 (12. 12. 2026.): ispravljena oznaka izdanja na 1.0.Y.Z.DD.MM.GGGG.
- 1.1112.115.104 (11. 12. 2026.): prva verzija bez oznake beta, nova oznaka 1.DDMM.Y.Z; instalacija sama traži administratorska prava kad treba; emisija od više pesama dobija jingl na svakih 5 ili 6 pesama, a jingl ili pesma može ručno da se ubaci između njenih pesama.
- 0.114.103 beta  semafor: OK uz svaku napomenu (kod manjka pesama sivo dok se ne dopuni); prevlačenje jinglova i pesama u šemu, red „fali“ u šemi, iskorišćeni jinglovi bledi; sređena dugmad u Dodaj sa diska; Nazad sa Jinglova; meni Sastavi dan, Jinglovi, U etru; bez upozorenja u U etru; Google uvoz samo preko iCal adrese
- 0.110.100 beta  emitovanje ponovo šalje naslov pesme 20 i 45 s posle povezivanja (Zeno ne prima naslov uz samo povezivanje)
- 0.110.99 beta  podešavanja emitovanja: izbor učestanosti ima svoj red ispod kvaliteta, pa se kbps opet vidi
- 0.110.98 beta  emitovanje ima izbor učestanosti strima (44.1 kHz podrazumevano, 48, 32, 22.05 kHz ili Auto kao kartica); lame preuzorkuje, mikser i kartica ostaju na svojoj učestanosti
- 0.98.81 beta  plejlista je segment do hita, posle emisije kreće sledeći segment, polja početak i kraj uz plejliste, vreme okvirno po hitu
- 0.96.79 beta  blok ima kraj (2 h ili upisan), govorne emisije tačno i cele, X za vreme etra samo umanji, početak bloka na nekoliko sekundi
- 0.93.77 beta  emitovanje: Zeno test stanica, lokalni probni server ili pravi etar (svaki sa svojim podacima), test ton, oznaka TEST/U ETRU u traci
- 0.91.76 beta  pomoć: naslov i stavke menija prevedeni, nova tema „Podešavanja“ i opisi limitera i normalizacije
- 0.91.74 beta  normalizacija glasnoće: svaka pesma na istoj glasnoći (−14 LUFS), iz ReplayGain taga ili merenjem; dužina pesme ista
- 0.90.74 beta  limiter na izlazu miksera (vrhovi do −1,5 dB) — zaštita strima od klipovanja
- 0.89.74 beta  prelaz između pesama do 12 sekundi (ranije 5)
- 0.88.74 beta  pomoć, O programu i meniji na desni klik prevedeni; rečnik proširen
- 0.88.73 beta  jezik: srpski/engleski u Podešavanjima (menja odmah); prva faza prevoda — glavni prozor i Podešavanja
- 0.87.73 beta  U etru kao klasičan plejer: Ctrl+A, Delete, desni klik „Obriši izabrano/sve“ i dugme „Obriši sve“
- 0.86.73 beta  dugme „Isprazni dan“ briše sve iz dana i ostavlja prazan spisak da ga sastaviš iznova
- 0.85.73 beta  Red i Ostatak dana su samo tih prelaz iz crne u sivu (bez linija i sužavanja)
- 0.85.72 beta  Ostatak dana je isti 3D usek (dubina i tamo gde pesme idu) i skroluje se kad stavki ima mnogo
- 0.84.71 beta  red je kutija u perspektivi: pod se sužava u dubinu, vide se gornja ivica i oba boka, pesme tonu u mrak
- 0.83.70 beta  gornja traka je jedna kartica (sat, etar, sledi), red je ležište sa slotovima, mirnija paleta, zaobljenije pločice
- 0.80.69 beta  red u koji idu pesme je udubljen (blaga dubina); ivica se oboji dok prevlačiš muziku u prozor
- 0.79.68 beta  polje za vreme pored svakog foldera i fajla (Metronom...), trajanje foldera i bloka
- 0.76.66 beta  jednostavniji Sastavi dan: semafor, tri koraka, dan se slaže sam, vreme iz imena foldera, dan po satima
- 0.71.64 beta  u ponoć se emitovanje samo prekine (poslednja pesma se završi), na serveru nastavlja njegov Auto DJ
- 0.70.64 beta  Pusti sa praznim redom pušta spisak na ekranu (od izabrane pesme ili od prve)
- 0.70.63 beta  spektar po hercima (20 Hz - 20 kHz, 31 stubić sa oznakama); naslov po sredini trake, veća vremena levo i desno
- 0.69.62 beta  ako server ne primi naslov preko BASSenc-a, šalje se sam na /admin/metadata i odgovor ide u dnevnik
- 0.69.61 beta  posle ponovnog povezivanja naziv i izvođač se ponovo pošalju; naslov i izvođač u dva reda u traci
- 0.69.58 beta  naslov po sredini, spektar kao ekvilajzer (32 stubića sa vrhovima), vremena u uglovima spektra
- 0.69.56 beta  traka „U etru“ kao RadioBOSS: spektar preko cele širine, vremena levo/desno, tačke u pozadini
- 0.68.55 beta  strim više nije usporen (enkoder dobija frekvenciju kartice, ne fiksno 44,1 kHz)
- 0.68.53 beta  kad muzika stane emitovanje čeka (nije „veza pukla“), naziv se šalje jednom, razlog u dnevniku
- 0.68.50 beta  kolona „#“, uvezene pesme po folderu i broju iz imena (ne po abecedi), „U etru“
- 0.67.48 beta  emitovanje čeka muziku (ne otvara vezu dok ništa ne svira), razlog greške u dnevniku
- 0.67.46 beta  horizontalni merač nivoa u donjoj traci: zeleno do −3 dB, blagi prelaz u crveno do 0 dB
- 0.66.46 beta  traka za vezu nije rastegnuta preko celog prozora, kraći tekstovi stanja
- 0.66.45 beta  donji deo: jedna traka za vezu sa serverom (tačka, status, dugme), boja prati stanje
- 0.66.44 beta  veza se sama vrati na server, jasnije stanje emitovanja (Povezan na server, Veza pukla)
- 0.65.43 beta  emitovanje na Zeno.fm: dugme Uključi emitovanje, status u traci, Probno i Test veze, naziv pesme na etru
- 0.63.42 beta  kraći levi meni, pilule iznad Biblioteke i Statistike, Emisije imaju svoju stranu
- 0.62.41 beta  podaci za Zeno.fm u Podešavanjima, Ostatak dana i Kraj plejliste, razmak u jinglovima
- 0.61.38 beta  raspored kao u RadioBOSS-u: gore sat, Na etru i Sledi, dole pesma, dugmad i status, bez mini trake
- 0.58.36 beta  dan ide bez prelaza između pesama
- 0.58.35 beta  bez dodatnih jinglova, blok posle hita kreće odmah
- 0.58.34 beta  pesme se pomeraju unutar bloka da ne štrče, blok kreće do 30 sekundi od vremena
- 0.58.32 beta  program ne meša pesme, prevlačenje i desni klik u listi dana, izmene dok dan traje
- 0.54.29 beta  vreme bloka i emisije je okvirno, poslednje pesme smeju posle ponoći, jinglovi druge boje
- 0.54.26 beta  Počni iznova, izbor početka dana se više ne gubi, bez kvačice Bez prekida
- 0.53.23 beta  nov gornji deo, Na etru, Ostatak dana, Folderi, Emitovano, desni klik na traku
- 0.46.20 beta  plejliste sa vremenom kao blokovi sa jinglovima i hitom
- 0.43.19 beta  početak dana bira korisnik, jingl na svake tri pesme bez ponavljanja
- 0.42.17 beta  blok hita kreće 15 sekundi pre termina
- 0.42.16 beta  Sastavi dan: slaganje i puštanje dana po satu, jinglovi, dnevnik
- 0.37.16 beta  izvođač i naslov odvojeni, kolone se pomeraju prevlačenjem
- 0.36.14 beta  zbijen spisak pesama, izbor kolona, uklanjanje izabranih pesama
- 0.34.11 beta  dugmad Pomoć (F1) i O programu, spisak tehnologija i Licence.txt
- 0.32.11 beta  logoi bez pozadine, natpisi na dugmadima za nasumično i ponavljanje, nasumičan početak albuma
- 0.32.8 beta  logo u gornjoj traci kad ništa ne svira
- 0.32.7 beta  logoi Bronxamp i BronxSoft, uvodni ekran, nova ikonica
- 0.30.6 beta  naziv se piše BronxSoft, sa velikim S
- 0.30.5 beta  Dodaj album, Dodaj pesme i prevlačenje iz Explorer-a, dodata muzika ide u red
- 0.26.5 beta  vidljiva dugmad na albumima i pesmama, uklanjanje albuma iz biblioteke, ispravka nestajanja omota
- 0.22.4 beta  novi naziv BronxSoft Bronxamp, Šta je novo, upravljanje redom, emisije bez unapred upisanih, ispravke (Sačuvaj u Podešavanjima, pauza)
- 0.18.0 beta  sve funkcije specifikacije: reprodukcija bez prekida i crossfade, biblioteka, zid omota, pretraga, emisije sa KRAJ EMISIJE, statistika, preslušavanje, mini traka, Windows integracija
- 0.1.0 alfa  specifikacija i dizajn (bez koda)
