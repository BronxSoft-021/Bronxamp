using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Bronxamp.Podaci;

public sealed record GoogleTermin(string Naziv, DateTime Pocetak, DateTime Kraj);

public static class GoogleKalendar
{
    public static string Kljuc(string naziv)
    {
        var slova = naziv.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray();
        return Regex.Replace(new string(slova).ToLowerInvariant(), @"[^\p{L}\p{N}]+", " ").Trim();
    }

    public static string Veza(string naziv) => Kljuc(naziv.Split(':', 2)[0]);

    public static string? PredloziIzvor(string naziv, IEnumerable<string> folderi, IEnumerable<string> fajlovi)
    {
        var trazeno = Kljuc(naziv);
        if (trazeno.Length == 0) return null;

        var serija = Veza(naziv);
        var epizoda = Regex.Match(naziv, @"#\s*([0-9]+)\s*$");
        var reci = trazeno.Split(' ');
        var izvori = folderi.Select(p => (Putanja: p, Ime: Path.GetFileName(Path.TrimEndingDirectorySeparator(p)), Folder: true))
            .Concat(fajlovi.Select(p => (Putanja: p, Ime: Path.GetFileNameWithoutExtension(p), Folder: false)));
        var poklapanja = izvori.DistinctBy(p => p.Putanja, StringComparer.OrdinalIgnoreCase)
            .Select(p =>
            {
                var ime = Kljuc(p.Ime);
                int ocena = OcenaIzvora(ime, trazeno, serija, epizoda);
                var delimicno = ocena == 0 && p.Folder && !epizoda.Success ? OcenaReci(ime, reci) : default;
                return (p.Putanja, Ocena: (ocena, delimicno));
            })
            .Where(p => p.Ocena != default).OrderByDescending(p => p.Ocena).Take(2).ToList();
        return poklapanja.Count > 0 && (poklapanja.Count == 1 || poklapanja[0].Ocena != poklapanja[1].Ocena)
            ? poklapanja[0].Putanja : null;
    }

    private static (int Tacne, int Slicne, int Razlika) OcenaReci(string ime, string[] trazeneReci)
    {
        var reci = ime.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (!reci.Where(r => r.Any(char.IsDigit)).SequenceEqual(trazeneReci.Where(r => r.Any(char.IsDigit))))
            return default;

        if (reci.Length == 1 && trazeneReci.Length == 1 && Math.Min(reci[0].Length, trazeneReci[0].Length) >= 7)
        {
            int razlika = BrojIzmena(reci[0], trazeneReci[0]);
            return razlika == 1 ? (0, 1, -razlika) : default;
        }

        var preostale = trazeneReci.Where(r => !r.Any(char.IsDigit)).ToHashSet();
        var reciFoldera = reci.Where(r => !r.Any(char.IsDigit)).Distinct().ToArray();
        var nepodudarne = reciFoldera.Where(r => !preostale.Remove(r)).ToArray();
        int tacne = reciFoldera.Length - nepodudarne.Length;
        int slicne = 0;
        int ukupnaRazlika = 0;
        foreach (string rec in nepodudarne)
        {
            var bliske = preostale.Select(r => (Rec: r, Razlika: BrojIzmena(rec, r)))
                .Where(r => r.Razlika > 0).OrderBy(r => r.Razlika).Take(2).ToArray();
            if (bliske.Length == 0 || (bliske.Length == 2 && bliske[0].Razlika == bliske[1].Razlika)) continue;
            preostale.Remove(bliske[0].Rec);
            slicne++;
            ukupnaRazlika += bliske[0].Razlika;
        }

        int ukupno = tacne + slicne;
        return tacne >= 1 && ukupno >= 2
            && (slicne > 0 || nepodudarne.Length == 0 || preostale.Count == 0)
            && ukupno * 2 > Math.Max(reciFoldera.Length, ukupno + preostale.Count)
            ? (tacne, slicne, -ukupnaRazlika) : default;
    }

    private static int BrojIzmena(string a, string b)
    {
        int duzina = Math.Min(a.Length, b.Length);
        int dozvoljeno = duzina >= 8 ? 2 : duzina >= 5 ? 1 : 0;
        if (dozvoljeno == 0 || Math.Abs(a.Length - b.Length) > dozvoljeno) return 0;

        var udaljenost = new int[a.Length + 1, b.Length + 1];
        for (int i = 0; i <= a.Length; i++) udaljenost[i, 0] = i;
        for (int j = 0; j <= b.Length; j++) udaljenost[0, j] = j;
        for (int i = 1; i <= a.Length; i++)
        for (int j = 1; j <= b.Length; j++)
        {
            int zamena = udaljenost[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
            udaljenost[i, j] = Math.Min(zamena, 1 + Math.Min(udaljenost[i - 1, j], udaljenost[i, j - 1]));
            if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                udaljenost[i, j] = Math.Min(udaljenost[i, j], udaljenost[i - 2, j - 2] + 1);
        }
        int razlika = udaljenost[a.Length, b.Length];
        return razlika <= dozvoljeno ? razlika : 0;
    }

    private static int OcenaIzvora(string ime, string trazeno, string serija, Match epizoda)
    {
        if (ime == trazeno) return 6;
        if (ime.StartsWith(trazeno + " ", StringComparison.Ordinal)) return 5;
        if ((" " + ime + " ").Contains(" " + trazeno + " ", StringComparison.Ordinal)) return 4;

        if (epizoda.Success && trazeno.StartsWith("metronom ", StringComparison.Ordinal))
        {
            var broj = Regex.Match(ime, @"^metronom (?:cuka )?([0-9]+)(?: |$)");
            return broj.Success && broj.Groups[1].Value.TrimStart('0') == epizoda.Groups[1].Value.TrimStart('0') ? 3 : 0;
        }

        if (serija != trazeno && serija.Length > 0)
        {
            if (ime.StartsWith(serija + " ", StringComparison.Ordinal)
                && trazeno.StartsWith(ime + " ", StringComparison.Ordinal)) return 3;
            if (ime == serija) return 2;
            if (ime.StartsWith(serija + " ", StringComparison.Ordinal)) return 1;
        }

        return trazeno == "hard core hour" && Regex.IsMatch(ime, @"^hard core (?:volume|vol) [0-9]+(?: |$)") ? 1 : 0;
    }
}
