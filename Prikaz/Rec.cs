using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Markup;

namespace Bronxamp.Prikaz;

/// <summary>
/// All visible text in one place. The key is the Serbian text; the table below holds the English one, and a
/// missing translation simply stays Serbian. XAML uses <c>{p:Prevod Tekst}</c>, code uses <see cref="T(string)"/>.
/// Changing <see cref="Jezik"/> refreshes every binding at once.
/// </summary>
public sealed class Rec : INotifyPropertyChanged
{
    /// <summary>The one instance bindings listen to.</summary>
    public static readonly Rec Vece = new();

    private static string _jezik = "sr";

    public static string Jezik
    {
        get => _jezik;
        set
        {
            if (_jezik == value) return;
            _jezik = value;
            Vece.PropertyChanged?.Invoke(Vece, new PropertyChangedEventArgs(nameof(Vrednost)));
            Promenjen?.Invoke();
        }
    }

    public static bool EngleskiJezik => _jezik == "en";

    public static event Action? Promenjen;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Only a handle for bindings: its value changes when the language changes, so the text is read again.</summary>
    public string Vrednost => _jezik;

    public static string T(string? kljuc) => string.IsNullOrEmpty(kljuc) ? "" : EngleskiJezik ? Prevedi(kljuc) : Nazad(kljuc);

    public static string ProblemDana(string tekst)
    {
        if (!EngleskiJezik) return T(tekst);
        foreach (var (obrazac, prevod) in PrevodProblemaDana)
        {
            var prevedeno = System.Text.RegularExpressions.Regex.Replace(tekst, obrazac, prevod);
            if (prevedeno != tekst) return prevedeno;
        }
        return T(tekst);
    }

    private static readonly (string Obrazac, string Prevod)[] PrevodProblemaDana =
    [
        ("^Hit dana u (.+) pada u emisiju, pa ide posle nje, u (.+)[.]$", "The hit scheduled for $1 follows the show at $2."),
        ("^„(.+)“ kreće tek u (.+), a ne oko (.+): preklapa se sa onim što ide pre[.]$", "“$1” starts at $2 instead of around $3 because the previous item runs over."),
        ("^Emisija „(.+)“ nema nijedan fajl[.]$", "There are no files for “$1”."),
        ("^Ponestalo je jinglova posle (.+): isti jingl ne sme dva puta u danu[.]$", "Ran out of jingles after $1. Each jingle may air once per day."),
        ("^Nema dovoljno jinglova za hit dana, onaj u (.+) ide bez njega[.]$", "There are no hit jingles left for $1."),
        ("^Upiši vreme za emisiju „(.+)“ [(]na primer 20:00[)][.]$", "Enter a start time for “$1”, for example 20:00."),
    ];

    public static string T(string format, params object?[] args) => string.Format(T(format), args);

    /// <summary>"1 pesma / 2 pesme / 5 pesama" — or the same in English.</summary>
    public static string Pesama(int n) => EngleskiJezik
        ? n == 1 ? "1 song" : $"{n} songs"
        : n == 1 ? "1 pesma" : n < 5 ? $"{n} pesme" : $"{n} pesama";

    /// <summary>Day of the week, 0 = Sunday, as it is written in the date of a day.</summary>
    public static string Dan(int danUNedelji)
    {
        string[] sr = ["nedelja", "ponedeljak", "utorak", "sreda", "četvrtak", "petak", "subota"];
        string[] en = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
        return (EngleskiJezik ? en : sr)[Math.Clamp(danUNedelji, 0, 6)];
    }

    /// <summary>A line of the broadcast log: the type at the start is translated, the rest is data.</summary>
    public static string Zapis(string linija) => !EngleskiJezik
        ? linija
        : linija
            .Replace("KRAJ ", "END ")
            .Replace("Pesma ", "Song ")
            .Replace("Jingl ", "Jingle ")
            .Replace("Spica ", "Opening ")
            .Replace("Za danas više nema šta da svira.", "nothing left to play that day")
            .Replace("Dan je zaustavljen.", "the day was stopped")
            .Replace("Program je ponovo pokrenut", "the programme was started again");

    /// <summary>"1 jingl / 2 jingla / 5 jinglova" — or the same in English.</summary>
    public static string Jinglova(int n) => EngleskiJezik
        ? n == 1 ? "1 jingle" : $"{n} jingles"
        : n == 1 ? "1 jingl" : n < 5 ? $"{n} jingla" : $"{n} jinglova";

    private static string Prevedi(string kljuc) => Engleski.TryGetValue(kljuc, out var en) ? en : kljuc;

    private static string Nazad(string kljuc) => NazadRecnik.TryGetValue(kljuc, out var sr) ? sr : kljuc;

    /// <summary>English → Serbian, so texts already translated can be put back when Serbian is chosen again.</summary>
    private static Dictionary<string, string>? _nazad;

    private static Dictionary<string, string> NazadRecnik => _nazad ??= NapraviNazad();

    private static Dictionary<string, string> NapraviNazad()
    {
        var nazad = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (sr, en) in Engleski) nazad.TryAdd(en, sr);
        return nazad;
    }

    /// <summary>Serbian → English. Add a line here for every new text.</summary>
    private static readonly Dictionary<string, string> Engleski = new(StringComparer.Ordinal)
    {
        ["Dan je ispražnjen. Dodaj šta ide u dan — spisak se slaže sam."] = "The day has been cleared. Add the content and the schedule will rebuild automatically.",
        ["Dan je zaustavljen."] = "The day has been stopped.",
        ["Dan je završen."] = "The day has ended.",
        ["Dan je nastavljen od mesta na kome treba da bude po satu."] = "The day resumed at the scheduled point.",
        ["Izaberi folder levo."] = "Select a folder on the left.",
        ["U ovom folderu nema muzike."] = "This folder contains no music.",
        ["Zvučna kartica nije dostupna."] = "The audio device is unavailable.",
        ["Ne mogu da otvorim „{0}“. Fajl možda više ne postoji."] = "Could not open “{0}”. The file may have been moved or deleted.",
        ["Dok traje dan redosled je stalan."] = "The playback order is fixed while the day is running.",
        ["{0:N0} izvođača"] = "{0:N0} artists",
        ["Još nema albuma."] = "There are no albums yet.",
        ["Desni klik na pesmu i „Dodaj u omiljeno“."] = "Right-click a track and choose Add to favourites.",
        ["1 put"] = "1 play",
        ["{0} puta"] = "{0} plays",
        ["od 1. {0:MM.} ovog meseca"] = "Since {0:1 MMM}",
        ["od ponedeljka {0:dd.MM.}"] = "Since Monday, {0:d MMM}",
        ["U ovom periodu još ništa nije slušano."] = "Nothing was played in this period.",
        ["Sve je puštano u poslednjih godinu dana."] = "Everything has been played in the past year.",
        ["Još nema emisija. Napravi prvu dugmetom Nova emisija."] = "There are no shows yet. Select New show to create one.",
        ["Emisija „{0}“ je prazna. Desni klik na album ili pesmu i „Dodaj u emisiju“."] = "The show “{0}” is empty. Right-click an album or track and choose Add to show.",
        ["Sledi posle ove pesme: {0}."] = "Up next after this track is {0}.",
        ["Album „{0}“ je uklonjen iz biblioteke. Vraćaš ga u Podešavanjima."] = "“{0}” was removed from the library. You can restore it in Settings.",
        ["Iz spiska je uklonjeno: {0}. Vraćaš ih u Podešavanjima."] = "Removed from the list: {0}. You can restore them in Settings.",
        ["Pazi: „{0}“ je u emisiji {1} puštana {2:dd.MM.yyyy.}"] = "“{0}” was played in {1} on {2:d MMM yyyy}.",
        ["Pazi: {0} je puštano u emisiji {1} u poslednjih {2} nedelja."] = "{0} were played in {1} in the last {2} weeks.",
        ["Dodato u emisiju {0}: {1}."] = "Added to {0}: {1}.",
        ["Napravljena emisija {0}: {1}."] = "Created {0} with {1}.",
        ["Red je prazan. Izaberi album ili pesmu, pa Pusti."] = "The queue is empty. Select an album or track, then press Play.",
        ["Dodato u omiljeno."] = "Added to favourites.",
        ["Uklonjeno iz omiljenog."] = "Removed from favourites.",
        ["Tu nema muzike. Plejer pušta MP3, FLAC, OGG, OPUS, M4A i WAV."] = "No music was found. Supported formats are MP3, FLAC, OGG, OPUS, M4A and WAV.",
        ["Čitam muziku. Pesme stižu u red čim se čitanje završi."] = "Reading music. Tracks will appear in the queue when loading finishes.",
        ["U izabranom folderu nema muzike."] = "The selected folder contains no music.",
        ["Prvo izaberi pesme. Ctrl+A bira sve."] = "Select tracks first. Ctrl+A selects all.",
        ["Nedavno slušano"] = "Recently played",
        ["Nedavno dodato"] = "Recently added",
        ["Puštano pre više od godinu dana"] = "Played over a year ago",
        ["Nikad puštano"] = "Never played",
        ["Za vesti pre hita izaberi hit dana."] = "Choose the hit of the day to schedule news before it.",
        ["Podesi vesti"] = "Schedule news",
        ["Pusti celo"] = "Play in full",
        ["Izaberi audio fajl"] = "Choose audio file",
        ["Pre hita dana"] = "Before the hit of the day",
        ["Termini vesti"] = "News times",
        ["Navedi sate zarezima ili unesi raspon za razmak od dva sata. Uz opciju Pre hita dana unesi sate postojećih hitova."] = "Separate times with commas, or enter a range for two-hour intervals. With Before the hit of the day selected, enter existing hit times.",
        ["Ukloni vesti"] = "Remove news",
        ["Proveri audio fajl i upisane termine vesti."] = "Check the audio file and news times.",
        ["Zadati sati"] = "Scheduled times",
        ["Vesti nisu zakazane."] = "No news scheduled.",
        ["Datoteka za vesti nije dostupna."] = "The news audio file is unavailable.",
        ["Vesti"] = "News",
        ["{0} ne staje"] = "{0} do not fit",
        ["Blok: muzički folder. Pusti celo: album ili emisija ide bez prekida."] = "Block: music folder. Play in full: the album or show plays without interruption.",
        ["GOOGLE KALENDAR"] = "GOOGLE CALENDAR",
        ["Podešavanja kalendara"] = "Calendar settings",
        ["Dodaj privatnu iCal adresu u Podešavanja → Opšte."] = "Add the private iCal address in Settings → General.",
        ["Proveravam kalendar..."] = "Checking the calendar…",
        ["Kalendar je dostupan."] = "Calendar is reachable.",
        ["Provera nije uspela. Proveri privatnu iCal adresu."] = "The check failed. Verify the private iCal address.",
        ["Skupi bočni meni"] = "Collapse sidebar",
        ["Proširi bočni meni"] = "Expand sidebar",
        ["Naslov pesme"] = "Song title",
        ["Kraj bloka"] = "End of block",
        ["Nepoznat izvođač"] = "Unknown artist",
        ["Izvori"] = "Sources",
        ["Nazad na pripremu"] = "Back to preparation",
        ["Programska šema"] = "Programme schedule",
        ["Google kalendar"] = "Google Calendar",
        ["(bez jingla)"] = "(no jingle)",
        ["Red"] = "Queue",
        ["Folder"] = "Folder",
        ["Puštano: {0}"] = "Played: {0}",
        ["Izaberi uvodnu špicu (dole, u delu Napredno)."] = "Choose the opening theme (below, under Advanced).",
        ["Izaberi jingl za hit dana na početku dana (dole, u delu Napredno)."] = "Choose the hit jingle for the start of the day (below, under Advanced).",
        ["Izaberi jingl posle hita na početku dana (dole, u delu Napredno)."] = "Choose the jingle after the hit at the start of the day (below, under Advanced).",
        ["Izaberi folder"] = "Choose folder",
        ["  Slušalice:"] = "  Headphones:",
        ["Ubaci pre reda"] = "Insert before row",
        ["Ubaci posle reda"] = "Insert after row",
        ["Dodaj na kraj"] = "Add at end",
        ["Označi red u šemi ili dodaj pesme na kraj."] = "Select a row or add the songs at the end.",
        ["Red {0} · {1}"] = "Row {0} · {1}",
        ["Dodato pesama: {0}"] = "Songs added: {0}",
        ["Ubacivanje nije moguće. Proveri fajlove i izaberi mesto između celih stavki."] = "Unable to insert songs. Check the files and choose a position between complete items.",
        ["Hit dana je izabran."] = "Hit of the day selected.",
        ["Termin je dodat u šemu."] = "Slot added to the schedule.",
        ["Skupi izvore"] = "Collapse sources",
        ["Prikaži izvore"] = "Show sources",
        ["Pretraži pomoć"] = "Search help",
        ["Rezultati pretrage pomoći"] = "Help search results",
        ["Nema rezultata. Probaj kraći upit ili izaberi temu levo."] = "No results. Try a shorter query or select a topic on the left.",
        ["Dodaj sa diska"] = "Add from disk",
        ["Folder emisija"] = "Shows folder",
        ["Folderi šeme"] = "Schedule folders",
        ["Uključi podfoldere"] = "Include subfolders",
        ["Označi jingl"] = "Set jingle type",
        ["Dodaj kao emisiju"] = "Add as a show",
        ["Postavi kao hit dana"] = "Set as hit of the day",
        ["Dodaj označene pesme"] = "Add selected songs",
        ["Učitavam izvore..."] = "Loading sources…",
        ["Nema audio fajlova u ovom izvoru."] = "No audio files in this source.",
        ["Izvor nije dostupan."] = "The source is unavailable.",
        ["Označeno {0} · ukupno {1}"] = "Selected {0} · total {1}",
        ["Oznaka jingla je sačuvana."] = "Jingle type saved.",
        ["Upiši vreme u formatu HH:mm."] = "Enter a time in HH:mm format.",
        ["Termin je zauzet ili izvor nije dostupan."] = "The slot is occupied or the source is unavailable.",
        ["Preslušaj"] = "Cue",
        ["Privatna iCal adresa"] = "Private iCal address",
        ["Učitaj sa iCal adrese"] = "Load from iCal address",
        ["iCal adresa nije sačuvana."] = "The iCal address could not be saved.",
        ["Učitavanje nije uspelo. Proveri izvor i pristup Google kalendaru."] = "Could not load the schedule. Check the source and Google Calendar access.",
        ["Uvoz iz Google kalendara"] = "Import from Google Calendar",
        ["Dodaj označene termine"] = "Add selected slots",
        ["Termin"] = "Slot",
        ["Vreme"] = "Time",
        ["Izbor za termin"] = "Slot selection",
        ["Ručno dodaj pesme"] = "Add songs manually",
        ["Dodaj pesme iz „{0}“"] = "Add songs from “{0}”",
        ["Izaberi drugi folder"] = "Choose another folder",
        ["Ubaci označene pesme ovde"] = "Insert selected songs here",
        ["Preostalo za dopunu: {0}"] = "Time left to fill: {0}",
        ["Označene pesme traju {0}, a na raspolaganju je {1}."] = "The selected songs run for {0}. There is {1} available.",
        ["Izaberi folder sa muzikom za ovaj termin."] = "Choose a music folder for this slot.",
        ["Za ovaj datum nema termina za uvoz."] = "There are no slots to import for this date.",
        ["Proveri ponuđene foldere i označi termine koje želiš u šemi."] = "Review suggested folders and select slots to import.",
        ["Učitavanje je prekinuto."] = "Loading was cancelled.",
        ["Dodato: {0} od {1} označenih termina. Zauzeti počeci se preskaču."] = "Added {0} of {1} selected slots. Occupied start times are skipped.",
        ["Veze sa folderima nisu sačuvane."] = "Folder mappings could not be saved.",
        ["Celodnevna šema"] = "Full-day schedule",
        ["Prazan termin"] = "Unscheduled time",
        ["Izaberi pesme za dopunu"] = "Choose songs to fill the gap",
        ["Dodaj predložene pesme"] = "Add suggested songs",
        ["Fali {0}"] = "{0} to fill",
        ["Planirani početak  {0}\nPočetak po šemi  {1}\nKraj sadržaja  {2}\nGranica termina  {3}"] =
            "Scheduled start  {0}\nStart in preview  {1}\nContent ends  {2}\nSlot boundary  {3}",
        ["Nijedna izabrana pesma ne staje u ovaj termin."] = "None of the selected songs fit this slot.",
        ["{0} · ukupno {1} · preostaje približno {2}"] = "{0} · {1} total · approximately {2} left",
        ["Pesme su dodate u šemu."] = "The songs were added to the schedule.",
        ["Šema se promenila. Ponovo izaberi pesme."] = "The schedule changed. Choose the songs again.",
        ["Opšte"] = "General",
        ["FOLDERI SA MUZIKOM"] = "MUSIC FOLDERS",
        ["Folder sa jinglovima"] = "Jingle folder",
        ["Izaberi folder sa jinglovima"] = "Choose a jingle folder",
        ["Nema jinglova u ovom folderu. Izaberi folder u kome su tvoji jinglovi."] = "No jingles found in this folder. Choose the folder that contains your jingles.",
        ["Zvuk"] = "Audio",
        ["Glavni izlaz"] = "Main output",
        ["Preslušavanje"] = "Headphone cue",
        ["Ekvilajzer glavnog izlaza"] = "Main output equalizer",
        ["Ovaj ekvilajzer je za zasebno preslušavanje pesme. Ako pesmu slušaš kroz glavni plejer, koristi Glavni izlaz."]
            = "This equalizer is for cue playback. For a song playing through the main player, use Main output.",
        ["Za odvojeno slušanje izaberi drugi izlaz za slušalice."] = "Choose a different headphone output to listen separately.",
        ["Preslušaj trenutnu pesmu"] = "Cue current track",
        ["Zaustavi preslušavanje"] = "Stop cue playback",
        ["Prvo pusti pesmu da bi je probao na izlazu za preslušavanje."] = "Play a track first to try it on the cue output.",
        ["Za preslušavanje treba drugi izlazni uređaj."] = "Cue playback requires another output device.",
        ["Preslušavanje na uređaju „{0}“ nije uspelo."] = "Cue playback on “{0}” failed.",
        ["Probno preslušavanje je pokrenuto."] = "Cue playback started.",
        ["Izlaz „{0}“ nije dostupan."] = "Output “{0}” is unavailable.",
        ["Aktivni izlaz: {0}"] = "Active output: {0}",
        ["Izlaz za preslušavanje"] = "Cue output",
        ["Prebacivanje na „{0}“ nije uspelo. Aktivni izlaz: {1}."] = "Could not switch to “{0}”. Active output: {1}.",
        ["Glavni mikser šalje isti obrađeni zvuk na izabrani izlaz i na strim."] = "The main mixer sends the same processed audio to the selected output and the stream.",
        ["Vrhovi iznad −1,5 dB se prigušuju. Ne menja dužinu pesme. Primenjuje se odmah."] = "Peaks above −1.5 dB are reduced immediately. Track length stays the same.",
        ["Normalizacija odmah utiče na pesme kojima je izmerena glasnoća."] = "Normalization takes effect immediately on tracks with measured loudness.",
        ["Sačuvano"] = "Saved",
        ["Emitovanje"] = "Broadcasting",
        ["EMISIJE"] = "SHOWS",
        ["Prvo pokretanje"] = "First-run guide",
        ["Prvo pokretanje Bronxampa"] = "Bronxamp first-run guide",
        ["1 · Glavni izlaz"] = "1 · Main output",
        ["2 · Slušalice"] = "2 · Headphones",
        ["3 · Biblioteka"] = "3 · Library",
        ["4 · Probni Icecast"] = "4 · Test Icecast",
        ["Izaberi izlaz koji će koristiti plejer."] = "Choose the device for main playback.",
        ["Izaberi drugi uređaj za preslušavanje."] = "Choose a second device for cue playback.",
        ["Pusti probni ton"] = "Play test tone",
        ["Izaberi folder sa muzikom"] = "Choose a music folder",
        ["Proveri vezu sa lokalnim probnim serverom."] = "Check the connection to the local test server.",
        ["Ako nemaš lokalni Icecast, možeš odmah da sačuvaš podešavanja."] = "If you do not run a local Icecast server, you can save your settings now.",
        ["Na 127.0.0.1:8000 nema dostupnog probnog servera. Ako ne koristiš lokalni Icecast, ovaj korak možeš da preskočiš."] = "No test server is available at 127.0.0.1:8000. If you do not use local Icecast, you can skip this step.",
        ["Port je dostupan, ali proba emitovanja nije uspela. Proveri da li je na njemu Icecast i da li prihvata probnu vezu za /test.mp3."] = "The port is reachable, but the broadcast test failed. Check that Icecast is running and accepts the source connection for /test.mp3.",
        ["Proveravam vezu…"] = "Checking connection…",
        ["Izaberi uređaj."] = "Choose a device.",
        ["Probni ton je pokrenut."] = "Test tone started.",
        ["Uređaj nije dostupan."] = "The device is unavailable.",
        ["Probni ton nije uspeo."] = "Could not play the test tone.",
        ["Preskoči"] = "Skip",
        ["Dalje"] = "Next",
        ["Provera zvuka kod slušaoca"] = "Listener audio check",
        ["Javna adresa strima"] = "Public stream URL",
        ["Proveri zvuk"] = "Check audio",
        ["Raspored se promenio. Ponovi proveru fajlova."] = "The schedule changed. Check the files again.",
        ["Svira sada"] = "Now playing",
        ["Do kraja pesme"] = "Time remaining",
        ["Veza sa serverom"] = "Server connection",
        ["Zvuk na adresi slušaoca"] = "Audio at listener URL",
        ["Podesi adresu"] = "Set listener URL",
        ["Adresa za slušanje nije podešena."] = "No listener URL is configured.",
        ["Zvuk još nije proveren."] = "Audio has not been checked yet.",
        ["Poslednja provera u {0}"] = "Last checked at {0}",
        ["Unesi javnu HTTP ili HTTPS adresu strima."] = "Enter the public HTTP or HTTPS stream URL.",
        ["Proveravam zvuk…"] = "Checking audio…",
        ["Na adresi za slušanje ima zvuka."] = "Audio detected at the listener URL.",
        ["Na strimu je izmerena tišina."] = "Silence detected on the stream.",
        ["Adresa nije vratila prepoznatljiv zvuk."] = "The URL returned no recognizable audio.",
        ["Isteklo je vreme za proveru."] = "The audio check timed out.",
        ["Adresa za slušanje nije dostupna."] = "The listener URL is unavailable.",
        ["Provera zvuka nije uspela."] = "The audio check failed.",
        ["Podrazumevani izlaz"] = "Default output",
        ["Automatski (prvi koji nije glavni)"] = "Automatic (first other device)",
        ["Vrati uklonjeno ({0})"] = "Restore removed tracks ({0})",
        ["Ukloniti folder iz biblioteke?"] = "Remove the folder from the library?",
        ["Fajlovi na disku se ne diraju, samo pesme nestaju iz plejera."] = "The tracks are removed from the player library. Their files stay on disk.",
        ["Sakrij"] = "Hide",
        ["bez"] = "Off",
        ["U etru · {0}"] = "On air · {0}",
        ["Folder „{0}“ nije dostupan."] = "Folder “{0}” is unavailable.",
        ["Čeka se {0:dd.MM. u HH:mm:ss}."] = "Waiting until {0:dd MMM HH:mm:ss}.",
        ["dan kreće {0:dd.MM. u HH:mm:ss} · još {1}"] = "schedule starts {0:dd MMM HH:mm:ss} · {1} left",
        ["dan se nastavlja {0:dd.MM. u HH:mm:ss} · još {1}"] = "schedule resumes {0:dd MMM HH:mm:ss} · {1} left",
        ["Prvo ide u {0:HH:mm:ss}"] = "First item at {0:HH:mm:ss}",
        ["Svira: {0}"] = "Playing: {0}",
        ["od {0:HH:mm:ss} · kraj u {1}"] = "from {0:HH:mm:ss} · ends at {1}",
        // Left menu
        ["U etru"] = "On air",
        ["Sastavi dan"] = "Build the day",
        ["Jinglovi"] = "Jingles",
        ["Biblioteka"] = "Library",
        ["Folderi"] = "Folders",
        ["Emitovano"] = "Played",
        ["Statistika"] = "Statistics",
        ["Podešavanja"] = "Settings",
        ["M U Z I K A"] = "M U S I C",
        ["I Z V E Š T A J"] = "R E P O R T S",

        // Library
        ["Albumi"] = "Albums",
        ["Izvođači"] = "Artists",
        ["Nedavno"] = "Recent",
        ["Omiljeno"] = "Favourites",
        ["Emisije"] = "Shows",
        ["Omoti"] = "Covers",
        ["Lista"] = "List",
        ["Godina"] = "Year",
        ["+ Dodaj album"] = "+ Add album",
        ["+ Dodaj pesme"] = "+ Add songs",
        ["Klikni na „+ Dodaj album“ iznad i izaberi folder sa muzikom."] = "Click \"+ Add album\" above and choose a music folder.",
        ["Pusti album"] = "Play album",
        ["Pusti sledeće"] = "Play next",
        ["Dodaj u red"] = "Add to queue",
        ["Ukloni iz biblioteke"] = "Remove from library",
        ["Dodaj u omiljeno"] = "Add to favourites",
        ["Ukloni iz omiljenog"] = "Remove from favourites",
        ["Isprazni red"] = "Clear the queue",
        ["Otvori album"] = "Open the album",
        ["Otvori folder"] = "Open the folder",
        ["Preslušaj na slušalicama"] = "Cue on headphones",
        ["Ukloni ceo album iz reda"] = "Remove the whole album from the queue",
        ["Pretraži: \"ekv 1983\", \"metal 90-e\"..."] = "Search: \"ekv 1983\", \"90s metal\"…",

        // Queue and day
        ["SLEDI"] = "UP NEXT",
        ["Sačuvaj kao emisiju"] = "Save as a show",
        ["Isprazni"] = "Clear",
        ["Red je prazan. Klikni album na zidu, dodaj muziku dugmadima ili je prevuci u prozor iz Explorer-a."]
            = "The queue is empty. Click an album on the wall, add music with the buttons, or drag it into the window.",
        ["KRAJ"] = "END OF",
        ["PLEJLISTE"] = "QUEUE",
        ["OSTATAK DANA"] = "REST OF THE DAY",
        ["KRAJ PROGRAMA"] = "END OF PROGRAMME",
        ["pa Auto DJ na serveru"] = "then Auto DJ on the server",
        ["Ništa ne svira"] = "Nothing is playing",
        ["Ništa"] = "Nothing",
        ["Sledi"] = "Next",

        // Transport and status
        ["Pusti"] = "Play",
        ["Pauza"] = "Pause",
        ["Stop"] = "Stop",
        ["Sledeća"] = "Next",
        ["Prethodna"] = "Previous",
        ["Jačina"] = "Volume",
        ["Umanji"] = "Minimise",
        ["Uvećaj"] = "Maximise",
        ["Zatvori"] = "Close",
        ["Pomoć (F1)"] = "Help (F1)",
        ["Pomoć"] = "Help",
        ["O programu"] = "About",
        ["Šta je novo"] = "What's new",
        ["Novo"] = "New",
        ["Dorada"] = "Improved",
        ["Nije povezan"] = "Not connected",
        ["Povezivanje…"] = "Connecting…",
        ["Povezan na server"] = "Connected to the server",
        ["Uključi emitovanje"] = "Start broadcasting",
        ["Prekini emitovanje"] = "Stop broadcasting",
        ["Čeka muziku"] = "Waiting for music",

        // Day screen
        ["Pokreni dan"] = "Start the day",
        ["Zaustavi"] = "Stop",
        ["ODSTUPANJE"] = "DEVIATION",
        ["Pusti sledeće (posle ove pesme)"] = "Play next (after this song)",
        ["Dodaj u red (na kraj)"] = "Add to queue (at the end)",
        ["Pomeri gore"] = "Move up",
        ["Pomeri dole"] = "Move down",
        ["Ukloni iz reda"] = "Remove from the queue",
        ["Dupli klik pušta ovu pesmu"] = "Double-click plays this song",
        ["Preostalo"] = "Remaining",
        ["Proteklo"] = "Elapsed",
        ["Koliko još traje"] = "Time left",
        ["Desni klik: skoči na to mesto u pesmi"] = "Right click: jump to that point in the song",
        ["Izaberi folder sa albumom. Muzika se može i prevući u prozor."] = "Pick an album folder. Music can also be dragged into the window.",
        ["Izaberi jednu ili više pesama. Muzika se može i prevući u prozor."] = "Pick one or more songs. Music can also be dragged into the window.",
        ["Ukloni iz spiska (fajl ostaje na disku)"] = "Remove from the list (the file stays on disk)",
        ["Prikaži pesme"] = "Show songs",

        ["Vreme početka, na primer 20:00"] = "Start time, e.g. 20:00",
        ["Jingl emisije"] = "Show jingle",
        ["Jingl koji ide pre ovoga"] = "Jingle that goes before this one",
        ["Bez vremena, redom popunjavaju dan, svaka do sledećeg hita. Upiši početak i kraj pored foldera (okvirno, na primer 09:00 – 11:00; vreme se ravna po hitu dana) i on postaje blok:"]
            = "Without a time they fill the day in order, each until the next hit. Type a start and an end next to a folder (roughly, e.g. 09:00 – 11:00; the time follows the hit of the day) and it becomes a block:",
        ["Kraj, okvirno (11:00 je hit u 10:59:45). Prazno znači 2 sata posle početka."]
            = "End, roughly (11:00 is the hit at 10:59:45). Empty means 2 hours after the start.",
        ["Pesme iz plejlista"] = "Songs from the playlists",
        ["Početak dana"] = "Start of the day",
        ["nastavak"] = "continued",
        ["Kraj programa, kreće Auto DJ"] = "End of the programme, Auto DJ takes over",
        ["vreme iz imena"] = "time from the name",
        ["Šta ide danas"] = "What is on today",
        ["ili prevuci folder ovde iz Explorer-a"] = "or drag a folder here from Explorer",
        ["Ukloni iz dana"] = "Remove from the day",
        ["Izbaci iz dana"] = "Remove from the day",
        ["Ovde idu plejliste i emisije za taj dan. Vreme u imenu foldera, na primer „20.00 Koncertacija“, program upiše sam."]
            = "Playlists and shows for that day go here. A time in the folder name, e.g. \"20.00 Koncertacija\", is filled in by the program.",
        ["Upiši vreme početka (na primer 15:00), pa ovaj folder postaje blok sa svojim vremenom"]
            = "Type a start time (e.g. 15:00) and this folder becomes a block with its own time",
        ["Klik na red pokazuje šta je u njemu. Pesma po pesma, sa prevlačenjem i ubacivanjem, je u delu U etru."]
            = "Clicking a row shows what is inside. Song by song, with dragging and inserting, is on the On air page.",
        ["Dan se slaže sam čim ima šta da svira."] = "The day builds itself as soon as there is something to play.",
        ["Napredno: folderi, odstupanje, špica i jinglovi za hit, oznake jinglova"]
            = "Advanced: folders, deviation, opening and hit jingles, jingle labels",
        ["Program sam počinje u 08:59:45 i ide do ponoći. Može se pokrenuti i ranije, pa čeka svoje vreme."]
            = "The programme starts by itself at 08:59:45 and runs until midnight. It can be started earlier and waits for its time.",
        ["Upiši vreme početka emisije, na primer 19:05"] = "Type the show start time, e.g. 19:05",
        ["Ostali fajlovi u folderu šeme. Ako je neki emisija u jednom fajlu, upiši joj vreme početka:"]
            = "Other files in the schedule folder. If one is a show in a single file, type its start time:",
        ["DAN PO SATIMA"] = "DAY BY HOUR",
        ["Slažem..."] = "Building…",
        ["Samo pesme"] = "Songs only",
        ["Dnevnik rada (eksperimentalno)"] = "Activity log (experimental)",
        ["Dnevnik rada"] = "Activity log",
        ["Opcije programa dana"] = "Day schedule options",
        ["Zabeleži trenutak"] = "Mark this moment",
        ["Kopiraj poslednjih 10 minuta"] = "Copy the last 10 minutes",
        ["Detaljno"] = "Details",
        ["Samo greške"] = "Errors only",
        ["Nema zabeleženih grešaka u ovoj sesiji."] = "No errors have been recorded in this session.",
        ["Naslov „{0}“ je poslat serveru ({1})."] = "The title “{0}” was sent to the server ({1}).",
        ["Slanje naslova „{0}“ nije uspelo ({1})."] = "Sending the title “{0}” failed ({1}).",
        ["Adresa izvora nije podešena."] = "The source address is not configured.",
        ["Istek vremena"] = "Timed out",
        ["Još nema zapisa u ovoj sesiji."] = "No entries in this session yet.",
        ["Trenutak označio operater."] = "Moment marked by the operator.",
        ["Trenutak je zabeležen."] = "Moment marked.",
        ["Nema zapisa u poslednjih 10 minuta."] = "There are no entries from the last 10 minutes.",
        ["Poslednjih 10 minuta je kopirano."] = "The last 10 minutes were copied.",
        ["Kopiranje nije uspelo. Pokušaj ponovo."] = "Copy failed. Try again.",
        ["Greška"] = "Error",
        ["Oznaka"] = "Marker",
        ["Detalj"] = "Detail",
        ["Događaj"] = "Event",
        ["Šema je složena za {0:dd.MM.yyyy}."] = "Schedule built for {0:dd MMM yyyy}.",
        ["Program dana je pokrenut."] = "The day has been started.",
        ["Pušteno: {0}"] = "Played: {0}",
        ["Pušteno: {0}. Zadato {1:HH:mm:ss}. Odstupanje {2:+0;-0;0} s."] = "Played: {0}. Scheduled for {1:HH:mm:ss}. Difference {2:+0;-0;0} s.",
        ["Preskočeno zbog satnice: {0}"] = "Skipped to keep to the schedule: {0}",
        ["Merenje glasnoće za „{0}“ nije uspelo ({1})."] = "Loudness measurement failed for “{0}” ({1}).",
        ["Datoteka „{0}“ ne može da se otvori ({1})."] = "Could not open “{0}” ({1}).",
        ["IZGLED EKRANA U ETRU"] = "ON AIR APPEARANCE",
        ["Izgled ekrana U etru"] = "On air appearance",
        ["Ceo dan"] = "Whole day",
        ["Zadata vremena"] = "Set times",
        ["Složi iznova"] = "Rebuild",
        ["emisija"] = "show",
        ["Ne staje u blok, ostaje van dana:"] = "Does not fit the block, stays out of the day:",
        ["Ove pesme ne staju u blok i neće se pustiti. Klik na red ih pokazuje."]
            = "These songs do not fit the block and will not be played. Click a row to see them.",

        ["Briše ručne izmene i slaže dan iz foldera iznova. Fajlovi na disku se ne diraju."]
            = "Clears the manual changes and rebuilds the day from the folders. Files on disk are left alone.",
        ["Izaberi fajl..."] = "Choose a file…",
        ["Hit dana"] = "Hit of the day",
        ["Stavi hit dana u folder šeme (kad je tamo jedan fajl, program ga uzme sam) ili ga izaberi ovde."]
            = "Put the hit of the day in the schedule folder (a single file there is taken by itself) or pick it here.",
        ["Program ga je našao sam: jedini fajl u folderu šeme."] = "The program found it: the only file in the schedule folder.",
        ["Isprazni dan"] = "Empty the day",
        ["Briše sve iz dana (emisije, plejliste i hit) i ostavlja prazan spisak da ga sastaviš iznova. Muzika na disku se ne dira."]
            = "Deletes everything in the day (shows, playlists and the hit) and leaves an empty list to build again. Music on disk is left alone.",
        ["Sledeći dan"] = "Next day",
        ["Prethodni dan"] = "Previous day",
        ["POČETAK DANA"] = "START OF THE DAY",
        ["Pusti emisiju"] = "Play the show",
        ["Obriši emisiju"] = "Delete the show",
        ["Desni klik na album ili pesmu i „Dodaj u emisiju“."] = "Right-click an album or a song and choose \"Add to the show\".",
        ["Ukloni iz emisije"] = "Remove from the show",
        ["Istorija"] = "History",
        ["Pesme"] = "Songs",
        ["Izmeni"] = "Edit",
        ["Ukloni izabrano"] = "Remove selected",
        ["Još ništa nije emitovano."] = "Nothing has been broadcast yet.",
        ["Ove nedelje"] = "This week",
        ["Ovog meseca"] = "This month",
        ["+ Nova emisija"] = "+ New show",
        ["Program sam ubacuje samo nasumične. Jinglovi emisija se biraju uz emisiju, a ručni se ubacuju kad ti poželiš."]
            = "The programme only inserts random jingles. Show jingles are chosen with the show, manual ones are inserted when you want.",

        ["sekundi od punog sata."] = "seconds from the full hour.",
        ["Hit dana sme da krene ±"] = "The hit of the day may start ±",
        ["FOLDERI"] = "FOLDERS",
        ["Jingl za hit dana"] = "Jingle for the hit of the day",
        ["Špica"] = "Opening",
        ["Bira se jednom i program ih pamti."] = "Chosen once, the program remembers them.",
        ["Jingl posle hita"] = "Jingle after the hit",
        ["Obriši sve"] = "Delete all",
        ["Briše sve iz liste (kao u klasičnim plejerima). Dok dan traje, pesma koja svira i odsvirano ostaju."]
            = "Deletes everything in the list (as in classic players). While the day runs, the song on air and what already played stay.",
        ["Trajanje"] = "Duration",
        ["Naslov"] = "Title",
        ["Vrsta"] = "Type",
        ["Početak"] = "Start",
        ["Zadato"] = "Scheduled",
        ["Izvođač"] = "Artist",
        ["Dan još nije složen. Otvori Sastavi dan."] = "The day is not built yet. Open Build the day.",

        // Settings
        ["Adresa"] = "Address",
        ["Korisnik"] = "User",
        ["Lozinka"] = "Password",
        ["Izlaz"] = "Output",
        ["Kvalitet"] = "Quality",
        ["Učestanost"] = "Sample rate",
        ["Prikaži"] = "Show",
        ["Test veze"] = "Test connection",
        ["Skeniraj ponovo"] = "Rescan",
        ["Dodaj folder"] = "Add folder",
        ["nedelja"] = "weeks",
        ["ZVUK"] = "SOUND",
        ["PRELAZ IZMEĐU PESAMA"] = "CROSSFADE BETWEEN SONGS",
        ["Upozori ako je pesma puštana u istoj emisiji u poslednjih"]
            = "Warn if a song was played in the same show in the last",
        ["Prelaz i kad svira album (inače album ide bez prekida i bez prelaza)"]
            = "Crossfade even inside an album (otherwise an album plays gapless, without crossfade)",
        ["Slušalice (preslušavanje)"] = "Headphones (cue)",
        ["Kanali za emitovanje"] = "Broadcast channels",
        ["Kanal za emitovanje"] = "Broadcast channel",
        ["Naziv kanala"] = "Channel name",
        ["Dodaj kanal"] = "Add channel",
        ["Novi kanal"] = "New channel",
        ["Izaberi kanal"] = "Choose a channel",
        ["Protokol"] = "Protocol",
        ["ID strima"] = "Stream ID",
        ["Adresa za slušanje"] = "Listener URL",
        ["Ostavi prazno ako servis ne daje ID strima."] = "Leave blank if the service does not provide a stream ID.",
        ["Ukloniti kanal za emitovanje?"] = "Remove this broadcast channel?",
        ["Kanal će biti uklonjen kada sačuvaš podešavanja."] = "The channel will be removed when you save settings.",
        ["Poslati test ton na ovaj kanal?"] = "Send a test tone to this channel?",
        ["Slušaoci priključeni na kanal mogu da čuju test ton."] = "Listeners tuned to this channel may hear the test tone.",
        ["Unesi ime ili IP adresu servera i ispravan port."] = "Enter the server hostname or IP address and a valid port.",
        ["Unesi ispravan Icecast mount."] = "Enter a valid Icecast mount point.",
        ["SHOUTcast ID strima mora biti veći od nule."] = "Enter a positive SHOUTcast stream ID.",
        ["Unesi lozinku za emitovanje."] = "Enter the broadcast password.",
        ["Gde emitujem:"] = "Broadcast to:",
        ["+ Dodaj folder ili emisiju"] = "+ Add folder or show",
        ["blok"] = "block",
        ["Kraj bloka, okvirno (11:00 je hit u 10:59:45). Prazno znači 2 sata posle početka."]
            = "End of the block, roughly (11:00 is the hit at 10:59:45). Empty means 2 hours after the start.",
        ["Blok = folder sa pesmama (jinglovi unutra, hit ga prekida). Emisija = jedan fajl, ide cela, oko svog vremena."]
            = "Block = a folder of songs (jingles inside, the hit breaks in). Show = one file, played whole, about on its time.",
        ["Govorne i snimljene emisije (jedan fajl u folderu šeme). Upiši vreme početka i emisija ide cela, oko tog vremena:"]
            = "Talk and recorded shows (one file in the schedule folder). Type a start time and the show plays whole, about then:",
        ["Lokalni probni server"] = "Local test server",
        ["Pošalji test ton"] = "Send test tone",
        ["Učestanost koju strim šalje serveru. 44.1 kHz je kao RadioBOSS; „Auto“ šalje onoliko koliko radi zvučna kartica"]
            = "Sample rate the stream sends to the server. 44.1 kHz is what RadioBOSS sends; \"Auto\" sends whatever the sound card runs at",
        ["30 sekundi tihog tona od 1 kHz sa naslovom „Bronxamp - test ton“, da na serveru čuješ i vidiš da sve stiže"]
            = "30 seconds of a quiet 1 kHz tone titled \"Bronxamp - test tone\", to hear and see on the server that everything arrives",
        ["Lokalni probni server na ovom računaru (127.0.0.1:8000): ništa ne izlazi na internet."]
            = "Local test server on this computer (127.0.0.1:8000): nothing goes out to the internet.",
        ["Emitovati u pravi etar?"] = "Broadcast on air?",
        ["Da, u etar"] = "Yes, on air",
        ["U ETRU"] = "ON AIR",
        ["LOKALNO"] = "LOCAL",
        ["TEST"] = "TEST",
        [" (pravi etar)"] = " (on air)",
        [" (lokalni probni server)"] = " (local test server)",
        ["Emitovanje je isključeno"] = "Broadcasting is off",
        ["Kuda ide emitovanje (bira se u Podešavanjima)"] = "Where the broadcast goes (chosen in Settings)",
        ["Promenjeno je kuda se emituje, pa je veza prekinuta. Uključi emitovanje ponovo."]
            = "The broadcast target changed, so the connection was closed. Turn broadcasting on again.",
        ["Prvo zaustavi muziku: test ton se pušta umesto nje."] = "Stop the music first: the test tone plays in its place.",
        ["test ton"] = "test tone",
        ["Test ton"] = "Test tone",
        ["Veza nije uspela."] = "The connection failed.",
        ["Veza nije uspela: {0}"] = "The connection failed: {0}",
        ["Veza sa serverom je uspostavljena."] = "Connected to the server.",
        ["Test veze je dostupan kada je emitovanje isključeno."] = "The connection test is available when broadcasting is off.",
        ["Test ton ide na server 30 sekundi, sa naslovom „Bronxamp - test ton“. Poslušaj ga na stranici stanice."]
            = "The test tone goes to the server for 30 seconds, titled \"Bronxamp - test tone\". Listen to it on the station's page.",
        ["Nivo zvuka: zeleno do −3 dB, blagi prelaz u crveno od −3 do 0 dB"]
            = "Sound level: green up to −3 dB, fading into red from −3 to 0 dB",
        ["  Slušalice:"] = "  Headphones:",
        ["A-Š"] = "A–Z",
        ["JEZIK / LANGUAGE"] = "LANGUAGE / JEZIK",

        // Messages and statuses built in code
        ["Veza pukla — vraćam se…"] = "Connection dropped — reconnecting…",
        ["Nije se povezao…"] = "Could not connect…",
        ["Prekinuto u ponoć"] = "Stopped at midnight",
        ["SLEDI · {0}"] = "UP NEXT · {0}",
        ["SLEDI · {0} {1:dd.MM.}"] = "UP NEXT · {0} {1:dd.MM.}",
        ["... još {0}"] = "… {0} more",
        ["Stavki: {0} · {1}"] = "Items: {0} · {1}",
        ["Još {0} · kraj u {1}"] = "{0} left · ends at {1}",
        ["{0} · prelaz {1:0.#} s"] = "{0} · crossfade {1:0.#} s",
        ["{0} · bez prelaza"] = "{0} · no crossfade",
        ["Skeniram {0:N0} / {1:N0}"] = "Scanning {0:N0} / {1:N0}",
        ["Sledi u {0}"] = "Next at {0}",
        ["Dodato na kraj reda: {0}."] = "Added to the end of the queue: {0}.",
        ["Novih jinglova: {0}. Proveri njihove oznake u delu Jinglovi."]
            = "New jingles: {0}. Check their labels on the Jingles page.",

        ["{0} · još {1}"] = "{0} · {1} left",
        ["Dan svira"] = "The day is on air",
        ["Čeka"] = "Waiting",
        ["Dan nije pokrenut"] = "The day is not running",
        ["Dan nije složen."] = "The day is not built.",
        ["Dan još nije složen."] = "The day is not built yet.",
        ["Folder sa šemom ili jinglovima nije dostupan."] = "The schedule or jingles folder is not available.",
        ["Slažem dan..."] = "Building the day…",
        ["Dan nije složen: neki fajl nije dostupan."] = "The day is not built: a file is not available.",
        ["Taj dan je prošao."] = "That day has passed.",
        ["{0} · {1} · kraj u {2}{3}"] = "{0} · {1} · ends at {2}{3}",
        [" · ostalo neiskorišćeno: {0}"] = " · unused: {0}",

        // About and help
        ["Verzija {0}"] = "Version {0}",
        ["Muzički plejer za Windows. Program ništa ne šalje na internet, sve ostaje na ovom računaru."]
            = "A music player for Windows. The program sends nothing to the internet; everything stays on this computer.",
        ["KORIŠĆENE TEHNOLOGIJE"] = "TECHNOLOGIES USED",
        ["osnova programa i prozori"] = "the program itself and its windows",
        ["zvuk, prelazi, spektar"] = "sound, crossfades, spectrum",
        ["FLAC i Opus fajlovi"] = "FLAC and Opus files",
        ["slanje zvuka na server"] = "sending audio to a broadcast server",
        ["veza između programa i BASS-a"] = "the link between the program and BASS",
        ["veza između programa i BASSenc-a"] = "the link between the program and BASSenc",
        ["pretvaranje u MP3 za etar"] = "converting to MP3 for broadcast",
        ["čitanje tagova i omota"] = "reading tags and covers",
        ["biblioteka, emisije, istorija"] = "library, shows, history",
        ["veza između programa i SQLite-a"] = "the link between the program and SQLite",
        ["pomoć za izradu prozora"] = "help with building the windows",
        ["LCD cifre"] = "LCD digits",
        ["besplatno za nekomercijalnu upotrebu"] = "free for non-commercial use",
        ["javno vlasništvo"] = "public domain",
        ["Licence"] = "Licences",
        ["Dodaj u emisiju"] = "Add to the show",
        ["Nova emisija..."] = "New show…",

        ["{0} za {1}"] = "{0} in {1}",
        ["{0} čeka kraj trenutne stavke."] = "{0} is waiting for the current item to finish.",
        ["Odstupanje"] = "Deviation",
        ["+ Dodaj"] = "+ Add",
        ["Najslušanije"] = "Most played",
        ["Nije puštano godinu dana"] = "Not played for a year",
        ["Ručno"] = "Manual",
        ["Nasumičan"] = "Random",
        ["prazan"] = "empty",
        ["Ništa nije pronađeno."] = "Nothing was found.",
        ["Žanr"] = "Genre",
        ["Broj pesme"] = "Track no.",
        ["Puštano"] = "Played",
        ["Poslednji put"] = "Last played",
        ["Dodato"] = "Added",
        ["Frekvencija"] = "Sample rate",
        ["Veličina"] = "Size",
        ["Naziv fajla"] = "File name",
        ["Slušano"] = "Listens",
        ["Izaberi šta se vidi u spisku"] = "Choose what the list shows",
        ["OBRADA ZVUKA"] = "AUDIO PROCESSING",
        ["Limiter (zaštita strima od klipovanja)"] = "Limiter (protects the stream from clipping)",
        ["Vrhovi iznad −1,5 dB se prigušuju. Ne menja dužinu pesme. Primenjuje se pri sledećem pokretanju."]
            = "Peaks above −1.5 dB are pressed down. It does not change the length of a song. Applied at the next start.",
        ["Vrhovi iznad −1,5 dB se prigušuju. Ne menja dužinu pesme. Primenjuje se odmah pošto sačuvaš."]
            = "Peaks above −1.5 dB are pressed down. It does not change the length of a song. Applied as soon as you save.",
        ["Normalizuj glasnoću"] = "Normalize loudness",
        ["Svaka pesma se pušta na istoj glasnoći. Dužina pesme se ne menja, pa raspored dana ostaje tačan."]
            = "Every song plays at the same loudness. A song stays as long as it is, so the day keeps its clock.",
        ["Cilj"] = "Target",
        ["LUFS (za strim −14)"] = "LUFS (−14 for a stream)",
        ["Prag"] = "Threshold",
        ["Izmeri biblioteku"] = "Measure the library",
        ["Merenje… {0:N0} / {1:N0}"] = "Measuring… {0:N0} / {1:N0}",
        ["Izmereno: {0:N0}."] = "Measured: {0:N0}.",
        ["Sve pesme imaju izmerenu glasnoću."] = "Every song already has its loudness measured.",
        ["Merim glasnoću {0:N0} / {1:N0}"] = "Measuring loudness {0:N0} / {1:N0}",
        ["{0} stvari treba da se srede"] = "{0} things to sort out",
        ["{0} stvari treba da se sredi"] = "{0} things to sort out",
        ["Sve je spremno"] = "All set",
        ["Jedna stvar treba da se sredi"] = "One thing to sort out",
        ["Sve je spremno (napomene su pročitane)"] = "All set (notes read)",
        ["OK sklanja napomenu. Kad fali pesama, red nestaje sam čim se popuni."]
            = "OK puts the note away. When songs are missing, the line goes away by itself once the gap is filled.",
        ["Prevuci jingl ili pesmu na ovaj red da popuniš rupu."] = "Drag a jingle or a song onto this row to fill the gap.",
        ["← Nazad"] = "← Back",
        ["Ubaci pre izabranog"] = "Insert before selected",
        ["Ubaci posle izabranog"] = "Insert after selected",
        ["— fali {0} do {1} —"] = "— {0} missing until {1} —",
        ["staje: {0}"] = "fits: {0}",
        ["fali"] = "gap",
        ["Prevuci jingl ili pesmu na mesto u šemi, ili označi red pa klikni Ubaci."] = "Drag a jingle or a song to its place in the schedule, or select a row and click Insert.",
        ["Dodato jinglova: {0}"] = "Jingles added: {0}",
        ["Sakrij iskorišćene"] = "Hide used",
        ["Bledi su već u današnjoj šemi. Ručno smeju opet."] = "Faded ones are already in today's schedule. You may still add them by hand.",
        ["Koje jinglove pokazuje spisak"] = "Which jingles the list shows",
        ["U šemi"] = "In schedule",
        ["Preslušaj na slušalicama (opet klik zaustavlja)"] = "Cue on headphones (click again to stop)",
        ["Svi jinglovi"] = "All jingles",
        ["Prevuci u šemu desno, ili označi pa klikni Ubaci."] = "Drag into the schedule on the right, or check and click Insert.",
        ["← Nazad na Sastavi dan"] = "← Back to Build the day",
        ["Fali pesama za {0} do {1}."] = "Not enough songs for {0} until {1}.",
        ["Proveri fajlove"] = "Check files",
        ["Proveravam fajlove…"] = "Checking files…",
        ["{0} — „{1}“: izvor nije dostupan ({2})."] = "{0} — “{1}”: source unavailable ({2}).",
        ["Fajl nije dostupan"] = "File unavailable",
        ["Fajl ne može da se otvori"] = "File could not be opened",
        ["Svi fajlovi u rasporedu su dostupni."] = "All scheduled files are available.",
        ["Proveri označene fajlove u rasporedu."] = "Check the flagged files in the schedule.",
        ["Prekid od {0} — povezivanje…"] = "Offline since {0} — connecting…",
        ["Prekid od {0} — vraćam se…"] = "Offline since {0} — retrying…",
        ["Ekvilajzer za preslušavanje"] = "Headphone cue equalizer",
        ["Bas"] = "Bass",
        ["Srednji"] = "Mid",
        ["Visoki"] = "Treble",
        ["Vrati na ravno"] = "Reset to flat",
        ["Dan je složen. Pogledaj listu i pokreni ga."] = "The day is built. Check the list and start it.",
        ["Dan je složen, ali proveri upozorenja."] = "The day is built, but check the warnings.",
        ["Za danas više nema šta da svira."] = "There is nothing left to play today.",
        ["Izaberi album ili emisiju"] = "Pick an album or a show",
        ["Čitam folder..."] = "Reading the folder…",
        ["Jingl hit"] = "Hit jingle",
        ["HIT DANA"] = "HIT OF THE DAY",
        ["Pesma"] = "Song",
        ["Jingl"] = "Jingle",
        ["Emisija"] = "Show",

        // Common
        ["Dodaj"] = "Add",
        ["Ukloni"] = "Remove",
        ["Sačuvaj"] = "Save",
        ["Otkaži"] = "Cancel",
        ["Promeni"] = "Change",
        ["Otvori"] = "Open",
        ["Nazad"] = "Back",
        ["Da"] = "Yes",
        ["Ne"] = "No",
    };
}

/// <summary>XAML: <c>Text="{p:Prevod Pusti}"</c> — the key is the Serbian text.</summary>
[MarkupExtensionReturnType(typeof(object))]
public sealed class Prevod : MarkupExtension
{
    public Prevod()
    {
    }

    public Prevod(string kljuc) => Kljuc = kljuc;

    public string Kljuc { get; set; } = "";

    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new Binding(nameof(Rec.Vrednost))
        {
            Source = Rec.Vece,
            Mode = BindingMode.OneWay,
            Converter = PrevodKonvertor.Jedan,
            ConverterParameter = Kljuc,
        }.ProvideValue(serviceProvider);
}

/// <summary>Turns a key into the text of the chosen language.</summary>
public sealed class PrevodKonvertor : IValueConverter
{
    public static readonly PrevodKonvertor Jedan = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => Rec.T(parameter as string);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}
