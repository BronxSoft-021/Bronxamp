# BronxSoft Bronxamp

Muzički plejer i automatizacija internet radija za Windows.

Music player and internet radio automation for Windows.

**[Preuzmi instalaciju / Download setup](https://github.com/BronxSoft-021/Bronxamp/releases/latest/download/Bronxamp-0.114.103-Setup-win-x64.exe)** · [Prenosivi ZIP / Portable ZIP](https://github.com/BronxSoft-021/Bronxamp/releases/latest/download/Bronxamp-0.114.103-win-x64.zip) · [Sva izdanja / All releases](https://github.com/BronxSoft-021/Bronxamp/releases)

Trenutna verzija / Current version: **0.114.103 beta** · [Šta je novo / What's new](https://github.com/BronxSoft-021/Bronxamp/releases/tag/v0.114.103)

**[Srpski](#srpski) · [English](#english) · [Slike / Screenshots](#slike--screenshots)**

## Slike / Screenshots

**Biblioteka i plejer / Library and player**

![Bronxamp sa bibliotekom albuma, kontrolama plejera i redom za reprodukciju](dizajn/biblioteka.png)

**Raspored emitovanja / Broadcast schedule**

![Bronxamp sa zakazanim stavkama u dnevnom rasporedu emitovanja](dizajn/raspored.png)

Slike su snimljene u Bronxampu sa demonstracionom bibliotekom.

Screenshots show Bronxamp with a demo library.

## Srpski

Besplatan muzički plejer i program za puštanje radija, napravljen za **UnderGRAND** radio iz Novog Sada kao
zamena za RadioBOSS. Pouzdanost ide ispred izgleda: program ne sme da utihne.

**Status: beta.** Program se svakodnevno razvija i još nije u etru. Podrazumevani jezik programa je srpski, a u podešavanjima možeš izabrati engleski.

### Šta radi

**Program za etar**
- **Sastavi dan:** ubaciš pesme u folder sa šemom dana, kažeš koji je hit dana i u koje vreme idu emisije, a
  program sam ubaci jinglove (na svake tri pesme, nijedan se ne ponavlja u toku dana), hit dana na svaka dva
  sata i složi ceo dan sa tačnim vremenom svake stavke.
- Semafor pokazuje da li je sve spremno, svaku stvar u svom redu. Napomena ima svoje dugme OK, a manjak pesama
  nestaje sam kad se dopuni. Dan po satima pokazuje šta ide kad i koliko traje.
- Meni ide redom kako se radi: **Sastavi dan**, **Jinglovi**, pa **U etru**.
- Vreme može da stoji u imenu foldera („20.00 Koncertacija“), pa ne mora da se kuca.
- Dan ide po satu: hit dana kreće na nekoliko sekundi od punog sata, blokovi i emisije do pola minuta od svog
  vremena. Posle pada ili restarta program nastavlja od stavke koja po satu treba da svira.
- **Emitovanje** na Icecast server (na primer Zeno.fm) preko BASSenc i LAME, sa naslovom pesme (posle povezivanja se šalje ponovo, jer ga Zeno uz samo povezivanje ne prihvata).
  Učestanost strima se bira u podešavanjima (44.1 kHz podrazumevano, 48, 32 ili 22.05 kHz, ili Auto kao zvučna kartica), kao u RadioBOSS-u.
  Veza se sama vraća kad pukne i sama se prekida u ponoć. Provera zvuka kod slušaoca koristi javnu adresu strima.
- Dnevnik emitovanog: šta je stvarno pušteno i kad.

**Plejer**
- Biblioteka sa skeniranjem foldera (MP3, FLAC, OGG, OPUS, M4A, WAV), zid omota, spisak pesama i pretraga
  jednim poljem („ekv 1983“, „metal 90-e“).
- Reprodukcija bez prekida između pesama i crossfade.
- Emisije sa istorijom i upozorenjem na skoro puštene pesme, statistika.
- Preslušavanje na slušalicama dok glavni izlaz svira.
- Spektar po hercima (20 Hz - 20 kHz), merač nivoa, medijski tasteri i kontrole Windowsa.

### Pomoć u programu

Pritisni **F1** ili klikni **?** pri dnu bočnog menija. U polje **Pretraži pomoć** upiši, na primer, „ne čujem slušalice“, „Google kalendar“ ili „fali muzike“. Klik na rezultat otvara celu temu.

### Ručna priprema dana

1. U **Sastavi dan** izaberi datum i klikni **Dodaj sa diska**. Izvori i šema su na istom ekranu.
2. Najlakše je prevlačenjem: uhvati pesmu ili jingl levo i spusti ga u šemu desno; narandžasta linija pokazuje gde pada. Dugme **▶** preslušava na izlazu za slušalice, a isto dugme (**■**) zaustavlja.
3. Gde fali muzike, šema ima žuti red **„— fali … do … —“**; spusti jingl ili pesmu baš na njega. Jinglovi i pesme koji su već u danu su bledi, sa vremenom u koloni **U šemi**.
4. Može i bez prevlačenja: označi levo, izaberi red i klikni **Ubaci pre izabranog** ili **Ubaci posle izabranog**. Za praznu šemu ili kraj liste koristi **Dodaj na kraj**.
5. Iz panela **Izvori** možeš da postaviš hit dana ili zakažeš snimljenu emisiju. Za album ili koncert označi **Pusti celo**. Vrsta jingla se menja na strani **Jinglovi**.

### Priprema dana iz Google kalendara

1. U **Sastavi dan** izaberi datum i hit dana, pa dodaj gotovu govornu emisiju ako je ima.
2. Pri prvom povezivanju nalepi privatnu iCal adresu u **Podešavanja → Opšte**. Po želji proveri vezu, pa klikni **Sačuvaj**. Zatim klikni **Uvoz iz Google kalendara** pored datuma. U Google kalendaru adresa je pod **Settings → Integrate calendar → Secret address in iCal format**. Bronxamp je šifrovano sačuva na računaru kad sačuvaš podešavanja.
3. Proveri predloge foldera i potvrdi označene termine. Ako nema jasnog poklapanja, izaberi folder ručno za taj datum. Za album ili koncert označi **Pusti celo**.
4. Po potrebi otvori **Podesi vesti**. Izaberi snimak i termine za taj datum. Možeš uneti listu sati ili raspon u koracima od dva sata. Uz **Pre hita dana** unosiš sate odabranih hitova. Ako album, koncert ili emisija još traje, zakazane vesti i hit čekaju kraj. Kad čekaju oba, prvo idu vesti.
5. Otvori **Celodnevna šema**, proveri upozorenja i dopuni termine izabranim pesmama. Kad je sve spremno, klikni **Pokreni dan**.

### Preuzimanje

- **Instalacija.** Pokreni `Bronxamp-<verzija>-Setup-win-x64.exe`. Instalira se za trenutni Windows nalog i dodaje Bronxamp u meni Start. Prečica na radnoj površini je izborna.
- **Prenosiva verzija.** Raspakuj ceo ZIP i pokreni `Bronxamp.exe` iz raspakovanog foldera.
- Oba paketa uključuju .NET. Instaliranu verziju možeš ukloniti kroz Windows podešavanja. Biblioteka i podešavanja ostaju sačuvani.

- Windows 10 verzija 2004 (build 19041) ili noviji i Windows 11, x64.
- Program nije digitalno potpisan, pa Windows SmartScreen pri prvom pokretanju može da pita
  („Više informacija“ → „Svejedno pokreni“).
- Podaci programa (biblioteka, podešavanja, složeni dani, dnevnik) su u `%APPDATA%\BronxSoft Bronxamp\`.
- Lozinka za emitovanje se čuva šifrovana i može da je pročita samo isti Windows nalog na istom računaru.

### Pravljenje iz koda

Treba [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bat
dotnet build Bronxamp.csproj
dotnet run --project Testovi
```

`Napravi publish.bat` pravi `publish\Bronxamp.exe` sa svim što mu treba. Biblioteke BASS (x64) su u `lib\x64`,
preuzete sa [un4seen.com](https://www.un4seen.com).

Za instalacioni EXE pokreni `& '.\Napravi instalaciju.ps1'` u PowerShellu uz [Inno Setup 6](https://jrsoftware.org/inno-setup/downloads). Ako `ISCC.exe` stoji drugde, prosledi putanju opcijom `-Compiler`. Instalacija i pripremljeni fajlovi izlaze u `dist`.

Kod je podeljen na `Zvuk/` (BASS, mikser, emitovanje), `Podaci/` (biblioteka, slaganje dana, podešavanja),
`Vm/` (view-modeli), `Prikaz/` (WPF prozori) i `Sistem/` (integracija sa Windowsom). U `Testovi/` su provere
zvuka, dana, biblioteke i emitovanja, kao i ekranski test koji otvara pravi prozor.

### Licenca

Kod Bronxampa je pod licencom **MIT** (vidi [LICENSE](LICENSE)).

Delovi drugih autora zadržavaju svoje licence; spisak i puni tekstovi su u [Licence.txt](Licence.txt).
Najvažnije:

- **BASS, BASSmix, BASSFLAC, BASSOPUS i BASSenc** (Un4seen Developments) su besplatni samo za
  **nekomercijalnu** upotrebu. Bronxamp se ne prodaje i od njega se ne zarađuje. Ko želi da koristi kod u
  komercijalne svrhe, mora da kupi licencu na [un4seen.com](https://www.un4seen.com).
- **LAME** (`lame.exe`) i **TagLib#** su pod LGPL 2.1; to su zasebni fajlovi i mogu se zameniti drugom verzijom.
- **DSEG** fontovi su pod SIL Open Font License 1.1.
- ManagedBass, CommunityToolkit.Mvvm i Microsoft.Data.Sqlite su pod MIT, a SQLite je javno vlasništvo.

### Autor

**BronxSoft**, za UnderGRAND radio, Novi Sad. Program je besplatan i nema reklama.

---

## English

A free music player and radio automation program for Windows, made for **UnderGRAND**, a non-profit internet
radio from Novi Sad, Serbia, as a replacement for RadioBOSS. Reliability comes before looks: the program must
never go silent.

**Status: beta.** It is developed every day and is not on air yet. The program defaults to Serbian, and you can switch to English in Settings.

### Features

**On-air automation**
- **Build the day** ("Sastavi dan"): put songs into the day's schedule folder, say which song is the hit of the
  day and when the shows start, and the program places the jingles (every three songs, none repeated during the
  day) and the hit of the day every two hours, and builds the whole day with an exact time for every item.
- A traffic light shows whether everything is ready, one line per item. A note has its own OK button, and a
  shortage of songs goes away by itself once it is filled. The day-by-hours view shows what plays when and for
  how long.
- The menu follows the work: **Build the day**, **Jingles**, then **On air**.
- A time can be part of a folder name ("20.00 Koncertacija"), so nobody has to type it.
- The day follows the clock: the hit of the day starts within a few seconds of the hour, blocks and shows
  within half a minute of their time. After a crash or restart the program carries on from the item that
  should be playing by the clock.
- **Streaming** to an Icecast server (for example Zeno.fm) through BASSenc and LAME, with the song title (sent again after connecting, because Zeno ignores a title that arrives with the connection).
  The stream sample rate is chosen in Settings (44.1 kHz by default, 48, 32 or 22.05 kHz, or Auto to follow the sound card), as in RadioBOSS.
  The connection comes back by itself when it drops, and closes by itself at midnight. The listener audio check uses the public stream URL.
- A log of what was really played and when.

**Player**
- Library with folder scanning (MP3, FLAC, OGG, OPUS, M4A, WAV), cover wall, song list and one-field search
  ("ekv 1983", "metal 90-e").
- Gapless playback and crossfade.
- Shows with history and a warning for recently played songs, statistics.
- Pre-listening on headphones while the main output plays.
- Spectrum by frequency (20 Hz - 20 kHz), level meter, media keys and Windows media controls.

### In-app help

Press **F1** or click **?** at the bottom of the sidebar. In **Search help**, type a problem such as “no sound”, “Google Calendar” or “not enough music”. Select a result to open its full topic.

### Building a day manually

1. In **Build the day**, choose a date and click **Add from disk**. Sources and the schedule share the same screen.
2. The easiest way is dragging: grab a song or a jingle on the left and drop it into the schedule on the right; an orange line shows where it lands. **▶** cues on the headphones output, and the same button (**■**) stops it.
3. Where music is missing, the schedule has a yellow row **"— … missing until … —"**; drop a jingle or a song right on it. Jingles and songs already in the day are faded, with their time in the **In schedule** column.
4. Without dragging: check items on the left, select a row and click **Insert before selected** or **Insert after selected**. Use **Add at end** for an empty schedule or the end of the list.
5. In **Sources**, set the hit or schedule a recording. Select **Play in full** for an album or concert. A jingle's kind is changed on the **Jingles** page.

### Building a day from Google Calendar

1. In **Build the day**, select a date and hit of the day. Add any recorded talk show.
2. On first use, paste the private iCal address in **Settings → General**. You can test the connection before pressing **Save**. Click **Import from Google Calendar** next to the date. In Google Calendar, see **Settings → Integrate calendar → Secret address in iCal format**. Bronxamp stores it encrypted when you save Settings.
3. Review suggested folders and add the selected slots. If a match is unclear, choose a folder for that date. Select **Play in full** for an album or concert.
4. Open **Schedule news** if needed. Choose the recording and enter a list of times or a two-hour range for that date. In **Before the hit of the day** mode, enter the hit times. Pending news and the hit wait until a full-length show, album or concert ends. If both are due, news goes first.
5. Review the **Full-day schedule** and add songs to fill any gaps. Use **Start the day** when ready.

### Download

- **Installer.** Run `Bronxamp-<verzija>-Setup-win-x64.exe`. It installs for the current Windows account, adds a Start menu shortcut and offers an optional desktop shortcut.
- **Portable build.** Extract the full ZIP and run `Bronxamp.exe` from the extracted folder.
- Both packages include .NET. You can uninstall the installed build from Windows Settings. Your library and settings are retained.

- Windows 10 version 2004 (build 19041) or later and Windows 11, x64.
- The program is not code-signed, so Windows SmartScreen may ask on the first run
  ("More info" → "Run anyway").
- Program data (library, settings, built days, log) is in `%APPDATA%\BronxSoft Bronxamp\`.
- The streaming password is stored encrypted and can only be read by the same Windows account on the same
  computer.

### Building from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bat
dotnet build Bronxamp.csproj
dotnet run --project Testovi
```

`Napravi publish.bat` builds `publish\Bronxamp.exe` with everything it needs. The BASS libraries (x64) are in
`lib\x64`, downloaded from [un4seen.com](https://www.un4seen.com).

To build the installer, run `& '.\Napravi instalaciju.ps1'` in PowerShell with [Inno Setup 6](https://jrsoftware.org/inno-setup/downloads). Pass the path with `-Compiler` if `ISCC.exe` is elsewhere. The installer and published files go in `dist`.

The code is split into `Zvuk/` (sound: BASS, mixer, streaming), `Podaci/` (data: library, building the day,
settings), `Vm/` (view models), `Prikaz/` (WPF windows) and `Sistem/` (Windows integration). `Testovi/` holds
tests for sound, the day, the library and streaming, and a screen test that opens the real window. Names in the
code are in Serbian.

### License

Bronxamp's own code is licensed under **MIT** (see [LICENSE](LICENSE)).

Parts by other authors keep their own licenses; the list and full texts are in [Licence.txt](Licence.txt).
Most importantly:

- **BASS, BASSmix, BASSFLAC, BASSOPUS and BASSenc** (Un4seen Developments) are free for **non-commercial**
  use only. Bronxamp is not sold and earns no money. Anyone who wants to use the code commercially must buy a
  license at [un4seen.com](https://www.un4seen.com).
- **LAME** (`lame.exe`) and **TagLib#** are under LGPL 2.1; they are separate files and can be replaced with
  another version.
- The **DSEG** fonts are under the SIL Open Font License 1.1.
- ManagedBass, CommunityToolkit.Mvvm and Microsoft.Data.Sqlite are under MIT, and SQLite is public domain.

### Author

**BronxSoft**, for UnderGRAND radio, Novi Sad. The program is free and has no ads.
