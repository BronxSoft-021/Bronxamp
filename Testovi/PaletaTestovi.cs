using System.Text.Json.Nodes;
using System.Text;
using System.Net.WebSockets;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using Bronxamp.Podaci;
using Bronxamp.Sistem;
using Bronxamp.Zvuk;
using static Bronxamp.Testovi.Spisak;

namespace Bronxamp.Testovi;

public static class PaletaTestovi
{
    /// <summary>A jingle from the palette plays over an idle player, and the player goes quiet when it ends.</summary>
    public static Task Jingl()
    {
        using var plejer = new ZvukPlejer(dekodiranje: true);
        Tvrdi(plejer.Pokreni(0), "BASS nije pokrenut");
        var folder = Path.Combine(Path.GetTempPath(), "bronxamp-paleta-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var semplovi = plejer.UcitajJingl(ZvukTestovi.NapisiWav(folder, "jingl.wav", 440, 0, 44100 / 2), 0);
        Tvrdi(semplovi != null && Math.Abs(semplovi.Length / 2.0 / plejer.Frekvencija - 0.5) < 0.05, "jingl nije učitan ceo");
        Tvrdi(plejer.PustiJingl(semplovi!) && plejer.ImaZvukaZaEmitovanje, "jingl ne drži izlaz otvoren");
        var zvuk = ZvukTestovi.Procitaj(plejer.Mikser, plejer.Frekvencija / 5);
        Tvrdi(zvuk.Any(v => Math.Abs(v) > 0.05f), "jingl se ne čuje");
        Tvrdi(plejer.OstaloJingla is > 0 and < 0.5, $"preostalo vreme jingla: {plejer.OstaloJingla}");
        ZvukTestovi.Procitaj(plejer.Mikser, plejer.Frekvencija);
        Tvrdi(plejer.OstaloJingla == 0, "jingl se nije završio");
        plejer.ZaustaviJingl();
        Tvrdi(!plejer.ImaZvukaZaEmitovanje, "posle jingla izlaz mora da stane");
        return Task.CompletedTask;
    }

    public static Task Pustanja()
    {
        var folder = Path.Combine(Path.GetTempPath(), "bronxamp-pustanja-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder, "2026-12-24.txt"),
        [
            $"14:05:00  {"Pesma",-13} Gnile Duše - Jaz sem v redu  [zadato 14:05:00, 0 s]",
            "15:00:00  KRAJ  Dan je zaustavljen.",
        ]);
        File.WriteAllLines(Path.Combine(folder, "2026-12-25.txt"), [$"09:18:00  {"Pesma",-13} Gnile Duše - Jaz sem v redu"]);
        var sve = ProslaPustanja.Ucitaj(folder, ["Pesma"]);
        Tvrdi(sve.Count == 1 && sve["Gnile Duše - Jaz sem v redu"].Count == 2, "dnevnik nije pročitan");
        Tvrdi(ProslaPustanja.Poslednje(sve, "Gnile Duše - Jaz sem v redu", new(2026, 12, 25, 9, 18, 0)) == new DateTime(2026, 12, 24, 14, 5, 0),
            "stavka koja upravo ide ne sme da navede samu sebe");
        Tvrdi(ProslaPustanja.Poslednje(sve, "Gnile Duše - Jaz sem v redu", new(2026, 12, 25, 12, 0, 0)) == new DateTime(2026, 12, 25, 9, 18, 0),
            "poslednje puštanje nije najnovije");
        return Task.CompletedTask;
    }

    /// <summary>The server with the program's own connection and two phones: the acceptance list of the specification.</summary>
    public static async Task Telefon()
    {
        for (int s = 0; s < 120; s++)
            Tvrdi(Bronxamp.Vm.GlavniVm.ProbniPrekid(TimeSpan.FromSeconds(120 - s)) == (s >= 15 && s < 75), "proba strima " + s);
        var folder = Path.Combine(Path.GetTempPath(), "bronxamp-server-" + Guid.NewGuid().ToString("N"));
        using var baza = new Bronxamp.Server.Baza(folder);
        var token = baza.NoviHost("studio");
        var server = Bronxamp.Server.Program.Napravi(baza, false, "--urls=http://127.0.0.1:0");
        await server.StartAsync();
        var adresa = new Uri(server.Urls.First() + "/");
        using var studio = new ServerTelefona(adresa, token);
        using var http = new HttpClient { BaseAddress = new Uri(adresa, "api/v1/"), Timeout = TimeSpan.FromSeconds(20) };

        using (var lazni = new ServerTelefona(adresa, "pogresan"))
            try
            {
                await lazni.Nalozi();
                Tvrdi(false, "pogrešan token mora da se odbije");
            }
            catch (HttpRequestException ex) { Tvrdi(ex.StatusCode == HttpStatusCode.Unauthorized, "pogrešan token: 401"); }
        Tvrdi((await http.GetAsync("state")).StatusCode == HttpStatusCode.Unauthorized, "bez prijave nema stanja");

        await studio.SacuvajNalog("urednik@primer.rs", "lozinka-123", "editor");
        await studio.SacuvajNalog("gledalac@primer.rs", "lozinka-123", "viewer");
        Tvrdi((await studio.Nalozi()).Count == 2, "nalozi nisu sačuvani");

        async Task<JsonElement> Prijavi(string email, string lozinka = "lozinka-123")
        {
            var o = await http.PostAsJsonAsync("auth/login", new { email, password = lozinka, device = "Test telefon" });
            Tvrdi(o.IsSuccessStatusCode, $"prijava: {o.StatusCode}");
            return await o.Content.ReadFromJsonAsync<JsonElement>();
        }
        async Task<ClientWebSocket> Telefon(string zeton)
        {
            var ws = new ClientWebSocket();
            await ws.ConnectAsync(new Uri($"ws://{adresa.Authority}/api/v1/ws"), Rok());
            await Posalji(ws, new JsonObject { ["type"] = "auth", ["token"] = zeton });
            await Cekaj(ws, "auth.ok");
            return ws;
        }
        static CancellationToken Rok() => new CancellationTokenSource(TimeSpan.FromSeconds(8)).Token;
        static Task Posalji(ClientWebSocket ws, JsonObject p) => ws.SendAsync(Encoding.UTF8.GetBytes(p.ToJsonString()), WebSocketMessageType.Text, true, Rok());
        static async Task<JsonObject?> Primi(ClientWebSocket ws)
        {
            var sve = new MemoryStream();
            var deo = new byte[4096];
            var rok = Rok();
            while (true)
            {
                var r = await ws.ReceiveAsync(deo.AsMemory(), rok);
                if (r.MessageType == WebSocketMessageType.Close) return null;
                sve.Write(deo, 0, r.Count);
                if (r.EndOfMessage) return (JsonObject)JsonNode.Parse(sve.ToArray())!;
            }
        }
        static async Task<JsonObject> Cekaj(ClientWebSocket ws, string vrsta, Func<JsonObject, bool>? uslov = null)
        {
            while (await Primi(ws) is { } p)
                if (p["type"]?.ToString() == vrsta && (uslov == null || uslov(p))) return p;
            throw new Exception("veza zatvorena dok se čeka " + vrsta);
        }

        var prijava = await Prijavi("urednik@primer.rs");
        var zeton = prijava.GetProperty("accessToken").GetString()!;
        Tvrdi((await http.PostAsJsonAsync("auth/login", new { email = "urednik@primer.rs", password = "pogresna1" })).StatusCode == HttpStatusCode.Unauthorized, "pogrešna lozinka");
        using var prvi = await Telefon(zeton);
        using var drugi = await Telefon((await Prijavi("urednik@primer.rs")).GetProperty("accessToken").GetString()!);
        using var gledalac = await Telefon((await Prijavi("gledalac@primer.rs")).GetProperty("accessToken").GetString()!);

        // The program's own connection class, playing the part of the player.
        int izvrsenja = 0, revizija = 1;
        string status = "playing";
        bool daljinske = true;
        using var host = new HostVeza(adresa, token, "studio", () => true);
        JsonObject Snimak(long seq) => new()
        {
            ["v"] = 1, ["type"] = "state.snapshot", ["seq"] = seq, ["controlRevision"] = revizija,
            ["player"] = new JsonObject { ["status"] = status, ["playbackId"] = "play-1", ["title"] = "Proba" },
            ["remoteEnabled"] = daljinske, ["allowedActions"] = new JsonArray("PAUSE", "STOP"), ["etar"] = true,
        };
        long seq = 0;
        host.Spojen += () => _ = host.Posalji(Snimak(++seq));
        host.Komanda += p =>
        {
            izvrsenja++;
            status = "paused";
            revizija++;
            _ = host.Posalji(new JsonObject { ["type"] = "command.result", ["commandId"] = p["commandId"]!.ToString(), ["status"] = "succeeded", ["reason"] = "" });
            _ = host.Posalji(Snimak(++seq));
        };
        host.Pokreni();

        static bool Ima(JsonObject p) => p["player"]?["title"]?.ToString() == "Proba";
        var snimak = await Cekaj(prvi, "state.snapshot", Ima);
        await Cekaj(drugi, "state.snapshot", Ima);
        await Cekaj(gledalac, "state.snapshot", Ima);

        JsonObject Zahtev(string id, JsonObject s, double pre = 0) => new()
        {
            ["v"] = 1, ["type"] = "command.request", ["commandId"] = id, ["action"] = "PAUSE",
            ["hostSessionId"] = s["hostSessionId"]!.ToString(), ["expectedControlRevision"] = (long)s["controlRevision"]!,
            ["expectedPlaybackId"] = "play-1", ["issuedAt"] = DateTimeOffset.UtcNow.AddSeconds(-pre),
        };
        async Task<string> Ishod(ClientWebSocket ws, JsonObject zahtev)
        {
            await Posalji(ws, zahtev);
            var r = await Cekaj(ws, "command.result", p => p["commandId"]!.ToString() == zahtev["commandId"]!.ToString());
            return $"{r["status"]} {r["reason"]}".Trim();
        }
        string Novi() => Guid.NewGuid().ToString();
        static async Task Ocekuj(Task<string> dobijeno, string ocekivano)
        {
            var d = await dobijeno;
            Tvrdi(d == ocekivano, $"očekivano „{ocekivano}“, dobijeno „{d}“");
        }

        await Ocekuj(Ishod(gledalac, Zahtev(Novi(), snimak)), "rejected FORBIDDEN");
        await Ocekuj(Ishod(prvi, Zahtev(Novi(), snimak, pre: 8)), "rejected EXPIRED");
        var pauza = Zahtev(Novi(), snimak);
        var sat = System.Diagnostics.Stopwatch.StartNew();
        await Ocekuj(Ishod(prvi, pauza), "succeeded");
        Console.WriteLine($"    komanda i ishod: {sat.ElapsedMilliseconds} ms (lokalno)");
        Tvrdi(sat.ElapsedMilliseconds < 1000, "komanda sporija od sekunde");
        await Cekaj(drugi, "state.snapshot", p => p["player"]?["status"]?.ToString() == "paused");
        await Ocekuj(Ishod(prvi, (JsonObject)pauza.DeepClone()), "succeeded");
        await Ocekuj(Ishod(drugi, Zahtev(Novi(), snimak)), "rejected STALE_STATE");
        Tvrdi(izvrsenja == 1, $"komanda je izvršena {izvrsenja} puta");

        // Another idle computer does not take the station over.
        using (var drugiRacunar = new ClientWebSocket())
        {
            await drugiRacunar.ConnectAsync(new Uri($"ws://{adresa.Authority}/api/v1/ws"), Rok());
            await Posalji(drugiRacunar, new JsonObject { ["type"] = "auth", ["kind"] = "host", ["token"] = baza.NoviHost("drugi"), ["busy"] = false });
            Tvrdi((await Cekaj(drugiRacunar, "error"))["code"]!.ToString() == "HOST_ALREADY_ACTIVE", "drugi računar je preuzeo stanicu");
        }

        // A second copy using the very same token cannot take over from a live encoder.
        foreach (var prioritet in new[] { 0, 1, 2, 3, 4 })
        {
            using var drugiStudio = new ClientWebSocket();
            await drugiStudio.ConnectAsync(new Uri($"ws://{adresa.Authority}/api/v1/ws"), Rok());
            await Posalji(drugiStudio, new JsonObject { ["type"] = "auth", ["kind"] = "host", ["token"] = token,
                ["priority"] = prioritet, ["busy"] = prioritet > 0 });
            Tvrdi((await Cekaj(drugiStudio, "error"))["code"]!.ToString() == "HOST_ALREADY_ACTIVE" && host.Povezan,
                "isti token prekinuo aktivni studio");
        }
        daljinske = false;
        await host.Posalji(Snimak(++seq));
        var iskljuceno = await Cekaj(prvi, "state.snapshot", p => (bool?)p["remoteEnabled"] == false);
        await Ocekuj(Ishod(prvi, Zahtev(Novi(), iskljuceno)), "rejected REMOTE_DISABLED");

        host.Dispose();
        await Cekaj(prvi, "host.status", p => (bool?)p["online"] == false);
        await Ocekuj(Ishod(prvi, Zahtev(Novi(), iskljuceno)), "rejected HOST_OFFLINE");

        // Refresh rotates, and a kicked phone loses both tokens and its open connection.
        var obnova = prijava.GetProperty("refreshToken").GetString()!;
        var nova = await (await http.PostAsJsonAsync("auth/refresh", new { refreshToken = obnova })).Content.ReadFromJsonAsync<JsonElement>();
        Tvrdi(nova.GetProperty("refreshToken").GetString() != obnova, "token za obnovu se ne menja");
        foreach (var u in await studio.Uredjaji()) await studio.Izbaci(u.Id);
        while (await Primi(prvi) != null) { }
        Tvrdi((await http.PostAsJsonAsync("auth/refresh", new { refreshToken = nova.GetProperty("refreshToken").GetString() })).StatusCode == HttpStatusCode.Unauthorized, "izbačen telefon se vraća");

        HttpStatusCode poslednji = default;
        for (int i = 0; i < 7; i++) poslednji = (await http.PostAsJsonAsync("auth/login", new { email = "urednik@primer.rs", password = "x" })).StatusCode;
        Tvrdi(poslednji == HttpStatusCode.TooManyRequests, "pogađanje lozinke nije usporeno");

        Tvrdi(ServerTelefona.Adresa("primer.rs") is { Scheme: "https" } && ServerTelefona.Adresa("http://primer.rs") == null, "samo https spolja");
        var probni = new string('A', 64);
        Tvrdi(ServerTelefona.IzFajla($"studio.txt\r\n\r\n```\r\nhttps://primer.rs\r\n{probni}\r\n```") == ("https://primer.rs", probni)
            && ServerTelefona.IzFajla(probni) == ("", probni) && ServerTelefona.IzFajla("http://primer.rs\nkratko") == ("", ""), "uvoz fajla za telefone");
        baza.Odrzavanje(90);
        var kopija = Directory.GetFiles(Path.Combine(folder, "backup")).Single();
        await server.StopAsync();
        await server.DisposeAsync();
        using var iz = new Bronxamp.Server.Baza(Path.Combine(folder, "vraceno"));
        File.Copy(kopija, Path.Combine(folder, "druga.db"));
        var vraceno = Path.Combine(folder, "iz-kopije");
        Directory.CreateDirectory(vraceno);
        File.Copy(kopija, Path.Combine(vraceno, "bronxamp.db"));
        using var posle = new Bronxamp.Server.Baza(vraceno);
        Tvrdi(posle.Nalozi().Length == 2 && posle.Host(token) == "studio", "kopija baze ne vraća naloge");
    }
}
