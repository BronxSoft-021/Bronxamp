using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bronxamp.Podaci;

public sealed record VestiZaDan(string Putanja, string Sati, bool PreHita);

public sealed record PodkastFeed(string Adresa, string Naziv);

public sealed record TerminKalendaraZaDan(string Naziv, string Izvor, string Vreme, string Kraj, bool Cela, List<string>? Fajlovi = null,
    string? Jingl = null);

public sealed record ZapamcenaEmisija(string Vreme, string? Jingl, string? Kraj = null, bool Cela = false);

public sealed record ZapamcenList(string? Hit, List<string> Iskljucene, List<string> Dodato,
    List<TerminKalendaraZaDan>? Rucno = null);
public sealed record OporavakEmitovanja(DateTime Datum, string ProfilId, string Host, int Port, string Mount, string Korisnik,
    ProtokolEmitovanja Protokol = ProtokolEmitovanja.Icecast, int? StreamId = null);

public sealed class Podesavanja
{
    private static readonly JsonSerializerOptions Format = new() { WriteIndented = true };

    public double Prelaz { get; set; } = 3;
    public bool PrelazUAlbumima { get; set; }
    /// <summary>When the activity log was last looked at; errors after that are counted in the menu.</summary>
    public DateTimeOffset? DnevnikPregledan { get; set; }

    public bool PrelazUDanu { get; set; }
    public int UpozorenjeNedelja { get; set; } = 8;

    /// <summary>Stored by name: Windows renumbers devices when one is plugged in or out.</summary>
    public string? Izlaz { get; set; }
    public string? Slusalice { get; set; }
    public bool EkvilajzerPreslusavanja { get; set; }
    public bool EkvilajzerGlavnogIzlaza { get; set; }
    public double BasGlavnogIzlaza { get; set; }
    public double SrednjiGlavnogIzlaza { get; set; }
    public double VisokiGlavnogIzlaza { get; set; }
    public double BasPreslusavanja { get; set; }
    public double SrednjiPreslusavanja { get; set; }
    public double VisokiPreslusavanja { get; set; }

    /// <summary>The shows that early versions created on their own have been cleaned up.</summary>
    public bool PocetneEmisijeUklonjene { get; set; }
    public float Jacina { get; set; } = 1f;
    public bool Mesanje { get; set; }
    public Ponavljanje Ponavljanje { get; set; }
    public string Prikaz { get; set; } = "Omoti";

    /// <summary>"sr" or "en". The key of the text, not the text itself: see <see cref="Prikaz.Rec"/>.</summary>
    public string Jezik { get; set; } = "sr";
    public bool GraphiteUEtru { get; set; }
    /// <summary>Studio skin of the On air screen: the Graphite layout with a blue-black palette.</summary>
    public bool StudioUEtru { get; set; }
    /// <summary>Console theme: charcoal and orange, its own top bar and the broadcast mixer on the On air screen.</summary>
    public bool KonzolaUEtru { get; set; }
    /// <summary>Tape recorder theme: walnut, aluminium, two turning reels and two needle meters.</summary>
    public bool MagnetofonUEtru { get; set; }
    public bool MixerOtvoren { get; set; } = true;
    public string? Mikrofon { get; set; }
    public double JacinaMuzike { get; set; } = 1;
    public double JacinaMikrofona { get; set; } = 0.5;
    public double JacinaMastera { get; set; } = 1;
    public bool Talkover { get; set; } = true;

    /// <summary>Limiter on the mixer: keeps peaks below full scale so the stream cannot clip.</summary>
    public bool Limiter { get; set; }

    /// <summary>Play every song at the same loudness (measured at scan time, see <see cref="Podaci.Baza"/>).</summary>
    public bool Normalizuj { get; set; }

    /// <summary>Target loudness in LUFS. −14 is the usual choice for a stream.</summary>
    public double CiljLufs { get; set; } = -14;

    /// <summary>If a song is already within this many dB of the target, it is left alone.</summary>
    public double PragDb { get; set; } = 1;

    public string FolderSema { get; set; } = Path.Combine(Putanje.Podaci, "šema");
    public string FolderJinglovi { get; set; } = Path.Combine(Putanje.Podaci, "jinglovi");
    public double Tolerancija { get; set; } = 5;

    public List<ProfilEmitovanja> ProfiliEmitovanja { get; set; } = [ProfilEmitovanja.Lokalni()];
    public string AktivniProfilId { get; set; } = ProfilEmitovanja.LokalniId;
    public OporavakEmitovanja? StreamOporavak { get; set; }

    [JsonIgnore]
    public ProfilEmitovanja? AktivniProfil => ProfiliEmitovanja.FirstOrDefault(p => p.Id == AktivniProfilId);

    /// <summary>The opening of the day. Empty until the people pick it.</summary>
    /// <summary>Sending what is on air to the server the phones read; the key is stored encrypted like the passwords.</summary>
    public bool Telefon { get; set; }
    public string TelefonServer { get; set; } = "";
    public string TelefonKljuc { get; set; } = "";
    public string TelefonRacunar { get; set; } = Environment.MachineName;
    /// <summary>Off until turned on in the Phones window: a phone then only watches.</summary>
    public bool TelefonKomande { get; set; }
    /// <summary>The jingles on F2 to F8; an empty string is a free button.</summary>
    public List<string> JinglPaleta { get; set; } = [];
    public bool JinglPaletaSakrivena { get; set; }
    public string? PocetakSpica { get; set; }

    /// <summary>The closing, if the radio has one.</summary>
    public string? KrajSpica { get; set; }

    /// <summary>By file name, so a jingle keeps its label if the folder moves.</summary>
    public Dictionary<string, VrstaJingla> OznakeJinglova { get; set; } = [];
    public Dictionary<string, VestiZaDan> VestiPoDanu { get; set; } = [];
    public Dictionary<string, List<TerminKalendaraZaDan>> KalendarPoDanu { get; set; } = [];
    public Dictionary<string, string> JinglPoEmisiji { get; set; } = [];
    public Dictionary<string, ZapamcenaEmisija> Emisije { get; set; } = [];

    /// <summary>What was chosen on the sheet of each day, so it is still there after a restart or an update.</summary>
    public Dictionary<string, ZapamcenList> ListPoDanu { get; set; } = [];

    /// <summary>A day that waits for a later date should go on air when it starts.</summary>
    public bool EmitujKadKreneDan { get; set; }

    public static IReadOnlyList<string> PodrazumevaneKolone { get; } = ["Izvodjac", "Naslov", "Trajanje"];

    /// <summary>Columns of the song list, in their order on screen.</summary>
    public List<string> KoloneSpiska { get; set; } = [.. PodrazumevaneKolone];
    public Dictionary<string, double> SirineKolona { get; set; } = [];
    /// <summary>Podcast feeds the user added. None come with the program.</summary>
    public List<PodkastFeed> Podkasti { get; set; } = [];
    /// <summary>Column widths and order of the day lists, as the user left them.</summary>
    public Dictionary<string, double> SirineListi { get; set; } = [];
    public Dictionary<string, List<string>> RedosledListi { get; set; } = [];
    public List<string> SkriveneKolone { get; set; } = [];
    /// <summary>"U etru": what has been played is not listed, and the rows are lower so more of them fit.</summary>
    public bool SakrijOdsvirano { get; set; }
    public bool ZbijeniRedovi { get; set; }
    /// <summary>"Podkasti": shows the user does not want to see (by key; "" is everything outside a show).</summary>
    public List<string> SkriveneEmisije { get; set; } = [];
    public bool EpizodaBezOpisa { get; set; }
    public bool EpizodaBezDatuma { get; set; }
    public bool EpizodaBezTrajanja { get; set; }
    public bool SamoSkinuteEpizode { get; set; }

    public double? Levo { get; set; }
    public double? Gore { get; set; }
    public double Sirina { get; set; } = 1440;
    public double Visina { get; set; } = 860;
    public string FolderEmisija { get; set; } = "";
    public bool UzakMeni { get; set; }
    public bool Uvecan { get; set; }

    public static Podesavanja Ucitaj()
    {
        try
        {
            if (Sistem.SiguranFajl.Procitaj(Putanje.Podesavanja, IzJson) is { } p) return p;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            Dnevnik.Greska("Učitavanje podešavanja", ex);
        }
        return new Podesavanja();
    }

    public static Podesavanja IzJson(string json)
    {
        using var dokument = JsonDocument.Parse(json);
        var koren = dokument.RootElement;
        var p = koren.Deserialize<Podesavanja>() ?? new Podesavanja();
        if (koren.ValueKind != JsonValueKind.Object) return p;
        if (koren.TryGetProperty(nameof(ProfiliEmitovanja), out _))
        {
            p.ProfiliEmitovanja ??= [];
            if (!p.ProfiliEmitovanja.Any(profil => profil.Id == ProfilEmitovanja.LokalniId))
                p.ProfiliEmitovanja.Insert(0, ProfilEmitovanja.Lokalni());
            if (p.AktivniProfil == null) p.AktivniProfilId = ProfilEmitovanja.LokalniId;
            return p;
        }

        string Tekst(string kljuc, string podrazumevano = "") =>
            koren.TryGetProperty(kljuc, out var vrednost) && vrednost.ValueKind == JsonValueKind.String
                ? vrednost.GetString() ?? podrazumevano : podrazumevano;
        int Broj(string kljuc, int podrazumevano) =>
            koren.TryGetProperty(kljuc, out var vrednost) && vrednost.ValueKind == JsonValueKind.Number && vrednost.TryGetInt32(out int broj)
                ? broj : podrazumevano;

        int kbps = Broj("StreamKbps", 128), hz = Broj("StreamHz", 44100);
        p.ProfiliEmitovanja[0] = p.ProfiliEmitovanja[0] with
        {
            Kbps = kbps, Hz = hz, AdresaSlusaoca = Tekst("StreamLokalniJavniUrl", p.ProfiliEmitovanja[0].AdresaSlusaoca),
        };
        foreach (var (id, naziv, prefiks, url) in new[]
                 {
                     ("Test", "Test stanica", "StreamTest", "StreamTestJavniUrl"),
                     ("Etar", "Glavna stanica", "Stream", "StreamEtarJavniUrl"),
                 })
        {
            string mount = Tekst(prefiks + "Mount"), lozinka = Tekst(prefiks + "Lozinka");
            if (mount.Length == 0 && lozinka.Length == 0 && Tekst(url).Length == 0) continue;
            p.ProfiliEmitovanja.Add(new(id, naziv, Tekst(prefiks + "Server"), Broj(prefiks + "Port", 80),
                mount, Tekst(prefiks + "Korisnik", "source"), lozinka, Tekst(url), kbps, hz));
        }
        var cilj = Tekst("StreamCilj", "Test");
        if (p.ProfiliEmitovanja.Any(profil => profil.Id == cilj)) p.AktivniProfilId = cilj;
        if (p.StreamOporavak is { ProfilId: null } stari && p.AktivniProfil is { } profil)
            p.StreamOporavak = stari with { ProfilId = profil.Id };
        return p;
    }

    public void Sacuvaj(bool iRezervu = false)
    {
        try
        {
            Sistem.SiguranFajl.Upisi(Putanje.Podesavanja, JsonSerializer.Serialize(this, Format), iRezervu);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException
                                       or ArgumentException or NotSupportedException)
        {
            Dnevnik.Greska("Čuvanje podešavanja", ex);
        }
    }
}
