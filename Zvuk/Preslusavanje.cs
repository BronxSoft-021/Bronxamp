using ManagedBass;

namespace Bronxamp.Zvuk;

/// <summary>Plays one track on a second output device, independently of the main player (headphones cue).</summary>
public sealed class Preslusavanje : IDisposable
{
    private int _kanal;
    private readonly Ekvilajzer _ekvilajzer = new(0);

    // A stream from the internet is often only waiting for data, and a paused one is still being listened to.
    public bool Svira => _kanal != 0 && Bass.ChannelIsActive(_kanal) != PlaybackState.Stopped;
    public bool Pauziran => _kanal != 0 && Bass.ChannelIsActive(_kanal) == PlaybackState.Paused;

    public void PauzaIliNastavi()
    {
        if (Pauziran) Bass.ChannelPlay(_kanal);
        else if (_kanal != 0) Bass.ChannelPause(_kanal);
    }

    public double Pozicija => _kanal == 0 ? 0 : Bass.ChannelBytes2Seconds(_kanal, Bass.ChannelGetPosition(_kanal));
    public double Trajanje => _kanal == 0 ? 0 : Bass.ChannelBytes2Seconds(_kanal, Bass.ChannelGetLength(_kanal));

    public bool Pusti(string putanja, int uredjaj, bool ekvilajzer = false, double bas = 0, double srednji = 0, double visoki = 0)
    {
        Zaustavi();
        int prethodni = Bass.CurrentDevice;
        if (!Bass.Init(uredjaj, 44100, DeviceInitFlags.Default, IntPtr.Zero, IntPtr.Zero) && Bass.LastError != Errors.Already)
        {
            Dnevnik.Upisi($"Preslušavanje, uređaj {uredjaj}: {Bass.LastError}");
            return false;
        }

        Bass.CurrentDevice = uredjaj;
        _kanal = Bass.CreateStream(putanja, 0, 0, BassFlags.Float | BassFlags.AutoFree);
        Bass.CurrentDevice = prethodni;

        if (_kanal == 0)
        {
            Dnevnik.Upisi($"Preslušavanje \"{putanja}\": {Bass.LastError}");
            return false;
        }
        _ekvilajzer.Postavi(_kanal, new(ekvilajzer, bas, srednji, visoki));
        return Bass.ChannelPlay(_kanal);
    }

    private int _zahtev;

    /// <summary>An address is being connected to; nothing plays yet, and nothing has failed.</summary>
    public bool Povezuje { get; private set; }

    /// <summary>Like <see cref="Pusti"/> for an address on the internet. Connecting takes a moment, so it is not waited for on screen.</summary>
    public async Task<bool> PustiAdresu(string adresa, int uredjaj)
    {
        Zaustavi();
        int zahtev = _zahtev;
        Povezuje = true;
        int kanal = await Task.Run(() =>
        {
            if (!Bass.Init(uredjaj, 44100, DeviceInitFlags.Default, IntPtr.Zero, IntPtr.Zero) && Bass.LastError != Errors.Already) return 0;
            int prethodni = Bass.CurrentDevice;
            Bass.CurrentDevice = uredjaj;
            int k = Bass.CreateStream(adresa, 0, BassFlags.AutoFree, null, IntPtr.Zero);
            if (k == 0) Dnevnik.Upisi($"Preslušavanje sa interneta: {Bass.LastError}");
            Bass.CurrentDevice = prethodni;
            return k;
        });
        // Stopped, or something else chosen, while this was connecting.
        if (zahtev != _zahtev)
        {
            if (kanal != 0) Bass.StreamFree(kanal);
            return true;
        }
        Povezuje = false;
        _kanal = kanal;
        return _kanal != 0 && Bass.ChannelPlay(_kanal);
    }

    public void PostaviEkvilajzer(OpseziZvuka opsezi)
    {
        if (Svira) _ekvilajzer.Postavi(_kanal, opsezi);
    }

    public bool Premotaj(double sekunde) =>
        _kanal != 0 && Bass.ChannelSetPosition(_kanal, Bass.ChannelSeconds2Bytes(_kanal, Math.Clamp(sekunde, 0, Math.Max(0, Trajanje - 1))));

    public void Zaustavi()
    {
        _zahtev++;
        Povezuje = false;
        if (_kanal != 0) Bass.StreamFree(_kanal);
        _kanal = 0;
        _ekvilajzer.ZaboraviKanal();
    }

    public void Dispose() => Zaustavi();
}
