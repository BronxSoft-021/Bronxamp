using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Bronxamp.Sistem;

/// <summary>
/// The open connection from this computer to the server: state goes out, commands come in. Everything happens in
/// the background and nothing in the player ever waits for it.
/// </summary>
public sealed class HostVeza : IDisposable
{
    private readonly Uri _adresa;
    private readonly string _token, _ime;
    private readonly Func<int> _prioritet;
    private readonly CancellationTokenSource _kraj = new();
    private readonly SemaphoreSlim _slanje = new(1);
    private volatile ClientWebSocket? _ws;
    private volatile bool _gotovo;

    /// <summary>The server's clock minus this one.</summary>
    public TimeSpan Pomak { get; private set; }
    public bool Povezan => _ws != null;

    /// <summary>Raised on a background thread.</summary>
    public event Action<JsonObject>? Komanda;
    /// <summary>A new connection: the next state has to go whole.</summary>
    public event Action? Spojen;
    /// <summary>Once per outage, with the reason.</summary>
    public event Action<string>? Prekid;
    public event Action? Pripravnost;

    public HostVeza(Uri server, string token, string ime, Func<bool> zauzet)
        : this(server, token, ime, () => zauzet() ? 2 : 0) { }

    public HostVeza(Uri server, string token, string ime, Func<int> prioritet)
    {
        var u = new UriBuilder(new Uri(server, "api/v1/ws")) { Scheme = server.Scheme == Uri.UriSchemeHttps ? "wss" : "ws" };
        _adresa = u.Uri;
        (_token, _ime, _prioritet) = (token, ime, prioritet);
    }

    public void Pokreni() => _ = Task.Run(Radi);

    private async Task Radi()
    {
        int cekanje = 1;
        bool javljeno = false;
        bool ceka = false;
        while (!_kraj.IsCancellationRequested && !_gotovo)
        {
            string razlog = "";
            bool podrzavaPrioritet = false;
            int zahtev = _prioritet();
            using var ws = new ClientWebSocket();
            try
            {
                ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(5);
                ws.Options.KeepAliveTimeout = TimeSpan.FromSeconds(15);
                using (var rok = CancellationTokenSource.CreateLinkedTokenSource(_kraj.Token))
                {
                    rok.CancelAfter(TimeSpan.FromSeconds(10));
                    await ws.ConnectAsync(_adresa, rok.Token);
                    var poslato = DateTimeOffset.UtcNow;
                    zahtev = _prioritet();
                    await Salji(ws, new JsonObject { ["v"] = 1, ["type"] = "auth", ["kind"] = "host", ["token"] = _token, ["name"] = _ime, ["busy"] = zahtev >= 2, ["priority"] = zahtev });
                    var odgovor = await Primi(ws, rok.Token);
                    podrzavaPrioritet = odgovor?["standby"]?.GetValue<bool>() == true;
                    if (odgovor?["type"]?.ToString() != "auth.ok")
                        throw new WebSocketException(odgovor?["code"]?.ToString() ?? ws.CloseStatusDescription ?? "auth");
                    var sredina = poslato + (DateTimeOffset.UtcNow - poslato) / 2;
                    Pomak = DateTimeOffset.TryParse(odgovor["serverTime"]?.ToString(), out var s) ? s - sredina : TimeSpan.Zero;
                }
                _ws = ws;
                ceka = false;
                cekanje = 1;
                javljeno = false;
                Spojen?.Invoke();
                while (await Primi(ws, _kraj.Token) is { } p)
                    if (p["type"]?.ToString() == "command.execute") Komanda?.Invoke(p);
                razlog = ws.CloseStatusDescription ?? "";
            }
            catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or JsonException or System.Net.Http.HttpRequestException or ObjectDisposedException or InvalidOperationException)
            {
                razlog = ex.Message;
            }
            finally
            {
                _ws = null;
            }
            if (_kraj.IsCancellationRequested || _gotovo) return;
            if (razlog is "replaced" or "HOST_ALREADY_ACTIVE" or "another computer is on")
            {
                if (!ceka) Pripravnost?.Invoke();
                ceka = true;
                // Old servers replace even a live host on every login with the same token.
                // Yield until this studio starts a new, higher-priority activity.
                int prethodni = razlog == "replaced" ? _prioritet() : Math.Min(zahtev, _prioritet());
                try
                {
                    for (int i = 0; !_gotovo; i++)
                    {
                        var sada = _prioritet();
                        if (sada > prethodni || (i >= (sada >= 3 ? 3 : 10) && sada > 0 && (podrzavaPrioritet || razlog != "replaced"))) break;
                        prethodni = sada;
                        await Task.Delay(400, _kraj.Token);
                    }
                }
                catch (OperationCanceledException) { return; }
                continue;
            }
            if (!javljeno) Prekid?.Invoke(razlog);
            javljeno = true;
            try { await Task.Delay(TimeSpan.FromSeconds(cekanje + Random.Shared.NextDouble()), _kraj.Token); }
            catch (OperationCanceledException) { return; }
            cekanje = Math.Min(cekanje * 2, 30);
        }
    }

    private static async Task<JsonObject?> Primi(ClientWebSocket ws, CancellationToken prekid)
    {
        using var sve = new MemoryStream();
        var deo = new byte[4096];
        while (true)
        {
            var r = await ws.ReceiveAsync(deo.AsMemory(), prekid);
            if (r.MessageType != WebSocketMessageType.Text || sve.Length + r.Count > 16 * 1024) return null;
            sve.Write(deo, 0, r.Count);
            if (r.EndOfMessage) return JsonNode.Parse(sve.ToArray()) as JsonObject;
        }
    }

    private async Task Salji(ClientWebSocket ws, JsonObject poruka)
    {
        await _slanje.WaitAsync(_kraj.Token).ConfigureAwait(false);
        try
        {
            using var rok = new CancellationTokenSource(TimeSpan.FromSeconds(8));
            await ws.SendAsync(Encoding.UTF8.GetBytes(poruka.ToJsonString()), WebSocketMessageType.Text, true, rok.Token).ConfigureAwait(false);
        }
        finally { _slanje.Release(); }
    }

    /// <summary>Sends if connected; what cannot go now is dropped, the next state replaces it.</summary>
    public async Task Posalji(JsonObject poruka)
    {
        if (_ws is not { } ws) return;
        try { await Salji(ws, poruka).ConfigureAwait(false); }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException or InvalidOperationException) { ws.Abort(); }
    }

    /// <summary>The last word before leaving on purpose, so that the phones do not take the silence for a fault.</summary>
    public async Task Zavrsi(JsonObject poslednje)
    {
        _gotovo = true;
        if (_ws is { } ws)
        {
            await Posalji(poslednje).ConfigureAwait(false);
            try
            {
                using var rok = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                await ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "done", rok.Token).ConfigureAwait(false);
                await Task.Delay(500).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException or InvalidOperationException) { }
        }
        Dispose();
    }

    public void Dispose()
    {
        _kraj.Cancel();
        try { _ws?.Abort(); }
        catch (ObjectDisposedException) { }
    }
}
