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
        var izvori = folderi.Select(p => (Putanja: p, Ime: Path.GetFileName(p)))
            .Concat(fajlovi.Select(p => (Putanja: p, Ime: Path.GetFileNameWithoutExtension(p))));
        var poklapanja = izvori.DistinctBy(p => p.Putanja, StringComparer.OrdinalIgnoreCase)
            .Select(p => (p.Putanja, Ocena: OcenaIzvora(Kljuc(p.Ime), trazeno, serija, epizoda)))
            .Where(p => p.Ocena > 0).OrderByDescending(p => p.Ocena).Take(2).ToList();
        return poklapanja.Count > 0 && (poklapanja.Count == 1 || poklapanja[0].Ocena > poklapanja[1].Ocena)
            ? poklapanja[0].Putanja : null;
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
