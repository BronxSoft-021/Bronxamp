using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Bronxamp.Podaci;

public sealed record GoogleTermin(string Naziv, DateTime Pocetak, DateTime Kraj);

public static class GoogleKalendar
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    public static List<GoogleTermin> Termini(string json, DateTime datum)
    {
        using var dokument = JsonDocument.Parse(json);
        var rezultat = new List<GoogleTermin>();
        foreach (var e in dokument.RootElement.GetProperty("items").EnumerateArray())
        {
            string? naziv = e.TryGetProperty("summary", out var summary) ? summary.GetString()?.Trim() : null;
            if (string.IsNullOrEmpty(naziv) || naziv.StartsWith("AUTO DJ", StringComparison.OrdinalIgnoreCase)
                || e.TryGetProperty("status", out var status) && status.GetString() == "cancelled") continue;
            if (!Vreme(e, "start", out var od) || !Vreme(e, "end", out var doVremena)
                || od.Date != datum.Date || doVremena <= od || doVremena > od.Date.AddDays(1)) continue;
            rezultat.Add(new(naziv, od, doVremena));
        }
        return rezultat.Distinct().OrderBy(e => e.Pocetak).ToList();
    }

    private static bool Vreme(JsonElement e, string kljuc, out DateTime lokalno)
    {
        lokalno = default;
        if (!e.TryGetProperty(kljuc, out var vrednost) || !vrednost.TryGetProperty("dateTime", out var vreme)
            || !DateTimeOffset.TryParse(vreme.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var t)) return false;
        lokalno = t.LocalDateTime;
        return true;
    }

    public static string Kljuc(string naziv)
    {
        var slova = naziv.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray();
        return Regex.Replace(new string(slova).ToLowerInvariant(), @"[^\p{L}\p{N}]+", " ").Trim();
    }

    public static string Veza(string naziv) => Kljuc(naziv.Split(':', 2)[0]);

    public static string? PredloziFolder(string naziv, IEnumerable<string> folderi) =>
        PredloziIzvor(naziv, folderi, []);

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

    public static async Task<List<GoogleTermin>> Ucitaj(string konfiguracija, DateTime datum, CancellationToken otkaz)
    {
        using var client = JsonDocument.Parse(await File.ReadAllTextAsync(konfiguracija, otkaz));
        var installed = client.RootElement.GetProperty("installed");
        var id = installed.GetProperty("client_id").GetString()!;
        var secret = installed.GetProperty("client_secret").GetString()!;
        string verifier = Base64Url(RandomNumberGenerator.GetBytes(32));
        string state = Base64Url(RandomNumberGenerator.GetBytes(32));

        // Only the browser callback is accepted on the loopback address.
        var probniPort = new TcpListener(IPAddress.Loopback, 0);
        probniPort.Start();
        var port = ((IPEndPoint)probniPort.LocalEndpoint).Port;
        probniPort.Stop();
        string redirect = $"http://127.0.0.1:{port}/";
        using var slusalac = new HttpListener();
        slusalac.Prefixes.Add(redirect);
        slusalac.Start();

        string upit = Upit(new()
        {
            ["client_id"] = id, ["redirect_uri"] = redirect, ["response_type"] = "code",
            ["scope"] = "https://www.googleapis.com/auth/calendar.events.readonly",
            ["state"] = state, ["code_challenge_method"] = "S256",
            ["code_challenge"] = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))),
        });
        Process.Start(new ProcessStartInfo("https://accounts.google.com/o/oauth2/v2/auth?" + upit) { UseShellExecute = true });
        string code;
        while (true)
        {
            var odgovor = await slusalac.GetContextAsync().WaitAsync(otkaz);
            var podaci = odgovor.Request.QueryString;
            bool validan = podaci["state"] == state;
            var poruka = Encoding.UTF8.GetBytes(validan
                ? "Bronxamp: return to the application. / Vratite se u aplikaciju."
                : "Bronxamp: invalid request.");
            odgovor.Response.StatusCode = validan ? 200 : 400;
            odgovor.Response.ContentType = "text/plain; charset=utf-8";
            odgovor.Response.ContentLength64 = poruka.Length;
            await odgovor.Response.OutputStream.WriteAsync(poruka, otkaz);
            odgovor.Response.Close();
            if (!validan) continue;
            code = podaci["code"] ?? throw new OperationCanceledException();
            break;
        }

        using var forma = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = id, ["client_secret"] = secret, ["code"] = code,
            ["code_verifier"] = verifier, ["redirect_uri"] = redirect, ["grant_type"] = "authorization_code",
        });
        using var token = await Http.PostAsync("https://oauth2.googleapis.com/token", forma, otkaz);
        token.EnsureSuccessStatusCode();
        using var pristup = JsonDocument.Parse(await token.Content.ReadAsStringAsync(otkaz));
        string? accessToken = pristup.RootElement.GetProperty("access_token").GetString();

        var parametri = new Dictionary<string, string>
        {
            ["timeMin"] = new DateTimeOffset(datum.Date).ToString("O"),
            ["timeMax"] = new DateTimeOffset(datum.Date.AddDays(1)).ToString("O"),
            ["singleEvents"] = "true", ["orderBy"] = "startTime",
            ["fields"] = "nextPageToken,items(summary,start,end,status)",
        };
        var termini = new List<GoogleTermin>();
        do
        {
            using var zahtev = new HttpRequestMessage(HttpMethod.Get,
                "https://www.googleapis.com/calendar/v3/calendars/primary/events?" + Upit(parametri));
            zahtev.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var strana = await Http.SendAsync(zahtev, otkaz);
            strana.EnsureSuccessStatusCode();
            string json = await strana.Content.ReadAsStringAsync(otkaz);
            termini.AddRange(Termini(json, datum));
            using var lista = JsonDocument.Parse(json);
            if (!lista.RootElement.TryGetProperty("nextPageToken", out var sledeca) || sledeca.GetString() is not { Length: > 0 } oznaka) break;
            parametri["pageToken"] = oznaka;
        } while (true);
        return termini.Distinct().OrderBy(e => e.Pocetak).ToList();
    }

    private static string Upit(Dictionary<string, string> parametri) => string.Join("&",
        parametri.Select(p => Uri.EscapeDataString(p.Key) + "=" + Uri.EscapeDataString(p.Value)));

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
