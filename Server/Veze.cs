using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Bronxamp.Server;

/// <summary>One open WebSocket. Sending is serialised; a client that does not take its messages is dropped.</summary>
public sealed class Klijent(WebSocket ws)
{
    public const int Granica = 16 * 1024;
    private readonly SemaphoreSlim _slanje = new(1);
    public string Sesija = "";

    public async Task Posalji(JsonObject poruka)
    {
        await _slanje.WaitAsync();
        try
        {
            if (ws.State != WebSocketState.Open) return;
            using var rok = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await ws.SendAsync(Encoding.UTF8.GetBytes(poruka.ToJsonString()), WebSocketMessageType.Text, true, rok.Token);
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException) { ws.Abort(); }
        finally { _slanje.Release(); }
    }

    /// <summary>The next message, or null when the connection ends or what came is not one of ours.</summary>
    public async Task<JsonObject?> Primi(CancellationToken prekid)
    {
        var sve = new MemoryStream();
        var deo = new byte[4096];
        try
        {
            while (true)
            {
                var r = await ws.ReceiveAsync(deo.AsMemory(), prekid);
                if (r.MessageType != WebSocketMessageType.Text || sve.Length + r.Count > Granica) return null;
                sve.Write(deo, 0, r.Count);
                if (r.EndOfMessage) return JsonNode.Parse(sve.ToArray()) as JsonObject;
            }
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or JsonException or ObjectDisposedException) { return null; }
    }

    public async Task Zatvori(int kod, string razlog)
    {
        await _slanje.WaitAsync();
        try
        {
            using var rok = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            if (ws.State is WebSocketState.Open or WebSocketState.CloseReceived)
                await ws.CloseOutputAsync((WebSocketCloseStatus)kod, razlog, rok.Token);
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException) { ws.Abort(); }
        finally { _slanje.Release(); }
    }
}

/// <summary>The one studio computer, the phones that listen, and the commands between them.</summary>
public sealed class Veze(Baza baza)
{
    public const int ZaPrijavuSekundi = 5, SvezeSekundi = 20, OdgovorSekundi = 10;
    private readonly object _brava = new();
    private readonly ConcurrentDictionary<Klijent, byte> _telefoni = new();
    private readonly ConcurrentDictionary<string, Klijent> _cekaju = new();
    private readonly Dictionary<string, Queue<DateTime>> _ucestalost = [];
    private Klijent? _host;
    private string _hostSesija = "";
    private int _prioritet;
    private long _seq;
    private JsonObject? _stanje;
    private DateTimeOffset _stiglo;

    public static string Tekst(JsonObject? o, string ime) => o?[ime] is JsonValue v && v.TryGetValue(out string? s) ? s : "";
    private static long Broj(JsonObject o, string ime) => o[ime] is JsonValue v && v.TryGetValue(out long b) ? b : -1;
    private static bool Da(JsonObject? o, string ime) => o?[ime] is JsonValue v && v.TryGetValue(out bool b) && b;

    public bool HostNaVezi { get { lock (_brava) return _host != null; } }

    /// <summary>The last known state with how old it is. After a restart of the server there is no computer until it sends again.</summary>
    public JsonObject Stanje()
    {
        lock (_brava)
        {
            var (json, stiglo) = _stanje != null ? (_stanje.ToJsonString(), _stiglo)
                : baza.Stanje() is { } s ? (s.Json, s.Stiglo) : ("{}", default);
            var odgovor = (JsonObject)JsonNode.Parse(json)!;
            odgovor["type"] = "state.snapshot";
            odgovor["hostOnline"] = _host != null;
            odgovor["ageMs"] = stiglo == default ? -1 : (long)(DateTimeOffset.UtcNow - stiglo).TotalMilliseconds;
            return odgovor;
        }
    }

    private Task SviTelefoni(JsonObject poruka)
    {
        var json = poruka.ToJsonString();
        return Task.WhenAll(_telefoni.Keys.Select(t => t.Posalji((JsonObject)JsonNode.Parse(json)!)));
    }

    /// <summary>Signed out, kicked or changed accounts lose their open connections at once.</summary>
    public async Task ZatvoriOdjavljene()
    {
        foreach (var t in _telefoni.Keys)
            if (baza.PoId(t.Sesija) == null) await t.Zatvori(4001, "signed out");
    }

    public async Task Ugasi()
    {
        Klijent? host;
        lock (_brava) host = _host;
        foreach (var k in _telefoni.Keys.Append(host)) if (k != null) await k.Zatvori(1001, "server stopping");
    }

    public async Task Obradi(WebSocket ws, string ip, CancellationToken gasenje)
    {
        var klijent = new Klijent(ws);
        using var rok = new CancellationTokenSource(TimeSpan.FromSeconds(ZaPrijavuSekundi));
        var auth = await klijent.Primi(rok.Token);
        if (auth == null || Tekst(auth, "type") != "auth") { await klijent.Zatvori(4001, "auth first"); return; }
        var zeton = Tekst(auth, "token");
        if (Tekst(auth, "kind") == "host")
        {
            if (baza.Host(zeton) is { } ime) await Host(klijent, ime, auth, gasenje);
            else await klijent.Zatvori(4001, "unknown token");
        }
        else if (baza.PoZetonu(zeton) is { } sesija) await Telefon(klijent, sesija, ip, gasenje);
        else await klijent.Zatvori(4001, "unknown token");
    }

    private async Task Host(Klijent k, string ime, JsonObject auth, CancellationToken gasenje)
    {
        Klijent? stari;
        int prioritet = auth["priority"] == null ? (Da(auth,"busy") ? 2 : 0) : (int)Math.Clamp(Broj(auth,"priority"), 0, 4);
        var sesija = "host-" + Guid.NewGuid().ToString("N")[..12];
        lock (_brava)
        {
            stari = _host;
            // Tokens identify a station, not a particular process. On a tie keep the current session.
            if (stari != null && prioritet <= _prioritet) stari = k;
            else (_host, _hostSesija, _prioritet, _seq) = (k, sesija, prioritet, -1);
        }
        if (stari == k)
        {
            await k.Posalji(new JsonObject { ["type"] = "error", ["code"] = "HOST_ALREADY_ACTIVE", ["standby"] = true });
            await k.Zatvori(4009, "another computer is on");
            return;
        }
        if (stari != null) await stari.Zatvori(4009, "replaced");
        await k.Posalji(new JsonObject { ["type"] = "auth.ok", ["serverTime"] = DateTimeOffset.UtcNow, ["hostSessionId"] = sesija, ["standby"] = true });
        await SviTelefoni(new JsonObject { ["type"] = "host.status", ["online"] = true });

        while (await k.Primi(gasenje) is { } p)
        {
            // The token may be revoked while the connection is open.
            if (Tekst(p, "type") == "state.snapshot")
            {
                if (!baza.Hostovi().Contains(ime)) break;
                JsonObject kopija;
                lock (_brava)
                {
                    if (_host != k) break;
                    if (Broj(p, "seq") <= _seq) continue;
                    _seq = Broj(p, "seq");
                    p["hostSessionId"] = sesija;
                    p["computer"] = ime;
                    _prioritet = Da(p,"etar") ? 4 : Tekst(p,"stream") is "connecting" or "lost" ? 3
                        : Da(p,"test") ? 0 : Da(p,"dan") ? 2 : p["startAt"] != null ? 1 : 0;
                    (_stanje, _stiglo) = (p, DateTimeOffset.UtcNow);
                    kopija = Stanje();
                }
                baza.SacuvajStanje(p.ToJsonString());
                await SviTelefoni(kopija);
            }
            else if (Tekst(p, "type") == "command.result") await Rezultat(p, ime);
        }

        bool bioTekuci;
        lock (_brava)
        {
            bioTekuci = _host == k;
            if (bioTekuci) (_host, _prioritet) = (null, 0);
        }
        await k.Zatvori(1000, "bye");
        if (bioTekuci) await SviTelefoni(new JsonObject { ["type"] = "host.status", ["online"] = false });
    }

    private async Task Telefon(Klijent k, Sesija s, string ip, CancellationToken gasenje)
    {
        k.Sesija = s.Id;
        _telefoni[k] = 0;
        try
        {
            await k.Posalji(new JsonObject { ["type"] = "auth.ok", ["serverTime"] = DateTimeOffset.UtcNow, ["role"] = s.Uloga, ["hostOnline"] = HostNaVezi });
            await k.Posalji(Stanje());
            // The connection does not outlive the access token; the phone renews it and comes back.
            using var istek = CancellationTokenSource.CreateLinkedTokenSource(gasenje);
            istek.CancelAfter(s.Istice - DateTimeOffset.UtcNow is { Ticks: > 0 } jos ? jos : TimeSpan.Zero);
            while (await k.Primi(istek.Token) is { } p)
            {
                if (baza.PoId(s.Id) is not { } sada) break;
                baza.Videna(s.Id);
                if (Tekst(p, "type") == "command.request") await Zahtev(k, sada, p);
            }
        }
        finally
        {
            _telefoni.TryRemove(k, out _);
            await k.Zatvori(4001, "session ended");
        }
    }

    private bool Precesto(string email)
    {
        lock (_brava)
        {
            if (!_ucestalost.TryGetValue(email, out var q)) _ucestalost[email] = q = new();
            while (q.Count > 0 && DateTime.UtcNow - q.Peek() > TimeSpan.FromMinutes(1)) q.Dequeue();
            if (q.Count >= 10) return true;
            q.Enqueue(DateTime.UtcNow);
            return false;
        }
    }

    private static JsonObject Ishod(string id, string status, string razlog = "") =>
        new() { ["type"] = "command.result", ["commandId"] = id, ["status"] = status, ["reason"] = razlog };

    private async Task Zahtev(Klijent telefon, Sesija s, JsonObject p)
    {
        var (id, akcija) = (Tekst(p, "commandId"), Tekst(p, "action"));
        if (!Guid.TryParse(id, out _) || akcija.Length is 0 or > 20 || !akcija.All(z => z is >= 'A' and <= 'Z' or '_')) return;
        var otisak = Baza.Otisak($"{s.Email}|{akcija}|{Tekst(p, "hostSessionId")}|{Broj(p, "expectedControlRevision")}|{Tekst(p, "expectedPlaybackId")}");
        if (baza.NadjiKomandu(id) is { } stara)
        {
            await telefon.Posalji(stara.Otisak == otisak ? Ishod(id, stara.Status, stara.Razlog) : Ishod(id, "rejected", "CONFLICT"));
            return;
        }

        var sada = DateTimeOffset.UtcNow;
        Klijent? host;
        string razlog = "";
        lock (_brava)
        {
            host = _host;
            if (s.Uloga is not ("admin" or "editor")) razlog = "FORBIDDEN";
            else if (host == null) razlog = "HOST_OFFLINE";
            else if (_stanje == null || (sada - _stiglo).TotalSeconds > SvezeSekundi) razlog = "STALE_STATE";
            else if (!Da(_stanje, "remoteEnabled")) razlog = "REMOTE_DISABLED";
            else if (_stanje["allowedActions"] is not JsonArray dozvoljene || !dozvoljene.Any(a => a?.ToString() == akcija)) razlog = "NOT_ALLOWED";
            else if (Tekst(p, "hostSessionId") != _hostSesija || Broj(p, "expectedControlRevision") != Broj(_stanje, "controlRevision")
                     || Tekst(p, "expectedPlaybackId") != Tekst(_stanje["player"] as JsonObject, "playbackId")) razlog = "STALE_STATE";
            else if (!DateTimeOffset.TryParse(Tekst(p, "issuedAt"), out var izdata) || Math.Abs((sada - izdata).TotalSeconds) > 5) razlog = "EXPIRED";
        }
        if (razlog == "" && Precesto(s.Email)) razlog = "TOO_MANY";

        // Written down before it goes anywhere: if the record cannot be kept, the command is not sent.
        baza.UpisiKomandu(new Komanda(id, otisak, s.Email, akcija, razlog == "" ? "accepted" : "rejected", razlog));
        baza.Zabelezi(s.Email, akcija, s.Uredjaj, razlog == "" ? "accepted" : "rejected", razlog);
        if (razlog != "") { await telefon.Posalji(Ishod(id, "rejected", razlog)); return; }

        _cekaju[id] = telefon;
        await telefon.Posalji(new JsonObject { ["type"] = "command.accepted", ["commandId"] = id });
        var zaHost = (JsonObject)p.DeepClone();
        zaHost["type"] = "command.execute";
        zaHost["user"] = s.Email;
        zaHost["expiresAt"] = DateTimeOffset.Parse(Tekst(p, "issuedAt")).AddSeconds(5);
        await host!.Posalji(zaHost);
        _ = Task.Delay(TimeSpan.FromSeconds(OdgovorSekundi)).ContinueWith(async _ =>
        {
            if (!_cekaju.TryRemove(id, out var ceka)) return;
            baza.IshodKomande(id, "unknown", "NO_ANSWER");
            await ceka.Posalji(Ishod(id, "unknown", "NO_ANSWER"));
        });
    }

    private async Task Rezultat(JsonObject p, string host)
    {
        var (id, status, razlog) = (Tekst(p, "commandId"), Tekst(p, "status"), Tekst(p, "reason"));
        if (status is not ("succeeded" or "rejected" or "failed" or "expired") || razlog.Length > 40) return;
        if (baza.NadjiKomandu(id) is not { Status: "accepted" or "unknown" } k) return;
        baza.IshodKomande(id, status, razlog);
        baza.Zabelezi(k.Email, k.Akcija, host, status, razlog);
        if (_cekaju.TryRemove(id, out var telefon)) await telefon.Posalji(Ishod(id, status, razlog));
    }
}
