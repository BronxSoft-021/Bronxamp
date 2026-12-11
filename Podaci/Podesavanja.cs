using System.Text.Json;
using System.Text.Json.Serialization;

namespace Bronxamp.Podaci;

public sealed record VestiZaDan(string Putanja, string Sati, bool PreHita);

public sealed record TerminKalendaraZaDan(string Naziv, string Izvor, string Vreme, string Kraj, bool Cela, List<string>? Fajlovi = null);

public sealed record ZapamcenaEmisija(string Vreme, string? Jingl, string? Kraj = null, bool Cela = false);
public sealed record OporavakEmitovanja(DateTime Datum, CiljEmitovanja Cilj, string Host, int Port, string Mount, string Korisnik);

/// <summary>
/// Where the stream goes. The test station comes first, so a fresh or upgraded install never starts on air by
/// itself: the real station has to be picked, and the program asks before it is.
/// </summary>
public enum CiljEmitovanja { Test, Lokalno, Etar }

public sealed class Podesavanja
{
    private static readonly JsonSerializerOptions Format = new() { WriteIndented = true };

    public double Prelaz { get; set; } = 3;
    public bool PrelazUAlbumima { get; set; }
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

    /// <summary>Limiter on the mixer: keeps peaks below full scale so the stream cannot clip.</summary>
    public bool Limiter { get; set; }

    /// <summary>Play every song at the same loudness (measured at scan time, see <see cref="Podaci.Baza"/>).</summary>
    public bool Normalizuj { get; set; }

    /// <summary>Target loudness in LUFS. −14 is the usual choice for a stream.</summary>
    public double CiljLufs { get; set; } = -14;

    /// <summary>If a song is already within this many dB of the target, it is left alone.</summary>
    public double PragDb { get; set; } = 1;

#if BRONXAMP_PROBA
    public string FolderSema { get; set; } = Path.Combine(Putanje.Podaci, "šema");
    public string FolderJinglovi { get; set; } = Path.Combine(Putanje.Podaci, "jinglovi");
#else
    public string FolderSema { get; set; } = IzvorDana.PodrazumevanaSema;
    public string FolderJinglovi { get; set; } = IzvorDana.PodrazumevaniJinglovi;
#endif
    public double Tolerancija { get; set; } = 5;

    /// <summary>The real station (on air). The address and user are public, the mount is not shown to anyone else.</summary>
    public string StreamServer { get; set; } = "link.zeno.fm";
    public int StreamPort { get; set; } = 80;
    public string StreamMount { get; set; } = "";
    public string StreamKorisnik { get; set; } = "source";

    /// <summary>Encrypted for this Windows user, see <see cref="Sistem.Zastita"/>.</summary>
    public string StreamLozinka { get; set; } = "";
    public string StreamFormat { get; set; } = "MP3";
    public int StreamKbps { get; set; } = 128;

    /// <summary>
    /// Sample rate sent to the server: 44100, 48000, or 0 for the sound card's own rate. LAME resamples from the
    /// mixer's rate, so a 48 kHz card can still send 44.1 kHz (as RadioBOSS does). A settings file from before has no value and gets 44100.
    /// </summary>
    public int StreamHz { get; set; } = 44100;
    public string StreamJavniUrl { get; set; } = "";

    /// <summary>
    /// Test station, Zeno test station or the real station. Replaced the old "probno" box (16. 11. 2026); a
    /// settings file from before has no value here and so starts on the test station.
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public CiljEmitovanja StreamCilj { get; set; } = CiljEmitovanja.Test;
    public OporavakEmitovanja? StreamOporavak { get; set; }

    /// <summary>The Zeno test station: its own address, mount and password, so it never mixes with the real one.</summary>
    public string StreamTestServer { get; set; } = "link.zeno.fm";
    public int StreamTestPort { get; set; } = 80;
    public string StreamTestMount { get; set; } = "";
    public string StreamTestKorisnik { get; set; } = "source";

    /// <summary>Encrypted for this Windows user, like <see cref="StreamLozinka"/>.</summary>
    public string StreamTestLozinka { get; set; } = "";

    /// <summary>The opening of the day. Empty until the people pick it.</summary>
    public string? PocetakSpica { get; set; }
    public string? PocetakJinglHita { get; set; }
    public string? PocetakJingl { get; set; }

    /// <summary>By file name, so a jingle keeps its label if the folder moves.</summary>
    public Dictionary<string, VrstaJingla> OznakeJinglova { get; set; } = [];
    public Dictionary<string, VestiZaDan> VestiPoDanu { get; set; } = [];
    public Dictionary<string, List<TerminKalendaraZaDan>> KalendarPoDanu { get; set; } = [];
    public Dictionary<string, ZapamcenaEmisija> Emisije { get; set; } = [];

    public static IReadOnlyList<string> PodrazumevaneKolone { get; } = ["Izvodjac", "Naslov", "Trajanje"];

    /// <summary>Columns of the song list, in their order on screen.</summary>
    public List<string> KoloneSpiska { get; set; } = [.. PodrazumevaneKolone];
    public Dictionary<string, double> SirineKolona { get; set; } = [];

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
            if (File.Exists(Putanje.Podesavanja))
                return JsonSerializer.Deserialize<Podesavanja>(File.ReadAllText(Putanje.Podesavanja)) ?? new Podesavanja();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            Dnevnik.Greska("Učitavanje podešavanja", ex);
        }
        return new Podesavanja();
    }

    public void Sacuvaj()
    {
        try
        {
            // Through a temporary file, so a crash during the write cannot leave a broken file behind.
            var privremeni = Putanje.Podesavanja + ".novo";
            File.WriteAllText(privremeni, JsonSerializer.Serialize(this, Format));
            File.Move(privremeni, Putanje.Podesavanja, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException
                                       or ArgumentException or NotSupportedException)
        {
            Dnevnik.Greska("Čuvanje podešavanja", ex);
        }
    }
}
