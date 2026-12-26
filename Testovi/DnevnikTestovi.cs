using Bronxamp.Podaci;
using static Bronxamp.Testovi.Spisak;

namespace Bronxamp.Testovi;

public static class DnevnikTestovi
{
    public static Task CuvarDana()
    {
        var folder = Path.Combine(Putanje.Podaci, "cuvar");
        var vece = new DateTime(2026, 12, 20, 20, 0, 0);
        var dan = new SlozenDan { Pocetak = vece, Kraj = vece.AddHours(6), Pokrenut = true };
        dan.Sacuvaj(folder);
        Tvrdi(SlozenDan.UToku(folder, vece.AddHours(1)) != null && SlozenDan.UToku(folder, vece.AddHours(5)) != null, "dan koji traje, i posle ponoći");
        Tvrdi(SlozenDan.UToku(folder, vece.AddHours(6)) == null, "dan je prošao");
        Tvrdi(SlozenDan.UToku(folder, vece.AddDays(-1)) != null, "dan pokrenut uveče za sutra čeka i posle novog pokretanja programa");
        dan.Pokrenut = false;
        dan.Sacuvaj(folder);
        Tvrdi(SlozenDan.UToku(folder, vece.AddHours(1)) == null, "zaustavljen dan se ne pokreće");
        Tvrdi(Sistem.Cuvar.Pauza(0).TotalSeconds == 1 && Sistem.Cuvar.Pauza(2).TotalSeconds == 15 && Sistem.Cuvar.Pauza(50).TotalSeconds == 60, "pauze između pokretanja");
        return Task.CompletedTask;
    }

    public static Task Rezerva()
    {
        var folder = Path.Combine(Putanje.Podaci, "nestanak-struje");
        var datum = new DateTime(2026, 12, 20, 9, 0, 0);
        var fajl = SlozenDan.Putanja(folder, datum);
        void Ostecen(string putanja) => File.WriteAllBytes(putanja, new byte[500]);
        new SlozenDan { Pocetak = datum, Neiskorisceno = 1 }.Sacuvaj(folder);
        new SlozenDan { Pocetak = datum, Neiskorisceno = 2, Pokrenut = true }.Sacuvaj(folder);
        Tvrdi(SlozenDan.Ucitaj(folder, datum)?.Neiskorisceno == 2, "poslednji upis nije pročitan");
        new SlozenDan { Pocetak = datum, Neiskorisceno = 3, Pokrenut = true }.Sacuvaj(folder);
        Ostecen(fajl);
        Tvrdi(SlozenDan.Ucitaj(folder, datum) is { Neiskorisceno: 2, Pokrenut: true }, "dan nije vraćen iz rezervne kopije");

        // The good copy must survive the save that follows the repair.
        new SlozenDan { Pocetak = datum, Neiskorisceno = 4 }.Sacuvaj(folder);
        Ostecen(fajl);
        Tvrdi(SlozenDan.Ucitaj(folder, datum)?.Neiskorisceno == 2, "oštećen fajl je istisnuo dobru rezervu");
        Ostecen(fajl);
        Ostecen(Sistem.SiguranFajl.Rezerva(fajl));
        Tvrdi(SlozenDan.Ucitaj(folder, datum) == null, "oba oštećena: dan ne sme da postoji");
        SlozenDan.Obrisi(folder, datum);
        Tvrdi(Directory.GetFiles(folder).Length == 0, "obrisan dan je ostavio fajl iza sebe");

        // A stopped day: the backup must not bring it back as a running one.
        var vece = new DateTime(2026, 12, 20, 9, 0, 0);
        new SlozenDan { Pocetak = vece, Kraj = vece.AddHours(15), Pokrenut = true }.Sacuvaj(folder);
        new SlozenDan { Pocetak = vece, Kraj = vece.AddHours(15), Pokrenut = true }.Sacuvaj(folder);
        new SlozenDan { Pocetak = vece, Kraj = vece.AddHours(15), Pokrenut = false }.Sacuvaj(folder, iRezervu: true);
        Ostecen(fajl);
        Tvrdi(SlozenDan.Ucitaj(folder, datum) is { Pokrenut: false } && SlozenDan.UToku(folder, vece.AddHours(2)) == null,
            "zaustavljen dan se iz rezervne kopije vratio kao pokrenut");

        // Saving cut off between its steps: the main file is gone, the copies beside it are good.
        new SlozenDan { Pocetak = datum, Neiskorisceno = 5 }.Sacuvaj(folder);
        new SlozenDan { Pocetak = datum, Neiskorisceno = 6 }.Sacuvaj(folder);
        File.Delete(fajl);
        Tvrdi(SlozenDan.Ucitaj(folder, datum)?.Neiskorisceno == 5 && File.Exists(fajl), "bez glavnog fajla rezervna kopija nije pročitana");
        File.Copy(fajl, Sistem.SiguranFajl.Novi(fajl), true);
        File.WriteAllText(Sistem.SiguranFajl.Novi(fajl), File.ReadAllText(fajl).Replace("\"Neiskorisceno\": 5", "\"Neiskorisceno\": 7"));
        File.Delete(fajl);
        Tvrdi(SlozenDan.Ucitaj(folder, datum)?.Neiskorisceno == 7 && !File.Exists(Sistem.SiguranFajl.Novi(fajl)),
            "prekinut upis: novija verzija nije vraćena");
        SlozenDan.Obrisi(folder, datum);
        Tvrdi(SlozenDan.Ucitaj(folder, datum) == null, "obrisan dan se vratio iz kopije");

        bool bilo = File.Exists(Putanje.Podesavanja);
        var pre = bilo ? File.ReadAllBytes(Putanje.Podesavanja) : [];
        try
        {
            var p = new Podesavanja { CiljLufs = -17 };
            Sistem.SiguranFajl.Obrisi(Putanje.Podesavanja);
            p.Sacuvaj();
            Podesavanja.Ucitaj();   // saved only once: the first reading makes the backup
            Ostecen(Putanje.Podesavanja);
            Tvrdi(Podesavanja.Ucitaj().CiljLufs == -17, "podešavanja nisu vraćena iz rezervne kopije");
        }
        finally
        {
            Sistem.SiguranFajl.Obrisi(Putanje.Podesavanja);
            if (bilo) File.WriteAllBytes(Putanje.Podesavanja, pre);
        }
        return Task.CompletedTask;
    }

    public static Task Cuvanje()
    {
        string Fajl(DateTime d) => Path.Combine(Putanje.DnevnikRada, $"{d:yyyy-MM-dd}.txt");
        var danas = DateTime.Today;
        var pre = DateTimeOffset.Now;

        DnevnikRada.Upisi(VrstaZapisaRada.Greska, "Proba dnevnika\r\nu dva reda\tsa tabom");
        var upisan = DnevnikRada.IzLinije(File.ReadAllLines(Fajl(danas))[^1]);
        Tvrdi(upisan is { Vrsta: VrstaZapisaRada.Greska, Opis: "Proba dnevnika u dva reda\tsa tabom" } && upisan.Vreme >= pre, $"zapis nije isti na disku: {upisan}");
        Tvrdi(DnevnikRada.ZaDan(danas).Any(z => z == upisan), "današnji dan nema novi zapis");
        Tvrdi(DnevnikRada.GresakaOd(pre) == 1 && DnevnikRada.GresakaOd(DateTimeOffset.Now) == 0, "nove greške nisu dobro izbrojane");
        Tvrdi(DnevnikRada.PrvaGreskaOd(pre) == upisan!.Vreme && DnevnikRada.PrvaGreskaOd(DateTimeOffset.Now) == null, "prva nova greška nije nađena");

        // A busy day: more entries than memory holds must not hide the first error.
        for (int i = 0; i < 5001; i++) DnevnikRada.Upisi(VrstaZapisaRada.Detalj, $"Popunjavanje {i}");
        Tvrdi(DnevnikRada.ZaDan(danas).Any(z => z == upisan), "posle 5.001 zapisa greška je nestala iz prikaza");
        Tvrdi(DnevnikRada.GresakaOd(pre) == 1 && DnevnikRada.PrvaGreskaOd(pre) == upisan.Vreme, "posle 5.001 zapisa greška nije izbrojana");

        // An older day is read from the disk, and a line cut short by a crash does not hide the others.
        var stari = danas.AddDays(-5);
        var zapis = new ZapisRada(new DateTimeOffset(stari.AddHours(20)), VrstaZapisaRada.Dogadjaj, "Dan je završen.");
        File.WriteAllLines(Fajl(stari), [DnevnikRada.ULiniju(zapis), "2026-12-", ""]);
        Tvrdi(DnevnikRada.ZaDan(stari) is [var jedini] && jedini == zapis, "stari dan nije pročitan");

        File.WriteAllText(Fajl(danas.AddDays(-DnevnikRada.DanaNaDisku)), "");
        File.WriteAllText(Fajl(danas.AddDays(-DnevnikRada.DanaNaDisku + 1)), "");
        var tudji = Path.Combine(Putanje.DnevnikRada, "beleška.txt");
        File.WriteAllText(tudji, "");
        DnevnikRada.ObrisiStare(danas);
        Tvrdi(!File.Exists(Fajl(danas.AddDays(-DnevnikRada.DanaNaDisku))), "stari dnevnik nije obrisan");
        Tvrdi(File.Exists(Fajl(danas.AddDays(-DnevnikRada.DanaNaDisku + 1))) && File.Exists(tudji), "obrisano je više nego što treba");
        Tvrdi(DnevnikRada.Dani() is [var prvi, ..] dani && prvi == danas && dani.Contains(stari), "spisak dana nije dobar");
        return Task.CompletedTask;
    }
}
