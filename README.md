# BronxSoft Bronxamp

Music player and internet radio automation for Windows.

Muzički plejer i automatizacija internet radija za Windows.

**[Download setup](https://github.com/BronxSoft-021/Bronxamp/releases/download/v1.0.115.105.12.12.2026/Bronxamp-1.0.115.105.12.12.2026-Setup-win-x64.exe)** · [Portable ZIP](https://github.com/BronxSoft-021/Bronxamp/releases/download/v1.0.115.105.12.12.2026/Bronxamp-1.0.115.105.12.12.2026-win-x64.zip) · [All releases](https://github.com/BronxSoft-021/Bronxamp/releases)

Current version: **1.0.115.105.12.12.2026** · [What's new](https://github.com/BronxSoft-021/Bronxamp/releases/tag/v1.0.115.105.12.12.2026)

**[English](#english) · [Srpski](#srpski)**

---

## English

A free music player and radio automation program for Windows, made for **UnderGRAND**, a non-profit internet
radio from Novi Sad, Serbia, as a replacement for RadioBOSS. Reliability comes before looks: the program must
never go silent.

The program defaults to Serbian; English is chosen in **Settings**.

### Screenshots

**Build the day: sources and the schedule side by side**

![Building the day: demo jingles on the left, the day's schedule on the right](dizajn/dodaj-sa-diska-en.png)

**On air: the day by the clock**

![The day on air with the opening theme, hit of the day and a show at fixed times](dizajn/raspored-en.png)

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
- **Streaming** to an Icecast server (for example Zeno.fm) through BASSenc and LAME, with the song title. The
  sample rate is chosen in Settings (44.1 kHz by default). The connection comes back by itself when it drops,
  and closes by itself at midnight.
- A log of what was really played and when.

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
3. Review the suggested folders and add the selected slots. **Schedule news** adds news at chosen times.
4. Review the **Full-day schedule**, fill any gaps and click **Start the day**.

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

Stable releases use **1.0.Y.Z.DD.MM.YYYY**. The last three fields are the release date. Y counts
every new feature since the start and Z every fix or polish. Earlier betas were 0.Y.Z.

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

**BronxSoft**, for UnderGRAND radio, Novi Sad. The program is free and has no ads.

---

## Srpski

Besplatan muzički plejer i program za puštanje radija, napravljen za **UnderGRAND** radio iz Novog Sada kao
zamena za RadioBOSS. Pouzdanost ide ispred izgleda: program ne sme da utihne.

Podrazumevani jezik programa je srpski, a u **Podešavanjima** možeš izabrati engleski.

### Slike

**Sastavi dan: izvori i šema jedno pored drugog**

![Sastavi dan: demo jinglovi levo, programska šema desno](dizajn/dodaj-sa-diska.png)

**U etru: dan po satu**

![Dan u etru sa špicom, hitom dana i emisijom u zadato vreme](dizajn/raspored.png)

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
- **Emitovanje** na Icecast server (na primer Zeno.fm) preko BASSenc i LAME, sa naslovom pesme. Učestanost se
  bira u podešavanjima (podrazumevano 44.1 kHz). Veza se sama vraća kad pukne i sama se prekida u ponoć.
- Dnevnik emitovanog: šta je stvarno pušteno i kad.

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
3. Proveri predloge foldera i potvrdi označene termine. **Podesi vesti** dodaje vesti u izabrane termine.
4. Otvori **Celodnevna šema**, dopuni rupe i klikni **Pokreni dan**.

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

Stabilna izdanja koriste **1.0.Y.Z.DD.MM.GGGG**. Poslednja tri polja čine datum izdanja, Y je broj novih stvari od
početka, a Z broj svih dorada i ispravki. Ranije beta verzije su bile 0.Y.Z.

### Pravljenje iz koda

Treba [.NET 10 SDK](https://dotnet.microsoft.com/download); komande i raspored foldera su u engleskom delu
iznad. Biblioteke BASS (x64) su u `lib\x64`, preuzete sa [un4seen.com](https://www.un4seen.com).

### Licenca

Kod Bronxampa je pod licencom **MIT** (vidi [LICENSE](LICENSE)). Delovi drugih autora zadržavaju svoje
licence; spisak i puni tekstovi su u [Licence.txt](Licence.txt). Najvažnije: **BASS** i dodaci (uključujući
**BASSenc**) su besplatni samo za **nekomercijalnu** upotrebu, **LAME** i **TagLib#** su pod LGPL 2.1, a
**DSEG** fontovi pod SIL Open Font License 1.1.

### Autor

**BronxSoft**, za UnderGRAND radio, Novi Sad. Program je besplatan i nema reklama.
