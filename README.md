# BronxSoft Bronxamp

Music player and internet radio automation for Windows.

**[Download the Windows installer, portable ZIP or Android APK](https://github.com/BronxSoft-021/Bronxamp/releases/latest)** · [What changed](RELEASE-NOTES.md) · [Development roadmap](ROADMAP.md)

**1.2.157.169** · Phase 2

**[English](#english) · [Srpski](#srpski)**

---

## English

A free music player and radio automation program for Windows. Build a daily schedule, cue music and
broadcast the main mix from the same application.

The program defaults to Serbian; English is chosen in **Settings**.
Press **F1** to open Help and search the instructions in the selected language.

### Screenshots

**Build the day: sources and the schedule side by side**

![Building the day: demo jingles on the left, the day's schedule on the right](dizajn/dodaj-sa-diska-en.png)

**On air** shows the current and next tracks, the countdown and an audio check from the listener URL.

![Compact On air screen with stream status and schedule](dizajn/on-air-compact-en.png)

Choose **Classic**, **Graphite**, **Studio** or **Console** with the theme button next to the volume, or in **Settings → General → App theme**. Console adds a broadcast mixer. In every theme, the microphone button or **F9** puts your voice on the broadcast: click the button to turn it on and off, or hold F9 to talk.

![Bronxamp with the Studio app theme](dizajn/app-theme-studio-en.png)

**Broadcast channels** keep source credentials and listener audio checks separate for each Icecast or SHOUTcast destination.

![Broadcasting settings and channel profiles](dizajn/broadcast-channels-en.png)

**Magnetofon theme**: walnut and metal, two reels that turn while the music plays, two VU needles and a red ON AIR lamp.

![The On air screen in the Magnetofon tape recorder theme](dizajn/tema-magnetofon.png)

**Library and player**

![Album wall, the queue and the player controls](dizajn/biblioteka-en.png)

Screenshots show a demo library.

### Features

**On-air automation**
- **Build the day:** put songs into the day's schedule folder, say which song is the hit of the day and when
  the shows start, and the program places the jingles (every three songs, none repeated during the day) and the
  hit of the day every two hours, and builds the whole day with an exact time for every item.
- A show made of several songs (an album, a concert) gets a jingle every 5 or 6 songs, spread evenly; a show of
  one file is never cut.
- A traffic light lists every item that needs attention on its own line. A note has its own OK button, and a
  shortage of songs goes away by itself once it is filled. The day-by-hours view shows what plays when.
- The menu follows the work: **Build the day**, **Jingles**, then **On air**.
- A time can be part of a folder name ("20.00 Koncertacija"), so nobody has to type it.
- The day follows the clock: the hit of the day starts within a few seconds of the hour, blocks and shows
  within half a minute of their time. After a crash or restart the program carries on from the item that
  should be playing by the clock.
- **Streaming** to Icecast or SHOUTcast servers through BASSenc and LAME. Save multiple channel profiles in
  **Settings → Broadcasting** and select one to send the main mix to. Enter the external encoder credentials
  supplied by your host and, separately, the direct listener URL for audio checks. Icecast supports SOURCE
  or PUT. SHOUTcast accepts a stream ID when your host provides one. Each profile has its own MP3 bitrate
  and sample rate. Use a plain TCP ingest endpoint. The listener URL may use HTTP or HTTPS.
- A log of what was really played and when.
- **Podcasts:** add an RSS address, listen to episodes and put them in the schedule.
- On air, choose the columns, hide played songs or use compact rows.

**Phones (optional)**
- **Test monitoring in two minutes.** In **Settings → Phones**, enable reporting and save the connection. While the day and broadcasting are stopped, select **Monitoring test · 2 min**. All connected devices can receive test alerts. **Simulate a failed start** checks the alarm without playing audio or changing the schedule.
- **Scheduled start.** The Android countdown works from the moment a day is scheduled. With notifications enabled, the phone gives a one-minute reminder and confirms the start on playback. It warns if the computer is missing 35 seconds before the scheduled time or playback remains unconfirmed 5 seconds after it. Optional beeps cover the final five seconds while the app is open.
- **Daily schedule.** An external hit stays selected after a restart. A missing file blocks rebuilding to protect the saved schedule. Manually added shows, including those after midnight, stay with their chosen programme day.
- **Android.** Test alerts are labelled, the alert border respects system bars, and tapping the version opens the change history.
- An Android app shows what is on air, counts down to the start of the programme and notifies when something is
  wrong. It goes through your own server (folder [Server](Server/README.md), Docker); no third-party service.
- Accounts are made in the program. Play, Pause and Stop work only if you turn them on. No skipping, no volume.
- A jingle palette on F2 to F8 plays a jingle over the music.

**Player**
- Library with folder scanning (MP3, FLAC, OGG, OPUS, M4A, WAV), cover wall, song list and one-field search
  ("ekv 1983", "metal 90-e").
- Gapless playback and crossfade, loudness normalization.
- Shows with history and a warning for recently played songs, statistics.
- Pre-listening on headphones while the main output plays.
- Spectrum by frequency (20 Hz - 20 kHz), level meter, media keys and Windows media controls.

### Building a day by hand

1. In **Build the day**, choose a date and click **Add from disk**. Sources and the schedule share one screen.
2. Drag a song or a jingle from the left and drop it into the schedule on the right; an orange line shows where
   it lands. **▶** cues on the headphones output, and the same button (**■**) stops it.
3. Where music is missing, the schedule has a yellow row **"— … missing until … —"**; drop a jingle or a song
   right on it. Items already in the day are faded, with their time in the **In schedule** column.
4. Without dragging: check items on the left, select a row and click **Insert before selected** or
   **Insert after selected**. **Add at end** is for an empty schedule or the end of the list.
5. In **Sources**, set the hit or schedule a recording. Select **Play in full** for an album or concert.
   A jingle's kind is changed on the **Jingles** page.

### Building a day from Google Calendar

1. In **Build the day**, select a date and the hit of the day. Add any recorded talk show.
2. On first use, paste the private iCal address in **Settings → General** (in Google Calendar:
   **Settings → Integrate calendar → Secret address in iCal format**). Bronxamp stores it encrypted. Then click
   **Import from Google Calendar** next to the date.
3. Review **Slot selection** beside each calendar entry and add the selected slots. Source choices apply to the selected date.
   **Schedule news** adds news at chosen times.
4. For a shortage, click **Add songs manually**. The schedule offers the block's folder, or use **Choose another folder**.
   Check the songs and their total duration, then click **Insert selected songs here**. Review the schedule before clicking **Start the day**.

![Compact calendar import preview](dizajn/calendar-import-en.png)

### In-app help

Press **F1** or click **?** at the bottom of the sidebar, and type a problem such as "no sound" or "not enough
music" into **Search help**.

### Download

- **Installer:** run `Bronxamp-<version>-Setup-win-x64.exe`. It installs for the current Windows account and
  adds Bronxamp to the Start menu. If an older Bronxamp is in Program Files, Setup asks for administrator rights
  by itself.
- **Portable:** extract the whole ZIP and run `Bronxamp.exe`.
- Both include .NET. Windows 10 version 2004 (build 19041) or later, or Windows 11, x64.
- The program is not code-signed, so SmartScreen may ask on the first run ("More info" → "Run anyway").
- Program data (library, settings, built days, log) is in `%APPDATA%\BronxSoft Bronxamp\`. The streaming
  password is stored encrypted and only the same Windows account on the same computer can read it.

### Version numbers

The current format is **1.F.Y.Z**. F is the development phase. Y counts new features and Z counts
fixes and refinements across all phases. Earlier editions keep their published version
numbers, some of which end with the release date.

### Building from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bat
dotnet build Bronxamp.csproj
dotnet run --project Testovi
```

`Napravi publish.bat` builds `publish\Bronxamp.exe` with everything it needs. The BASS libraries (x64) are in
`lib\x64`, from [un4seen.com](https://www.un4seen.com). For the installer, run `& '.\Napravi instalaciju.ps1'`
in PowerShell with [Inno Setup 6](https://jrsoftware.org/inno-setup/downloads) (`-Compiler` if `ISCC.exe` is
elsewhere); the output goes to `dist`.

The code is split into `Zvuk/` (sound: BASS, mixer, streaming), `Podaci/` (data: library, building the day,
settings), `Vm/` (view models), `Prikaz/` (WPF windows) and `Sistem/` (Windows integration). `Testovi/` holds
tests for sound, the day, the library and streaming, and a screen test that opens the real window. Names in the
code are in Serbian.

### License

Bronxamp's own code is licensed under **MIT** (see [LICENSE](LICENSE)). Parts by other authors keep their own
licenses; the list and full texts are in [Licence.txt](Licence.txt). Most importantly:

- **BASS, BASSmix, BASSFLAC, BASSOPUS and BASSenc** (Un4seen Developments) are free for **non-commercial**
  use only. Bronxamp is not sold and earns no money. Commercial use needs a license from
  [un4seen.com](https://www.un4seen.com).
- **LAME** (`lame.exe`) and **TagLib#** are under LGPL 2.1; they are separate files and can be replaced.
- The **DSEG** fonts are under the SIL Open Font License 1.1.
- ManagedBass, CommunityToolkit.Mvvm and Microsoft.Data.Sqlite are under MIT, and SQLite is public domain.

### Author

**BronxSoft**, Novi Sad. The program is free and has no ads.

---

## Srpski

Besplatan muzički plejer i program za emitovanje radija na Windowsu.

Podrazumevani jezik programa je srpski, a u **Podešavanjima** možeš izabrati engleski.
Pritisni **F1** da otvoriš Pomoć i pretražiš uputstvo na izabranom jeziku.

[Preuzmi instalater za Windows, prenosivi ZIP ili Android APK](https://github.com/BronxSoft-021/Bronxamp/releases/latest) · [Šta je promenjeno](RELEASE-NOTES.md#srpski) · [Plan razvoja](ROADMAP.md#srpski)

### Slike

**Sastavi dan: izvori i šema jedno pored drugog**

![Sastavi dan: demo jinglovi levo, programska šema desno](dizajn/dodaj-sa-diska.png)

**U etru** na jednom mestu prikazuje trenutnu i sledeću pesmu, odbrojavanje i rezultat provere zvuka na adresi slušaoca.

![Kompaktni ekran U etru sa statusom strima i programskom šemom](dizajn/on-air-compact-sr.png)

Izaberi **Classic**, **Graphite**, **Studio** ili **Console** dugmetom za temu pored jačine zvuka, ili u **Podešavanja → Opšte → Tema aplikacije**. Console ima i mikser emitovanja. U svakoj temi dugme za mikrofon ili **F9** pušta tvoj glas u emitovanje: klik na dugme ga uključuje i isključuje, a F9 možeš i da držiš dok govoriš.

![Bronxamp u temi Studio](dizajn/app-theme-studio-sr.png)

**Kanali za emitovanje** odvojeno čuvaju podatke za prijavu i adresu slušaoca za svaki Icecast ili SHOUTcast kanal.

![Podešavanja kanala za emitovanje](dizajn/broadcast-channels-sr.png)

**Tema Magnetofon**: drvo i metal, dva koluta koja se okreću dok svira, dve VU igle i crvena lampa U ETRU.

![Ekran U etru u temi Magnetofon](dizajn/tema-magnetofon.png)

**Biblioteka i plejer**

![Zid omota, red za puštanje i kontrole plejera](dizajn/biblioteka.png)

Slike su snimljene sa demonstracionom bibliotekom.

### Šta radi

**Program za etar**
- **Sastavi dan:** ubaciš pesme u folder sa šemom dana, kažeš koji je hit dana i u koje vreme idu emisije, a
  program sam ubaci jinglove (na svake tri pesme, nijedan se ne ponavlja u toku dana), hit dana na svaka dva
  sata i složi ceo dan sa tačnim vremenom svake stavke.
- Emisija od više pesama (album, koncert) dobija jingl na svakih 5 ili 6 pesama, ravnomerno; emisija od jednog
  fajla se nikad ne seče.
- Semafor nabraja svaku stvar koju treba srediti, u svom redu. Napomena ima svoje dugme OK, a manjak pesama
  nestaje sam kad se dopuni. Dan po satima pokazuje šta ide kad.
- Meni ide redom kako se radi: **Sastavi dan**, **Jinglovi**, pa **U etru**.
- Vreme može da stoji u imenu foldera („20.00 Koncertacija“), pa ne mora da se kuca.
- Dan ide po satu: hit dana kreće na nekoliko sekundi od punog sata, blokovi i emisije do pola minuta od svog
  vremena. Posle pada ili restarta program nastavlja od stavke koja po satu treba da svira.
- **Emitovanje** na Icecast ili SHOUTcast preko BASSenc i LAME. U **Podešavanja → Emitovanje** možeš sačuvati
  više kanala i izabrati jedan koji prima glavni miks. Podatke spoljnog enkodera uzmi od servisa. Za Icecast
  izaberi SOURCE ili PUT, a za SHOUTcast upiši ID strima ako ga servis daje. Svaki kanal ima svoj MP3 kvalitet,
  učestanost i direktnu adresu za slušanje. Za slanje zvuka koristi TCP ulaz servisa. Adresa slušaoca može biti
  HTTP ili HTTPS.
- Dnevnik emitovanog: šta je stvarno pušteno i kad.
- **Podkasti:** dodaš RSS adresu, slušaš epizode i ubaciš ih u šemu.
- U etru biraš kolone, sakrivaš odsvirano ili zbijaš redove.

**Telefoni (po želji)**
- **Proba nadzora za dva minuta.** U **Podešavanja → Telefoni** uključi slanje stanja i sačuvaj vezu. Dok dan i emitovanje miruju, klikni **Proba nadzora · 2 min**. Svi povezani uređaji mogu da dobiju probna obaveštenja. Opcija **Simuliraj neuspešan početak** proverava alarm bez puštanja muzike i menjanja šeme.
- **Zakazani početak.** Android odbrojava od zakazivanja dana. Uz uključena obaveštenja telefon najavljuje poslednji minut i potvrđuje početak kad program zasvira. Upozorava ako se računar ne javi 35 sekundi pre termina ili početak nije potvrđen 5 sekundi posle termina. Dok je aplikacija otvorena, možeš uključiti zvučne signale za poslednjih pet sekundi.
- **Dnevna šema.** Hit iz drugog foldera ostaje izabran posle restarta. Ako fajl nedostaje, program zaustavlja ponovno slaganje da sačuva prethodnu šemu. Ručno dodate emisije, uključujući one posle ponoći, ostaju uz izabrani programski dan.
- **Android.** Probna obaveštenja imaju jasnu oznaku, okvir upozorenja prati sistemske trake, a dodir na verziju otvara istoriju izmena.
- Android aplikacija pokazuje šta je u etru, odbrojava do početka programa i javlja kad nešto nije u redu. Ide
  preko tvog sopstvenog servera (folder [Server](Server/README.md), Docker), bez tuđih servisa.
- Nalozi se prave u programu. Play, Pauza i Stop rade samo ako ih uključiš. Nema preskakanja ni jačine.
- Jingl paleta na F2 do F8 pušta jingl preko muzike.

**Plejer**
- Biblioteka sa skeniranjem foldera (MP3, FLAC, OGG, OPUS, M4A, WAV), zid omota, spisak pesama i pretraga
  jednim poljem („ekv 1983“, „metal 90-e“).
- Reprodukcija bez prekida između pesama i crossfade, ujednačena glasnoća.
- Emisije sa istorijom i upozorenjem na skoro puštene pesme, statistika.
- Preslušavanje na slušalicama dok glavni izlaz svira.
- Spektar po hercima (20 Hz - 20 kHz), merač nivoa, medijski tasteri i kontrole Windowsa.

### Ručna priprema dana

1. U **Sastavi dan** izaberi datum i klikni **Dodaj sa diska**. Izvori i šema su na istom ekranu.
2. Uhvati pesmu ili jingl levo i spusti ga u šemu desno; narandžasta linija pokazuje gde pada. Dugme **▶**
   preslušava na izlazu za slušalice, a isto dugme (**■**) zaustavlja.
3. Gde fali muzike, šema ima žuti red **„— fali … do … —“**; spusti jingl ili pesmu baš na njega. Ono što je
   već u danu je bledo, sa vremenom u koloni **U šemi**.
4. Bez prevlačenja: označi levo, izaberi red i klikni **Ubaci pre izabranog** ili **Ubaci posle izabranog**.
   **Dodaj na kraj** je za praznu šemu ili kraj liste.
5. Iz panela **Izvori** postavljaš hit dana ili zakazuješ snimljenu emisiju. Za album ili koncert označi
   **Pusti celo**. Vrsta jingla se menja na strani **Jinglovi**.

### Priprema dana iz Google kalendara

1. U **Sastavi dan** izaberi datum i hit dana, pa dodaj gotovu govornu emisiju ako je ima.
2. Pri prvom povezivanju nalepi privatnu iCal adresu u **Podešavanja → Opšte** (u Google kalendaru:
   **Settings → Integrate calendar → Secret address in iCal format**). Bronxamp je čuva šifrovano. Zatim klikni
   **Uvoz iz Google kalendara** pored datuma.
3. Proveri **Izbor za termin** uz svaku stavku kalendara, pa potvrdi označene termine. Izbor izvora važi za izabrani datum.
   **Podesi vesti** dodaje vesti u izabrane termine.
4. Kad fali muzike, klikni **Ručno dodaj pesme**. Šema nudi folder tog bloka, a možeš i da klikneš **Izaberi drugi folder**.
   Označi pesme, proveri zbir trajanja i klikni **Ubaci označene pesme ovde**. Proveri šemu pre nego što klikneš **Pokreni dan**.

![Kompaktni pregled uvoza kalendara](dizajn/calendar-import-sr.png)

### Pomoć u programu

Pritisni **F1** ili klikni **?** pri dnu bočnog menija i u polje **Pretraži pomoć** upiši problem, na primer
„ne čujem slušalice“ ili „fali muzike“.

### Preuzimanje

- **Instalacija:** pokreni `Bronxamp-<verzija>-Setup-win-x64.exe`. Instalira se za trenutni Windows nalog i
  dodaje Bronxamp u meni Start. Ako je stariji Bronxamp u Program Files, instalacija sama traži
  administratorska prava.
- **Prenosiva verzija:** raspakuj ceo ZIP i pokreni `Bronxamp.exe`.
- Oba paketa uključuju .NET. Windows 10 verzija 2004 (build 19041) ili noviji, ili Windows 11, x64.
- Program nije digitalno potpisan, pa SmartScreen pri prvom pokretanju može da pita („Više informacija“ →
  „Svejedno pokreni“).
- Podaci programa (biblioteka, podešavanja, složeni dani, dnevnik) su u `%APPDATA%\BronxSoft Bronxamp\`.
  Lozinka za emitovanje se čuva šifrovana i može da je pročita samo isti Windows nalog na istom računaru.

### Brojevi verzija

Aktuelni format je **1.F.Y.Z**. F je razvojna faza. Y broji nove funkcije, a Z dorade i ispravke
kroz sve faze. Prethodna izdanja zadržavaju svoje objavljene oznake, od kojih se neke završavaju datumom.

### Pravljenje iz koda

Treba [.NET 10 SDK](https://dotnet.microsoft.com/download); komande i raspored foldera su u engleskom delu
iznad. Biblioteke BASS (x64) su u `lib\x64`, preuzete sa [un4seen.com](https://www.un4seen.com).

### Licenca

Kod Bronxampa je pod licencom **MIT** (vidi [LICENSE](LICENSE)). Delovi drugih autora zadržavaju svoje
licence; spisak i puni tekstovi su u [Licence.txt](Licence.txt). Najvažnije: **BASS** i dodaci (uključujući
**BASSenc**) su besplatni samo za **nekomercijalnu** upotrebu, **LAME** i **TagLib#** su pod LGPL 2.1, a
**DSEG** fontovi pod SIL Open Font License 1.1.

### Autor

**BronxSoft**, Novi Sad. Program je besplatan i nema reklama.
