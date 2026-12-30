using Bronxamp.Vm;
using Bronxamp.Zvuk;
using ManagedBass;
using ManagedBass.Enc;
using static Bronxamp.Testovi.Spisak;

namespace Bronxamp.Testovi;

public static class StudioTestovi
{
    public static Task Obrada()
    {
        using var studio = new StudioMikser();
        studio.PodesiFormat(48000);
        var semplovi = new float[960];
        var ulaz = new float[480];
        Array.Fill(semplovi, 0.4f);
        studio.JacinaMuzike = 0.5f;
        studio.JacinaMastera = 0.5f;
        studio.ObradiSemplove(semplovi, false);
        Tvrdi(Math.Abs(semplovi[^1] - 0.1f) < 0.001, "muzika i master moraju nezavisno da menjaju miks");

        studio.JacinaMikrofona = 1.5f;
        Array.Clear(semplovi);
        Array.Fill(ulaz, 0.2f);
        studio.DodajUlaz(ulaz);
        studio.ObradiSemplove(semplovi, true);
        Tvrdi(Math.Abs(semplovi[^1] - 0.15f) < 0.001, "mikrofon se čuje na oba kanala i bez muzike");

        studio.JacinaMuzike = 1;
        studio.JacinaMastera = 1;
        studio.JacinaMikrofona = 1;
        studio.Talkover = true;
        Array.Fill(ulaz, 0.1f);
        for (int i = 0; i < 30; i++)
        {
            Array.Fill(semplovi, 0.4f);
            studio.DodajUlaz(ulaz);
            studio.ObradiSemplove(semplovi, true);
        }
        Tvrdi(Math.Abs(semplovi[^1] - (0.4f * 0.178f + 0.1f)) < 0.005, "talkover ne spušta muziku za −15 dB");

        for (int i = 0; i < 30; i++)
        {
            Array.Fill(semplovi, 0.4f);
            studio.ObradiSemplove(semplovi, true);
        }
        Tvrdi(semplovi[^1] < 0.12f, "talkover nema zadržavanje posle govora");

        for (int i = 0; i < 220; i++)
        {
            Array.Fill(semplovi, 0.4f);
            studio.ObradiSemplove(semplovi, true);
        }
        Tvrdi(Math.Abs(semplovi[^1] - 0.4f) < 0.005, "talkover ne vraća prirodno jačinu muzike");
        return Task.CompletedTask;
    }

    /// <summary>Held: open while held. A short press: open until the next one.</summary>
    public static Task Pritisak()
    {
        var p = new PritisakMikrofona();
        TimeSpan U(double s) => TimeSpan.FromSeconds(s);
        Tvrdi(p.Pritisni(false, U(1)) && !p.Pritisni(true, U(1.1)), "pritisak mora da uključi, a ponavljanje tastera ne radi ništa");
        Tvrdi(p.Pusti(U(3)), "posle držanja mikrofon mora da se ugasi");
        Tvrdi(p.Pritisni(false, U(4)) && !p.Pusti(U(4.2)), "kratak klik ostavlja mikrofon uključen");
        Tvrdi(!p.Pritisni(true, U(60)) && p.Pusti(U(60.1)), "drugi klik mora da ga ugasi");
        Tvrdi(!p.Pusti(U(61)), "puštanje bez pritiska ne radi ništa");
        return Task.CompletedTask;
    }

    /// <summary>The encoder gets the microphone, the speakers of this computer never do.</summary>
    public static Task MikrofonSamoUEmisiju()
    {
        using var plejer = new ZvukPlejer(dekodiranje: true);
        Tvrdi(plejer.Pokreni(0), "BASS nije pokrenut");
        var fajl = Path.Combine(NoviFolder(), "emisija.wav");
        int enkoder = BassEnc.EncodeStart(plejer.Mikser, fajl, EncodeFlags.PCM, null, IntPtr.Zero);
        Tvrdi(enkoder != 0, $"enkoder: {Bass.LastError}");
        Tvrdi(plejer.PokreniMikserZaMikrofon(), "kontinuirani master nije pokrenut");
        plejer.JacinaMikrofona = 1;
        plejer.DodajUlazMikrofona(Enumerable.Repeat(0.5f, plejer.Frekvencija / 5).ToArray());
        var zvucnici = ZvukTestovi.Procitaj(plejer.Mikser, plejer.Frekvencija / 10);
        BassEnc.EncodeStop(enkoder);

        Tvrdi(zvucnici.Length > 0 && zvucnici.All(v => Math.Abs(v) < 0.001f), $"mikrofon se čuje na zvučnicima (vrh {zvucnici.Max(Math.Abs):F3})");
        var zapis = File.ReadAllBytes(fajl).AsSpan();
        int pocetak = zapis.IndexOf("data"u8) + 8;
        var emisija = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(zapis[pocetak..]);
        float vrh = 0;
        foreach (var v in emisija) vrh = Math.Max(vrh, Math.Abs(v));
        Tvrdi(Math.Abs(vrh - 0.5f) < 0.01f, $"mikrofon ne stiže do enkodera (vrh {vrh:F3})");
        return Task.CompletedTask;
    }

    public static Task JedanKanal()
    {
        using var studio = new StudioMikser();
        studio.PodesiFormat(48000);
        studio.JacinaMikrofona = 1;
        studio.KanaliUlaza = 2;
        float Kroz(float levo, float desno)
        {
            var ulaz = new float[200];
            for (int i = 0; i < ulaz.Length; i += 2) { ulaz[i] = levo; ulaz[i + 1] = desno; }
            var izlaz = new float[200];
            studio.DodajUlaz(ulaz);
            studio.ObradiSemplove(izlaz, true);
            return izlaz[^1];
        }
        Tvrdi(Math.Abs(Kroz(0.00001f, 0.5f) - 0.5f) < 0.001, "mikrofon na desnom ulazu mora da prođe punom jačinom");
        Tvrdi(Math.Abs(Kroz(0.5f, 0) - 0.5f) < 0.001, "mikrofon na levom ulazu mora da prođe punom jačinom");
        Tvrdi(Math.Abs(Kroz(0.4f, 0.4f) - 0.4f) < 0.001, "stereo mikrofon se ne udvostručuje");
        return Task.CompletedTask;
    }

    public static async Task TokMuzike()
    {
        // Exercise microphone-only output, music pause and end while the microphone mode is active.
        // The continuous audio bus is opened without accessing a physical recording device.
        using var plejer = new ZvukPlejer(dekodiranje: true);
        Tvrdi(plejer.Pokreni(0), "BASS nije pokrenut");
        Tvrdi(plejer.PokreniMikserZaMikrofon(), "kontinuirani master nije pokrenut");
        Tvrdi(plejer.ImaZvukaZaEmitovanje && plejer.Stanje == ZvukStanje.Stoji, "mikrofon mora da pokreće izlaz bez muzike");
        var samoMikrofon = ZvukTestovi.Procitaj(plejer.Mikser, 1000);
        Tvrdi(samoMikrofon.Length >= 2000, "mikser staje bez izvora muzike");

        var f = NoviFolder();
        var a = ZvukTestovi.NapisiWav(f, "a.wav", 440, 0, 44100, 0.5f);
        var b = ZvukTestovi.NapisiWav(f, "b.wav", 880, 0, 44100, 0.5f);
        Tvrdi(await plejer.PustiAsync(new ZvukStavka(a)), "pesma se ne otvara uz mikrofon");
        var sledeca = new ZvukStavka(b);
        var promena = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        plejer.PesmaPocela += s => { if (s == sledeca) promena.TrySetResult(); };
        plejer.PostaviSledecu(sledeca, 0);
        await Task.Delay(300);
        var prvi = ZvukTestovi.Procitaj(plejer.Mikser, 4000);
        Tvrdi(prvi.Any(v => Math.Abs(v) > 0.1f), "muzika se ne čuje uz mikrofon");
        double pozicija = plejer.Pozicija;
        plejer.Pauza();
        var pauza = ZvukTestovi.Procitaj(plejer.Mikser, 4000);
        Tvrdi(pauza.Length >= 8000 && pauza.All(v => Math.Abs(v) < 0.0001f), "pauza ne čuva izlaz mikrofona");
        Tvrdi(Math.Abs(plejer.Pozicija - pozicija) < 0.001, "pesma se pomera tokom pauze");
        plejer.Nastavi();
        var kraj = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        plejer.RedZavrsen += () => kraj.TrySetResult();
        ZvukTestovi.Procitaj(plejer.Mikser, plejer.Frekvencija * 11 / 10);   // the card may run at 48 kHz
        await Task.WhenAny(promena.Task, Task.Delay(1500));
        Tvrdi(promena.Task.IsCompleted && plejer.Tekuca == sledeca && !kraj.Task.IsCompleted,
            $"mikrofon prekida ili preskače unapred učitanu sledeću pesmu (promena {promena.Task.IsCompleted}, kraj {kraj.Task.IsCompleted}, tekuća {plejer.Tekuca?.Putanja}, stanje {plejer.Stanje}, poz {plejer.Pozicija:F2}, {plejer.Frekvencija} Hz)");
        ZvukTestovi.Procitaj(plejer.Mikser, plejer.Frekvencija * 11 / 10);   // the card may run at 48 kHz
        await Task.WhenAny(kraj.Task, Task.Delay(1500));
        Tvrdi(kraj.Task.IsCompleted && plejer.Stanje == ZvukStanje.Stoji && plejer.ImaZvukaZaEmitovanje,
            "kraj reda nije prijavljen dok je mikrofon otvoren");
        plejer.IskljuciMikrofon();
        Tvrdi(!plejer.ImaZvukaZaEmitovanje, "izlaz ostaje otvoren posle isključenja mikrofona");
    }
}
