using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Bronxamp.Sistem;

public sealed record NalogTelefona(string Email, string Role);
public sealed record PrijavljenTelefon(string Id, string Email, string Device, string Ip, DateTimeOffset Created, DateTimeOffset Seen);

/// <summary>Accounts and signed-in phones on the server (folder Server), managed with this computer's token.</summary>
public sealed class ServerTelefona : IDisposable
{
    private readonly HttpClient _http;

    public async Task<bool> MozeMirnaPrijava()
    {
        try { return await _http.GetFromJsonAsync<bool>("idle"); }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException or NotSupportedException)
        {
            // Legacy servers cannot safely accept a second idle login with the same token.
            return false;
        }
    }

    public ServerTelefona(Uri adresa, string token)
    {
        _http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = new Uri(adresa, "api/v1/admin/"), Timeout = TimeSpan.FromSeconds(10) };
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    /// <summary>The token and the passwords travel over this address, so only HTTPS, or this computer for a trial.</summary>
    public static Uri? Adresa(string upisano)
    {
        var tekst = upisano.Trim().TrimEnd('/');
        if (tekst.Length == 0) return null;
        if (!tekst.Contains("://")) tekst = "https://" + tekst;
        return Uri.TryCreate(tekst + "/", UriKind.Absolute, out var u) && u.UserInfo.Length == 0 &&
               (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp && u.IsLoopback) ? u : null;
    }

    /// <summary>A computer's name as it is shown on the server and the phones.</summary>
    /// <summary>
    /// A file made for a computer whose user should not have to type: the https address on one line and the
    /// computer token on another. Whatever else is in it is ignored; a part that is not there comes back empty.
    /// </summary>
    public static (string Adresa, string Token) IzFajla(string tekst)
    {
        var redovi = tekst.Split('\n').Select(r => r.Trim()).ToList();
        return (redovi.FirstOrDefault(r => r.Contains("://") && Adresa(r) != null) ?? "",
            redovi.FirstOrDefault(r => r.Length is >= 32 and <= 200 && r.All(z => char.IsAsciiLetterOrDigit(z) || "+/=_-".Contains(z))) ?? "");
    }

    public static string Ime(string tekst)
    {
        var ime = new string(tekst.Trim().ToLowerInvariant().Where(z => z is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_').Take(30).ToArray());
        return ime.Length >= 2 ? ime : "studio";
    }

    public async Task<List<PrijavljenTelefon>> Uredjaji() => await _http.GetFromJsonAsync<List<PrijavljenTelefon>>("devices") ?? [];

    public async Task<List<NalogTelefona>> Nalozi() => await _http.GetFromJsonAsync<List<NalogTelefona>>("users") ?? [];

    public async Task Izbaci(string id) => (await _http.DeleteAsync($"devices/{Uri.EscapeDataString(id)}")).EnsureSuccessStatusCode();

    /// <summary>Without a password only the role of an existing account changes.</summary>
    public async Task SacuvajNalog(string email, string? password, string role) =>
        (await _http.PutAsJsonAsync($"users/{Uri.EscapeDataString(email)}", new { password, role })).EnsureSuccessStatusCode();

    public async Task ObrisiNalog(string email) => (await _http.DeleteAsync($"users/{Uri.EscapeDataString(email)}")).EnsureSuccessStatusCode();

    public void Dispose() => _http.Dispose();
}
