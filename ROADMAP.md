# Bronxamp development roadmap

## English

### Phase 1 · Stabilise the daily workflow

Implemented in **1.1.118.112.13.12.2026**:

- **On air** shows the current track, countdown, next track and listener-side audio check. The connection indicator shows the encoder connection. The audio result comes from sampling the listener URL.
- Named broadcast channels keep their Icecast or SHOUTcast settings and listener URLs separate. One selected channel receives the main mix.
- The schedule checks files before a manual start, uses existing library loudness measurements and records new scheduled plays in the statistics. Old text logs remain available as archives.
- A show's jingle can be remembered for a date and for future episodes. Google Calendar uses the private iCal feed. The obsolete OAuth route and the misleading AAC choice were removed.
- The release number now includes the development phase. Automated Windows checks cover schedule logic, storage, settings and translations.

**Remaining acceptance check:** complete a multi-hour rehearsal with a non-production station. Include a long show, deferred news and hit of the day, reconnect after interruption, and listener audio verification. Rehearsal should use an actual station endpoint because provider dashboard rules, ingest credentials and metadata timing vary. The hosted Windows checks have passed. [GitHub Actions run](https://github.com/BronxSoft-021/Bronxamp/actions/runs/49139472817)

### Phase 2 · Keep broadcasts running

- **Released in 1.2.139.149:** new Console theme with a collapsible On air broadcast mixer, separate music, microphone and master channels, live microphone input, Talkover and master limiter. Verify mic device selection, gain and level meters, talkover return, microphone-off restart and regular scheduled broadcasting with real hardware.
- **Deferred trial:** when scheduled broadcasting has been confirmed, test opening the encoder connection three seconds before the opening jingle. For an 08:59:45 start, connect at 08:59:42, send silence until the scheduled time, then play the jingle from its first sample over the same connection. Use the direct Zeno test-station URL in Brave to check whether the entire jingle is heard and how long the handover from the server's Auto DJ takes.
- Run listener monitoring throughout a broadcast, with clear alerts for persistent silence and connection loss.
- Add automatic restart after a crash or hang, and test recovery against the current schedule clock.
- Define a fallback source for unreadable or exhausted schedules and test the return to the scheduled output.
- Back up and restore settings, schedules and databases. Check restoration on a clean installation.
- Extend the manual start check to scheduled starts and validate the entire recovery workflow. Decide how to confirm the schedule when files change after the check.

### Phase 3 · Improve scheduling and operator control

- Add track and artist separation rules, show profiles and richer jingle groups.
- Add schedule templates, operator notes, and clear controls for postponing events or editing future blocks during a broadcast.
- Keep the difference between scheduled time and actual time visible. Preserve full-length shows and the order of deferred news and hits.

### Phase 4 · Advanced broadcast tools

- Evaluate remote monitoring and manual control.
- Evaluate separate DSP processing for music, speech, jingles and the final mix, plus VST3 support.
- Add configurable cue points, metadata controls and export of the programme that actually aired. Investigate listener reports where a provider exposes usable data.

### Release numbering

`1.F.Y.Z` uses the development phase in `F`. The feature and fix counters `Y` and `Z` continue across phases.

### Help and translation check

Every new or changed feature requires a review of the in-app Help before release. Update the Serbian and English topics together, use the current interface labels, remove outdated instructions, and verify that search finds the new or changed instructions in both languages. Run the Help checks and record the change in the release notes. Public Markdown documents and release notes list English first and Serbian second. [Project guidance](AGENTS.md)

---

## Srpski

### Faza 1 · Stabilizacija svakodnevnog rada

Urađeno u izdanju **1.1.118.112.13.12.2026**:

- **U etru** prikazuje trenutnu i sledeću pesmu, odbrojavanje i proveru zvuka. Lampica pokazuje vezu enkodera sa serverom. Rezultat zvuka dolazi sa adrese slušaoca.
- Imenovani kanali imaju zasebne Icecast ili SHOUTcast podatke i adrese za slušanje. Glavni miks ide na jedan izabrani kanal.
- Pre ručnog starta program proverava fajlove. Šema koristi postojeća merenja glasnoće iz biblioteke i upisuje nova puštanja u statistiku. Stari tekstualni dnevnici ostaju arhiva.
- Izbor džingla pamti se za konkretan termin i buduće epizode. Google kalendar se učitava preko privatne iCal adrese. Uklonjeni su stari OAuth tok i AAC izbor koji je ranije slao MP3.
- Oznaka izdanja sadrži razvojnu fazu. Automatske provere na Windowsu pokrivaju šemu, bazu, podešavanja i prevode.

**Preostala završna provera:** odraditi višesatnu probu na test stanici. Uključiti dužu emisiju, odložene vesti i hit dana, ponovno povezivanje nakon prekida i proveru zvuka kod slušaoca. Za probu je potrebno stvarno test odredište jer se pravila prijave i kašnjenje metapodataka razlikuju po servisu. Windows provere na GitHub-u su prošle. [GitHub Actions provera](https://github.com/BronxSoft-021/Bronxamp/actions/runs/49139472817)

### Faza 2 · Pouzdanost etra

- **Objavljeno u 1.2.139.149:** nova tema Console sa sklopivim mikserom u U etru, zasebni kanali muzike, mikrofona i mastera, mikrofon uživo, Talkover i limiter mastera. Na pravom uređaju još proveriti izbor uređaja, jačinu i merače, povratak muzike posle govora, isključen mikrofon pri ponovnom pokretanju i redovno emitovanje po šemi.
- **Odložena proba:** kad je zakazano emitovanje potvrđeno, ispitati otvaranje veze enkodera tri sekunde pre špice. Za početak u 08:59:45 povezati se u 08:59:42, slati tišinu do termina, pa pustiti špicu od prvog tona preko iste veze. Preko direktnog linka Zeno test stanice u Brave-u proveriti da li se čuje cela špica i koliko traje prelaz sa serverskog Auto DJ-a.
- Pratiti zvuk kod slušaoca tokom celog emitovanja i jasno upozoriti na dužu tišinu ili prekid veze.
- Uvesti automatsko ponovno pokretanje nakon pada ili zamrzavanja i proveriti nastavak prema satu šeme.
- Odrediti rezervni izvor kad su fajlovi nedostupni ili se šema isprazni, pa proveriti povratak na planirani program.
- Uvesti čuvanje i vraćanje podešavanja, rasporeda i baze. Proveriti vraćanje na čistoj instalaciji.
- Proširiti proveru fajlova na zakazani start i ispitati ceo postupak oporavka. Odrediti kako se potvrđuje šema ako se fajlovi promene posle provere.

### Faza 3 · Priprema i uređivanje programa

- Uvesti pravila razmaka između ponavljanja pesama i izvođača, profile emisija i bolje grupisanje džinglova.
- Uvesti šablone dana, beleške za urednike i jednostavno odlaganje događaja ili izmenu budućih blokova dok program traje.
- Jasno prikazati razliku između zadatog i stvarnog vremena. Zadržati puštanje celih emisija i redosled odloženih vesti i hita dana.

### Faza 4 · Napredni alati za emitovanje

- Razmotriti daljinski nadzor i ručno upravljanje.
- Razmotriti odvojenu obradu muzike, govora, džinglova i finalnog miksa, kao i VST3.
- Uvesti podešavanje početka i kraja numere, kontrolu metapodataka i izvoz stvarno emitovanog programa. Ispitati izveštaje o slušanosti tamo gde servis daje podatke.

### Oznake izdanja

Format `1.F.Y.Z` koristi `F` za razvojnu fazu. Brojači novih funkcija i dorada, `Y` i `Z`, nastavljaju se kroz faze.

### Provera pomoći i prevoda

Posle svake nove ili izmenjene funkcije obavezno pregledati Pomoć u programu pre objave. Istovremeno ažurirati srpsku i englesku temu, koristiti nazive dugmadi iz aktuelnog interfejsa, ukloniti zastarela uputstva i proveriti da pretraga nalazi novi ili izmenjeni sadržaj na oba jezika. Pokrenuti testove za pomoć i upisati izmenu u beleške izdanja. Javni Markdown dokumenti i beleške idu prvo na engleskom, pa na srpskom. [Pravila projekta](AGENTS.md)
