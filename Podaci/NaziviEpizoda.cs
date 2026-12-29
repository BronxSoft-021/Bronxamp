using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Bronxamp.Podaci;

/// <summary>An episode with its title written the one way, the show it belongs to ("" when to none) and its number.</summary>
public sealed record UredjenaEpizoda(Epizoda Epizoda, string Serija, string ImeSerije, int? Broj);

/// <summary>
/// Titles are typed by hand, every week a little differently. Episodes of one show are all written as
/// "Show #001 – Subtitle". Only what the program shows and saves changes; the feed stays as it is.
/// </summary>
public static partial class NaziviEpizoda
{
    private sealed record Delovi(Epizoda Epizoda, string Ime, int? Broj, string Ostatak);

    // Fewer than this and there is no telling a show from a title with a dash in it.
    private const int NajmanjeUSeriji = 3;

    /// <summary>What makes two spellings one show: accents, capitals, brackets and a subtitle do not.</summary>
    public static string Kljuc(string ime)
    {
        var bez = Zagrada().Replace(ime, " ").ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        var kljuc = Razmaci().Replace(string.Concat(bez.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)), " ").Trim();
        // "MMA - Mala muzička avantura by X" has the subtitle after a dash; "MMMA" is a slip of the finger.
        kljuc = PodnaslovPreAutora().Replace(kljuc.Replace(" bay ", " by "), "");
        return Utrostruceno().Replace(kljuc, "$1$1");
    }

    private static Delovi Rastavi(Epizoda e)
    {
        var t = RedniSpreda().Replace(e.Naslov.Trim(), "");
        string ime = t, ostatak = "";
        int? broj = null;
        if (t.IndexOf('#') is var taraba and >= 0)
        {
            ime = t[..taraba];
            ostatak = t[(taraba + 1)..];
            if (BrojNaPocetku().Match(ostatak) is { Success: true } m && int.TryParse(m.Groups[1].Value, out int n))
                (broj, ostatak) = (n, m.Groups[2].Value);
        }
        else if (Razdvojen().Match(t) is { Success: true } r)
            (ime, ostatak) = (r.Groups[1].Value, r.Groups[2].Value);
        else if (BrojNaKraju().Match(t) is { Success: true } k)
            (ime, broj) = (k.Groups[1].Value, int.Parse(k.Groups[2].Value, CultureInfo.InvariantCulture));
        // "Show - 069 Title": a number with a leading zero is the episode's, even without the sign.
        if (broj == null && BrojSaNulom().Match(ostatak.Trim()) is { Success: true } nula)
            (broj, ostatak) = (int.Parse(nula.Groups[1].Value, CultureInfo.InvariantCulture), nula.Groups[2].Value);
        return new(e, ime.Trim(' ', '-', '–', '—', ':', ','), broj, ostatak.Trim().TrimStart('-', '–', '—', ':', '.', ' '));
    }

    public static IReadOnlyList<UredjenaEpizoda> Uredi(IReadOnlyList<Epizoda> epizode)
    {
        var delovi = epizode.Select(Rastavi).ToList();
        var kljucevi = delovi.Select(d => Kljuc(d.Ime)).ToList();
        // "MMA" alone is "MMA by X", when there is only one such X.
        var isto = new Dictionary<string, string>();
        var svi = kljucevi.Where(k => k.Length > 0).Distinct().ToList();
        foreach (var kratak in svi.Where(k => !k.Contains(" by ")))
            if (svi.Where(k => k.StartsWith(kratak.Split(" - ")[0] + " by ", StringComparison.Ordinal)).Take(2).ToList() is [var puni])
                isto[kratak] = puni;

        var rezultat = epizode.Select(e => new UredjenaEpizoda(e, "", "", null)).ToArray();
        var serije = Enumerable.Range(0, delovi.Count).Where(i => kljucevi[i].Length > 0)
            .GroupBy(i => isto.GetValueOrDefault(kljucevi[i], kljucevi[i])).Where(g => g.Count() >= NajmanjeUSeriji);
        foreach (var serija in serije)
        {
            var ime = Ime(serija.Where(i => kljucevi[i] == serija.Key).Select(i => delovi[i].Ime));
            var brojevi = serija.ToDictionary(i => i, i => delovi[i].Broj);
            // The written numbers are kept, gaps and all, when most episodes have one. Otherwise the date counts.
            if (brojevi.Values.Count(b => b != null) * 2 >= brojevi.Count)
            {
                if (!brojevi.ContainsValue(1))
                    foreach (var i in serija.Where(i => brojevi[i] == null && delovi[i].Ostatak.Contains("pilot", StringComparison.OrdinalIgnoreCase)).Take(1))
                        brojevi[i] = 1;
            }
            else
            {
                int n = 0;
                foreach (var i in serija.OrderBy(i => epizode[i].Datum).ThenByDescending(i => i)) brojevi[i] = ++n;
            }
            foreach (var i in serija)
            {
                var naslov = brojevi[i] is { } b ? $"{ime} #{b:000}" : ime;
                if (delovi[i].Ostatak.Length > 0) naslov += " – " + delovi[i].Ostatak;
                rezultat[i] = new(epizode[i] with { Naslov = naslov }, serija.Key, ime, brojevi[i]);
            }
        }
        return rezultat;
    }

    // Of all the ways a show was written: without slips, with the most accents, then the fewest capitals.
    private static string Ime(IEnumerable<string> pisanja)
    {
        var ime = pisanja
            .Select(p => Razmaci().Replace(PodnaslovPreAutora().Replace(Zagrada().Replace(p, " "), ""), " ").Trim().Replace(" bay ", " by "))
            .GroupBy(p => p)
            .OrderBy(g => Utrostruceno().IsMatch(g.Key))
            .ThenByDescending(g => g.Key.Count(c => c > 127 && char.IsLetter(c)))
            .ThenBy(g => (double)g.Key.Count(char.IsUpper) / g.Key.Length)
            .ThenByDescending(g => g.Count())
            .First().Key;

        // A name typed all in capitals ("GARAŽA") gets one capital; short ones are abbreviations ("MMA").
        int by = ime.IndexOf(" by ", StringComparison.OrdinalIgnoreCase);
        var (glava, rep) = by < 0 ? (ime, "") : (ime[..by], ime[by..]);
        if (!glava.Any(char.IsLower) && glava.Count(char.IsLetter) > 3)
            glava = glava[..1] + glava[1..].ToLower(CultureInfo.CurrentCulture);
        return glava + rep;
    }

    [GeneratedRegex(@"\([^)]*\)")] private static partial Regex Zagrada();
    [GeneratedRegex(@"\s+")] private static partial Regex Razmaci();
    [GeneratedRegex(@"\s[-–:]\s.*?(?= by )")] private static partial Regex PodnaslovPreAutora();
    [GeneratedRegex(@"(\p{L})\1{2,}")] private static partial Regex Utrostruceno();
    [GeneratedRegex(@"^\d{1,3}\s*[-–]\s+(?=\p{L})")] private static partial Regex RedniSpreda();
    [GeneratedRegex(@"^\s*(\d{1,4})(.*)$", RegexOptions.Singleline)] private static partial Regex BrojNaPocetku();
    [GeneratedRegex(@"^(0\d{1,2})(?!\d)(.*)$", RegexOptions.Singleline)] private static partial Regex BrojSaNulom();
    [GeneratedRegex(@"^(.+?)(?:\s+[-–]\s+|\s*:\s+)(.+)$")] private static partial Regex Razdvojen();
    [GeneratedRegex(@"^(.*?\D)\s+(\d{1,3})$")] private static partial Regex BrojNaKraju();
}
