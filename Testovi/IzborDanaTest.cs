using Bronxamp.Podaci;
using Bronxamp.Vm;
using static Bronxamp.Testovi.Spisak;

namespace Bronxamp.Testovi;

internal static class IzborDanaTest
{
    public static async Task Proveri(GlavniVm vm, string folder)
    {
        var radni = Directory.CreateDirectory(Path.Combine(folder, Guid.NewGuid().ToString("N"))).FullName;
        string Ton(string gde, string ime) => ZvukTestovi.NapisiWav(
            Directory.CreateDirectory(Path.Combine(radni, gde)).FullName, ime + ".wav", 440, 0, 44100 * 4);
        var lokalni = Ton("Sema", "Lokalni");
        var hit = Ton("Drugi", "Izabrani");
        var govor = Ton("Drugi", "Gluvo doba");
        var koncert = Ton("Koncert", "Snimak");
        vm.OtvoriSastaviDan();
        var dan = vm.Dan;
        var prvi = dan.Datumi[2];
        var drugi = dan.Datumi[3];
        dan.PostaviFolderSema(Path.GetDirectoryName(lokalni)!);
        dan.IzabranDan = prvi;
        dan.PostaviHitSaDiska(hit);
        dan.DodajEmisiju(govor);
        dan.Emisije.Single(e => e.Izvor == govor).Vreme = "00:04";
        dan.DodajEmisiju(Path.GetDirectoryName(koncert)!);
        var red = dan.Emisije.Single(e => e.JeFolder);
        red.Vreme = "17:00";
        red.Cela = true;
        await dan.Slozi();
        Tvrdi(Podesavanja.Ucitaj().ListPoDanu.Values.Any(l => l.Hit == hit && l.Rucno?.Count == 2),
            "izbori nisu sačuvani na disku");

        dan.IzabranDan = drugi;
        await dan.Slozi();
        Tvrdi(dan.Emisije.Count == 0 && dan.IzabranHit?.Putanja == lokalni, "preuzet izbor prethodnog dana");
        var sacuvan = SlozenDan.Ucitaj(Putanje.Dani, drugi.Datum);
        Tvrdi(sacuvan != null && sacuvan.Stavke.All(s => s.Fajl.Putanja != govor && s.Fajl.Putanja != koncert),
            "ručna emisija preneta u sačuvanu šemu");

        dan.IzabranDan = prvi;
        dan.Osvezi();
        Tvrdi(dan.IzabranHit?.Putanja == hit && dan.Emisije.Count == 2
            && dan.Emisije.Any(e => e.Izvor == govor && e.Vreme == "00:04")
            && dan.Emisije.Any(e => e.JeFolder && e.Cela && e.Vreme == "17:00"), "izgubljen izbor po datumu");
        await dan.Slozi();
        File.Move(hit, hit + ".sklonjen");
        dan.Osvezi();
        await dan.Slozi();
        Tvrdi(dan.IzabranHit?.Putanja == hit && dan.Stanje.Contains(hit)
            && SlozenDan.Ucitaj(Putanje.Dani, prvi.Datum)?.Stavke.Any(s => s.Fajl.Putanja == hit) == true,
            "nedostupan hit je zamenjen ili je izmenjena prethodna šema");
    }
}
