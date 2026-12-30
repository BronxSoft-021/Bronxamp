# Bronxamp 1.2.160.176

## English

### 1.2.160.176 (30 December 2026)

- **Voice alert.** The Android app announces a lost connection with a recorded voice.
- **One notification.** The phone shows status and alerts in one notification, and tapping it opens the same copy of the app.
- **Manual broadcasting.** The phone reports an interrupted broadcast even without a running day. A pause or stop is not a lost connection (needs the new program on the broadcasting computer).
- **Interruption test.** From the computer (**Settings → Phones**, simulate a stream interruption), or on the phone alone while the other computer broadcasts.
- **Two computers.** Faster handover between computers with separate tokens.
- **Fixed.** Delay measurement releases what it holds after an error.

### 1.2.157.169 (30 December 2026)

- **Microphone.** A microphone plugged into the second (right) input of the sound card is now heard on air.
- **Microphone button.** A click turns it on, the next one turns it off. F9 also works as hold-to-talk, and a short press no longer closes the microphone when the input is slow to open.
- **Measure delay.** On air shows how many seconds pass before a listener hears the desk.

### 1.2.156.166 (29 December 2026)

- **Android: countdown music.** The last strike now lands exactly on the start of the programme. The music begins 54 s before it.
- **Android: signing out.** Fixed the likely cause of the app not signing out.

### 1.2.156.164 (29 December 2026)

- **Podcasts.** A new page: add the RSS address of your show, listen to episodes and put them in the schedule at a time you choose. Episode titles of one show are written the same way ("Show #001 – Title") and listed by number. The **View** button chooses which shows are listed, whether description, date and length show, and downloaded episodes only.
- **Listening bar.** Time, −30 s, pause, +30 s, a slider and Stop for the episode you are listening to.
- **Columns.** On air has a **Columns** button (also a right click on the header): pick columns, basic or all, hide played songs, compact rows. Columns can be dragged, and their order and widths are remembered.
- **Two computers.** Monitoring follows the computer that is broadcasting. Update both computers and the phone server.
- **Android.** A new record icon, notifications that say what happened and why, and music in the last minute before the start.
- **Fixed.** Setup that asks for admin rights no longer starts the program as administrator, so its icon opens the running program again.

### 1.2.148.158 (26 December 2026)

- **Test monitoring in two minutes.** In **Settings → Phones**, enable reporting and save the connection. While the day and broadcasting are stopped, select **Monitoring test · 2 min**. All connected devices can receive test alerts. **Simulate a failed start** checks the alarm without playing audio or changing the schedule.
- **Scheduled start.** The Android countdown works from the moment a day is scheduled. With notifications enabled, the phone gives a one-minute reminder and confirms the start on playback. It warns if the computer is missing 35 seconds before the scheduled time or playback remains unconfirmed 5 seconds after it. Optional beeps cover the final five seconds while the app is open.
- **Daily schedule.** An external hit stays selected after a restart. A missing file blocks rebuilding to protect the saved schedule. Manually added shows, including those after midnight, stay with their chosen programme day.
- **Android.** Test alerts are labelled, the alert border respects system bars, and tapping the version opens the change history.

### 1.2.146.155 (26 December 2026)

- − After an update or a restart everything prepared for a day stays: the chosen hit, switched-off playlists, added shows and a day started for tomorrow, with its broadcast.

### 1.2.146.154 (26 December 2026)

- + The phone app shows its version and what is new (tap the version at the bottom of the screen).
- − The phone no longer reports a problem after the program is started without broadcasting: the program reports once and leaves.

### 1.2.145.153 (26 December 2026)

- Phones follow the broadcast only: the program connects a minute before it starts and leaves 30 s after it ends; the phone then says OFF AIR, with no alarm.

### 1.2.145.152 (26 December 2026)

- The On air list has Segment, Gain dB, Last played and End columns.
- A jingle palette on F2 to F8 plays over the music.
- An Android app, through your own server (folder Server), shows what is playing, turns green or blinking red and notifies when something is wrong. Accounts are managed in the program. Play, Pause and Stop only if you turn them on.
- In the Studio theme the seconds are written like the hours and minutes, without the round dial.
- News can be saved again (Save in Schedule news did not work in 1.2.139.149).
- Settings → Phones → Import from a file fills in the server address and token without typing.
- Phone settings have their own Phones tab in Settings.
- A new Magnetofon (tape recorder) theme: walnut and metal, two turning reels, two VU needles and a red ON AIR lamp.
- The Android app counts down to the start of the programme.

### Phase 2: themes, microphone and news

- The new **Console** theme joins Classic, Graphite and Studio: dark surfaces, orange details, a large clock and a collapsible Broadcast mixer.
- An optional **closing** plays last every day. The jingles around the first hit are picked by the program, different ones every day.
- **News** plays four times a day: from 9:00 before the hit of the day, or from 10:00.
- A **microphone button** next to ON AIR, and **F9**: hold to talk, or click to leave it on. The microphone goes only to the broadcast, never to the speakers.
- A **theme button** next to the volume switches the theme at once.
- **Build the day** uses the whole screen in two columns, with Start the day visible at once and clearly marked fields.
- Classic, Graphite and Studio each have their own top bar. The title and times no longer sit on top of the spectrum.
- The **ON AIR** button in the left corner turns green once Bronxamp is connected to the server. It works in every theme; one click starts or stops the broadcast.
- Music, Microphone and Master have independent gain and stereo level meters. Select a microphone, use the MIC button (orange MIC ON means live), enable Talkover to automatically duck music during speech, or enable the master Limiter. The microphone starts off when the application opens. Monitor is available if a separate headphones output is selected.
- The microphone has been checked by automated tests only, not yet with a real device. Try it off air first.
- The Windows x64 installer upgrades the regular Bronxamp installation. The portable ZIP can be extracted and run with `Bronxamp.exe`.

### App themes

- **Classic**, **Graphite** and **Studio** apply to the entire interface, from the sidebar and programme schedule to the library and player controls.
- In **Settings → General → App theme**, select a theme to preview it while music plays. **Save** or **OK** keeps the theme. **Cancel** restores the previous selection.
- If you use **Stop broadcasting**, Bronxamp keeps broadcasting off after restoring settings from a backup.

![Bronxamp with the Studio app theme](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.132.144/dizajn/app-theme-studio-en.png)

**+** new · **−** fix

**+** After a crash during the day the program starts again by itself and continues by the clock.<br>
**+** The activity log is in the left menu and is kept for 30 days.<br>
**+** The crossfade between songs can work while a built day plays.<br>
**+** Normalization evens out the jingles too.<br>
**+** The icon next to the clock has a frame in the colour of the connection.<br>
**+** Starting the day with broadcasting off asks whether to turn it on.<br>
**+** A Windows notification tells you when the server connection drops and when it is back.<br>
**+** Late-night shows can be added while the programme is running.<br>
**−** A power cut can no longer wipe the settings or stop the day from carrying on.<br>
**−** A stopped day stays stopped even if its file is damaged.<br>
**−** A file lost when saving is cut off is restored from the copy beside it.<br>
**−** The activity log counts every error of the day, also past 5,000 entries.<br>
**−** The encoder starts opening the source connection in the background.<br>
**−** Turning broadcasting off and on again no longer waits out an old pause.<br>
**−** After a failed connection, the retry pause is capped at 15 seconds.<br>
**−** The day continues after Windows restarts, once you open Bronxamp.<br>
**−** A short pause before a fixed time no longer drops the connection.<br>
**−** The icon's tooltip follows the current track and the state of the broadcast.<br>
**−** The bottom bar counts down to the end of the segment and names the next scheduled item.<br>
**−** A block is put together from the lengths of all the songs in its folder.<br>
**−** Slots after midnight belong to the previous evening's schedule.<br>
**−** The version list marks new features with + and fixes with −.

### Activity log in the left menu

- Open **Reports → Activity log**. Errors are red and always visible. **Details** adds every song, title and connection attempt.
- A red number next to the entry counts the new errors and goes away once you look at them.
- Entries are kept on the computer for 30 days, by day, so last night can still be read after a restart.

### Short pauses keep the connection

- When the day waits for a fixed time and the next item is at most 60 seconds away, the server connection stays open and listeners hear silence. It used to close and reconnect.
- In a longer pause the connection closes until the music starts, so the server's Auto DJ can take over.

### Crossfade during the day

- Turn on **Settings → Crossfade while the day plays too** and build the day again. The crossfade length comes from the slider above it.
- Only two songs in a row overlap. Jingles, the hit of the day, news and shows play from the first second to the last.
- The schedule takes the crossfades into account, so the hit of the day keeps its slot. The option is off by default.

### Jingles as loud as the songs

- With **Normalize loudness** on, Bronxamp measures the jingles, and the songs and hit of the day that are not in the library, by itself in the background. It measures a file again only when it changes.
- Loud jingles come down to the target. Quiet ones go up as far as their peaks allow. Recorded shows and news keep their own level.

### Icon next to the clock

- A coloured frame shows the connection while the window is hidden: green when connected, yellow while connecting, red when the connection drops and grey while waiting for music. No frame means broadcasting is off.
- The tooltip follows the current track and the state of the broadcast.

### Late-night shows

- Schedule a recording for a time like **00:04** on the preceding evening's programme. If the previous item runs late, the show waits and plays in full.
- While the programme is running, enter the time in **Build the day → Late-night show time** and select **Add late-night show**. Bronxamp appends the recording and displays its planned start.
- Broadcasting stays enabled while the show waits to start and while it plays. It also resumes if Bronxamp restarts after midnight. Help covers both workflows in English and Serbian.
- Google Calendar import offers slots after midnight with the preceding evening, including shows that cross midnight.
- If midnight has just passed and the programme is still playing, you can still add a show for **00:00**. It goes right after the last item.

### Fitting songs before the hit of the day

- Bronxamp now works with the lengths of all the songs in the folder, not just the last few. With two or three spare songs it calculates which to leave out, so the next slot is met within a second or two. The other songs keep their order.
- A music block can use unplayed songs from its own folder when the next song is too long. Bronxamp also selects intro jingles that bring the hit closer to its scheduled start.
- Shows set to **Play in full** keep their order. If the block runs short, Bronxamp keeps the scheduled item at its set time and shows a warning for manual fill.

### Compact calendar import

- The import preview shows each slot on one row, with separate time and title columns. Long titles are available on hover.
- **Slot selection** shows either a folder or a recording. Use the music-note button to choose an audio file. **Play in full** has its own column.

![Compact calendar import preview](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.123.128/dizajn/calendar-import-en.png)

### Calendar import, manual fills and stream diagnostics

- **Build the day** shows calendar entries and the programme schedule side by side. Each entry shows its source folder, which you can change for the selected date. Matching accepts minor typos and different word order. Equally close suggestions are left for manual selection.
- A shortage in the schedule offers the block's folder and **Choose another folder**. Check songs and their total duration, then insert them at the shortage. The selection must fit before the next scheduled item.
- Manual track changes and playback resumes send the current artist and title to the stream. **Activity log → Detailed** shows the outcome. **Errors only** filters the display, and copying the last 10 minutes includes the context.
- Windows x64 downloads include the installer and a portable ZIP. Help and **What's new** cover the changes in both languages.

The sections below describe earlier Phase 1 releases.

### Compact On air screen and live diagnostics

- The top bar shows the current track, time remaining and next item. The stream checks and **Activity log** share one row, giving the programme schedule the full workspace.
- Open **Activity log** to watch events and errors during the current run, mark a moment and copy the last 10 minutes.
- The countdown during playback follows the expected start of the next scheduled block. The display shows when the block is waiting for the current item to finish.

![Compact On air screen](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.121.125/dizajn/on-air-compact-en.png)

### Countdown and system tray

- The top bar counts down while Bronxamp waits for the scheduled start or the next item after a gap.
- While the day is running or broadcasting is on, **X** hides the window in the system tray. Click the Bronxamp icon next to the clock to restore the window. When both are stopped, **X** closes the program.

### Original On air skins

These screenshots show the original On air designs before the themes were extended to the rest of the app.

- **Graphite:** graphite panels, an amber clock and digits, a segmented spectrum and a segmented stereo meter.
- **Studio:** the same layout and sizes as Graphite, with blue-black panels and an ice-blue clock, digits and spectrum.
- **Classic:** the original look, still the default.

![On air screen with the Studio skin](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.120.121/dizajn/on-air-studio-en.png)

![On air screen with the Graphite skin](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.120.121/dizajn/on-air-graphite-en.png)

### Shorter version number

Versions are now `1.F.Y.Z`, without the date. Releases already published with a date keep their number.

The sections below cover the earlier Phase 1 releases.

### Schedule and broadcasting fixes

- When the schedule has a gap, the next scheduled item waits for its set time. The warning clears after you fill the gap manually.
- Listener audio checks identify Bronxamp in requests to the public stream. Track metadata is sent in the background so a slow reply does not delay preparation of the next track.
- **Build the day** keeps **Add from disk** available for schedule sources. The empty library points to **+ Add album** in the toolbar. The channel label is larger and has more room for long names.

A short live test confirmed the scheduled starts, automatic reconnect and return of audible audio after the forced outage. Intermittent silence also occurred at the listener URL while the encoder was connected. Its cause is still open, and the multi-hour acceptance check is pending.

### Help update

Press **F1** to open Help. Serbian and English now cover channel setup, listener audio checks, missing schedule files, show jingles, loudness normalization and scheduled playback statistics. Help search gives exact phrases such as “Show jingle” priority. Updating and checking both languages is now part of the [release checklist](https://github.com/BronxSoft-021/Bronxamp/blob/main/ROADMAP.md#help-and-translation-check).

### What changed in Phase 1 and why

- **On air puts the next decision in view.** The current and next tracks, time remaining, encoder connection and listener audio are visible together. Operators can tell whether the server is connected and whether listeners are receiving audible audio.
- **Broadcast settings work with channel profiles.** Save separate Icecast or SHOUTcast channels, each with its own source credentials, MP3 settings and listener URL. The selected channel receives the main mix. Older station settings are migrated into profiles.
- **Manual start checks the schedule.** Missing and unreadable files are flagged before playback begins. Saved schedules with legacy crossfade timings use gapless timing in On air.
- **Scheduled tracks use existing loudness measurements and appear in statistics.** This applies to new plays, including recordings loaded directly from disk. Existing text logs remain available as archives.
- **Show jingles and calendar import are simpler.** A manual jingle choice can be reused for later episodes. Google Calendar import uses the private iCal address. The old OAuth route and the unused AAC choice were removed.
- **The version includes the development phase.** In `1.F.Y.Z`, `F` is the phase and both change counters continue across releases.

![On air overview in English](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.118.112.13.12.2026/dizajn/on-air-phase-1-en.png)

![Broadcast channels in English](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.118.112.13.12.2026/dizajn/broadcast-channels-en.png)

In **Settings → Broadcasting**, add a channel or select a migrated one. Use the external encoder details from your provider. Enter the direct listener URL separately. Source connections use a plain TCP ingest endpoint. Listener checks accept HTTP and HTTPS.

Local verification covers schedule logic, migration, translations, Icecast SOURCE and PUT, and SHOUTcast login. A multi-hour rehearsal on a test station remains the last operational acceptance check. [Development roadmap](https://github.com/BronxSoft-021/Bronxamp/blob/v1.1.118.112.13.12.2026/ROADMAP.md)

---

## Srpski

### 1.2.160.176 (30. 12. 2026)

- **Glasovno upozorenje.** Android aplikacija prekid veze javlja snimljenim glasom.
- **Jedno obaveštenje.** Telefon stanje i upozorenja drži u jednom obaveštenju, a dodir na njega otvara isti primerak aplikacije.
- **Ručno emitovanje.** Telefon javlja prekid i kad dan nije pokrenut. Pauza i stop nisu prekid veze (potreban je novi program na računaru koji emituje).
- **Proba prekida.** Sa računara (**Podešavanja → Telefoni**, simuliraj prekid strima), ili samo na telefonu dok drugi računar emituje.
- **Dva računara.** Brža predaja nadzora između računara sa zasebnim ključevima.
- **Popravljeno.** Merenje kašnjenja oslobađa ono što drži i posle greške.

### 1.2.157.169 (30. 12. 2026)

- **Mikrofon.** Mikrofon priključen na drugi (desni) ulaz zvučne kartice sada se čuje u emitovanju.
- **Dugme za mikrofon.** Klik ga uključuje, sledeći isključuje. F9 radi i na držanje, a kratak pritisak više ne gasi mikrofon kada se ulaz sporo otvara.
- **Izmeri kašnjenje.** Na ekranu U etru pokazuje posle koliko sekundi slušalac čuje ono što ide iz programa.

### 1.2.156.166 (29. decembar 2026.)

- **Android: muzika za odbrojavanje.** Poslednji udarac sada pada tačno na početak programa. Muzika kreće 54 s ranije.
- **Android: odjava.** Ispravljen verovatni uzrok zbog kog aplikacija nije htela da se odjavi.

### 1.2.156.164 (29. decembar 2026.)

- **Podkasti.** Nova strana: dodaj RSS adresu svoje emisije, slušaj epizode i ubaci ih u šemu u vreme koje izabereš. Nazivi epizoda iste emisije su ujednačeni („Ime #001 – Naslov“) i poređani po broju. Dugme **Prikaz** bira koje emisije se vide, da li piše opis, datum i trajanje, i samo skinute.
- **Traka za slušanje.** Vreme, −30 s, pauza, +30 s, klizač i Zaustavi za epizodu koju slušaš.
- **Kolone.** U etru ima dugme **Kolone** (isto i desni klik na zaglavlje): izbor kolona, samo osnovne ili sve, sakrij odsvirano, zbijeni redovi. Kolone se premeštaju prevlačenjem, a redosled i širine se pamte.
- **Dva računara.** Nadzor prelazi na računar koji emituje. Ažuriraj oba računara i server za telefone.
- **Android.** Nova ikonica (ploča), obaveštenja kažu šta se desilo i zašto, i muzika u poslednjem minutu pred početak.
- **Ispravljeno.** Instalacija koja traži administratorska prava više ne pokreće program kao administrator, pa ikonica opet otvara pokrenut program.

### 1.2.148.158 (26. 12. 2026.)

- **Proba nadzora za dva minuta.** U **Podešavanja → Telefoni** uključi slanje stanja i sačuvaj vezu. Dok dan i emitovanje miruju, klikni **Proba nadzora · 2 min**. Svi povezani uređaji mogu da dobiju probna obaveštenja. Opcija **Simuliraj neuspešan početak** proverava alarm bez puštanja muzike i menjanja šeme.
- **Zakazani početak.** Android odbrojava od zakazivanja dana. Uz uključena obaveštenja telefon najavljuje poslednji minut i potvrđuje početak kad program zasvira. Upozorava ako se računar ne javi 35 sekundi pre termina ili početak nije potvrđen 5 sekundi posle termina. Dok je aplikacija otvorena, možeš uključiti zvučne signale za poslednjih pet sekundi.
- **Dnevna šema.** Hit iz drugog foldera ostaje izabran posle restarta. Ako fajl nedostaje, program zaustavlja ponovno slaganje da sačuva prethodnu šemu. Ručno dodate emisije, uključujući one posle ponoći, ostaju uz izabrani programski dan.
- **Android.** Probna obaveštenja imaju jasnu oznaku, okvir upozorenja prati sistemske trake, a dodir na verziju otvara istoriju izmena.

### 1.2.146.155 (26. 12. 2026.)

- − Posle ažuriranja ili ponovnog pokretanja ostaje sve što je spremljeno za dan: izabrani hit, isključene plejliste, dodate emisije i dan pokrenut za sutra, zajedno sa emitovanjem.

### 1.2.146.154 (26. 12. 2026.)

- + Aplikacija na telefonu pokazuje svoju verziju i šta je novo (dodir na verziju na dnu ekrana).
- − Telefon više ne javlja problem posle pokretanja programa koji ne emituje: program se jednom javi i odjavi.

### 1.2.145.153 (26. 12. 2026.)

- Telefoni se javljaju samo oko emitovanja: program se povezuje minut pre početka, a odjavljuje 30 s posle kraja; na telefonu tada piše NE EMITUJE, bez uzbune.

### 1.2.145.152 (26. 12. 2026.)

- U etru lista ima kolone Segment, Jačina dB, Puštano i Kraj.
- Jingl paleta na F2 do F8 ide preko muzike.
- Android aplikacija preko vašeg servera (folder Server) pokazuje šta svira, zeleno ili crveno koje blinka, i javlja kad nešto nije u redu. Nalozi se vode iz programa. Play, Pauza i Stop samo ako ih uključite.
- U temi Studio sekunde su ispisane kao sati i minuti, bez okruglog brojčanika.
- Vesti mogu ponovo da se sačuvaju (u 1.2.139.149 „Sačuvaj“ u Podesi vesti nije prolazilo).
- Podešavanja → Telefoni → Uvezi iz fajla popunjava adresu i token, bez kucanja.
- Telefoni imaju svoju karticu u Podešavanjima.
- Nova tema Magnetofon: drvo i metal, dva koluta trake koja se okreću, dve VU igle i crvena lampa U ETRU.
- Android aplikacija odbrojava do početka programa.

### Faza 2: teme, mikrofon i vesti

- Nova tema **Console** stoji pored tema Classic, Graphite i Studio: tamne površine, narandžasti detalji, veliki sat i sklopivi Mikser emitovanja.
- **Špica za kraj dana**, ako je imaš, ide poslednja svakog dana. Jinglove uz prvi hit program bira sam, svaki dan druge.
- **Vesti** idu četiri puta dnevno: od 9h pre hita dana ili od 10h.
- **Dugme za mikrofon** pored U ETRU i taster **F9**: drži dok govoriš, ili klikni da ostane uključen. Mikrofon ide samo u emitovanje, nikad na zvučnike.
- **Dugme za temu** pored jačine zvuka menja temu odmah.
- **Sastavi dan** koristi ceo ekran u dve kolone, Pokreni dan se vidi odmah, a polja su jasno označena.
- Classic, Graphite i Studio imaju svaka svoju gornju traku. Naslov i vremena više ne stoje preko talasa.
- Dugme **U ETRU** u levom uglu pozeleni kad se program poveže na server. Radi u svakoj temi, a jedan klik uključuje ili gasi emitovanje.
- Muzika, Mikrofon i Master imaju nezavisne klizače jačine i stereo merače nivoa. Izaberi mikrofon, koristi dugme MIC (narandžasto MIC ON znači da govor ide uživo), uključi Talkover za automatsko utišavanje muzike tokom govora ili uključi Limiter mastera. Mikrofon je isključen pri pokretanju programa. Monitor je dostupan kada je izabran poseban izlaz za slušalice.
- Mikrofon je proveren samo automatskim testovima, još ne sa pravim uređajem. Prvo ga probaj van etra.
- Windows x64 instalater nadograđuje redovnu instalaciju. Prenosivi ZIP raspakuj i pokreni `Bronxamp.exe`.

### Teme aplikacije

- **Classic**, **Graphite** i **Studio** važe za ceo interfejs, od bočnog menija i programske šeme do biblioteke i komandi plejera.
- U **Podešavanja → Opšte → Tema aplikacije** izaberi temu da je odmah vidiš dok muzika svira. **Sačuvaj** ili **OK** zadržava temu. **Otkaži** vraća prethodni izbor.
- Ako klikneš **Prekini emitovanje**, Bronxamp zadržava emitovanje ugašeno i nakon vraćanja podešavanja iz rezervne kopije.

![Bronxamp u temi Studio](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.132.144/dizajn/app-theme-studio-sr.png)

**+** novo · **−** ispravka

**+** Ako program pukne usred dana, sam se ponovo pokrene i nastavi po satu.<br>
**+** Dnevnik rada je u levom meniju i čuva se 30 dana.<br>
**+** Prelaz između pesama može da radi i dok svira složen dan.<br>
**+** Normalizacija ujednačava i jinglove.<br>
**+** Ikonica kod sata ima okvir u boji veze.<br>
**+** Kad pokreneš dan bez emitovanja, program pita da li da ga uključi.<br>
**+** Windows obaveštenje stiže kad veza sa serverom pukne i kad se vrati.<br>
**+** Noćna emisija može da se doda dok program traje.<br>
**−** Nestanak struje više ne može da obriše podešavanja ni da zaustavi nastavak dana.<br>
**−** Zaustavljen dan ostaje zaustavljen i kad mu se fajl ošteti.<br>
**−** Fajl koji nestane kad se čuvanje prekine vraća se iz kopije pored njega.<br>
**−** Dnevnik rada broji sve greške dana, i posle 5.000 zapisa.<br>
**−** Enkoder pokreće otvaranje veze sa serverom u pozadini.<br>
**−** Ponovno uključivanje emitovanja ne čeka zaostalu pauzu.<br>
**−** Posle neuspešnog povezivanja pauza do ponovnog pokušaja ograničena je na 15 sekundi.<br>
**−** Dan se nastavlja i posle restarta Windowsa, kad otvoriš Bronxamp.<br>
**−** Kratka pauza pred zadati termin više ne prekida vezu.<br>
**−** Uz ikonicu piše pesma koja sada svira i stanje emitovanja.<br>
**−** Donja traka odbrojava do kraja segmenta i piše šta je sledeće po satnici.<br>
**−** Blok se sastavlja po minutaži svih pesama iz foldera.<br>
**−** Termini posle ponoći pripadaju šemi prethodne večeri.<br>
**−** Spisak verzija obeležava novo znakom +, a ispravke znakom −.

### Dnevnik rada u levom meniju

- Otvori **Izveštaj → Dnevnik rada**. Greške su crvene i uvek se vide. **Detaljno** dodaje svaku pesmu, naslov i pokušaj povezivanja.
- Crveni broj pored stavke pokazuje koliko ima novih grešaka, a nestaje kad ih pogledaš.
- Zapisi se čuvaju na računaru 30 dana, po danima, pa sinoćni program vidiš i posle ponovnog pokretanja.

### Kratka pauza ne prekida vezu

- Kad program čeka zadati termin, a do sledeće stavke ima najviše 60 sekundi, veza sa serverom ostaje otvorena i slušaoci čuju tišinu. Ranije se prekidala, pa ponovo uspostavljala.
- Kod duže pauze veza se prekida dok muzika ne krene, pa na serveru može da preuzme Auto DJ.

### Prelaz tokom dana

- Uključi **Podešavanja → Prelaz i dok svira dan** i složi dan ponovo. Dužina prelaza je ona sa klizača iznad.
- Preklapaju se samo dve pesme zaredom. Jinglovi, hit dana, vesti i emisije idu od prve do poslednje sekunde.
- Program prelaze uračuna u satnicu, pa hit dana ostaje u svom terminu. Opcija je na početku isključena.

### Jinglovi glasni kao pesme

- Kad je uključeno **Normalizuj glasnoću**, Bronxamp sam u pozadini izmeri jinglove, kao i pesme i hit dana koji nisu u biblioteci. Fajl ponovo meri samo kad se promeni.
- Glasni jinglovi se spuštaju na cilj. Tihi se pojačavaju koliko im vrhovi dozvole. Snimljene emisije i vesti zadržavaju svoju glasnoću.

### Ikonica kod sata

- Obojen okvir pokazuje vezu dok je prozor sakriven: zelen kad je program povezan, žut dok se povezuje, crven kad veza pukne i siv dok čeka muziku. Bez okvira je emitovanje isključeno.
- Tekst ikonice prati pesmu koja svira i stanje emitovanja.

### Noćne emisije

- Snimak za termin poput **00:04** dodaj u programsku šemu prethodne večeri. Ako prethodna stavka potraje, emisija čeka i ide cela.
- Dok program traje, upiši termin u **Sastavi dan → Vreme noćne emisije** i klikni **Dodaj noćnu emisiju**. Bronxamp dodaje snimak na kraj šeme i prikazuje planirani početak.
- Emitovanje ostaje uključeno dok emisija čeka početak i dok se reprodukuje. Vraća se i ako se Bronxamp ponovo pokrene posle ponoći. Pomoć opisuje oba postupka na srpskom i engleskom.
- Uvoz iz Google kalendara nudi termine posle ponoći uz prethodno veče, kao i emisije koje prelaze ponoć.
- Ako je ponoć tek prošla, a program još svira, emisiju možeš da dodaš i za **00:00**. Ide odmah posle poslednje stavke.

### Slaganje pesama pred hit dana

- Bronxamp sada računa sa minutažom svih pesama iz foldera, a ne samo poslednjih nekoliko. Uz dve ili tri pesme viška izračuna koje da izostavi, pa sledeći termin pogađa u sekundu ili dve. Redosled ostalih pesama ne menja.
- Muzički blok može da uzme neiskorišćene pesme iz svog foldera ako je sledeća pesma preduga. Bronxamp bira i najavne džinglove tako da se početak hita bolje uklopi u satnicu.
- Emisije označene kao **Pusti celo** zadržavaju redosled. Ako fali muzike, sledeća zakazana stavka čeka svoj termin, a upozorenje ostaje za ručnu dopunu.

### Kompaktni pregled uvoza kalendara

- Svaki termin staje u jedan red, a vreme i naziv imaju svoje kolone. Duži naziv vidiš kad zadržiš miš preko njega.
- Kolona **Izbor za termin** prikazuje folder ili snimak. Audio fajl biraš dugmetom s notom. **Pusti celo** ima svoju kolonu.

![Kompaktni pregled uvoza kalendara](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.123.128/dizajn/calendar-import-sr.png)

### Uvoz kalendara, ručna dopuna i dijagnostika strima

- **Sastavi dan** prikazuje termine iz kalendara i programsku šemu jedan pored drugog. Uz svaki termin vidiš izvorni folder i možeš da ga promeniš za izabrani datum. Uparivanje prihvata sitne greške u kucanju i drugačiji redosled reči. Kad su predlozi jednako dobri, folder biraš ručno.
- Kad fali muzike, šema nudi folder tog bloka i dugme **Izaberi drugi folder**. Označi pesme, proveri zbir trajanja i ubaci ih na mesto upozorenja. Pesme moraju da stanu pre sledećeg zakazanog termina.
- Pri ručnoj promeni pesme ili nastavku reprodukcije šalju se trenutni izvođač i naslov. Ishod se vidi u **Dnevnik rada → Detaljno**. **Samo greške** sužava prikaz, a kopiranje poslednjih 10 minuta zadržava i okolne zapise.
- Za Windows x64 dostupni su instalater i prenosivi ZIP. Pomoć i **Šta je novo** opisuju promene na oba jezika.

Delovi ispod opisuju ranija izdanja prve faze.

### Kompaktni ekran U etru i praćenje rada

- Gornja traka prikazuje trenutnu pesmu, preostalo vreme i sledeću stavku. Provere strima i **Dnevnik rada** dele jedan red, pa programska šema ima celu širinu radnog prostora.
- Otvori **Dnevnik rada** da uživo pratiš događaje i greške iz te sesije, obeležiš trenutak i kopiraš poslednjih 10 minuta.
- Odbrojavanje tokom reprodukcije prati očekivani početak sledećeg zakazanog bloka. Traka pokazuje i kada blok čeka kraj trenutne stavke.

![Kompaktni ekran U etru](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.121.125/dizajn/on-air-compact-sr.png)

### Odbrojavanje i ikonica pored sata

- Gornja traka odbrojava dok Bronxamp čeka zakazani početak ili sledeću stavku posle rupe u rasporedu.
- Dok program dana traje ili je emitovanje uključeno, **X** sklanja prozor među ikonice pored sata. Klikni na ikonicu Bronxampa da vratiš prozor. Kada su dan i emitovanje zaustavljeni, **X** zatvara program.

### Prvobitni izgledi ekrana U etru

Slike prikazuju prvobitne izglede ekrana U etru pre nego što su teme proširene na ostatak aplikacije.

- **Graphite:** grafitni paneli, jantarni sat i brojevi, segmentni spektar i segmentni stereo metar.
- **Studio:** isti raspored i iste veličine kao Graphite, sa plavo-crnim panelima i ledeno plavim satom, brojevima i spektrom.
- **Classic:** dosadašnji izgled, i dalje podrazumevan.

![Ekran U etru u izgledu Studio](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.120.121/dizajn/on-air-studio-sr.png)

![Ekran U etru u izgledu Graphite](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.120.121/dizajn/on-air-graphite-sr.png)

### Kraća oznaka verzije

Oznaka je sada `1.F.Y.Z`, bez datuma. Izdanja koja su već objavljena sa datumom zadržavaju svoju oznaku.

Delovi ispod opisuju ranija izdanja prve faze.

### Ispravke satnice i emitovanja

- Kada u šemi ostane rupa, sledeća zakazana stavka čeka svoj termin. Upozorenje nestaje kad ručno popuniš rupu.
- Provera zvuka kod slušaoca identifikuje Bronxamp u zahtevu javnom strimu. Slanje izvođača i naslova ide u pozadini, pa spor odgovor servera ne zadržava pripremu sledeće pesme.
- Za izvore u ekranu **Sastavi dan** služi **Dodaj sa diska**. Prazna Biblioteka upućuje na **+ Dodaj album** u gornjoj traci. Oznaka kanala je veća i ima više prostora za duže nazive.

Kratka proba uživo potvrdila je zakazane početke, automatsko ponovno povezivanje i povratak zvuka posle kontrolisanog prekida. Na adresi slušaoca javljala se i povremena tišina uz aktivnu vezu enkodera. Uzrok još nije utvrđen, a završna višesatna provera ostaje otvorena.

### Dopunjena pomoć

Pritisni **F1** da otvoriš Pomoć. Srpsko i englesko uputstvo sada pokrivaju podešavanje kanala, proveru zvuka kod slušaoca, nedostupne fajlove u šemi, džinglove emisija, normalizaciju i statistiku programskog dana. Pretraga pomoći daje prednost tačnim izrazima, na primer „Jingl emisije“. Provera oba jezika je sada deo [pravila za objavu](https://github.com/BronxSoft-021/Bronxamp/blob/main/ROADMAP.md#provera-pomoći-i-prevoda).

### Šta je promenjeno u prvoj fazi i zašto

- **U etru daje pregled na jednom mestu.** Trenutna i sledeća pesma, preostalo vreme, veza enkodera i stanje zvuka kod slušaoca vide se zajedno. Operater može da razlikuje uspešnu prijavu na server od stvarnog zvuka na izlazu.
- **Emitovanje koristi profile kanala.** Sačuvaj odvojene Icecast ili SHOUTcast kanale sa sopstvenim podacima za prijavu, MP3 kvalitetom i adresom slušaoca. Glavni miks ide na izabrani kanal. Stari podaci stanica prenose se u profile.
- **Ručni start proverava šemu.** Nedostupni fajlovi i fajlovi koji ne mogu da se otvore označavaju se pre pokretanja. Stare šeme koje sadrže vremena sa preklopom sada se preračunavaju za etar bez preklopa.
- **Zakazane pesme koriste postojeća merenja glasnoće i ulaze u statistiku.** Ovo važi za nova puštanja, uključujući snimke dodate direktno sa diska. Stari tekstualni dnevnici ostaju arhiva.
- **Džinglovi emisija i kalendar su jednostavniji.** Ručni izbor džingla može da se koristi u budućim epizodama. Google kalendar se uvozi preko privatne iCal adrese. Uklonjeni su stari OAuth tok i AAC izbor koji nije imao svoj enkoder.
- **Oznaka verzije uključuje razvojnu fazu.** U formatu `1.F.Y.Z`, `F` je razvojna faza, a brojači izmena nastavljaju se kroz izdanja.

![Pregled U etru na srpskom](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.118.112.13.12.2026/dizajn/on-air-phase-1-sr.png)

![Kanali za emitovanje na srpskom](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.118.112.13.12.2026/dizajn/broadcast-channels-sr.png)

U **Podešavanja → Emitovanje** dodaj kanal ili izaberi preneti profil. Unesi podatke spoljnog enkodera koje daje servis. Direktnu adresu za slušanje unesi u posebno polje. Za slanje zvuka koristi TCP ulaz servisa. Za proveru zvuka kod slušaoca mogu se koristiti HTTP i HTTPS.

Lokalno su provereni šema, prenos podešavanja, prevodi i prijava preko Icecast SOURCE, Icecast PUT i SHOUTcast. Višesatna proba na test stanici ostaje završna provera u radu. [Plan razvoja](https://github.com/BronxSoft-021/Bronxamp/blob/v1.1.118.112.13.12.2026/ROADMAP.md#srpski)
