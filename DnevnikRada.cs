using System.Globalization;

namespace Bronxamp;

public enum VrstaZapisaRada { Dogadjaj, Greska, Detalj, Oznaka }

public sealed record ZapisRada(DateTimeOffset Vreme, VrstaZapisaRada Vrsta, string Opis);

/// <summary>
/// What the program did and what went wrong, shared by the player and background workers. Every entry goes to
/// a file of its day at once, so last night can be read in the morning, also after a crash. Must never throw.
/// </summary>
public static class DnevnikRada
{
    public const int DanaNaDisku = 30;
    private const int NajviseUMemoriji = 5000;

    /// <summary>
    /// Errors are kept apart, the oldest ones first: a fault that repeats without end must not push the first
    /// error out of the count. What comes past this many is only counted.
    /// </summary>
    internal const int NajviseGresaka = 100_000;
    private const string FormatFajla = "yyyy-MM-dd";

    private static readonly object Brava = new();

    /// <summary>Today and yesterday, from the disk, then everything written since.</summary>
    private static readonly Queue<ZapisRada> Zapisi = new();

    private static readonly List<DateTimeOffset> Greske = [];

    private static int _gresakaPreko;

    /// <summary>Entries the disk refused. They are shown from here, since the day's file does not have them.</summary>
    private static readonly List<ZapisRada> NisuNaDisku = [];

    private static long _revizija;

    static DnevnikRada()
    {
        foreach (var z in Ucitaj(DateTime.Today.AddDays(-1)).Concat(Ucitaj(DateTime.Today)))
        {
            if (Zapisi.Count == NajviseUMemoriji) Zapisi.Dequeue();
            Zapisi.Enqueue(z);
            if (z.Vrsta != VrstaZapisaRada.Greska) continue;
            if (Greske.Count < NajviseGresaka) Greske.Add(z.Vreme);
            else _gresakaPreko++;
        }
    }

    public static long Revizija => Interlocked.Read(ref _revizija);

    /// <summary>An error was written down. Called on whatever thread it happened on.</summary>
    public static event Action? NovaGreska;

    public static void Upisi(VrstaZapisaRada vrsta, string opis)
    {
        var zapis = new ZapisRada(DateTimeOffset.Now, vrsta, opis.ReplaceLineEndings(" "));
        lock (Brava)
        {
            if (Zapisi.Count == NajviseUMemoriji) Zapisi.Dequeue();
            Zapisi.Enqueue(zapis);
            if (vrsta == VrstaZapisaRada.Greska)
            {
                if (Greske.Count < NajviseGresaka) Greske.Add(zapis.Vreme);
                else _gresakaPreko++;
            }
            Interlocked.Increment(ref _revizija);
            try
            {
                Directory.CreateDirectory(Putanje.DnevnikRada);
                File.AppendAllText(Fajl(zapis.Vreme.LocalDateTime), ULiniju(zapis) + Environment.NewLine);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (NisuNaDisku.Count == NajviseUMemoriji) NisuNaDisku.RemoveAt(0);
                NisuNaDisku.Add(zapis);
            }
        }
        if (vrsta == VrstaZapisaRada.Greska) NovaGreska?.Invoke();
    }

    public static ZapisRada[] Snimak()
    {
        lock (Brava) return Zapisi.ToArray();
    }

    public static ZapisRada[] PoslednjihDesetMinuta(DateTimeOffset sada)
    {
        var od = sada.AddMinutes(-10);
        return Snimak().Where(z => z.Vreme >= od && z.Vreme <= sada).ToArray();
    }

    /// <summary>
    /// One day, oldest first, all of it from its file (memory holds only the last entries), with what the disk
    /// refused added back. Read under the lock, so a line being written is not read half way.
    /// </summary>
    public static ZapisRada[] ZaDan(DateTime dan)
    {
        lock (Brava)
        {
            var naDisku = Ucitaj(dan);
            var odbijeno = NisuNaDisku.Where(z => z.Vreme.LocalDateTime.Date == dan.Date).ToList();
            return odbijeno.Count == 0 ? naDisku : naDisku.Concat(odbijeno).OrderBy(z => z.Vreme).ToArray();
        }
    }

    /// <summary>Days that can be opened, newest first. Today is always there.</summary>
    public static List<DateTime> Dani() => DaniNaDisku().Append(DateTime.Today).Distinct().OrderDescending().ToList();

    /// <summary>Errors since the log was last looked at (from yesterday on). Those past the limit are newer than all kept ones.</summary>
    public static int GresakaOd(DateTimeOffset? pregledano)
    {
        lock (Brava) return Greske.Count(v => pregledano == null || v > pregledano) + _gresakaPreko;
    }

    /// <summary>The oldest error nobody has looked at: the log opens on its day.</summary>
    public static DateTimeOffset? PrvaGreskaOd(DateTimeOffset? pregledano)
    {
        lock (Brava)
        {
            foreach (var v in Greske)
                if (pregledano == null || v > pregledano) return v;
            return null;
        }
    }

    /// <summary>Removes this log's own files older than <see cref="DanaNaDisku"/> days, and nothing else.</summary>
    public static void ObrisiStare(DateTime danas)
    {
        foreach (var dan in DaniNaDisku().Where(d => d <= danas.Date.AddDays(-DanaNaDisku)))
        {
            try { File.Delete(Fajl(dan)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    public static string ULiniju(ZapisRada z) => $"{z.Vreme.ToString("O", CultureInfo.InvariantCulture)}\t{z.Vrsta}\t{z.Opis}";

    /// <summary>Null for a line cut short by a crash.</summary>
    public static ZapisRada? IzLinije(string linija) =>
        linija.Split('\t', 3) is [var vreme, var vrsta, var opis]
        && DateTimeOffset.TryParseExact(vreme, "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out var kad)
        && Enum.TryParse<VrstaZapisaRada>(vrsta, out var v)
            ? new ZapisRada(kad, v, opis) : null;

    private static string Fajl(DateTime dan) =>
        Path.Combine(Putanje.DnevnikRada, dan.ToString(FormatFajla, CultureInfo.InvariantCulture) + ".txt");

    private static List<DateTime> DaniNaDisku()
    {
        var dani = new List<DateTime>();
        try
        {
            if (!Directory.Exists(Putanje.DnevnikRada)) return dani;
            foreach (var f in Directory.EnumerateFiles(Putanje.DnevnikRada, "*.txt"))
                if (DateTime.TryParseExact(Path.GetFileNameWithoutExtension(f), FormatFajla, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dan))
                    dani.Add(dan);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return dani;
    }

    private static ZapisRada[] Ucitaj(DateTime dan)
    {
        try
        {
            var fajl = Fajl(dan);
            return File.Exists(fajl) ? File.ReadLines(fajl).Select(IzLinije).OfType<ZapisRada>().ToArray() : [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}
