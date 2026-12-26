using System.Globalization;
using System.IO;
using System.Text.Json.Nodes;
using System.Windows.Threading;
using Bronxamp.Podaci;
using Bronxamp.Prikaz;
using Bronxamp.Sistem;
using Bronxamp.Zvuk;

namespace Bronxamp.Vm;

public sealed partial class GlavniVm
{
    private HostVeza? _telefon;
    private (bool, string, string, string) _telefonPodesen;
    private DispatcherTimer? _telefonSat;
    private string _telefonKljucStanja = "";
    private DateTime _telefonPoslato;
    private long _telefonSeq, _telefonRevizija;
    private object? _telefonStavka;
    private string _telefonPustanje = "", _telefonUpravljanje = "";
    private List<string>? _izvrsene;

    /// <summary>Starts or stops the connection to the phones' server after Settings. False when the settings are not usable.</summary>
    public bool OsveziTelefon()
    {
        var p = Podesavanja;
        var token = Zastita.Desifruj(p.TelefonKljuc);
        var sada = (p.Telefon, p.TelefonServer, token, p.TelefonRacunar);
        if (sada == _telefonPodesen) return !p.Telefon || _telefon != null;

        _telefonSat?.Stop();
        _telefon?.Dispose();
        _telefon = null;
        _telefonPodesen = sada;
        if (!p.Telefon) return true;
        if (ServerTelefona.Adresa(p.TelefonServer) is not { } adresa || token.Length == 0) return false;
        var veza = new HostVeza(adresa, token, ServerTelefona.Ime(p.TelefonRacunar), () => Dan.DanTraje || Plejer.PovezanNaServer);
        veza.Spojen += () => _ui.BeginInvoke(() => _telefonKljucStanja = "");
        veza.Komanda += poruka => _ui.BeginInvoke(() => IzvrsiSaTelefona(poruka));
        veza.Prekid += razlog => _ui.BeginInvoke(() =>
        {
            if (_telefon == veza) Dnevnik.Greska(Rec.T("Nema veze sa serverom za telefone"), new IOException(razlog));
        });
        _telefon = veza;
        _telefonSat ??= NoviSatTelefona();
        _telefonSat.Start();
        veza.Pokreni();
        return true;
    }

    private DispatcherTimer NoviSatTelefona()
    {
        var sat = new DispatcherTimer(DispatcherPriority.Background, _ui) { Interval = TimeSpan.FromMilliseconds(500) };
        sat.Tick += (_, _) => PosaljiTelefonima();
        return sat;
    }

    // At once when something changes, otherwise every ten seconds; in between the phone counts the time itself.
    private void PosaljiTelefonima()
    {
        if (_telefon is not { Povezan: true } veza) return;
        var s = StanjeZaTelefon();
        var poredjenje = (JsonObject)s.DeepClone();
        poredjenje.Remove("observedAt");
        poredjenje.Remove("seq");
        ((JsonObject)poredjenje["player"]!).Remove("positionMs");
        var kljuc = poredjenje.ToJsonString();
        if (kljuc == _telefonKljucStanja && DateTime.UtcNow - _telefonPoslato < TimeSpan.FromSeconds(10)) return;
        (_telefonKljucStanja, _telefonPoslato) = (kljuc, DateTime.UtcNow);
        s["seq"] = ++_telefonSeq;
        _ = veza.Posalji(s);
    }

    /// <summary>What a phone may ask for right now. No skipping and no volume, by decision; nothing while the microphone is open.</summary>
    public IReadOnlyList<string> DozvoljeneKomande()
    {
        if (!Podesavanja.TelefonKomande || Plejer.MikrofonUkljucen) return [];
        return Plejer.StanjeZvuka switch
        {
            ZvukStanje.Svira => ["PAUSE", "STOP"],
            ZvukStanje.Pauza => ["PLAY", "STOP"],
            _ when Dan.DanTraje => ["STOP"],
            _ => Plejer.ImaTekucu ? ["PLAY"] : [],
        };
    }

    /// <summary>Only what is on screen anyway: no file paths, server address or passwords.</summary>
    public JsonObject StanjeZaTelefon()
    {
        var stanje = Plejer.StanjeZvuka;
        var stavka = Plejer.StavkaNaEtru;
        if (!ReferenceEquals(stavka, _telefonStavka))
        {
            _telefonStavka = stavka;
            _telefonPustanje = stavka == null ? "" : "play-" + Guid.NewGuid().ToString("N")[..12];
        }
        var dozvoljene = DozvoljeneKomande();
        var upravljanje = $"{stanje}|{_telefonPustanje}|{string.Join(',', dozvoljene)}";
        if (upravljanje != _telefonUpravljanje)
        {
            _telefonUpravljanje = upravljanje;
            _telefonRevizija++;
        }
        var (strim, strimStanje) = (Plejer.StanjeStrima, Plejer.StatusEmitovanja);
        return new JsonObject
        {
            ["v"] = 1,
            ["type"] = "state.snapshot",
            ["controlRevision"] = _telefonRevizija,
            ["observedAt"] = DateTimeOffset.UtcNow,
            ["player"] = new JsonObject
            {
                ["status"] = stanje switch { ZvukStanje.Svira => "playing", ZvukStanje.Pauza => "paused", _ => "stopped" },
                ["playbackId"] = _telefonPustanje,
                ["title"] = Plejer.NaEtruPesma,
                ["artist"] = Plejer.NaEtruIzvodjac,
                ["positionMs"] = (long)(Plejer.PozicijaSekundi * 1000),
                ["durationMs"] = (long)(Plejer.TrajanjeSekundi * 1000),
            },
            ["next"] = new JsonObject { ["title"] = Plejer.KarticaSledi ?? "" },
            ["automation"] = Dan.DanTraje ? "auto" : "manual",
            ["stream"] = strim,
            ["remoteEnabled"] = Podesavanja.TelefonKomande,
            ["allowedActions"] = new JsonArray(dozvoljene.Select(d => (JsonNode?)d).ToArray()),
            ["jezik"] = Podesavanja.Jezik,
            ["etar"] = Plejer.PovezanNaServer,
            ["veza"] = strimStanje,
            ["dan"] = Dan.DanTraje,
            ["segment"] = Dan.SegmentNaEtru,
            ["sledeceU"] = Plejer.KarticaSlediVreme,
            ["zadato"] = Dan.KarticaZadatoVreme,
        };
    }

    private string FajlIzvrsenih => Path.Combine(Putanje.Podaci, "daljinske.txt");

    // Written before the player is touched: after a crash in between, the same command is not done again.
    private bool VecIzvrsena(string id)
    {
        _izvrsene ??= File.Exists(FajlIzvrsenih) ? File.ReadAllLines(FajlIzvrsenih).ToList() : [];
        if (_izvrsene.Contains(id)) return true;
        _izvrsene.Add(id);
        if (_izvrsene.Count > 200) _izvrsene.RemoveRange(0, _izvrsene.Count - 200);
        File.WriteAllLines(FajlIzvrsenih, _izvrsene);
        return false;
    }

    /// <summary>The computer has the last word: everything is checked again here, just before acting.</summary>
    public string IzvrsiKomandu(JsonObject p, DateTimeOffset vremeServera)
    {
        string T(string ime) => p[ime]?.ToString() ?? "";
        var sada = StanjeZaTelefon();
        var akcija = T("action");
        if (!Podesavanja.TelefonKomande) return "REMOTE_DISABLED";
        if (!DateTimeOffset.TryParse(T("expiresAt"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var rok) || vremeServera > rok) return "EXPIRED";
        if (T("expectedControlRevision") != sada["controlRevision"]!.ToString() || T("expectedPlaybackId") != _telefonPustanje) return "STALE_STATE";
        if (!DozvoljeneKomande().Contains(akcija)) return "NOT_ALLOWED";
        try
        {
            if (VecIzvrsena(T("commandId"))) return "DUPLICATE";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Dnevnik.Greska(Rec.T("Komanda sa telefona"), ex);
            return "NOT_RECORDED";
        }

        DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Rec.T("Komanda sa telefona: {0} ({1})", akcija, T("user")));
        switch (akcija)
        {
            case "PAUSE": Plejer.PauzirajCommand.Execute(null); break;
            case "PLAY": Plejer.PustiCommand.Execute(null); break;
            case "STOP" when Dan.DanTraje: Dan.Zaustavi(); break;
            case "STOP": Plejer.Stop(); break;
        }
        return "";
    }

    private void IzvrsiSaTelefona(JsonObject p)
    {
        if (_telefon is not { } veza) return;
        var razlog = IzvrsiKomandu(p, DateTimeOffset.UtcNow + veza.Pomak);
        _ = veza.Posalji(new JsonObject
        {
            ["v"] = 1,
            ["type"] = "command.result",
            ["commandId"] = p["commandId"]?.ToString(),
            ["status"] = razlog == "" ? "succeeded" : razlog == "EXPIRED" ? "expired" : "rejected",
            ["reason"] = razlog,
        });
        _telefonKljucStanja = "";
        PosaljiTelefonima();
    }
}
