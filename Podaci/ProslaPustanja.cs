using System.Globalization;

namespace Bronxamp.Podaci;

/// <summary>When something was last on air, read from the logs of what was played. The library knows only its own
/// songs; the songs of a day come from the schedule folder, so the logs are the one place that knows them all.</summary>
public static class ProslaPustanja
{
    /// <summary>"Artist - Title" to the times it was played, from the newest daily logs.</summary>
    public static Dictionary<string, List<DateTime>> Ucitaj(string folder, IEnumerable<string> vrste, int dana = 60)
    {
        var sve = new Dictionary<string, List<DateTime>>(StringComparer.OrdinalIgnoreCase);
        if (!Directory.Exists(folder)) return sve;
        var pocetci = vrste.Select(v => v.PadRight(13) + " ").ToList();
        try
        {
            foreach (var fajl in Directory.EnumerateFiles(folder, "*.txt").OrderDescending().Take(dana))
            {
                if (!DateTime.TryParseExact(Path.GetFileNameWithoutExtension(fajl), "yyyy-MM-dd",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var datum)) continue;
                foreach (var red in File.ReadLines(fajl))
                {
                    if (red.Length < 11 || !TimeSpan.TryParseExact(red[..8], @"hh\:mm\:ss", CultureInfo.InvariantCulture, out var vreme)) continue;
                    var ostatak = red[10..];
                    if (pocetci.FirstOrDefault(p => ostatak.StartsWith(p, StringComparison.Ordinal)) is not { } pocetak) continue;
                    var opis = ostatak[pocetak.Length..];
                    int zadato = opis.IndexOf("  [", StringComparison.Ordinal);
                    if (zadato >= 0) opis = opis[..zadato];
                    if (!sve.TryGetValue(opis, out var kada)) sve[opis] = kada = [];
                    kada.Add(datum + vreme);
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Dnevnik.Greska("Čitanje dnevnika emitovanog", ex);
        }
        return sve;
    }

    /// <summary>The last time before the item's own start; ten minutes before it, so a played item does not list itself.</summary>
    public static DateTime? Poslednje(IReadOnlyDictionary<string, List<DateTime>> pustanja, string opis, DateTime pocetak)
    {
        if (!pustanja.TryGetValue(opis, out var kada)) return null;
        var ranije = kada.Where(k => k < pocetak.AddMinutes(-10)).ToList();
        return ranije.Count == 0 ? null : ranije.Max();
    }
}
