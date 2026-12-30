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

    /// <summary>The computer shows itself to the phones this long before the programme starts.</summary>
    public const int TelefonPre = 60;

    /// <summary>For the screen test, which has no broadcast and cannot wait half a minute.</summary>
    public bool? TelefonProba { get; set; }
    public TimeSpan TelefonRep { get; set; } = TimeSpan.FromSeconds(30);

    private DateTime _telefonRadioDo;
    private DateTime? _najavaTelefona;
    private DateTimeOffset? _rokProbe;
    private bool _simulirajGresku, _probaStrima;
    internal static bool ProbniPrekid(TimeSpan ostalo) => ostalo.TotalSeconds is <= 105 and > 45;
    private bool _cekaVezuProbe;
    public bool ProbaNadzora => _rokProbe.HasValue;
    public string OpisProbe { get; private set; } = "";
    private bool ZauzetNadzor => Dan.DanTraje || Plejer.EmitovanjeUToku || Plejer.PovezanNaServer;

    public void ProbajNadzor(bool greska, bool strim = false)
    {
        if (ProbaNadzora) { ZavrsiProbuNadzora("Proba je prekinuta."); return; }
        if (ZauzetNadzor) { OpisProbe = Rec.T("Proba je dostupna dok dan i emitovanje nisu pokrenuti."); return; }
        if (!Podesavanja.Telefon || !OsveziTelefon()) { OpisProbe = Rec.T("Upiši adresu servera (https) i token računara."); return; }
        _probaStrima = strim;
        _simulirajGresku = greska && !strim;
        _cekaVezuProbe = true;
        _rokProbe = DateTimeOffset.UtcNow.AddSeconds(15);
        _telefonKljucStanja = "";
        OtkucajTelefona();
    }

    private void ZavrsiProbuNadzora(string opis)
    {
        _rokProbe = null;
        _telefonKljucStanja = "";
        OpisProbe = Rec.T(opis);
        if (!TelefonTrebaSada) _ = OdjaviTelefon();
    }

    private void KorakProbe()
    {
        if (_rokProbe is not { } rok) return;
        if (ZauzetNadzor) { ZavrsiProbuNadzora("Proba je prekinuta."); return; }
        var sada = DateTimeOffset.UtcNow;
        if (_cekaVezuProbe)
        {
            if (_telefon?.Povezan != true)
            {
                OpisProbe = Rec.T("Povezivanje…");
                if (sada >= rok) ZavrsiProbuNadzora("Nema veze sa serverom za telefone");
                return;
            }
            _cekaVezuProbe = false;
            rok = sada.AddMinutes(2);
            _rokProbe = rok;
        }
        var ostalo = rok - sada;
        if (ostalo.TotalSeconds <= (_probaStrima ? 0 : _simulirajGresku ? -12 : -6))
        {
            ZavrsiProbuNadzora(_telefon?.Povezan == true ? "Proba nadzora je završena." : "Nema veze sa serverom za telefone");
            return;
        }
        OpisProbe = _telefon?.Povezan != true ? Rec.T("Nema veze sa serverom za telefone")
            : _probaStrima ? Rec.T(ProbniPrekid(ostalo) ? "Simulirani prekid strima" : "Simulirana veza sa strimom")
                + " · " + TimeSpan.FromSeconds(Math.Ceiling(ostalo.TotalSeconds)).ToString(@"mm\:ss")
            : ostalo > TimeSpan.Zero ? Rec.T("Proba nadzora") + " · " + TimeSpan.FromSeconds(Math.Ceiling(ostalo.TotalSeconds)).ToString(@"mm\:ss")
            : Rec.T(_simulirajGresku ? "Simulacija kašnjenja" : "Simulacija početka programa");
    }

    /// <summary>
    /// Whether this is the computer the phones should watch now. A day that waits for its first item counts only
    /// shortly before it, although the broadcast may be switched on already; a pause in the middle of a day counts.
    /// </summary>
    public static bool TelefonTreba(TimeSpan? doPocetka, bool dan, bool emitovanje) =>
        doPocetka is { } ostalo ? ostalo <= TimeSpan.FromSeconds(TelefonPre) : dan || emitovanje;

    private bool TelefonTrebaSada => TelefonProba ?? (Plejer.PovezanNaServer || TelefonTreba(Dan.DoPocetka, Dan.DanTraje, Plejer.EmitovanjeUToku));
    private volatile int _prioritetTelefona;
    private bool _uPripravnosti, _telefonZatvoren;
    private int PrioritetTelefona() => Plejer.PovezanNaServer ? 4
        : Plejer.EmitovanjeUToku && Dan.DoPocetka == null ? 3
        : Dan.DanPoceo ? 2 : Dan.DanTraje ? 1 : 0;

    private async Task ProveriMirnuPrijavu(Uri server, string token)
    {
        var postavke = _telefonPodesen;
        using var provera = new ServerTelefona(server, token);
        if (await provera.MozeMirnaPrijava() && !_telefonZatvoren && _telefonPodesen == postavke && _telefon == null && !Dan.DanTraje)
        {
            _telefonRadioDo = DateTime.UtcNow;
            PoveziTelefon();
        }
    }

    /// <summary>Takes over the settings. False when they are on but not usable.</summary>
    public bool OsveziTelefon()
    {
        var p = Podesavanja;
        var token = Zastita.Desifruj(p.TelefonKljuc);
        var sada = (p.Telefon, p.TelefonServer, token, p.TelefonRacunar);
        bool ispravno = ServerTelefona.Adresa(p.TelefonServer) != null && token.Length > 0;
        if (sada == _telefonPodesen) return !p.Telefon || ispravno;

        _telefonSat?.Stop();
        _rokProbe = null;
        OpisProbe = "";
        OdjaviTelefon();
        _telefonPodesen = sada;
        if (!p.Telefon) return true;
        if (!ispravno) return false;
        _telefonRadioDo = DateTime.UtcNow;
        if (TelefonTrebaSada || Dan.DanTraje) PoveziTelefon();
        else _ = ProveriMirnuPrijavu(ServerTelefona.Adresa(p.TelefonServer)!, token);
        _telefonSat ??= NoviSatTelefona();
        _telefonSat.Start();
        return true;
    }

    private void OtkucajTelefona()
    {
        _prioritetTelefona = PrioritetTelefona();
        KorakProbe();
        // Publish a new or cancelled schedule once, even during the quiet overnight interval.
        if (_najavaTelefona != Dan.NajavaPocetka)
        {
            _najavaTelefona = Dan.NajavaPocetka;
            _telefonRadioDo = DateTime.UtcNow;
            if (_telefon == null) PoveziTelefon();
        }
        if (TelefonTrebaSada || ProbaNadzora)
        {
            _telefonRadioDo = DateTime.UtcNow;
            if (_telefon == null) PoveziTelefon();
        }
        else if (_telefon is { } veza)
        {
            // The goodbye needs a connection; without one for this long (another computer is on) it is given up.
            var proslo = DateTime.UtcNow - _telefonRadioDo;
            if ((veza.Povezan && proslo >= TelefonRep) || proslo >= TimeSpan.FromMinutes(2)) OdjaviTelefon();
        }
        PosaljiTelefonima();
    }

    private void PoveziTelefon()
    {
        var p = Podesavanja;
        if (ServerTelefona.Adresa(p.TelefonServer) is not { } adresa) return;
        _prioritetTelefona = PrioritetTelefona();
        var veza = new HostVeza(adresa, Zastita.Desifruj(p.TelefonKljuc), ServerTelefona.Ime(p.TelefonRacunar), () => _prioritetTelefona);
        veza.Pripravnost += () => _ui.BeginInvoke(() =>
        {
            if (_telefon != veza || _uPripravnosti) return;
            _uPripravnosti = true;
            DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Rec.T("Drugi računar vodi nadzor. Ovaj računar je u pripravnosti."));
            if (ProbaNadzora) ZavrsiProbuNadzora("Drugi računar vodi nadzor. Ovaj računar je u pripravnosti.");
        });
        veza.Spojen += () => _ui.BeginInvoke(() =>
        {
            if (_telefon != veza) return;
            if (_uPripravnosti) DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Rec.T("Ovaj računar je preuzeo nadzor."));
            _uPripravnosti = false;
            _telefonKljucStanja = "";
        });
        veza.Komanda += poruka => _ui.BeginInvoke(() => { if (_telefon == veza && veza.Povezan) IzvrsiSaTelefona(poruka); });
        veza.Prekid += razlog => _ui.BeginInvoke(() =>
        {
            if (_telefon == veza) Dnevnik.Greska(Rec.T("Nema veze sa serverom za telefone"), new IOException(razlog));
        });
        _telefon = veza;
        veza.Pokreni();
    }

    /// <summary>Leaves the server on purpose and says so. The returned task ends when that has gone out.</summary>
    private Task OdjaviTelefon()
    {
        if (_telefon is not { } veza) return Task.CompletedTask;
        _telefon = null;
        var poslednje = StanjeZaTelefon();
        poslednje["seq"] = ++_telefonSeq;
        poslednje["allowedActions"] = new JsonArray();
        poslednje["kraj"] = true;
        return Task.Run(() => veza.Zavrsi(poslednje));
    }

    private DispatcherTimer NoviSatTelefona()
    {
        var sat = new DispatcherTimer(DispatcherPriority.Background, _ui) { Interval = TimeSpan.FromMilliseconds(500) };
        sat.Tick += (_, _) => OtkucajTelefona();
        return sat;
    }

    // At once when something changes, otherwise every ten seconds; in between the phone counts the time itself.
    private void PosaljiTelefonima()
    {
        if (_telefon is not { Povezan: true } veza) return;
        var s = StanjeZaTelefon();
        var poredjenje = (JsonObject)s.DeepClone();
        poredjenje.Remove("observedAt");
        poredjenje.Remove("sentAtMs");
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
        if (ProbaNadzora || !Podesavanja.TelefonKomande || Plejer.MikrofonUkljucen) return [];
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
        var snapshot = new JsonObject
        {
            ["v"] = 1,
            ["type"] = "state.snapshot",
            ["controlRevision"] = _telefonRevizija,
            ["observedAt"] = DateTimeOffset.UtcNow,
            ["sentAtMs"] = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            ["startAt"] = Dan.NajavaPocetka is { } pocetak ? new DateTimeOffset(pocetak).ToUnixTimeMilliseconds() : (long?)null,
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
            // By hand, a pause or a stop is not a broken connection; during a day silence still is.
            ["bezMuzike"] = Plejer.CekaMuziku && !Dan.DanTraje,
            ["remoteEnabled"] = Podesavanja.TelefonKomande,
            ["allowedActions"] = new JsonArray(dozvoljene.Select(d => (JsonNode?)d).ToArray()),
            ["jezik"] = Podesavanja.Jezik,
            ["etar"] = Plejer.PovezanNaServer,
            ["veza"] = strimStanje,
            ["dan"] = Dan.DanPoceo,
            ["segment"] = Dan.SegmentNaEtru,
            ["sledeceU"] = Plejer.KarticaSlediVreme,
            ["zadato"] = Dan.KarticaZadatoVreme,
        };
        if (_rokProbe is { } rok && !_cekaVezuProbe && !ZauzetNadzor)
        {
            var pocelo = !_simulirajGresku && DateTimeOffset.UtcNow >= rok;
            var ime = Rec.T("Proba nadzora");
            snapshot["test"] = true;
            snapshot["startAt"] = pocelo ? null : JsonValue.Create(rok.ToUnixTimeMilliseconds());
            snapshot["dan"] = pocelo;
            snapshot["remoteEnabled"] = false;
            snapshot["player"] = new JsonObject { ["title"] = ime, ["artist"] = "", ["status"] = "stopped", ["playbackId"] = "", ["durationMs"] = 0, ["positionMs"] = 0 };
            snapshot["next"] = new JsonObject { ["title"] = ime };
            snapshot["zadato"] = ime;
            if (_probaStrima)
            {
                // Never advertise a fake live encoder to the server or claim broadcast priority.
                snapshot["startAt"] = null;
                snapshot["dan"] = false;
                snapshot["testStream"] = ProbniPrekid(rok - DateTimeOffset.UtcNow) ? "lost" : "connected";
            }
            snapshot["segment"] = ime;
            snapshot["sledeceU"] = ime + " · " + rok.ToLocalTime().ToString("HH:mm:ss");
        }
        return snapshot;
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
        if (ProbaNadzora || !Podesavanja.TelefonKomande) return "REMOTE_DISABLED";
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
