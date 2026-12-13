using System.Text.Json.Serialization;

namespace Bronxamp.Podaci;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ProtokolEmitovanja { Icecast, IcecastPut, Shoutcast }

public sealed record ProfilEmitovanja(
    string Id, string Naziv, string Server = "", int Port = 8000, string Mount = "",
    string Korisnik = "source", string Lozinka = "", string AdresaSlusaoca = "",
    int Kbps = 128, int Hz = 44100, ProtokolEmitovanja Protokol = ProtokolEmitovanja.Icecast,
    int? StreamId = null)
{
    public const string LokalniId = "local-test";
    public const string LokalniServer = "127.0.0.1";
    public const int LokalniPort = 8000;
    public const string LokalniMount = "/test.mp3";
    public const string LokalnaLozinka = "bronxamp-test";

    public static ProfilEmitovanja Lokalni() => new(LokalniId, "Lokalni probni server",
        LokalniServer, LokalniPort, LokalniMount, Lozinka: Sistem.Zastita.Sifruj(LokalnaLozinka),
        AdresaSlusaoca: "http://127.0.0.1:8000/test.mp3");

    public string? GreskaVeze()
    {
        if (Uri.CheckHostName(Server.Trim('[', ']')) == UriHostNameType.Unknown || Port is < 1 or > 65535)
            return "Unesi ime ili IP adresu servera i ispravan port.";
        if (Protokol != ProtokolEmitovanja.Shoutcast &&
            (string.IsNullOrWhiteSpace(Mount) || Mount.Any(c => char.IsWhiteSpace(c) || c is '?' or '#' or '\\')))
            return "Unesi ispravan Icecast mount.";
        if (Protokol == ProtokolEmitovanja.Shoutcast && StreamId is <= 0)
            return "SHOUTcast ID strima mora biti veći od nule.";
        if (string.IsNullOrEmpty(Sistem.Zastita.Desifruj(Lozinka)))
            return "Unesi lozinku za emitovanje.";
        return null;
    }
}
