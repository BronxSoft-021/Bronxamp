using System.IO;
using System.Windows.Media;
using Bronxamp.Sistem;
using Drawing = System.Drawing;

namespace Bronxamp.Testovi;

public static class IkonaTestovi
{
    public static Task CuvarVeze()
    {
        var t = new DateTime(2026, 12, 19, 12, 0, 0);
        var c = new Zvuk.CuvarVeze();
        Zvuk.PromenaVeze? Za(int s, bool ukljuceno = true, bool povezan = false, bool ceka = false) =>
            c.Proveri(t.AddSeconds(s), ukljuceno, povezan, ceka);

        Spisak.Tvrdi(Za(0, povezan: true) == null, "prvo povezivanje je tiho");
        Spisak.Tvrdi(Za(1) == null && Za(8) == null && Za(9, povezan: true) == null, "kratak prekid je tih");
        Spisak.Tvrdi(Za(20) == null && Za(29) == null && Za(30) == Zvuk.PromenaVeze.Pukla, "prekid od 10 s se javlja");
        Spisak.Tvrdi(Za(31) == null && Za(600) == null, "isti prekid se ne ponavlja");
        Spisak.Tvrdi(Za(601, povezan: true) == Zvuk.PromenaVeze.Vratila && Za(602, povezan: true) == null, "povratak jednom");
        Spisak.Tvrdi(Za(610, ceka: true) == null && Za(900, ceka: true) == null, "čekanje muzike nije prekid");
        Spisak.Tvrdi(Za(901, ukljuceno: false) == null && Za(950) == null && Za(960) == Zvuk.PromenaVeze.NijeUspela, "nikad povezano");
        Spisak.Tvrdi(Za(970, ukljuceno: false) == null && Za(971, povezan: true) == null, "gašenje briše stanje");
        return Task.CompletedTask;
    }

    /// <summary>The frame has its colour on all four sides and leaves the motif alone; the text fits what Windows takes.</summary>
    public static Task OkvirITekst()
    {
        var putanja = Path.Combine(AppContext.BaseDirectory, "Bronxamp.exe");
        using var osnovna = File.Exists(putanja) ? Drawing.Icon.ExtractIcon(putanja, 0, 32)! : (Drawing.Icon)Drawing.SystemIcons.Application.Clone();
        var folder = Spisak.NoviFolder();
        foreach (var (ime, boja) in new[]
        {
            ("zelen", Color.FromRgb(0x3F, 0xB2, 0x7F)), ("zut", Color.FromRgb(0xE8, 0xB3, 0x3A)),
            ("crven", Color.FromRgb(0xD9, 0x4A, 0x3A)), ("siv", Color.FromRgb(0x9A, 0xA1, 0xA7)),
        })
            foreach (int v in new[] { 16, 24, 32 })
            {
                using var slika = IkonaKodSata.Nacrtaj(osnovna, boja, v);
                var ocekivana = Drawing.Color.FromArgb(boja.R, boja.G, boja.B);
                foreach (var (x, y) in new[] { (0, v / 2), (v - 1, v / 2), (v / 2, 0), (v / 2, v - 1) })
                    Spisak.Tvrdi(slika.GetPixel(x, y).ToArgb() == ocekivana.ToArgb(), $"okvir {ime} {v}px na {x},{y}");
                Spisak.Tvrdi(slika.GetPixel(v / 4, v / 2).ToArgb() != ocekivana.ToArgb(), $"okvir {ime} {v}px prekriva motiv");
                slika.Save(Path.Combine(folder, $"ikona-{ime}-{v}.png"));
            }
        Console.WriteLine($"      slike: {folder}");

        Spisak.Tvrdi(IkonaKodSata.Sastavi("Porcelain - Moby", "Nije povezan") == "Porcelain - Moby\nNije povezan", "kratak tekst");
        var dugacak = IkonaKodSata.Sastavi(new string('a', 300), "UnderGRAND: Povezan na server");
        Spisak.Tvrdi(dugacak.Length <= 127 && dugacak.EndsWith("…\nUnderGRAND: Povezan na server"), $"dug naslov: {dugacak.Length}");
        Spisak.Tvrdi(IkonaKodSata.Sastavi(new string('a', 300), new string('b', 300)).Length <= 127, "oba reda duga");
        return Task.CompletedTask;
    }
}
