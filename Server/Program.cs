using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace Bronxamp.Server;

public record Prijava(string? Email, string? Password, string? Device);
public record Obnova(string? RefreshToken);
public record NoviNalog(string? Password, string? Role);

public static partial class Program
{
    [GeneratedRegex(@"^[a-z0-9._%+-]{1,64}@[a-z0-9.-]{1,120}\.[a-z]{2,}$")]
    private static partial Regex Email();

    private static string Promenljiva(string ime, string inace) => Environment.GetEnvironmentVariable(ime) is { Length: > 0 } v ? v : inace;

    public static int Main(string[] args)
    {
        var baza = new Baza(Promenljiva("BRONXAMP_PODACI", "podaci"));
        if (args.Length > 0 && !args[0].StartsWith("--")) return Komanda(baza, args);
        Napravi(baza, Promenljiva("BRONXAMP_IZA_PROXYJA", "") == "1", args).Run();
        return 0;
    }

    /// <summary>The administrator's commands, run inside the container.</summary>
    private static int Komanda(Baza baza, string[] a)
    {
        switch (a)
        {
            case ["admin", var email] when Email().IsMatch(email.ToLowerInvariant()):
                Console.Write("Password (at least 8 characters): ");
                var lozinka = SakrivenUnos();
                if (lozinka.Length is < 8 or > 200) return Greska("The password must be 8 to 200 characters.");
                baza.SacuvajNalog(email.ToLowerInvariant(), lozinka, "admin");
                Console.WriteLine("Saved.");
                return 0;
            case ["users"]:
                foreach (var n in baza.Nalozi()) Console.WriteLine(n);
                return 0;
            case ["remove-user", var email]:
                baza.ObrisiNalog(email.ToLowerInvariant());
                return 0;
            case ["host-token", "new", var ime] when ime.Length is >= 1 and <= 30:
                Console.WriteLine("Enter this token in Bronxamp on the computer. It is shown only now:");
                Console.WriteLine(baza.NoviHost(ime));
                return 0;
            case ["host-token", "list"]:
                foreach (var h in baza.Hostovi()) Console.WriteLine(h);
                return 0;
            case ["host-token", "revoke", var ime]:
                return baza.OpozoviHost(ime) ? 0 : Greska("No such token.");
            case ["backup", var putanja]:
                baza.Kopija(putanja);
                return 0;
            default:
                return Greska("Commands: admin <email> | users | remove-user <email> | host-token new|list|revoke <name> | backup <file>");
        }
    }

    private static int Greska(string tekst)
    {
        Console.Error.WriteLine(tekst);
        return 1;
    }

    private static string SakrivenUnos()
    {
        if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
        var tekst = "";
        for (ConsoleKeyInfo t; (t = Console.ReadKey(true)).Key != ConsoleKey.Enter;)
            tekst = t.Key == ConsoleKey.Backspace ? tekst[..Math.Max(0, tekst.Length - 1)] : tekst + t.KeyChar;
        Console.WriteLine();
        return tekst;
    }

    public static WebApplication Napravi(Baza baza, bool izaProxyja, params string[] args)
    {
        var builder = WebApplication.CreateSlimBuilder(args);
        builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = Klijent.Granica);
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        var app = builder.Build();
        app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(5), KeepAliveTimeout = TimeSpan.FromSeconds(15) });

        var veze = new Veze(baza);
        var origini = Promenljiva("BRONXAMP_ORIGIN", "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var dana = int.TryParse(Promenljiva("BRONXAMP_DANA_EVIDENCIJE", "90"), out var d) && d > 0 ? d : 90;
        var odrzavanje = new Timer(_ =>
        {
            try { baza.Odrzavanje(dana); }
            catch (Exception ex) { app.Logger.LogError(ex, "Upkeep failed"); }
        }, null, TimeSpan.FromSeconds(10), TimeSpan.FromHours(1));
        app.Lifetime.ApplicationStopping.Register(() =>
        {
            odrzavanje.Dispose();
            veze.Ugasi().Wait(TimeSpan.FromSeconds(3));
        });

        var promasaji = new ConcurrentDictionary<string, (int Broj, DateTimeOffset Prvi)>();
        // Behind a reverse proxy the last address in the header is the one the proxy itself saw.
        string Ip(HttpContext c) =>
            (izaProxyja ? c.Request.Headers["X-Forwarded-For"].ToString().Split(',')[^1].Trim() : "") is { Length: > 0 and <= 45 } ip
                ? ip
                : c.Connection.RemoteIpAddress?.ToString() ?? "";
        bool Zakocen(string k) => promasaji.TryGetValue(k, out var p) && p.Broj >= 5 && DateTimeOffset.UtcNow - p.Prvi < TimeSpan.FromMinutes(1);
        void Promasaj(string k)
        {
            if (promasaji.Count > 10_000) promasaji.Clear();
            var sada = DateTimeOffset.UtcNow;
            promasaji.AddOrUpdate(k, (1, sada), (_, p) => sada - p.Prvi < TimeSpan.FromMinutes(1) ? (p.Broj + 1, p.Prvi) : (1, sada));
        }
        static string Zeton(HttpContext c) =>
            c.Request.Headers.Authorization.ToString() is var z && z.StartsWith("Bearer ", StringComparison.Ordinal) ? z[7..] : "";
        static IResult Odbij(int status, string code, string message) => Results.Json(new { code, message }, statusCode: status);
        IResult Neprijavljen() => Odbij(401, "UNAUTHORIZED", "Sign in first.");

        var api = app.MapGroup("/api/v1");
        api.MapGet("/health", () =>
        {
            try { baza.Hostovi(); return Results.Ok(new { ok = true }); }
            catch (Exception) { return Odbij(503, "DATABASE", "The database is not available."); }
        });

        api.MapPost("/auth/login", (Prijava p, HttpContext c) =>
        {
            var ip = Ip(c);
            var email = (p.Email ?? "").Trim().ToLowerInvariant();
            if (Zakocen(ip) || Zakocen(email)) return Odbij(429, "TOO_MANY", "Too many attempts, wait a minute.");
            var uredjaj = new string((p.Device ?? "").Where(z => !char.IsControl(z)).Take(60).ToArray());
            if (Email().IsMatch(email) && p.Password is { Length: <= 200 } lozinka && baza.Prijavi(email, lozinka, uredjaj, ip) is { } z)
            {
                baza.Zabelezi(email, "LOGIN", uredjaj, "succeeded");
                return Results.Ok(z);
            }
            Promasaj(ip);
            Promasaj(email);
            return Odbij(401, "BAD_LOGIN", "Wrong address or password.");
        });
        api.MapPost("/auth/refresh", (Obnova o, HttpContext c) =>
            baza.Obnovi(o.RefreshToken ?? "", Ip(c)) is { } z ? Results.Ok(z) : Neprijavljen());
        api.MapPost("/auth/logout", async (HttpContext c) =>
        {
            if (baza.PoZetonu(Zeton(c)) is not { } s) return Neprijavljen();
            baza.Odjavi(s.Id);
            await veze.ZatvoriOdjavljene();
            return Results.NoContent();
        });
        api.MapGet("/me", (HttpContext c) => baza.PoZetonu(Zeton(c)) is { } s
            ? Results.Ok(new { email = s.Email, role = s.Uloga, commands = s.Uloga is "admin" or "editor" })
            : Neprijavljen());
        api.MapGet("/state", (HttpContext c) => baza.PoZetonu(Zeton(c)) != null
            ? Results.Text(veze.Stanje().ToJsonString(), "application/json")
            : Neprijavljen());
        api.MapGet("/commands/{id}", (string id, HttpContext c) =>
        {
            if (baza.PoZetonu(Zeton(c)) is not { } s) return Neprijavljen();
            var k = baza.NadjiKomandu(id);
            return k != null && (k.Email == s.Email || s.Uloga == "admin")
                ? Results.Ok(new { commandId = k.Id, action = k.Akcija, status = k.Status, reason = k.Razlog })
                : Odbij(404, "NOT_FOUND", "No such command.");
        });
        api.MapGet("/audit", (HttpContext c, long? cursor) => baza.PoZetonu(Zeton(c)) switch
        {
            null => Neprijavljen(),
            { Uloga: "admin" } => Results.Ok(baza.Evidencija(cursor ?? long.MaxValue)),
            _ => Odbij(403, "FORBIDDEN", "Administrators only."),
        });

        api.MapGet("/ws", async (HttpContext c) =>
        {
            if (!c.WebSockets.IsWebSocketRequest) { c.Response.StatusCode = 400; return; }
            // A browser names the page it came from; the program and the app do not.
            var origin = c.Request.Headers.Origin.ToString();
            if (origin.Length > 0 && !origini.Contains(origin)) { c.Response.StatusCode = 403; return; }
            using var ws = await c.WebSockets.AcceptWebSocketAsync();
            await veze.Obradi(ws, Ip(c), app.Lifetime.ApplicationStopping);
        });

        // The studio computer manages accounts and phones with its own token.
        var studio = api.MapGroup("/admin");
        studio.AddEndpointFilter(async (kontekst, sledeci) =>
        {
            var c = kontekst.HttpContext;
            var ip = "host:" + Ip(c);
            if (Zakocen(ip)) return Odbij(429, "TOO_MANY", "Too many attempts, wait a minute.");
            if (baza.Host(Zeton(c)) != null) return await sledeci(kontekst);
            Promasaj(ip);
            return Neprijavljen();
        });
        // An idle desktop may clear a stale status only if it will not replace another studio's countdown.
        studio.MapGet("/idle", () => Results.Ok(!veze.HostNaVezi && veze.Stanje()["startAt"] == null));
        studio.MapGet("/users", () => baza.Nalozi());
        studio.MapPut("/users/{email}", async (string email, NoviNalog n) =>
        {
            email = email.Trim().ToLowerInvariant();
            if (!Email().IsMatch(email) || !Baza.Uloge.Contains(n.Role) || n.Password is { Length: < 8 or > 200 })
                return Odbij(400, "BAD_REQUEST", "Check the address, password and role.");
            if (!baza.SacuvajNalog(email, n.Password, n.Role!)) return Odbij(400, "BAD_REQUEST", "A new account needs a password.");
            baza.Zabelezi("studio", "USER_SAVED", email, "succeeded");
            await veze.ZatvoriOdjavljene();
            return Results.NoContent();
        });
        studio.MapDelete("/users/{email}", async (string email) =>
        {
            baza.ObrisiNalog(email.ToLowerInvariant());
            baza.Zabelezi("studio", "USER_REMOVED", email, "succeeded");
            await veze.ZatvoriOdjavljene();
            return Results.NoContent();
        });
        studio.MapGet("/devices", () => baza.Uredjaji());
        studio.MapDelete("/devices/{id}", async (string id) =>
        {
            baza.Odjavi(id);
            baza.Zabelezi("studio", "DEVICE_REMOVED", id, "succeeded");
            await veze.ZatvoriOdjavljene();
            return Results.NoContent();
        });
        return app;
    }
}
