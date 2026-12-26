using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace Bronxamp.Server;

public sealed record Sesija(string Id, string Email, string Uloga, string Uredjaj, DateTimeOffset Istice);
public sealed record Zetoni(string AccessToken, string RefreshToken, int ExpiresIn, string Role);
public sealed record Komanda(string Id, string Otisak, string Email, string Akcija, string Status, string Razlog);

/// <summary>Everything that has to outlive the container, in one SQLite file.</summary>
public sealed class Baza : IDisposable
{
    public static readonly string[] Uloge = ["admin", "editor", "author", "viewer"];
    public static readonly TimeSpan TrajanjePristupa = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan TrajanjeObnove = TimeSpan.FromDays(30);
    // Hashing costs memory on purpose; no more than two at a time, so that the website next door does not feel it.
    private static readonly SemaphoreSlim Hesiranje = new(2);
    private const int SesijaPoNalogu = 5;

    private readonly object _brava = new();
    private readonly SqliteConnection _veza;
    public string Folder { get; }

    public Baza(string folder)
    {
        Folder = folder;
        Directory.CreateDirectory(folder);
        _veza = new SqliteConnection($"Data Source={Path.Combine(folder, "bronxamp.db")};Pooling=False");
        _veza.Open();
        Izvrsi("""
            PRAGMA journal_mode=WAL;
            PRAGMA busy_timeout=5000;
            CREATE TABLE IF NOT EXISTS users(email TEXT PRIMARY KEY, salt BLOB NOT NULL, hash BLOB NOT NULL, role TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS sessions(id TEXT PRIMARY KEY, email TEXT NOT NULL, device TEXT NOT NULL, ip TEXT NOT NULL,
                access TEXT NOT NULL, access_until INTEGER NOT NULL, refresh TEXT NOT NULL, previous TEXT NOT NULL, rotated INTEGER NOT NULL,
                refresh_until INTEGER NOT NULL, created INTEGER NOT NULL, seen INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS host_tokens(name TEXT PRIMARY KEY, hash TEXT NOT NULL, created INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS state(id INTEGER PRIMARY KEY, json TEXT NOT NULL, received INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS commands(id TEXT PRIMARY KEY, digest TEXT NOT NULL, email TEXT NOT NULL, action TEXT NOT NULL,
                status TEXT NOT NULL, reason TEXT NOT NULL, created INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS audit(id INTEGER PRIMARY KEY AUTOINCREMENT, at INTEGER NOT NULL, user TEXT NOT NULL,
                action TEXT NOT NULL, device TEXT NOT NULL, outcome TEXT NOT NULL, reason TEXT NOT NULL);
            """);
    }

    private static long Sekunde(DateTimeOffset t) => t.ToUnixTimeSeconds();
    private static long Sada => Sekunde(DateTimeOffset.UtcNow);
    public static string Otisak(string tekst) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(tekst)));
    private static string Slucajan(int bajtova = 32) => Convert.ToHexString(RandomNumberGenerator.GetBytes(bajtova));

    private SqliteCommand Naredba(string sql, object[] p)
    {
        var n = _veza.CreateCommand();
        n.CommandText = sql;
        for (int i = 0; i < p.Length; i++) n.Parameters.AddWithValue("$" + i, p[i]);
        return n;
    }

    private int Izvrsi(string sql, params object[] p)
    {
        lock (_brava)
        {
            using var n = Naredba(sql, p);
            return n.ExecuteNonQuery();
        }
    }

    private List<T> Citaj<T>(Func<SqliteDataReader, T> red, string sql, params object[] p)
    {
        lock (_brava)
        {
            using var n = Naredba(sql, p);
            using var r = n.ExecuteReader();
            var sve = new List<T>();
            while (r.Read()) sve.Add(red(r));
            return sve;
        }
    }

    private static byte[] Izvedi(string lozinka, byte[] so)
    {
        Hesiranje.Wait();
        try
        {
            using var argon = new Argon2id(Encoding.UTF8.GetBytes(lozinka)) { Salt = so, MemorySize = 19 * 1024, Iterations = 2, DegreeOfParallelism = 1 };
            return argon.GetBytes(32);
        }
        finally { Hesiranje.Release(); }
    }

    // Accounts

    public object[] Nalozi() => Citaj(r => (object)new { email = r.GetString(0), role = r.GetString(1) }, "SELECT email, role FROM users ORDER BY email").ToArray();

    /// <summary>A new account, or a changed one. Without a password only the role changes. Its sessions end.</summary>
    public bool SacuvajNalog(string email, string? lozinka, string uloga)
    {
        if (lozinka == null)
        {
            if (Izvrsi("UPDATE users SET role=$1 WHERE email=$0", email, uloga) == 0) return false;
        }
        else
        {
            var so = RandomNumberGenerator.GetBytes(16);
            Izvrsi("INSERT OR REPLACE INTO users VALUES($0,$1,$2,$3)", email, so, Izvedi(lozinka, so), uloga);
        }
        Izvrsi("DELETE FROM sessions WHERE email=$0", email);
        return true;
    }

    public void ObrisiNalog(string email)
    {
        Izvrsi("DELETE FROM users WHERE email=$0", email);
        Izvrsi("DELETE FROM sessions WHERE email=$0", email);
    }

    // Sessions

    public Zetoni? Prijavi(string email, string lozinka, string uredjaj, string ip)
    {
        var n = Citaj(r => (So: (byte[])r[0], Otisak: (byte[])r[1], Uloga: r.GetString(2)), "SELECT salt, hash, role FROM users WHERE email=$0", email).FirstOrDefault();
        // The same work for an unknown address, so that the time taken does not tell which accounts exist.
        var otisak = Izvedi(lozinka, n.So ?? new byte[16]);
        if (n.Otisak == null || !CryptographicOperations.FixedTimeEquals(otisak, n.Otisak)) return null;

        var (pristup, obnova) = (Slucajan(), Slucajan());
        lock (_brava)
        {
            // Changed or deleted while the password was being checked.
            if (Citaj(r => (byte[])r[0], "SELECT hash FROM users WHERE email=$0", email).FirstOrDefault() is not { } sada || !sada.SequenceEqual(n.Otisak)) return null;
            Izvrsi("DELETE FROM sessions WHERE id IN (SELECT id FROM sessions WHERE email=$0 ORDER BY seen DESC LIMIT -1 OFFSET $1)", email, SesijaPoNalogu - 1);
            Izvrsi("INSERT INTO sessions VALUES($0,$1,$2,$3,$4,$5,$6,'',0,$7,$8,$8)", Slucajan(8), email, uredjaj, ip,
                Otisak(pristup), Sekunde(DateTimeOffset.UtcNow + TrajanjePristupa), Otisak(obnova), Sekunde(DateTimeOffset.UtcNow + TrajanjeObnove), Sada);
        }
        return new Zetoni(pristup, obnova, (int)TrajanjePristupa.TotalSeconds, n.Uloga);
    }

    /// <summary>A new pair. The token just replaced works for one more minute: an answer lost on a mobile network must not sign the phone out.</summary>
    public Zetoni? Obnovi(string obnova, string ip)
    {
        var stari = Otisak(obnova);
        var (pristup, novi) = (Slucajan(), Slucajan());
        lock (_brava)
        {
            var s = Citaj(r => (Id: r.GetString(0), Uloga: r.GetString(1)),
                "SELECT s.id, u.role FROM sessions s JOIN users u ON u.email=s.email WHERE (s.refresh=$0 OR (s.previous=$0 AND s.rotated>$1)) AND s.refresh_until>$2",
                stari, Sada - 60, Sada).FirstOrDefault();
            if (s.Id == null) return null;
            Izvrsi("UPDATE sessions SET access=$1, access_until=$2, previous=$3, refresh=$4, rotated=$5, refresh_until=$6, ip=$7, seen=$5 WHERE id=$0",
                s.Id, Otisak(pristup), Sekunde(DateTimeOffset.UtcNow + TrajanjePristupa), stari, Otisak(novi), Sada, Sekunde(DateTimeOffset.UtcNow + TrajanjeObnove), ip);
            return new Zetoni(pristup, novi, (int)TrajanjePristupa.TotalSeconds, s.Uloga);
        }
    }

    private Sesija? Nadji(string uslov, string vrednost) => Citaj(
        r => new Sesija(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3), DateTimeOffset.FromUnixTimeSeconds(r.GetInt64(4))),
        $"SELECT s.id, s.email, u.role, s.device, s.access_until FROM sessions s JOIN users u ON u.email=s.email WHERE {uslov}=$0 AND s.access_until>$1",
        vrednost, Sada).FirstOrDefault();

    public Sesija? PoZetonu(string zeton)
    {
        if (zeton.Length == 0) return null;
        var s = Nadji("s.access", Otisak(zeton));
        if (s != null) Izvrsi("UPDATE sessions SET seen=$1 WHERE id=$0", s.Id, Sada);
        return s;
    }

    public Sesija? PoId(string id) => Nadji("s.id", id);

    public void Videna(string id) => Izvrsi("UPDATE sessions SET seen=$1 WHERE id=$0", id, Sada);

    public void Odjavi(string id) => Izvrsi("DELETE FROM sessions WHERE id=$0", id);

    public object[] Uredjaji() => Citaj(r => (object)new
    {
        id = r.GetString(0), email = r.GetString(1), device = r.GetString(2), ip = r.GetString(3),
        created = DateTimeOffset.FromUnixTimeSeconds(r.GetInt64(4)), seen = DateTimeOffset.FromUnixTimeSeconds(r.GetInt64(5)),
    }, "SELECT id, email, device, ip, created, seen FROM sessions WHERE refresh_until>$0 ORDER BY seen DESC", Sada).ToArray();

    // The studio computer

    public string NoviHost(string ime)
    {
        var zeton = Slucajan();
        Izvrsi("INSERT OR REPLACE INTO host_tokens VALUES($0,$1,$2)", ime, Otisak(zeton), Sada);
        return zeton;
    }

    public string? Host(string zeton) => zeton.Length == 0 ? null : Citaj(r => r.GetString(0), "SELECT name FROM host_tokens WHERE hash=$0", Otisak(zeton)).FirstOrDefault();
    public string[] Hostovi() => Citaj(r => r.GetString(0), "SELECT name FROM host_tokens ORDER BY name").ToArray();
    public bool OpozoviHost(string ime) => Izvrsi("DELETE FROM host_tokens WHERE name=$0", ime) > 0;

    public void SacuvajStanje(string json) => Izvrsi("INSERT OR REPLACE INTO state VALUES(1,$0,$1)", json, Sada);

    public (string Json, DateTimeOffset Stiglo)? Stanje() => Citaj(r => ((string, DateTimeOffset)?)(r.GetString(0), DateTimeOffset.FromUnixTimeSeconds(r.GetInt64(1))),
        "SELECT json, received FROM state WHERE id=1").FirstOrDefault();

    // Commands and the record of who did what

    public Komanda? NadjiKomandu(string id) => Citaj(r => new Komanda(r.GetString(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetString(4), r.GetString(5)),
        "SELECT id, digest, email, action, status, reason FROM commands WHERE id=$0", id).FirstOrDefault();

    public void UpisiKomandu(Komanda k) => Izvrsi("INSERT INTO commands VALUES($0,$1,$2,$3,$4,$5,$6)", k.Id, k.Otisak, k.Email, k.Akcija, k.Status, k.Razlog, Sada);

    public void IshodKomande(string id, string status, string razlog) => Izvrsi("UPDATE commands SET status=$1, reason=$2 WHERE id=$0", id, status, razlog);

    public void Zabelezi(string ko, string akcija, string uredjaj, string ishod, string razlog = "") =>
        Izvrsi("INSERT INTO audit(at,user,action,device,outcome,reason) VALUES($0,$1,$2,$3,$4,$5)", Sada, ko, akcija, uredjaj, ishod, razlog);

    public object[] Evidencija(long pre) => Citaj(r => (object)new
    {
        id = r.GetInt64(0), at = DateTimeOffset.FromUnixTimeSeconds(r.GetInt64(1)), user = r.GetString(2),
        action = r.GetString(3), device = r.GetString(4), outcome = r.GetString(5), reason = r.GetString(6),
    }, "SELECT * FROM audit WHERE id<$0 ORDER BY id DESC LIMIT 100", pre).ToArray();

    // Upkeep

    public void Kopija(string putanja)
    {
        lock (_brava)
        {
            using var cilj = new SqliteConnection($"Data Source={putanja};Pooling=False");
            cilj.Open();
            _veza.BackupDatabase(cilj);
        }
    }

    /// <summary>Once a day a copy, two weeks of them; records older than 90 days go.</summary>
    public void Odrzavanje(int danaEvidencije)
    {
        var kopije = Path.Combine(Folder, "backup");
        Directory.CreateDirectory(kopije);
        var danas = Path.Combine(kopije, $"bronxamp-{DateTime.UtcNow:yyyy-MM-dd}.db");
        if (!File.Exists(danas)) Kopija(danas);
        foreach (var stara in Directory.GetFiles(kopije, "bronxamp-*.db").Order().SkipLast(14)) File.Delete(stara);
        var granica = Sekunde(DateTimeOffset.UtcNow.AddDays(-danaEvidencije));
        Izvrsi("DELETE FROM audit WHERE at<$0", granica);
        Izvrsi("DELETE FROM commands WHERE created<$0", granica);
        Izvrsi("DELETE FROM sessions WHERE refresh_until<$0", Sada);
    }

    public void Dispose() => _veza.Dispose();
}
