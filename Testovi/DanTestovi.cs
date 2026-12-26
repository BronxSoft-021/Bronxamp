using Bronxamp.Podaci;
using static Bronxamp.Testovi.Spisak;

namespace Bronxamp.Testovi;

public static class DanTestovi
{
    private static readonly DateTime Dan = new(2026, 11, 5);

    private static List<FajlDana> Fajlovi(string ime, int koliko, int od, int doo, int seme)
    {
        var r = new Random(seme);
        return Enumerable.Range(0, koliko)
            .Select(i => new FajlDana($@"X:\{ime}\{i}.mp3", ime, $"{ime} {i}", r.Next(od, doo)))
            .ToList();
    }

    private static UlazDana Ulaz(int pesama = 260, IReadOnlyList<EmisijaDana>? emisije = null, double prelaz = 0) => new()
    {
        Pocetak = Dan.AddHours(9).AddSeconds(-15),
        Kraj = Dan.AddDays(1),
        TerminiHita = new[] { 11, 13, 15, 17, 19, 21, 23 }.Select(h => Dan.AddHours(h)).ToList(),
        Spica = new FajlDana(@"X:\spica.mp3", "", "Špica", 15),
        HitDana = new FajlDana(@"X:\hit.mp3", "Izvođač", "Hit", 200),
        JingloviHita = Fajlovi("JinglHit", 9, 6, 15, 1),
        Jinglovi = Fajlovi("Jingl", 200, 5, 80, 2),
        Pesme = Fajlovi("Pesma", pesama, 150, 330, 3),
        Emisije = emisije ?? [],
        Prelaz = prelaz,
    };

    public static Task RupaPreTermina()
    {
        var pocetak = Dan.AddHours(13);
        var emisija = pocetak.AddMinutes(3);
        var hit = emisija.AddMinutes(12);
        FajlDana Fajl(string naziv, double trajanje) => new($@"X:\{naziv}.mp3", "", naziv, trajanje);
        var plan = SlaganjeDana.Slozi(new UlazDana
        {
            Pocetak = pocetak,
            Kraj = hit.AddMinutes(15),
            Spica = Fajl("Špica", 40),
            Pesme = [Fajl("Duga pesma", 700)],
            Emisije = [new("Emisija", emisija.TimeOfDay, [Fajl("Emisija", 550)], null)],
            TerminiHita = [hit.AddSeconds(15)],
            HitDana = Fajl("Hit", 120),
        }, 7);

        var stavke = plan.Stavke;
        int indeksEmisije = stavke.FindIndex(s => s.Vrsta == VrstaStavke.Emisija);
        int indeksHita = stavke.FindIndex(s => s.Zadato == hit);
        Tvrdi(indeksEmisije > 0 && stavke[indeksEmisije].Pocetak == emisija, "emisija je poranila zbog rupe");
        Tvrdi(indeksHita > indeksEmisije && stavke[indeksHita].Pocetak == hit, "hit je poranio zbog rupe");
        Tvrdi(plan.Problemi.Count(p => p.StartsWith("Fali pesama")) >= 2, "rupe nisu prijavljene");
        TokDana.Preracunaj(stavke, 0, pocetak, 0);
        Tvrdi(stavke[indeksEmisije].Pocetak == emisija && stavke[indeksHita].Pocetak == hit, "preračun je pomerio termine");
        Tvrdi(TokDana.KrajNeprekidnogReda(stavke, 0) == indeksEmisije, "red se nastavlja preko rupe");
        return Task.CompletedTask;
    }

    public static Task EmisijaPoslePonoci()
    {
        var ponoc = Dan.AddDays(1);
        var snimak = new FajlDana(@"X:\Gluvo doba.mp3", "", "Gluvo doba", 1800);
        var nocna = new EmisijaDana("Gluvo doba", TimeSpan.FromMinutes(4), [snimak], null);
        var vecernji = new FajlDana(@"X:\Koncert.mp3", "", "Koncert", 600);
        var koncert = new EmisijaDana("Koncert", new TimeSpan(23, 50, 0), [vecernji], null);
        var raspored = SlaganjeDana.Slozi(Ulaz(0, [nocna, koncert]), 1);
        var stavke = raspored.Stavke;

        Tvrdi(stavke[^2].Fajl == vecernji && stavke[^2].Pocetak == ponoc.AddMinutes(-10), "večernji koncert je pomeren");
        Tvrdi(stavke[^1].Fajl == snimak && stavke[^1].Pocetak == ponoc.AddMinutes(4)
            && stavke[^1].Zadato == ponoc.AddMinutes(4), "Gluvo doba ne počinje u 00:04 posle večernjeg programa");
        Tvrdi(raspored.Kraj == ponoc.AddMinutes(34), "program se završava pre cele emisije");
        Tvrdi(TokDana.ZaVreme(stavke, ponoc.AddMinutes(3)) == null && TokDana.ZaVreme(stavke, ponoc.AddMinutes(5)) is { Pomak: 60 },
            "nastavak po satu ne čeka ili ne nalazi emisiju posle ponoći");

        var kasniKoncert = koncert with { Vreme = new TimeSpan(23, 58, 0) };
        var pomeren = SlaganjeDana.Slozi(Ulaz(0, [nocna, kasniKoncert]), 1);
        Tvrdi(pomeren.Stavke[^1].Pocetak == ponoc.AddMinutes(8) && pomeren.Kraj == ponoc.AddMinutes(38),
            "noćna emisija ne čeka da se prethodna završi");

        var aktivan = SlaganjeDana.Slozi(Ulaz(0, [kasniKoncert]), 1);
        var ranije = aktivan.Stavke.ToArray();
        Tvrdi(TokDana.DodajNocnuEmisiju(aktivan, ponoc.AddMinutes(-5), nocna.Vreme, snimak), "nije dodata u aktivnu šemu");
        Tvrdi(aktivan.Stavke.Take(ranije.Length).SequenceEqual(ranije)
            && aktivan.Stavke[^1].Pocetak == ponoc.AddMinutes(8) && aktivan.Stavke[^1].Zadato == ponoc.AddMinutes(4)
            && aktivan.Kraj == ponoc.AddMinutes(38), "aktivna šema je izmenjena pre dodate emisije ili je emisija skraćena");
        Tvrdi(!TokDana.DodajNocnuEmisiju(aktivan, ponoc.AddMinutes(39), nocna.Vreme, snimak), "dozvoljen je termin posle kraja programa");

        // Midnight has just passed and the concert still plays: 00:00 is accepted and goes right after it.
        var uPoslednjemCasu = SlaganjeDana.Slozi(Ulaz(0, [kasniKoncert]), 1);
        Tvrdi(TokDana.DodajNocnuEmisiju(uPoslednjemCasu, ponoc.AddMinutes(2), TimeSpan.Zero, snimak)
            && uPoslednjemCasu.Stavke[^1].Pocetak == ponoc.AddMinutes(8) && uPoslednjemCasu.Kraj == ponoc.AddMinutes(38),
            "00:00 nije prihvaćeno dok poslednja stavka još svira");
        return Task.CompletedTask;
    }

    /// <summary>
    /// What a person does with a list and a calculator: 2 or 3 songs too many, one or more of them left out, and the
    /// hit on its time. The rest keep their order, a jingle goes after every third song and none plays twice.
    /// </summary>
    public static Task UklapanjePoMinutazi()
    {
        var pocetak = Dan.AddHours(13);
        var termin = Dan.AddHours(15);
        var hit = new FajlDana(@"X:\hit.mp3", "", "Hit", 240);
        foreach (double prelaz in new[] { 0, 6.5 })
        for (int seme = 1; seme <= 25; seme++)
        {
            // Songs and jingles that last two hours, and then two or three songs more.
            var pesme = Fajlovi("Pesma", 60, 170, 420, seme);
            int dovoljno = 1;
            while (pesme.Take(dovoljno).Sum(p => p.Trajanje - prelaz * 2 / 3) + dovoljno / 3 * 20 < 7185) dovoljno++;
            pesme = pesme.Take(dovoljno + 1 + seme % 2).ToList();
            var dan = SlaganjeDana.Slozi(new UlazDana
            {
                Pocetak = pocetak, Kraj = termin.AddMinutes(5), HitDana = hit, TerminiHita = [termin],
                Jinglovi = Fajlovi("Jingl", 40, 8, 30, 100 + seme), JingloviHita = Fajlovi("JinglHit", 3, 6, 12, 1),
                Plejliste = [("Blok", pesme)], Prelaz = prelaz,
            }, seme);

            int indeksHita = dan.Stavke.FindIndex(s => s.Zadato == termin.AddSeconds(-15));
            var pre = dan.Stavke.Take(indeksHita).ToList();
            double odstupanje = (pre[^1].Pocetak.AddSeconds(pre[^1].Fajl.Trajanje) - termin.AddSeconds(-15)).TotalSeconds;
            Tvrdi(Math.Abs(odstupanje) <= 2, $"lista {seme}: {odstupanje:0.0} s od termina uz {pesme.Count} pesama");
            Tvrdi(!dan.Problemi.Any(p => p.StartsWith("Fali pesama") && p.Contains("14:59")), $"lista {seme}: prijavljena rupa");

            var mesta = pre.Where(s => s.Vrsta == VrstaStavke.Pesma).Select(s => pesme.IndexOf(s.Fajl)).ToList();
            Tvrdi(mesta.Zip(mesta.Skip(1)).All(x => x.First < x.Second), $"lista {seme}: promenjen redosled");
            var jinglovi = dan.Stavke.Where(s => s.Vrsta == VrstaStavke.Jingl).Select(s => s.Fajl.Putanja).ToList();
            Tvrdi(jinglovi.Distinct().Count() == jinglovi.Count, $"lista {seme}: jingl dva puta");
            int zaredom = 0;
            foreach (var s in pre)
            {
                zaredom = s.Vrsta == VrstaStavke.Pesma ? zaredom + 1 : 0;
                Tvrdi(zaredom <= 3, $"lista {seme}: više od tri pesme bez jingla");
            }
        }

        // Too few songs: all of them play and the shortage is reported, nothing is left out.
        var malo = Fajlovi("Malo", 10, 200, 300, 5);
        var kratko = SlaganjeDana.Slozi(new UlazDana
        {
            Pocetak = pocetak, Kraj = termin.AddMinutes(5), HitDana = hit, TerminiHita = [termin],
            Jinglovi = Fajlovi("Jingl", 40, 8, 30, 6), JingloviHita = Fajlovi("JinglHit", 3, 6, 12, 1),
            Plejliste = [("Malo", malo)],
        }, 5);
        Tvrdi(malo.All(p => kratko.Stavke.Any(s => s.Fajl == p)), "kad pesama fali, idu sve");
        Tvrdi(kratko.Problemi.Any(p => p.StartsWith("Fali pesama")), "manjak mora da se prijavi");
        return Task.CompletedTask;
    }

    public static Task RezervaPredHit()
    {
        var pocetak = Dan.AddHours(13);
        var termin = pocetak.AddMinutes(12);
        FajlDana Fajl(string folder, string naziv, double trajanje) => new($@"X:\{folder}\{naziv}.mp3", "", naziv, trajanje);
        var visak = Enumerable.Range(0, 55).Select(i => Fajl("Muzika", $"Duga {i}", 850)).ToList();
        var rezerva = Enumerable.Range(0, 6).Select(i => Fajl("Muzika", $"Rezerva {i}", 93)).ToList();
        var album = new[] { Fajl("Album", "Prva", 400), Fajl("Album", "Druga", 410) };
        var dan = SlaganjeDana.Slozi(new UlazDana
        {
            // The program adds its own two jingles to the opening hit, so the day starts that much earlier.
            Pocetak = pocetak.AddSeconds(-16), Kraj = termin.AddHours(1), Tolerancija = 15,
            HitDana = Fajl("Hit", "Hit", 135), TerminiHita = [termin, termin.AddMinutes(15)],
            Jinglovi = [Fajl("Jinglovi", "J1", 7), Fajl("Jinglovi", "J2", 9), Fajl("Jinglovi", "J3", 45),
                Fajl("Jinglovi", "J4", 8), Fajl("Jinglovi", "J5", 8)],
            JingloviHita = [Fajl("Jinglovi", "Hit J1", 8), Fajl("Jinglovi", "Hit J2", 9), Fajl("Jinglovi", "Hit J3", 8)],
            Plejliste = [("Muzika", [.. visak, .. rezerva]), ("Drugi folder", [Fajl("Drugi", "Tuđa pesma", 570)])],
            Emisije = [new("Album", termin.AddMinutes(7).TimeOfDay, album, null)],
        }, 7);
        var hit = dan.Stavke.First(s => s.Vrsta == VrstaStavke.HitDana && s.Pocetak > pocetak);
        var preHita = dan.Stavke.Where(s => s.Vrsta == VrstaStavke.Pesma && s.Pocetak < hit.Pocetak).ToList();
        Tvrdi(preHita.Select(s => s.Fajl).SequenceEqual(rezerva), "hit treba da koristi i rezervu iza prvih 48 pesama iz istog foldera");
        Tvrdi(Math.Abs((hit.Pocetak - termin).TotalSeconds) <= 15, $"pesma hit počinje u {hit.Pocetak:HH:mm:ss}");
        var emisija = dan.Stavke.Where(s => s.Vrsta == VrstaStavke.Emisija).ToList();
        Tvrdi(emisija.Select(s => s.Fajl).SequenceEqual(album)
            && emisija[1].Pocetak == emisija[0].Pocetak.AddSeconds(album[0].Trajanje), "album mora da ostane ceo i po redu");
        return Task.CompletedTask;
    }

    public static Task OdlozeneVesti()
    {
        var koncert = new EmisijaDana("Koncert", TimeSpan.FromHours(14),
            [new(@"X:/koncert.mp3", "", "Koncert", 132 * 60)], null);
        var vesti = new FajlDana(@"X:/vesti.mp3", "", "Vesti", 90);
        var hit = new FajlDana(@"X:/hit.mp3", "", "Hit", 180);
        var plan = SlaganjeDana.Slozi(new UlazDana
        {
            Pocetak = Dan.AddHours(9), Kraj = Dan.AddDays(1),
            Emisije = [koncert], HitDana = hit, TerminiHita = [Dan.AddHours(15), Dan.AddHours(17)],
            Vesti = [new(vesti, Dan.AddHours(16), false), new(vesti, Dan.AddHours(17), true)],
            Prelaz = 3,
        }, 7);
        var s = plan.Stavke;
        int i = s.FindIndex(x => x.Vrsta == VrstaStavke.Emisija);
        Tvrdi(s[i + 1].Vrsta == VrstaStavke.Vesti && s[i + 1].Pocetak == Dan.AddHours(16).AddMinutes(12),
            "vesti čekaju kraj koncerta bez preklopa");
        Tvrdi(s[i + 2].Vrsta == VrstaStavke.HitDana && s[i + 2].Pocetak == s[i + 1].Pocetak.AddSeconds(90),
            "odloženi hit sledi posle vesti");
        var predHit = s.Last(x => x.Vrsta == VrstaStavke.Vesti);
        Tvrdi(predHit.Pocetak == Dan.AddHours(17).AddSeconds(-105), "vesti pred hit završavaju kad počinje blok hita");
        // Four times a day with the first one at 9 h: the opening, the news, then the opening hit.
        var u = Ulaz();
        var rano = SlaganjeDana.Slozi(new UlazDana
        {
            Pocetak = u.Pocetak, Kraj = u.Kraj, TerminiHita = u.TerminiHita, Spica = u.Spica, HitDana = u.HitDana,
            JingloviHita = u.JingloviHita, Jinglovi = u.Jinglovi, Pesme = u.Pesme,
            Vesti = new[] { 9, 11, 13, 15 }.Select(h => new VestiDana(vesti, Dan.AddHours(h), true)).ToList(),
        }, 7).Stavke;
        Tvrdi(rano[0].Vrsta == VrstaStavke.Spica && rano[1].Vrsta == VrstaStavke.Vesti && rano[2].Vrsta == VrstaStavke.JinglHit
            && rano[3].Vrsta == VrstaStavke.HitDana, "u 9h idu špica, vesti, jingl, hit");
        Tvrdi(rano.Count(x => x.Vrsta == VrstaStavke.Vesti) == 4, "vesti ne idu četiri puta");
        Tvrdi(rano[1].Pocetak == rano[0].Pocetak.AddSeconds(u.Spica!.Trajanje), "vesti u 9h ne idu odmah posle špice");
        var delovi = PodelaDana.Podeli(rano);
        Tvrdi(delovi[1].Naziv == "Vesti" && delovi[1].Do == 2 && delovi[2].Naziv == "Hit dana", "vesti u 9h nisu svoj red u danu po satima");
        Tvrdi(Vm.DanStrana.TerminiVesti("10:00–16:00").Select(t => t.Hours).SequenceEqual(new[] { 10, 12, 14, 16 }),
            "raspon određuje sve termine na dva sata, uključujući poslednji");
        foreach (var izbor in new[] { Prikaz.VestiProzor.SatiOd9, Prikaz.VestiProzor.SatiOd10 })
            Tvrdi(Vm.DanStrana.TerminiVesti(izbor).Count == 4, "sati koje prozor za vesti upisuje ne mogu da se pročitaju: " + izbor);
        return Task.CompletedTask;
    }

    public static Task UvozIcalKalendara()
    {
        string pocetak = Dan.AddHours(15).ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'");
        string kraj = Dan.AddHours(17).ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'");
        string izuzetak = Dan.AddDays(7).AddHours(15).ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'");
        string ics = string.Join("\r\n", new[]
        {
            "BEGIN:VCALENDAR", "VERSION:2.0", "PRODID:-//Bronxamp//Test//EN",
            "BEGIN:VEVENT", "UID:postpunk-test",
            "DTSTART:" + pocetak, "DTEND:" + kraj,
            "RRULE:FREQ=WEEKLY;COUNT=3", "EXDATE:" + izuzetak,
            "SUMMARY:Post-Punk", "END:VEVENT",
            "BEGIN:VEVENT", "UID:ceo-dan",
            "DTSTART;VALUE=DATE:20261105", "DTEND;VALUE=DATE:20261106",
            "SUMMARY:Ceo dan", "END:VEVENT", "END:VCALENDAR",
        });
        var prvi = GoogleIcal.Termini(ics, Dan);
        Tvrdi(prvi.Count == 1 && prvi[0].Pocetak.Hour == 15 && prvi[0].Kraj.Hour == 17, $"iCal uvažava lokalno vreme i preskače celodnevne događaje: {pocetak} do {kraj}; {string.Join(", ", prvi)}");
        Tvrdi(GoogleIcal.Termini(ics, Dan.AddDays(7)).Count == 0, "iCal uvažava izuzetak iz ponavljanja");
        Tvrdi(GoogleIcal.Termini(ics, Dan.AddDays(14)).Single().Naziv == "Post-Punk", "iCal uvažava ponavljanje emisije");
        return Task.CompletedTask;
    }

    public static Task UvozNocnihTermina()
    {
        string Dogadjaj(string uid, DateTime od, DateTime kraj, string naziv) => string.Join("\r\n",
            "BEGIN:VEVENT", "UID:" + uid, $"DTSTART:{od:yyyyMMdd'T'HHmmss}", $"DTEND:{kraj:yyyyMMdd'T'HHmmss}", "SUMMARY:" + naziv, "END:VEVENT");
        var ponoc = Dan.AddDays(1);
        var ics = string.Join("\r\n", "BEGIN:VCALENDAR", "VERSION:2.0",
            Dogadjaj("govorna", ponoc, ponoc.AddHours(1), "Govorna"),
            Dogadjaj("preko", ponoc.AddMinutes(-90), ponoc.AddMinutes(-30).AddHours(1), "Preko ponoći"),
            Dogadjaj("jutro", ponoc.AddHours(9), ponoc.AddHours(10), "Sutrašnja"), "END:VCALENDAR");

        var vece = GoogleIcal.Termini(ics, Dan);
        Tvrdi(vece.Select(t => t.Naziv).SequenceEqual(["Preko ponoći", "Govorna"]), "noćni termini nisu uz prethodno veče");
        Tvrdi(GoogleIcal.Termini(ics, ponoc).Single().Naziv == "Sutrašnja", "noćni termin je ponuđen i narednog dana");
        Tvrdi(GoogleIcal.Termini(ics, Dan.AddDays(-1)).Count == 0, "noćni termin je ponuđen dan ranije");

        var emisije = vece.Select(t => new EmisijaDana(t.Naziv, t.Pocetak.TimeOfDay, [new FajlDana($@"X:\{t.Naziv}.mp3", "", t.Naziv, 1800)], null)).ToList();
        var plan = SlaganjeDana.Slozi(Ulaz(0, emisije), 1);
        Tvrdi(plan.Stavke[^1].Fajl.Naslov == "Govorna" && plan.Stavke[^1].Pocetak == ponoc, "emisija iz kalendara ne kreće u svoj termin");
        return Task.CompletedTask;
    }

    public static Task UvozGoogleKalendara()
    {
        var ics = string.Join("\r\n", new[]
        {
            "BEGIN:VCALENDAR", "VERSION:2.0",
            "BEGIN:VEVENT", "UID:auto", "DTSTART:20261105T000000", "DTEND:20261105T090000",
            "SUMMARY:AUTO DJ: Alternative Times", "END:VEVENT",
            "BEGIN:VEVENT", "UID:punk", "DTSTART:20261105T150000", "DTEND:20261105T170000",
            "SUMMARY:Post-Punk\\, Darkwave\\, Coldwave", "END:VEVENT",
            "BEGIN:VEVENT", "UID:fokus", "DTSTART:20261105T220000", "DTEND:20261106T000000",
            "SUMMARY:Fokus by Liman Crew: Domaćice", "END:VEVENT",
            "BEGIN:VEVENT", "UID:ceo", "DTSTART;VALUE=DATE:20261105", "DTEND;VALUE=DATE:20261106",
            "SUMMARY:Ceo dan", "END:VEVENT",
            "BEGIN:VEVENT", "UID:otkazano", "DTSTART:20261105T190000", "DTEND:20261105T200000",
            "STATUS:CANCELLED", "SUMMARY:Otkazano", "END:VEVENT", "END:VCALENDAR",
        });
        var termini = GoogleIcal.Termini(ics, Dan);
        Tvrdi(termini.Count == 2 && termini[0].Pocetak.Hour == 15 && termini[1].Kraj == Dan.AddDays(1),
            "uvaženi su samo aktivni programski termini i kraj u ponoć");
        Tvrdi(GoogleIcal.Termini(ics, Dan.AddDays(1)).Count == 0, "termini pripadaju izabranom danu");
        const string postPunk = "Post-Punk, Darkwave, Coldwave Playlist";
        Tvrdi(GoogleKalendar.PredloziIzvor(termini[0].Naziv, [postPunk, "#059"], []) == postPunk,
            "folder sa dodatkom Playlist treba da odgovara terminu");
        Tvrdi(GoogleKalendar.PredloziIzvor(termini[0].Naziv, [postPunk, postPunk + " 2"], []) == null,
            "među jednako dobrim folderima odlučuje operater");
        Tvrdi(GoogleKalendar.PredloziIzvor(termini[1].Naziv, [postPunk, "#059"], []) == null
            && GoogleKalendar.Veza(termini[1].Naziv) == GoogleKalendar.Veza("Fokus by Liman Crew: Komšinice"),
            "Fokus dobija isti ključ kad se promeni naslov epizode");
        Tvrdi(GoogleKalendar.PredloziIzvor("Dark & Heavy Metal", ["Metal", "Dark Metal", "Black Metal"], []) == "Dark Metal",
            "dodatna reč treba da dozvoli da se predloži Dark Metal");
        Tvrdi(GoogleKalendar.PredloziIzvor("Dark & Heavy Metal", ["Dark Metal", "Dark Heavy Metal"], []) == "Dark Heavy Metal",
            "tačno podudaranje ima prednost");
        Tvrdi(GoogleKalendar.PredloziIzvor("Dark & Heavy Metal", ["Dark Metal", "Dark Heavy"], []) == null,
            "jednaki delimični predlozi traže ručni izbor");
        Tvrdi(GoogleKalendar.PredloziIzvor("Dark & Heavy Metal", ["Metal", "Dark", "Dark Metal 2", "Dark Black Metal"], []) == null,
            "jedna zajednička reč ili različita oznaka ne smeju da proizvedu predlog");
        Tvrdi(GoogleKalendar.PredloziIzvor("Dark & Heavy Metal", ["Metal Dark"], []) == "Metal Dark",
            "iste reči mogu biti u drugom redosledu");
        Tvrdi(GoogleKalendar.PredloziIzvor("Dark & Heavy Metla", ["Dark Metal", "Black Metal"], []) == "Dark Metal",
            "zamena redosleda slova i dodatna reč ne skrivaju najbolji folder");
        Tvrdi(GoogleKalendar.PredloziIzvor("Altrntaive Rock", ["Alternative Rock", "Progressive Rock"], []) == "Alternative Rock",
            "dve tipografske izmene u dugoj reči prolaze uz zajedničku reč");
        Tvrdi(GoogleKalendar.PredloziIzvor("Relaxng", ["Relaxing", "Rock"], []) == "Relaxing",
            "jedno izostavljeno slovo u dugom jednorečnom nazivu");
        Tvrdi(GoogleKalendar.PredloziIzvor("Progressive Rok", ["Progressive Rock", "Progressive Roks"], []) == null,
            "kratka reč ne daje dovoljno siguran predlog");
        var neodlucno = GoogleKalendar.PredloziIzvor("Summer Moods", ["Summer Woods", "Summer Moons"], []);
        Tvrdi(neodlucno == null, $"jednako bliske greške traže ručni izbor, predloženo: {neodlucno}");
        Tvrdi(GoogleKalendar.PredloziIzvor("Alternativ Metal #059", ["Alternative Metal #060"], []) == null,
            "drugi broj epizode ne sme da se predloži");
        return Task.CompletedTask;
    }

    /// <summary>Only a song into a song overlaps, by exactly the crossfade; anything else starts when the one before ends.</summary>
    private static void ProveriPreklope(List<StavkaDana> s, double prelaz)
    {
        for (int i = 1; i < s.Count; i++)
        {
            double preklop = (s[i - 1].Pocetak.AddSeconds(s[i - 1].Fajl.Trajanje) - s[i].Pocetak).TotalSeconds;
            bool pesme = s[i - 1].Vrsta == VrstaStavke.Pesma && s[i].Vrsta == VrstaStavke.Pesma && s[i].Zadato == null;
            Tvrdi(pesme ? Math.Abs(preklop - prelaz) < 0.01 : preklop < 0.01,
                $"{s[i - 1].Vrsta} → {s[i].Vrsta} u {s[i].Pocetak:HH:mm:ss}: preklop {preklop:0.0} s");
        }
    }

    public static Task CeoDan()
    {
        foreach (double prelaz in new[] { 0.0, 3.0, 6.5, 12.0 })
        {
            var dan = SlaganjeDana.Slozi(Ulaz(prelaz: prelaz), 7);
            var s = dan.Stavke;

            Tvrdi(s[0].Vrsta == VrstaStavke.Spica && s[0].Pocetak == Dan.AddHours(9).AddSeconds(-15), "dan počinje špicom u 08:59:45");
            Tvrdi(s[1].Vrsta == VrstaStavke.JinglHit && s[2].Vrsta == VrstaStavke.HitDana && s[3].Vrsta == VrstaStavke.Jingl, "početni blok");
            Tvrdi(s.All(x => x.Vrsta != VrstaStavke.ZavrsnaSpica), "završna špica nije izabrana, a ide");
            Tvrdi(s.Count(x => x.Vrsta == VrstaStavke.HitDana) == 8, "hit dana ide na početku i u sedam termina");

            var zadate = s.Where(x => x.Zadato != null && x.Vrsta != VrstaStavke.Spica).ToList();
            Tvrdi(zadate.Count == 7, $"termina ima {zadate.Count}");
            Tvrdi(zadate[0].Zadato == Dan.AddHours(11).AddSeconds(-15), $"blok hita treba da krene u 10:59:45, a ne u {zadate[0].Zadato:HH:mm:ss}");
            double najgore = zadate.Max(x => Math.Abs((x.Pocetak - x.Zadato!.Value).TotalSeconds));
            Console.WriteLine($"      prelaz {prelaz}: {s.Count} stavki, najveće odstupanje {najgore:0.0} s, kraj {s[^1].Pocetak.AddSeconds(s[^1].Fajl.Trajanje):HH:mm:ss}, ostalo {dan.Neiskorisceno}, problemi {dan.Problemi.Count}");

            Tvrdi(najgore <= 5, $"hit kasni {najgore:0.0} s");
            ProveriPreklope(s, prelaz);
            Tvrdi(prelaz == 0 || s.Zip(s.Skip(1)).Count(p => p.Second.Pocetak < p.First.Pocetak.AddSeconds(p.First.Fajl.Trajanje - prelaz + 0.01)) > 50,
                "pesme se ne preklapaju");

            for (int i = 0; i < zadate.Count; i++)
            {
                int j = s.IndexOf(zadate[i]);
                Tvrdi(s[j].Vrsta == VrstaStavke.Jingl && s[j + 1].Vrsta == VrstaStavke.JinglHit && s[j + 2].Vrsta == VrstaStavke.HitDana && s[j + 3].Vrsta == VrstaStavke.Jingl,
                    "blok hita: jingl, jingl za hit, hit, jingl");
            }

            // A jingle every three songs, and none of them twice in a day.
            var jinglovi = s.Where(x => x.Vrsta is VrstaStavke.Jingl or VrstaStavke.JinglHit).Select(x => x.Fajl.Putanja).ToList();
            Tvrdi(jinglovi.Distinct().Count() == jinglovi.Count, "jingl se ponovio u toku dana");
            int pesama = s.Count(x => x.Vrsta == VrstaStavke.Pesma);
            double naJingl = pesama / (double)s.Count(x => x.Vrsta == VrstaStavke.Jingl);
            Console.WriteLine($"      jingl na {naJingl:0.00} pesama");
            Tvrdi(naJingl is > 2 and <= 3.1, $"jingl na {naJingl:0.0} pesama");
            int zaredom = 0, najvise = 0;
            for (int i = 1; i < s.Count; i++)
            {
                Tvrdi(s[i].Fajl.Putanja != s[i - 1].Fajl.Putanja, "isti fajl dva puta zaredom");
                zaredom = s[i].Vrsta == VrstaStavke.Pesma ? zaredom + 1 : 0;
                najvise = Math.Max(najvise, zaredom);
            }
            Tvrdi(najvise <= 3, $"{najvise} pesama bez jingla");
            Tvrdi(s.Select(x => x.Fajl.Putanja).Where(p => p.Contains("Pesma")).Distinct().Count() == pesama, "ista pesma dva puta");

            // Never a jingle the rhythm did not call for: outside the hit block, no two in a row.
            for (int i = 1; i < s.Count; i++)
                if (s[i].Vrsta == VrstaStavke.Jingl && s[i - 1].Vrsta == VrstaStavke.Jingl)
                    Tvrdi(false, $"dva jingla zaredom u {s[i].Pocetak:HH:mm:ss}");
            Tvrdi(dan.Problemi.Count == 0, string.Join("; ", dan.Problemi));
        }
        return Task.CompletedTask;
    }

    /// <summary>The way the people really work: playlists with a start time, one finished show, and blocks too long for their slot.</summary>
    public static Task Blokovi()
    {
        var dugi = new EmisijaDana("Dugi", new TimeSpan(9, 5, 0), Fajlovi("Dugi", 110, 150, 330, 4), null, true);
        var preveliki = new EmisijaDana("Preveliki", new TimeSpan(17, 5, 0), Fajlovi("Preveliki", 40, 150, 330, 5), null, true);
        var fajl = new EmisijaDana("Gotov", new TimeSpan(19, 5, 0), [new FajlDana(@"X:\gotov.mp3", "", "Gotov", 3600)], null);
        var kraj = new EmisijaDana("Kraj", new TimeSpan(20, 5, 0), Fajlovi("Kraj", 80, 150, 330, 6), new FajlDana(@"X:\jk.mp3", "", "Jingl bloka", 10), true);

        var ulaz = Ulaz(pesama: 0, emisije: [dugi, preveliki, fajl, kraj], prelaz: 3);
        var dan = SlaganjeDana.Slozi(ulaz, 7);
        var s = dan.Stavke;
        ProveriPreklope(s, 3);
        foreach (var p in dan.Problemi) Console.WriteLine("      " + p);

        Tvrdi(s.Count(x => x.Vrsta == VrstaStavke.Emisija) == 1, "samo gotov fajl je netaknuta emisija");
        Tvrdi(s.Count(x => x.Vrsta == VrstaStavke.HitDana) == 8, $"hitova {s.Count(x => x.Vrsta == VrstaStavke.HitDana)}");

        foreach (int sat in new[] { 11, 13, 15, 17, 21, 23 })
        {
            var termin = Dan.AddHours(sat).AddSeconds(-15);
            var blok = s.FirstOrDefault(x => x.Zadato == termin);
            Tvrdi(blok != null, $"nema hita u {termin:HH:mm:ss}");
            double odstupanje = Math.Abs((blok!.Pocetak - termin).TotalSeconds);
            Tvrdi(odstupanje <= 5, $"hit u {termin:HH:mm:ss} odstupa {odstupanje:0} s");
        }

        var pocetakBloka = s.First(x => x.Zadato == Dan.AddHours(17).AddMinutes(5));
        Tvrdi(pocetakBloka.Fajl.Izvodjac == "Preveliki", "blok ne kreće u svoje vreme");

        // Right after a hit the block just follows it, with nothing added in between.
        int b = s.IndexOf(pocetakBloka);
        Tvrdi(pocetakBloka.Okvirno && s[b - 2].Vrsta == VrstaStavke.HitDana && s[b - 1].Vrsta == VrstaStavke.Jingl, "blok treba da krene odmah posle hita");
        Tvrdi(s.First(x => x.Zadato == Dan.AddHours(20).AddMinutes(5)).Vrsta == VrstaStavke.JinglEmisije, "jingl bloka ide prvi");

        int zaredom = 0, najvise = 0;
        foreach (var x in s)
        {
            zaredom = x.Vrsta == VrstaStavke.Pesma ? zaredom + 1 : 0;
            najvise = Math.Max(najvise, zaredom);
        }
        Tvrdi(najvise <= 3, $"{najvise} pesama bez jingla");
        var jinglovi = s.Where(x => x.Vrsta is VrstaStavke.Jingl or VrstaStavke.JinglHit).Select(x => x.Fajl.Putanja).ToList();
        Tvrdi(jinglovi.Distinct().Count() == jinglovi.Count, "jingl se ponovio");
        Tvrdi(dan.Napomene.Any(p => p.Contains("Preveliki") && p.Contains("izostavljeno")), "izostavljene pesme moraju da se navedu");
        Tvrdi(!dan.Problemi.Any(p => p.Contains("izostavljeno")), "višak u bloku nije greška, semafor ostaje zelen");
        Tvrdi(dan.Izostavljeno.TryGetValue("Preveliki", out var ostale) && ostale.Count > 0, "izostavljene pesme po imenu bloka");

        // The last songs may run a little past midnight, but not on and on.
        var kraj2 = s[^1].Pocetak.AddSeconds(s[^1].Fajl.Trajanje);
        Console.WriteLine($"      kraj dana {kraj2:HH:mm:ss}");
        Tvrdi(kraj2 >= Dan.AddDays(1) && kraj2 <= Dan.AddDays(1).AddMinutes(21), $"kraj {kraj2:HH:mm:ss}");

        // A show in one piece: only its own jingles every 5 or 6 songs inside it, and the hit waits for its end.
        var komad = new EmisijaDana("Komad", new TimeSpan(10, 0, 0), Fajlovi("Komad", 30, 200, 240, 8), null);
        var uKomadu = SlaganjeDana.Slozi(Ulaz(emisije: [komad]), 7);
        int i = uKomadu.Stavke.FindIndex(x => x.Vrsta == VrstaStavke.Emisija);
        int poslednji = uKomadu.Stavke.FindLastIndex(x => x.Vrsta == VrstaStavke.Emisija);
        var unutra = uKomadu.Stavke.Skip(i).Take(poslednji - i + 1).ToList();
        Tvrdi(unutra.Count(x => x.Vrsta == VrstaStavke.Emisija) == 30
            && unutra.Count(x => x.Vrsta == VrstaStavke.Jingl) == SlaganjeDana.JingloviUEmisiji(30).Count
            && unutra.All(x => x.Vrsta is VrstaStavke.Emisija or VrstaStavke.Jingl), "emisija ostaje u komadu, samo sa svojim jinglovima");
        return Task.CompletedTask;
    }

    public static Task JingloviSeNePonavljaju()
    {
        var malo = new UlazDana
        {
            Pocetak = Ulaz().Pocetak,
            Kraj = Ulaz().Kraj,
            TerminiHita = Ulaz().TerminiHita,
            Spica = Ulaz().Spica,
            HitDana = Ulaz().HitDana,
            JingloviHita = Fajlovi("JinglHit", 3, 6, 15, 1),
            Jinglovi = Fajlovi("Jingl", 12, 5, 40, 2),
            Pesme = Ulaz().Pesme,
        };
        var dan = SlaganjeDana.Slozi(malo, 7);
        var jinglovi = dan.Stavke.Where(x => x.Vrsta is VrstaStavke.Jingl or VrstaStavke.JinglHit).Select(x => x.Fajl.Putanja).ToList();
        Tvrdi(jinglovi.Distinct().Count() == jinglovi.Count, "ponavljanje kad jinglova ima malo");
        Tvrdi(dan.Problemi.Any(p => p.StartsWith("Ponestalo je jinglova")), "manjak jinglova mora da se prijavi");
        Tvrdi(dan.Problemi.Any(p => p.StartsWith("Nema dovoljno jinglova za hit")), "manjak jinglova za hit mora da se prijavi");
        return Task.CompletedTask;
    }

    /// <summary>The people choose only the opening and the closing; the jingles around the hit differ from day to day.</summary>
    public static Task SpiceIJingloviPocetka()
    {
        var kraj = new FajlDana(@"X:\Jingl\5.mp3", "", "Odjava", 20);
        SlozenDan Za(int pomak, int pesama = 260, IReadOnlyList<EmisijaDana>? emisije = null, FajlDana? spica = null)
        {
            var u = Ulaz(pesama, emisije);
            return SlaganjeDana.Slozi(new UlazDana
            {
                Pocetak = u.Pocetak.AddDays(pomak), Kraj = u.Kraj.AddDays(pomak), TerminiHita = u.TerminiHita.Select(t => t.AddDays(pomak)).ToList(),
                Spica = u.Spica, SpicaKraj = spica ?? kraj, HitDana = u.HitDana, JingloviHita = u.JingloviHita, Jinglovi = u.Jinglovi,
                Pesme = u.Pesme, Emisije = u.Emisije,
            }, 1000 + pomak);
        }

        var dani = Enumerable.Range(0, 14).Select(i => Za(i).Stavke).ToList();
        foreach (var (juce, danas) in dani.Zip(dani.Skip(1)))
        {
            Tvrdi(danas[1].Vrsta == VrstaStavke.JinglHit && danas[1].Fajl != juce[1].Fajl, "isti jingl za hit dva dana zaredom");
            Tvrdi(danas[3].Vrsta == VrstaStavke.Jingl && danas[3].Fajl != juce[3].Fajl, "isti jingl posle hita dva dana zaredom");
        }
        var uTerminu = dani.Select(d => d[d.FindIndex(x => x.NazivZadatog == "Hit dana")].Fajl).Distinct().Count();
        Console.WriteLine($"      jinglova pred hit u 11h za 14 dana: {uTerminu}");
        Tvrdi(uTerminu >= 5, "pred hit u 11h ide stalno isti jingl");

        foreach (var s in dani)
        {
            Tvrdi(s[^1].Vrsta == VrstaStavke.ZavrsnaSpica && s.Count(x => x.Fajl.Putanja == kraj.Putanja) == 1, "završna špica ide jednom, na samom kraju");
            Tvrdi(Math.Abs((s[^1].Pocetak - s[^2].Pocetak.AddSeconds(s[^2].Fajl.Trajanje)).TotalSeconds) < 0.01, "završna špica ne ide odmah posle poslednje pesme");
            var poslednjiDeo = PodelaDana.Podeli(s)[^1];
            Tvrdi(poslednjiDeo.Naziv == PodelaDana.ZavrsnaSpica && poslednjiDeo.Od == s.Count - 1, "završna špica nije svoj red u danu po satima");
        }

        // Songs ran out: the hole stays, and the closing ends right at midnight.
        var malo = Za(0, pesama: 60);
        Tvrdi(malo.Stavke[^1].Vrsta == VrstaStavke.ZavrsnaSpica && malo.Stavke[^1].Pocetak.AddSeconds(20) == Dan.AddDays(1), "završna špica treba da se završi u ponoć");
        Tvrdi(malo.Problemi.Any(p => p.StartsWith("Fali pesama") && p.EndsWith("00:00.")), "manjak pesama do ponoći nije prijavljen");
        var pred = malo.Stavke.Count - 2;
        malo.Stavke.InsertRange(pred + 1, Fajlovi("Dodata", 30, 200, 300, 9).Select(f => new StavkaDana { Vrsta = VrstaStavke.Pesma, Fajl = f }));
        TokDana.Preracunaj(malo.Stavke, pred, malo.Stavke[pred].Pocetak, 0);
        Tvrdi(TokDana.ZaPreskakanje(malo.Stavke, pred, Dan.AddDays(1).AddMinutes(-3), 0, 5).Count == 0, "zbog završne špice se preskaču pesme");

        // A show past midnight still leaves the closing for the very end; the same file may open and close the day.
        var nocna = Za(0, emisije: [new EmisijaDana("Noćna", new TimeSpan(23, 30, 0), [new FajlDana(@"X:\nocna.mp3", "", "Noćna", 5400)], null)], spica: Ulaz().Spica);
        var z = nocna.Stavke[^1];
        Tvrdi(z.Vrsta == VrstaStavke.ZavrsnaSpica && z.Fajl == nocna.Stavke[0].Fajl, "posle noćne emisije nema završne špice");
        Tvrdi(nocna.Kraj == z.Pocetak.AddSeconds(z.Fajl.Trajanje), "dan se završava pre završne špice");

        var folder = Path.Combine(Radni, "dani-spica");
        malo.Problemi.Add("Izaberi jingl posle hita na početku dana (dole, u delu Napredno).");
        malo.Sacuvaj(folder);
        Tvrdi(!SlozenDan.Ucitaj(folder, malo.Pocetak)!.Problemi.Any(p => p.StartsWith("Izaberi jingl")), "stari dan traži izbor koga više nema");
        Tvrdi(SlozenDan.Ucitaj(folder, malo.Pocetak)!.Stavke[^1].Vrsta == VrstaStavke.ZavrsnaSpica, "završna špica nije sačuvana");
        return Task.CompletedTask;
    }

    public static Task Emisije()
    {
        var emisija = new EmisijaDana("Reggae", new TimeSpan(20, 0, 0), [new FajlDana(@"X:\em.mp3", "", "Reggae", 7200)], new FajlDana(@"X:\je.mp3", "", "Jingl emisije", 12));
        var dan = SlaganjeDana.Slozi(Ulaz(emisije: [emisija]), 7);
        var s = dan.Stavke;

        int i = s.FindIndex(x => x.Vrsta == VrstaStavke.JinglEmisije);
        Tvrdi(i > 0 && s[i + 1].Vrsta == VrstaStavke.Emisija, "jingl emisije ide pre emisije");
        Tvrdi(s[i].Okvirno && Math.Abs((s[i].Pocetak - Dan.AddHours(20)).TotalSeconds) <= 30, $"emisija kreće u {s[i].Pocetak:HH:mm:ss}");

        // The show runs across the 21h slot: the hit goes right after it, and the problem is reported.
        Tvrdi(s[i + 2].Vrsta == VrstaStavke.Jingl && s[i + 3].Vrsta == VrstaStavke.JinglHit && s[i + 4].Vrsta == VrstaStavke.HitDana, "hit ide odmah posle emisije");
        Tvrdi(dan.Problemi.Any(p => p.Contains("21:00")), "preklapanje mora da se prijavi");
        Tvrdi(s.Count(x => x.Vrsta == VrstaStavke.HitDana) == 8, "nijedan hit nije izgubljen");

        var kratka = SlaganjeDana.Slozi(Ulaz(pesama: 40), 7);
        Tvrdi(kratka.Problemi.Any(p => p.StartsWith("Fali pesama")), "premalo pesama mora da se prijavi");

        // A show of several songs gets a jingle every 5 or 6 songs; a short one runs whole.
        Tvrdi(SlaganjeDana.JingloviUEmisiji(10).SequenceEqual([5]), "10 pesama: jingl na sredini");
        Tvrdi(SlaganjeDana.JingloviUEmisiji(16).SequenceEqual([5, 11]), "16 pesama: posle pete i šeste");
        Tvrdi(SlaganjeDana.JingloviUEmisiji(8).Count == 0 && SlaganjeDana.JingloviUEmisiji(1).Count == 0, "kratka emisija bez jingla");
        var album = new EmisijaDana("Album", new TimeSpan(18, 0, 0), Fajlovi("Album", 10, 180, 300, 9), null);
        var sa = SlaganjeDana.Slozi(Ulaz(emisije: [album]), 7).Stavke;
        int a = sa.FindIndex(x => x.Vrsta == VrstaStavke.Emisija);
        Tvrdi(sa.Skip(a).Take(11).Select(x => x.Vrsta == VrstaStavke.Jingl ? "J" : x.Vrsta == VrstaStavke.Emisija ? "E" : "?")
            .SequenceEqual("EEEEEJEEEEE".Select(c => c.ToString())), "album od 10 pesama: jedan jingl posle pete");

        var druga = new EmisijaDana("Druga", new TimeSpan(20, 30, 0), [new FajlDana(@"X:\d.mp3", "", "Druga", 600)], null);
        Tvrdi(SlaganjeDana.Slozi(Ulaz(emisije: [emisija, druga]), 7).Problemi.Any(p => p.Contains("preklapa")), "dve emisije u isto vreme");
        return Task.CompletedTask;
    }

    /// <summary>A whole day on a fake clock, with the real files running a little longer or shorter than the tags said.</summary>
    public static Task TokCelogDana()
    {
        // Files that run a second off the tags keep the day on time. A song a whole minute off can only be
        // absorbed by dropping something, so the limit there is half of the longest song plus that minute.
        foreach (var (seme, smetnje, granica) in new[] { (1, false, 60.0), (2, false, 60.0), (3, true, 230.0), (4, true, 230.0) })
        {
            var dan = SlaganjeDana.Slozi(Ulaz(prelaz: 3), seme);
            var s = dan.Stavke;
            var r = new Random(seme);
            var sat = s[0].Pocetak;
            double najgore = 0;
            int preskoceno = 0;

            for (int i = 0; i < s.Count; i++)
            {
                if (s[i].Zadato is { } z && s[i].Vrsta != VrstaStavke.Spica)
                    najgore = Math.Max(najgore, Math.Abs((sat - z).TotalSeconds));

                double stvarno = s[i].Fajl.Trajanje + (r.NextDouble() - 0.5) * 2 + (smetnje && r.Next(40) == 0 ? 60 : 0);
                var kraj = sat.AddSeconds(stvarno);
                var izbaci = TokDana.ZaPreskakanje(s, i, kraj, 3, 5);
                foreach (int k in izbaci) s.RemoveAt(k);
                preskoceno += izbaci.Count;
                sat = i + 1 < s.Count ? kraj.AddSeconds(-TokDana.Preklop(s[i], s[i + 1], 3)) : kraj;
            }

            Console.WriteLine($"      seme {seme}, smetnje {smetnje}: najveće odstupanje {najgore:0} s, preskočeno {preskoceno}");
            Tvrdi(s.Count(x => x.Vrsta == VrstaStavke.HitDana) == 8, "hit je preskočen");
            Tvrdi(najgore < granica, $"odstupanje {najgore:0} s");
        }
        return Task.CompletedTask;
    }

    public static Task NastavakPoSatu()
    {
        var dan = SlaganjeDana.Slozi(Ulaz(), 7);
        var s = dan.Stavke;
        int mesto = s.FindIndex(40, x => x.Vrsta == VrstaStavke.Pesma);
        var cilj = s[mesto];

        var nadjeno = TokDana.ZaVreme(s, cilj.Pocetak.AddSeconds(12));
        Tvrdi(nadjeno is { } n && n.Indeks == mesto && Math.Abs(nadjeno.Value.Pomak - 12) < 0.01, $"posle pada: {nadjeno}");
        Tvrdi(TokDana.ZaVreme(s, Dan.AddHours(8)) == null, "pre početka nema šta da svira");
        Tvrdi(TokDana.ZaVreme(s, Dan.AddDays(1).AddHours(2)) == null, "posle kraja nema šta da svira");

        var folder = Path.Combine(Radni, "dani");
        dan.Pokrenut = true;
        dan.Prelaz = 6.5;
        dan.Sacuvaj(folder);
        var ucitan = SlozenDan.Ucitaj(folder, Dan);
        Tvrdi(ucitan?.Prelaz == 6.5, "prelaz nije sačuvan uz dan");
        Tvrdi(ucitan is { Pokrenut: true } && ucitan.Stavke.Count == s.Count && ucitan.Stavke[mesto].Pocetak == cilj.Pocetak, "dan nije sačuvan kako treba");
        return Task.CompletedTask;
    }

    public static Task LozinkaSifrovana()
    {
        var sifrovana = Sistem.Zastita.Sifruj("proba lozinke");
        Tvrdi(!sifrovana.Contains("proba") && Sistem.Zastita.Desifruj(sifrovana) == "proba lozinke", "lozinka");
        Tvrdi(Sistem.Zastita.Desifruj("nije sifrovano") == "" && Sistem.Zastita.Sifruj("") == "", "prazna ili pokvarena lozinka");
        return Task.CompletedTask;
    }

    public static Task ProfiliEmitovanja()
    {
        var novi = new Podesavanja();
        Tvrdi(novi.ProfiliEmitovanja.Count == 1 && novi.AktivniProfil?.Server == "127.0.0.1", "nov profil nudi samo lokalnu probu");
        var lozinka = Sistem.Zastita.Sifruj("lozinka enkodera");
        var raniji = Podesavanja.IzJson($$"""
            {
              "StreamServer":"radio.example","StreamPort":8080,"StreamMount":"uzivo","StreamLozinka":"{{lozinka}}",
              "StreamTestServer":"test.example","StreamTestMount":"/test.mp3",
              "StreamTestLozinka":"{{lozinka}}","StreamTestJavniUrl":"https://test.example/stream",
              "StreamCilj":"Test","StreamKbps":320,"StreamHz":48000
            }
            """);
        Tvrdi(raniji.ProfiliEmitovanja.Count == 3 &&
              raniji.AktivniProfil is { Server: "test.example", AdresaSlusaoca: "https://test.example/stream", Kbps: 320, Hz: 48000 },
              "stara podešavanja su sačuvana po kanalu");
        Tvrdi(raniji.ProfiliEmitovanja.Single(p => p.Id == "Etar").Server == "radio.example", "glavna stanica je preneta");
        var shout = new ProfilEmitovanja("cetvrti", "Drugi kanal", "radio2.example", 8030,
            Lozinka: lozinka, Protokol: ProtokolEmitovanja.Shoutcast, StreamId: 3);
        raniji.ProfiliEmitovanja.Add(shout);
        raniji.AktivniProfilId = shout.Id;
        var json = System.Text.Json.JsonSerializer.Serialize(raniji);
        var ponovo = Podesavanja.IzJson(json);
        Tvrdi(ponovo.AktivniProfil == shout && ponovo.ProfiliEmitovanja.Count == 4 && !json.Contains("lozinka enkodera"),
              "svi kanali i izbor su sačuvani, a lozinka je šifrovana");
        Tvrdi(shout.GreskaVeze() == null && (shout with { StreamId = 0 }).GreskaVeze() != null, "provera SHOUTcast ID-ja");
        var adresa = Zvuk.StreamEmisija.AdresaServera(shout.Server, shout.Port, "/unused", shout.Protokol, shout.StreamId);
        Tvrdi(adresa == "radio2.example:8030,3", "SHOUTcast 2 adresa sa ID-jem");
        Tvrdi(Zvuk.StreamEmisija.AdresaServera("::1", 8000, "/", ProtokolEmitovanja.Icecast, null) == "[::1]:8000/",
            "Icecast prihvata IPv6 i korenski mount");
        return Task.CompletedTask;
    }

    /// <summary>
    /// The translation table loads: a key written twice would throw when the table is built, and with it every
    /// window of the program. The texts of the last changes are there in English.
    /// </summary>
    public static Task RecnikSeUcitava()
    {
        var bio = Prikaz.Rec.Jezik;
        try
        {
            Prikaz.Rec.Jezik = "en";
            Tvrdi(Prikaz.Rec.T("+ Dodaj folder ili emisiju") == "+ Add folder or show", "prevod dugmeta");
            Tvrdi(Prikaz.Rec.T("blok") == "block" && Prikaz.Rec.T("emisija") == "show", "prevod vrste u rasporedu");
            Prikaz.Rec.Jezik = "sr";
            Tvrdi(Prikaz.Rec.T("+ Dodaj folder ili emisiju") == "+ Dodaj folder ili emisiju", "srpski ostaje srpski");
        }
        finally
        {
            Prikaz.Rec.Jezik = bio;
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// A block lasts two hours unless its end is typed; what does not fit by then drops out and the playlists
    /// without a time carry on. A show in one file starts close to its time and plays whole.
    /// </summary>
    /// <summary>
    /// Each playlist without a time is a segment: it runs to the next hit, and a show that breaks in closes it.
    /// After the show the next playlist starts; the rest of the one that was playing drops out.
    /// </summary>
    public static Task SegmentiPlejlista()
    {
        string[] imena = ["Art Rock", "Electro Synth", "Experimental", "FOkus", "Industrial", "Ska Punk", "Stoner", "Covers"];
        var plejliste = imena.Select((ime, i) => (ime, (IReadOnlyList<FajlDana>)Fajlovi(ime, 40, 150, 330, 10 + i))).ToList();
        var govor = new EmisijaDana("Razgovori", new TimeSpan(18, 0, 0), [new FajlDana(@"X:\razgovori.mp3", "", "Razgovori", 5600)], null);
        var ulaz = Ulaz(emisije: [govor]);
        var dan = SlaganjeDana.Slozi(new UlazDana
        {
            Pocetak = ulaz.Pocetak, Kraj = ulaz.Kraj, TerminiHita = ulaz.TerminiHita, Spica = ulaz.Spica,
            HitDana = ulaz.HitDana,
            JingloviHita = ulaz.JingloviHita, Jinglovi = ulaz.Jinglovi, Emisije = ulaz.Emisije, Plejliste = plejliste,
        }, 7);
        var s = dan.Stavke;
        foreach (var p in dan.Problemi) Console.WriteLine("      " + p);

        var delovi = PodelaDana.Podeli(s);
        foreach (var d in delovi.Where(d => d.Vrsta != VrstaDela.Hit))
            Console.WriteLine($"      {s[d.Od].Pocetak:HH:mm} – {s[d.Do - 1].Pocetak.AddSeconds(s[d.Do - 1].Fajl.Trajanje):HH:mm} {d.Naziv}{(d.Nastavak ? ", nastavak" : "")}");

        string? Plejlista(StavkaDana x) => imena.FirstOrDefault(i => x.Fajl.Putanja.Contains($@"\{i}"));
        var granice = s.Where(x => x.Vrsta is VrstaStavke.HitDana or VrstaStavke.Emisija).Select(x => x.Pocetak).ToList();
        foreach (var ime in imena)
        {
            var njene = s.Where(x => Plejlista(x) == ime).ToList();
            if (njene.Count == 0) continue;
            var (od, @do) = (njene[0].Pocetak, njene[^1].Pocetak);
            Tvrdi(!granice.Any(g => g > od && g < @do), $"plejlista „{ime}“ ide preko hita ili emisije ({od:HH:mm}–{@do:HH:mm})");
        }

        var emisija = s.First(x => x.Vrsta == VrstaStavke.Emisija);
        var pre = s.Last(x => x.Pocetak < emisija.Pocetak && Plejlista(x) != null);
        var posle = s.First(x => x.Pocetak > emisija.Pocetak && Plejlista(x) != null);
        Console.WriteLine($"      pre razgovora: {Plejlista(pre)}, posle: {Plejlista(posle)}");
        Tvrdi(Plejlista(pre) != Plejlista(posle), "posle emisije se ne nastavlja prekinuta plejlista");
        Tvrdi(!s.Any(x => x.Pocetak > emisija.Pocetak && Plejlista(x) == Plejlista(pre)), "prekinuta plejlista se ne vraća kasnije");
        Tvrdi(dan.Izostavljeno.ContainsKey(Plejlista(pre)!), "ostatak prekinute plejliste je izostavljen");
        Tvrdi(delovi.Any(d => d.Naziv == "Art Rock") && delovi.Any(d => d.Naziv == Plejlista(posle)), "redovi dana nose ime plejliste");
        return Task.CompletedTask;
    }

    public static Task SegmentUEtru()
    {
        var s = new List<StavkaDana>();
        void Dodaj(VrstaStavke vrsta, string? blok = null, string? zadato = null)
        {
            var pocetak = Dan.AddHours(12).AddMinutes(s.Count * 5);
            s.Add(new StavkaDana
            {
                Pocetak = pocetak, Vrsta = vrsta, Blok = blok, NazivZadatog = zadato, Zadato = zadato == null ? null : pocetak,
                Fajl = new FajlDana($@"X:\{s.Count}.mp3", "", $"{s.Count}", 300),
            });
        }
        Dodaj(VrstaStavke.Pesma, "Rest", "Rest");          // 0
        Dodaj(VrstaStavke.Pesma, "Rest");                  // 1
        Dodaj(VrstaStavke.Vesti, null, "Vesti");           // 2
        Dodaj(VrstaStavke.Pesma, "Rest");                  // 3
        Dodaj(VrstaStavke.JinglHit, null, "Hit dana");     // 4
        Dodaj(VrstaStavke.HitDana);                        // 5
        Dodaj(VrstaStavke.Jingl);                          // 6
        Dodaj(VrstaStavke.Pesma, "Rest");                  // 7
        Dodaj(VrstaStavke.Emisija, null, "Razgovori");     // 8
        Dodaj(VrstaStavke.JinglHit, null, "Hit dana");     // 9
        Dodaj(VrstaStavke.HitDana);                        // 10
        Dodaj(VrstaStavke.Pesma, "Drugi");                 // 11
        foreach (var (i, naziv, kraj) in new[]
        {
            (0, "Rest", 7), (1, "Rest", 7), (2, "Rest", 7), (3, "Rest", 7), (5, "Rest", 7), (7, "Rest", 7),
            (8, "Razgovori", 8), (10, "Hit dana", 10), (11, "Drugi", 11),
        })
            Tvrdi(PodelaDana.Segment(s, i) == (naziv, kraj), $"segment stavke {i}: {PodelaDana.Segment(s, i)}, očekivano {naziv} do {kraj}");
        Tvrdi(PodelaDana.Segment(s, 12) == null && PodelaDana.Segment([], 0) == null, "stavka van dana nema segment");
        return Task.CompletedTask;
    }

    public static Task KrajBloka()
    {
        var blok = new EmisijaDana("Dva sata", new TimeSpan(9, 5, 0), Fajlovi("Blok", 80, 150, 330, 4), null, true, new TimeSpan(11, 0, 0));
        var govor = new EmisijaDana("Razgovori", new TimeSpan(20, 0, 0), [new FajlDana(@"X:\razgovori.mp3", "", "Razgovori", 2400)], null);
        var dan = SlaganjeDana.Slozi(Ulaz(pesama: 300, emisije: [blok, govor]), 7);
        var s = dan.Stavke;
        foreach (var p in dan.Problemi) Console.WriteLine("      " + p);

        var izBloka = s.Where(x => x.Fajl.Putanja.Contains(@"\Blok")).ToList();
        Tvrdi(izBloka.Count > 0 && izBloka.All(x => x.Pocetak < Dan.AddHours(11)), "pesme bloka posle njegovog kraja");
        Tvrdi(dan.Izostavljeno.ContainsKey("Dva sata"), "višak bloka posle kraja je izostavljen");
        var delovi = PodelaDana.Podeli(s);
        foreach (var d in delovi.Take(6)) Console.WriteLine($"      {s[d.Od].Pocetak:HH:mm} {d.Naziv}{(d.Nastavak ? ", nastavak" : "")}");
        Tvrdi(!delovi.Any(d => d.Naziv == "Dva sata" && s[d.Od].Pocetak >= Dan.AddHours(11)), "posle kraja bloka redovi se ne zovu po bloku");
        Tvrdi(s.Any(x => x.Fajl.Putanja.Contains(@"\Pesma") && x.Pocetak > Dan.AddHours(11.1) && x.Pocetak < Dan.AddHours(13)),
            "posle kraja bloka idu plejliste bez vremena");

        var emisija = s.First(x => x.Vrsta == VrstaStavke.Emisija);
        double odstupanje = (emisija.Pocetak - Dan.AddHours(20)).TotalSeconds;
        Console.WriteLine($"      govorna emisija kreće {odstupanje:+0;-0;0} s od 20:00, traje do {emisija.Pocetak.AddSeconds(emisija.Fajl.Trajanje):HH:mm:ss}");
        Tvrdi(Math.Abs(odstupanje) <= 45, $"govorna emisija kreće {odstupanje:0} s od svog vremena");
        Tvrdi(!s.Any(x => x.Vrsta == VrstaStavke.HitDana && x.Pocetak > emisija.Pocetak && x.Pocetak < emisija.Pocetak.AddSeconds(emisija.Fajl.Trajanje)),
            "hit ne ide preko emisije");
        return Task.CompletedTask;
    }

    /// <summary>The time typed into a folder's name, and the day cut into lines by the hours.</summary>
    public static Task VremeIzImenaIDanPoSatima()
    {
        Tvrdi(IzvorDana.VremeIzImena("20.00 Koncertacija") is { Naziv: "Koncertacija" } a && a.Vreme == new TimeSpan(20, 0, 0), "20.00");
        Tvrdi(IzvorDana.VremeIzImena("9:05 Alternative") is { Naziv: "Alternative" } b && b.Vreme == new TimeSpan(9, 5, 0), "9:05");
        Tvrdi(IzvorDana.VremeIzImena("23h Laku noć") is { Naziv: "Laku noć" } c && c.Vreme == new TimeSpan(23, 0, 0), "23h");
        Tvrdi(IzvorDana.VremeIzImena("15.30h Domaće") is { Naziv: "Domaće" } d4 && d4.Vreme == new TimeSpan(15, 30, 0), "15.30h");
        foreach (var ime in new[] { "01. Hank - Tell The Leaves Not To Turn", "Vol.1", "Volume 14", "10 - Deset", "25.00 Ne postoji", "2026 Album", "Metronom 273" })
            Tvrdi(IzvorDana.VremeIzImena(ime) == null, $"nije vreme: {ime}");
        Tvrdi(IzvorDana.DatumFoldera("14-11-2026 20.00 Koncertacija") is { Naziv: "20.00 Koncertacija" }, "datum pa vreme");

        // What is typed into the time box: a whole time only, never a lone digit (TimeSpan would take "2" as two days).
        Tvrdi(Vm.DanStrana.ProcitajVreme("19:05") == new TimeSpan(19, 5, 0), "19:05");
        Tvrdi(Vm.DanStrana.ProcitajVreme("9.30") == new TimeSpan(9, 30, 0), "9.30");
        Tvrdi(Vm.DanStrana.ProcitajVreme("20h") == new TimeSpan(20, 0, 0), "20h");
        foreach (var t in new[] { "", "2", "19", "19:", "19:0", "24:00", "19:60", "abc" })
            Tvrdi(Vm.DanStrana.ProcitajVreme(t) == null, $"nije vreme: „{t}“");

        var alternative = new EmisijaDana("Alternative", new TimeSpan(9, 5, 0), Fajlovi("Alternative", 60, 150, 330, 4), null, true);
        var emisija = new EmisijaDana("Koncertacija", new TimeSpan(20, 0, 0), [new FajlDana(@"X:\koncertacija.mp3", "", "Koncertacija", 3500)], null);
        var dan = SlaganjeDana.Slozi(Ulaz(pesama: 0, emisije: [alternative, emisija]), 7);
        var s = dan.Stavke;
        var delovi = PodelaDana.Podeli(s);
        foreach (var d in delovi) Console.WriteLine($"      {s[d.Od].Pocetak:HH:mm:ss}  {d.Vrsta,-8} {d.Naziv}{(d.Nastavak ? ", nastavak" : "")}  ({d.Do - d.Od})");

        Tvrdi(delovi[0].Od == 0 && delovi[^1].Do == s.Count, "delovi pokrivaju ceo dan");
        for (int i = 1; i < delovi.Count; i++) Tvrdi(delovi[i].Od == delovi[i - 1].Do, "delovi idu jedan za drugim");
        Tvrdi(delovi[0].Vrsta == VrstaDela.Pocetak, "dan počinje početkom");
        Tvrdi(delovi.Count(d => d.Vrsta == VrstaDela.Hit) == s.Count(x => x.Vrsta == VrstaStavke.HitDana) - 1, "svaki hit posle početka je svoj red");
        foreach (var d in delovi.Where(d => d.Vrsta is VrstaDela.Hit or VrstaDela.Pocetak))
            Tvrdi(s.Skip(d.Od).Take(d.Do - d.Od).All(x => x.Vrsta != VrstaStavke.Pesma), "u redu hita nema pesama");
        Tvrdi(delovi.Count(d => d.Naziv == "Alternative" && !d.Nastavak) == 1, "blok se jednom zove po imenu");
        Tvrdi(delovi.Any(d => d.Naziv == "Alternative" && d.Nastavak), "posle hita blok ide kao nastavak");
        Tvrdi(delovi.Single(d => d.Vrsta == VrstaDela.Emisija).Naziv == "Koncertacija", "emisija je svoj red");
        return Task.CompletedTask;
    }

    public static Task ImenaIFolderi()
    {
        Tvrdi(IzvorDana.PredlogZa("Jingle - Pocetak programa.mp3") == VrstaJingla.Spica, "špica");
        Tvrdi(IzvorDana.PredlogZa("Jingle - Hit dana Jelena.mp3") == VrstaJingla.HitDana, "hit dana");
        Tvrdi(IzvorDana.PredlogZa("Jingle - Hit of the Day - 80s.mp3") == VrstaJingla.HitDana, "hit of the day");
        Tvrdi(IzvorDana.PredlogZa("Commercial - Gluvo doba.mp3") == VrstaJingla.Retko, "commercial");
        Tvrdi(IzvorDana.PredlogZa("Reklame - Biserka.mp3") == VrstaJingla.Retko, "reklame");
        Tvrdi(IzvorDana.PredlogZa("Ekološki trenutak - Jingle 01.mp3") == VrstaJingla.Retko, "ekološki trenutak");
        Tvrdi(IzvorDana.PredlogZa("lakunoc.mp3") == VrstaJingla.Retko, "laku noć");
        Tvrdi(IzvorDana.PredlogZa("Jingle - Etnopoganija - špica.mp3") == VrstaJingla.Emisija, "jingl emisije");
        Tvrdi(IzvorDana.PredlogZa("Jingle - Preslusavanje - jingle.mp3") == VrstaJingla.Emisija, "preslušavanje");
        Tvrdi(IzvorDana.PredlogZa("Jingle - Bolje Se Zivi.mp3") == VrstaJingla.Opsti, "običan jingl");

        Tvrdi(IzvorDana.DatumFoldera("05-11-2026 Reggae Tunes October 2026") is { Naziv: "Reggae Tunes October 2026" } d && d.Datum == Dan, "folder sa datumom");
        Tvrdi(IzvorDana.DatumFoldera("Focus 054") == null, "folder bez datuma");

        var folder = Path.Combine(Radni, "redosled");
        Directory.CreateDirectory(Path.Combine(folder, "Obrisane"));
        foreach (var ime in new[] { "10 - Deset.mp3", "2.Dva.mp3", "01 - Jedan.mp3", "beleska.txt", "Bez broja.mp3" })
            File.WriteAllBytes(Path.Combine(folder, ime), []);
        File.WriteAllBytes(Path.Combine(folder, "Obrisane", "stari.mp3"), []);
        var redom = IzvorDana.Fajlovi(folder).Select(Path.GetFileName).ToList();
        Tvrdi(string.Join("|", redom) == "01 - Jedan.mp3|2.Dva.mp3|10 - Deset.mp3|Bez broja.mp3", string.Join("|", redom));
        Tvrdi(IzvorDana.FajloviJinglova(folder).Count == 4, "podfolderi jinglova se ne čitaju");
        return Task.CompletedTask;
    }
}
