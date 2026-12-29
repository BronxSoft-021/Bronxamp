using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Bronxamp.Podaci;

public sealed record Epizoda(string Naslov, string Opis, DateTime? Datum, double Trajanje, string Adresa);

public sealed record Podkast(string Naziv, IReadOnlyList<Epizoda> Epizode);

/// <summary>Reads a podcast's RSS feed and downloads its episodes. Both are input from strangers.</summary>
public static class Podkasti
{
    private const long NajveciFeed = 30_000_000, NajvecaEpizoda = 2_000_000_000;
    private static readonly XNamespace Itunes = "http://www.itunes.com/dtds/podcast-1.0.dtd";
    private static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };

    public static string Folder => Path.Combine(Putanje.Podaci, "podkasti");

    public static bool JeAdresa(string tekst) =>
        Uri.TryCreate(tekst, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps);

    private static string Otisak(string adresa) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(adresa)))[..10];

    private static string Kes(string adresa) => Path.Combine(Folder, Otisak(adresa) + ".xml");

    public static Podkast Procitaj(Stream xml)
    {
        using var citac = XmlReader.Create(xml, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
        var kanal = XDocument.Load(citac).Root?.Element("channel") ?? throw new InvalidDataException("not an RSS feed");
        var epizode = new List<Epizoda>();
        foreach (var stavka in kanal.Elements("item"))
        {
            var adresa = stavka.Element("enclosure")?.Attribute("url")?.Value.Trim() ?? "";
            var naslov = Cist(stavka.Element("title")?.Value);
            if (naslov.Length == 0 || !JeAdresa(adresa)) continue;
            // Feeds often name the wrong weekday, which would make the whole date unreadable.
            DateTime? datum = DateTimeOffset.TryParse(Regex.Replace(stavka.Element("pubDate")?.Value ?? "", @"^\s*\p{L}+,\s*", ""), CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                ? d.LocalDateTime : null;
            epizode.Add(new Epizoda(naslov, Cist(stavka.Element("description")?.Value), datum,
                Sekunde(stavka.Element(Itunes + "duration")?.Value), adresa));
        }
        return new Podkast(Cist(kanal.Element("title")?.Value), [.. epizode.OrderByDescending(e => e.Datum ?? DateTime.MinValue)]);
    }

    private static string Cist(string? tekst)
    {
        if (string.IsNullOrWhiteSpace(tekst)) return "";
        var bez = WebUtility.HtmlDecode(Regex.Replace(tekst, "<[^>]*>", " "));
        return Regex.Replace(bez, @"\s+", " ").Trim();
    }

    /// <summary>"3401", "56:50" or "03:10:39".</summary>
    public static double Sekunde(string? tekst)
    {
        double ukupno = 0;
        foreach (var deo in (tekst ?? "").Trim().Split(':'))
        {
            if (!double.TryParse(deo, NumberStyles.Float, CultureInfo.InvariantCulture, out var broj) || broj < 0) return 0;
            ukupno = ukupno * 60 + broj;
        }
        return ukupno;
    }

    public static Podkast? IzKesa(string adresa)
    {
        try
        {
            if (!File.Exists(Kes(adresa))) return null;
            using var f = File.OpenRead(Kes(adresa));
            return Procitaj(f);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException or InvalidDataException)
        {
            return null;
        }
    }

    public static bool Zastareo(string adresa) =>
        !File.Exists(Kes(adresa)) || DateTime.UtcNow - File.GetLastWriteTimeUtc(Kes(adresa)) > TimeSpan.FromMinutes(15);

    /// <summary>Fetches the feed and keeps a copy, so the list is there without the internet too.</summary>
    public static async Task<Podkast> Preuzmi(string adresa)
    {
        using var rok = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var memorija = new MemoryStream();
        await Prenesi(adresa, memorija, NajveciFeed, rok, null);
        memorija.Position = 0;
        var podkast = Procitaj(memorija);
        Directory.CreateDirectory(Folder);
        await File.WriteAllBytesAsync(Kes(adresa), memorija.ToArray());
        return podkast;
    }

    public static void Zaboravi(string adresa)
    {
        try { File.Delete(Kes(adresa)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static string Ime(string tekst)
    {
        var ime = string.Concat(tekst.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? ' ' : c));
        ime = Regex.Replace(ime, @"\s+", " ").Trim().TrimEnd('.');
        return ime.Length == 0 ? "podkast" : ime.Length > 90 ? ime[..90].TrimEnd(' ', '.') : ime;
    }

    /// <summary>Where an episode is kept. The file name is what the schedule shows, so it is the title.</summary>
    public static string Fajl(string podkast, Epizoda e)
    {
        var kraj = Uri.TryCreate(e.Adresa, UriKind.Absolute, out var u) ? Path.GetExtension(u.AbsolutePath).ToLowerInvariant() : "";
        if (kraj is not (".mp3" or ".m4a" or ".ogg" or ".opus" or ".flac" or ".wav")) kraj = ".mp3";
        // The folder of the address keeps two episodes with one title apart.
        var mapa = Path.Combine(Folder, Ime(podkast), Otisak(e.Adresa));
        // Downloaded already, perhaps under the title as it was written before.
        if (Directory.Exists(mapa) && Directory.EnumerateFiles(mapa, "*" + kraj).FirstOrDefault() is { } skinut) return skinut;
        return Path.Combine(mapa, Ime(e.Naslov) + kraj);
    }

    /// <summary>Downloads to a side file first: a broken download must never look like an episode.</summary>
    public static async Task Skini(string adresa, string fajl, Action<double> napredak)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(fajl)!);
        var deo = fajl + ".deo";
        try
        {
            using var rok = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            await using (var izlaz = File.Create(deo))
                await Prenesi(adresa, izlaz, NajvecaEpizoda, rok, napredak);
            File.Move(deo, fajl, true);
        }
        finally
        {
            if (File.Exists(deo)) File.Delete(deo);
        }
    }

    // The time limit is on silence, not on the whole transfer: a three-hour show takes a while.
    private static async Task Prenesi(string adresa, Stream izlaz, long najvise, CancellationTokenSource rok, Action<double>? napredak)
    {
        using var odgovor = await Http.GetAsync(adresa, HttpCompletionOption.ResponseHeadersRead, rok.Token);
        odgovor.EnsureSuccessStatusCode();
        long duzina = odgovor.Content.Headers.ContentLength ?? 0, stiglo = 0;
        if (duzina > najvise) throw new InvalidDataException("too large");
        await using var ulaz = await odgovor.Content.ReadAsStreamAsync(rok.Token);
        var komad = new byte[81920];
        for (int n; (n = await ulaz.ReadAsync(komad, rok.Token)) > 0;)
        {
            if ((stiglo += n) > najvise) throw new InvalidDataException("too large");
            await izlaz.WriteAsync(komad.AsMemory(0, n), rok.Token);
            rok.CancelAfter(TimeSpan.FromSeconds(60));
            if (duzina > 0) napredak?.Invoke((double)stiglo / duzina);
        }
        if (duzina > 0 && stiglo < duzina) throw new IOException("cut short");
    }
}
