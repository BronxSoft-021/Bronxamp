using Bronxamp.Prikaz;
using static Bronxamp.Testovi.Spisak;

namespace Bronxamp.Testovi;

/// <summary>
/// The help is written twice, in Serbian and in English. A topic or a bullet added to one language has to be
/// added to the other too, and every literal in the windows has to have its translation.
/// </summary>
public static class PomocTestovi
{
    public static Task NaziviEpizoda()
    {
        int dan = 0;
        var ulaz = new[]
        {
            "MMA (Mala Muzička Avantura) by Željko Čačija - #008 Srbija", "MMA - Mala muzička avantura by Željko Čačija - #11 - Kraj",
            "MMMA (Mala Muzička Avantura) by Željko Čacija #059 - Grupe", "MMA by Željko Čačija - # 084 Osamdesete",
            "GARAŽA #01", "GARAŽA # 9", "GARAŽA #02",
            "RAZGOVORI UGODNI - Tona", "038 - RAZGOVORI UGODNI - Salto", "RAZGOVORI UGODNI : Zoran",
            "Sasvim druga stvar", "MMA by Željko Čačija – 069 Okružen", "MMA - Mala muzička avantura - # 13 - Tko", "MMA bay Željko Čačija - #082 Dan D",
        }.Select(n => new Podaci.Epizoda(n, "", new DateTime(2026, 1, 1).AddDays(dan++), 1, "http://x/" + dan)).ToList();
        var naslovi = Podaci.NaziviEpizoda.Uredi(ulaz).Select(u => u.Epizoda.Naslov).ToArray();
        string[] ocekivano =
        [
            "MMA by Željko Čačija #008 – Srbija", "MMA by Željko Čačija #011 – Kraj", "MMA by Željko Čačija #059 – Grupe",
            "MMA by Željko Čačija #084 – Osamdesete", "Garaža #001", "Garaža #009", "Garaža #002",
            "Razgovori ugodni #001 – Tona", "Razgovori ugodni #002 – Salto", "Razgovori ugodni #003 – Zoran", "Sasvim druga stvar",
            "MMA by Željko Čačija #069 – Okružen", "MMA by Željko Čačija #013 – Tko", "MMA by Željko Čačija #082 – Dan D",
        ];
        for (int i = 0; i < ocekivano.Length; i++) Tvrdi(naslovi[i] == ocekivano[i], $"„{naslovi[i]}“ umesto „{ocekivano[i]}“");
        return Task.CompletedTask;
    }

    /// <summary>Same number of topics, same number of bullets in each, and none of them empty.</summary>
    public static Task ObaJezika()
    {
        var sr = PomocProzor.TemeSr;
        var en = PomocEngleski.Teme;
        Tvrdi(sr.Length == en.Length, $"tema: srpski {sr.Length}, engleski {en.Length}");
        Tvrdi(sr.Length >= 13, $"tema ima {sr.Length}");

        for (int i = 0; i < sr.Length; i++)
        {
            Tvrdi(sr[i].Naslov.Length > 0 && en[i].Naslov.Length > 0, $"tema {i + 1} nema naslov");
            Tvrdi(sr[i].Stavke.Length == en[i].Stavke.Length,
                $"„{sr[i].Naslov}“: {sr[i].Stavke.Length} srpskih, {en[i].Stavke.Length} engleskih stavki");
            Tvrdi(sr[i].Stavke.All(s => s.Trim().Length > 0) && en[i].Stavke.All(s => s.Trim().Length > 0),
                $"prazna stavka u „{sr[i].Naslov}“");
        }

        // The help has to say what the program has now, not what it had before.
        var zvuk = string.Join(" ", sr.Single(t => t.Naslov == "Zvuk i prelazi").Stavke);
        Tvrdi(zvuk.Contains("12 sekundi"), "prelaz ide do 12 sekundi");
        Tvrdi(zvuk.Contains("Limiter"), "limiter nije opisan");
        Tvrdi(zvuk.Contains("Normalizacija"), "normalizacija nije opisana");
        Tvrdi(sr.Any(t => t.Naslov == "Podešavanja"), "nema teme o podešavanjima");
        return Task.CompletedTask;
    }

    public static Task PretragaPomoci()
    {
        var pre = Rec.Jezik;
        try
        {
            Rec.Jezik = "sr";
            Tvrdi(PomocProzor.Pronadji("simuliraj prekid strima").Any(), "proba strima");
            Tvrdi(PomocProzor.Pronadji("jedno obaveštenje").Any(), "jedno obaveštenje");
            Tvrdi(PomocProzor.Pronadji("dva računara").Any(r => r.Odlomak.Contains("jedan token")), "pomoć za dva računara");
            Tvrdi(PomocProzor.Pronadji("proba nadzora").Any(r => r.Odlomak.Contains("Simuliraj neuspešan početak")), "pomoć za probu nadzora");
            Tvrdi(PomocProzor.Pronadji("odbrojavanje na telefonu").Any() && PomocProzor.Pronadji("hit dana iz drugog foldera").Any() && PomocProzor.Pronadji("ručno dodate emisije").Any(), "pomoć za zakazivanje");
            Tvrdi(PomocProzor.Pronadji("dark metal").Any(r => r.Odlomak.Contains("izaberi folder ručno")), "pomoć za delimično uparivanje");
            Tvrdi(PomocProzor.Pronadji("ručno dodaj pesme").Any(r => r.Odlomak.Contains("Izaberi drugi folder")), "pomoć za dopunu iz foldera");
            Tvrdi(PomocProzor.Pronadji("tema aplikacije").Any(r => r.Odlomak.Contains("dok muzika svira")), "pomoć za teme");
            Tvrdi(PomocProzor.Pronadji("mikser emitovanja").Any(r => r.Odlomak.Contains("stereo VU")), "pomoć za mikser");
            Tvrdi(PomocProzor.Pronadji("mikrofon talkover").Any(r => r.Odlomak.Contains("utišava muziku")), "pomoć za Talkover");
            Tvrdi(PomocProzor.Pronadji("ikonice pored sata").Any(r => r.Odlomak.Contains("da vratiš prozor")), "pomoć za vraćanje prozora");
            Tvrdi(PomocProzor.Pronadji("dnevnik rada").Any(r => r.Odlomak.Contains("Crveni broj pored stavke")), "pomoć za dnevnik rada");
            foreach (var upit in new[] { "ne cujem slusalice", "не чујем слушалице" })
                Tvrdi(PomocProzor.Pronadji(upit).Any(r => r.Odlomak.StartsWith("Ne čujem slušalice")), upit);
            Tvrdi(PomocProzor.Pronadji("ubaci pre izabranog").Any(r => r.Odlomak.Contains("Ubaci pre izabranog")), "ručno ubacivanje");
            Tvrdi(PomocProzor.Pronadji("proveri fajlove").Any(r => r.Odlomak.Contains("dan ostaje zaustavljen")), "pomoć za neuspešnu proveru fajlova");
            Tvrdi(PomocProzor.Pronadji("rupa").Any(r => r.Odlomak.Contains("čeka svoj termin")), "pomoć za ručno popunjavanje rupe");
            Tvrdi(PomocProzor.Pronadji("dodaj album").Any(r => r.Odlomak.Contains("dugmad na vrhu")), "pomoć za dodavanje foldera");
            Tvrdi(PomocProzor.Pronadji("jingl emisije").Any(r => r.Odlomak.Contains("buduće epizode")), "pomoć za džinglove emisija");
            Tvrdi(PomocProzor.Pronadji("emisiju posle ponoci").Any(r => r.Odlomak.Contains("00:04")), "pomoć za noćnu emisiju");
            Tvrdi(PomocProzor.Pronadji("prekini emitovanje").Any(r => r.Odlomak.Contains("iz rezervne kopije")), "pomoć za ručno ugašeno emitovanje");
            Rec.Jezik = "en";
            Tvrdi(PomocProzor.Pronadji("dark metal").Any(r => r.Odlomak.Contains("choose the folder manually")), "English help for partial matching");
            Tvrdi(PomocProzor.Pronadji("add songs manually").Any(r => r.Odlomak.Contains("Choose another folder")), "English help for filling a slot from a folder");
            Tvrdi(PomocProzor.Pronadji("simulate a stream interruption").Any(), "stream test");
            Tvrdi(PomocProzor.Pronadji("one notification").Any(), "one notification");
            Tvrdi(PomocProzor.Pronadji("two computers").Any(r => r.Odlomak.Contains("one token")), "two computers help");
            Tvrdi(PomocProzor.Pronadji("monitoring test").Any(r => r.Odlomak.Contains("Simulate a failed start")), "monitoring test help");
            Tvrdi(PomocProzor.Pronadji("phone countdown").Any() && PomocProzor.Pronadji("hit of the day from another folder").Any() && PomocProzor.Pronadji("manually added shows").Any(), "English scheduling help");
            Tvrdi(PomocProzor.Pronadji("app theme").Any(r => r.Odlomak.Contains("while music keeps playing")), "English help for app themes");
            Tvrdi(PomocProzor.Pronadji("broadcast mixer").Any(r => r.Odlomak.Contains("stereo VU")), "English help for mixer");
            Tvrdi(PomocProzor.Pronadji("microphone talkover").Any(r => r.Odlomak.Contains("lowers the music")), "English help for Talkover");
            Tvrdi(PomocProzor.Pronadji("tema console").Any() && PomocProzor.Pronadji("console theme").Any(), "pomoć za temu Console");
            Tvrdi(PomocProzor.Pronadji("system tray").Any(r => r.Odlomak.Contains("to restore the window")), "English help for restoring the window");
            Tvrdi(PomocProzor.Pronadji("activity log").Any(r => r.Odlomak.Contains("counts new errors")), "English help for the activity log");
            Tvrdi(PomocProzor.Pronadji("Google Calendar will not load").Any(r => r.Odlomak.StartsWith("Google Calendar will not load")), "engleski upit");
            Tvrdi(PomocProzor.Pronadji("check files").Any(r => r.Odlomak.Contains("the day stays stopped")), "English help for the file check");
            Tvrdi(PomocProzor.Pronadji("gap").Any(r => r.Odlomak.Contains("waits for its set time")), "English help for filling a gap manually");
            Tvrdi(PomocProzor.Pronadji("add album").Any(r => r.Odlomak.Contains("top of Library")), "English help for adding a folder");
            Tvrdi(PomocProzor.Pronadji("show jingle").Any(r => r.Odlomak.Contains("later episodes")), "English help for show jingles");
            Tvrdi(PomocProzor.Pronadji("show after midnight").Any(r => r.Odlomak.Contains("00:04")), "English help for a late-night show");
            Tvrdi(PomocProzor.Pronadji("stop broadcasting").Any(r => r.Odlomak.Contains("restored from a backup")), "English help for keeping broadcasting off");
            Tvrdi(PomocProzor.Pronadji("zzxxzz").Count == 0, "upit bez rezultata");
        }
        finally { Rec.Jezik = pre; }
        return Task.CompletedTask;
    }

    /// <summary>„Pomoć“ is the title of the help window: it must become „Help“, not stay Serbian.</summary>
    public static Task NaslovPomoci()
    {
        var jezik = Rec.Jezik;
        try
        {
            Rec.Jezik = "sr";
            Tvrdi(Rec.T("Pomoć") == "Pomoć", $"na srpskom je „{Rec.T("Pomoć")}“");
            Rec.Jezik = "en";
            Tvrdi(Rec.T("Pomoć") == "Help", $"na engleskom je „{Rec.T("Pomoć")}“");
            Tvrdi(Rec.T("Pomoć (F1)") == "Help (F1)", "savet dugmeta za pomoć");
            Tvrdi(Rec.T("Dodaj u omiljeno") == "Add to favourites", "stavka menija za omiljeno");
            Tvrdi(Rec.T("Preslušaj na slušalicama") == "Cue on headphones", "stavka menija za preslušavanje");
            Tvrdi(Rec.T("Mikser emitovanja") == "Broadcast mixer" && Rec.T("Mikrofon") == "Microphone", "nazivi miksera i mikrofona");
        }
        finally
        {
            Rec.Jezik = jezik;
        }
        return Task.CompletedTask;
    }
}
