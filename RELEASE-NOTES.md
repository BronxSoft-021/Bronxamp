# Bronxamp 1.1.118.118.14.12.2026

## English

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
- **The version includes the development phase.** In `1.F.Y.Z.DD.MM.YYYY`, `F` is the phase and both change counters continue across releases.

![On air overview in English](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.118.112.13.12.2026/dizajn/on-air-phase-1-en.png)

![Broadcast channels in English](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.118.112.13.12.2026/dizajn/broadcast-channels-en.png)

In **Settings → Broadcasting**, add a channel or select a migrated one. Use the external encoder details from your provider. Enter the direct listener URL separately. Source connections use a plain TCP ingest endpoint. Listener checks accept HTTP and HTTPS.

Local verification covers schedule logic, migration, translations, Icecast SOURCE and PUT, and SHOUTcast login. A multi-hour rehearsal on a test station remains the last operational acceptance check. [Development roadmap](https://github.com/BronxSoft-021/Bronxamp/blob/v1.1.118.112.13.12.2026/ROADMAP.md)

---

## Srpski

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
- **Oznaka verzije uključuje razvojnu fazu.** U formatu `1.F.Y.Z.DD.MM.GGGG`, `F` je razvojna faza, a brojači izmena nastavljaju se kroz izdanja.

![Pregled U etru na srpskom](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.118.112.13.12.2026/dizajn/on-air-phase-1-sr.png)

![Kanali za emitovanje na srpskom](https://raw.githubusercontent.com/BronxSoft-021/Bronxamp/v1.1.118.112.13.12.2026/dizajn/broadcast-channels-sr.png)

U **Podešavanja → Emitovanje** dodaj kanal ili izaberi preneti profil. Unesi podatke spoljnog enkodera koje daje servis. Direktnu adresu za slušanje unesi u posebno polje. Za slanje zvuka koristi TCP ulaz servisa. Za proveru zvuka kod slušaoca mogu se koristiti HTTP i HTTPS.

Lokalno su provereni šema, prenos podešavanja, prevodi i prijava preko Icecast SOURCE, Icecast PUT i SHOUTcast. Višesatna proba na test stanici ostaje završna provera u radu. [Plan razvoja](https://github.com/BronxSoft-021/Bronxamp/blob/v1.1.118.112.13.12.2026/ROADMAP.md#srpski)
