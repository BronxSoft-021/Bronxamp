using ManagedBass;
using ManagedBass.DirectX8;

namespace Bronxamp.Zvuk;

/// <summary>Plays one track on a second output device, independently of the main player (headphones cue).</summary>
public sealed class Preslusavanje : IDisposable
{
    private int _kanal;
    private readonly List<int> _efekti = [];

    public bool Svira => _kanal != 0 && Bass.ChannelIsActive(_kanal) == PlaybackState.Playing;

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
        PostaviEkvilajzer(ekvilajzer, bas, srednji, visoki);
        return Bass.ChannelPlay(_kanal);
    }

    public void PostaviEkvilajzer(bool ukljucen, double bas, double srednji, double visoki)
    {
        UkloniEfekte();
        if (!ukljucen || _kanal == 0) return;

        foreach (var (frekvencija, pojacanje) in new[] { (100f, bas), (1000f, srednji), (6000f, visoki) })
        {
            if (!double.IsFinite(pojacanje) || pojacanje == 0) continue;
            int efekat = Bass.ChannelSetFX(_kanal, EffectType.DXParamEQ, 0);
            if (efekat != 0)
            {
                _efekti.Add(efekat);
                var parametri = new DXParamEQParameters
                {
                    fCenter = frekvencija,
                    fBandwidth = 24,
                    fGain = (float)Math.Clamp(pojacanje, -6, 6)
                };
                if (Bass.FXSetParameters(efekat, parametri)) continue;
            }
            Dnevnik.Upisi($"Ekvilajzer preslušavanja: {Bass.LastError}");
            UkloniEfekte();
            return;
        }
    }

    private void UkloniEfekte()
    {
        foreach (int efekat in _efekti) Bass.ChannelRemoveFX(_kanal, efekat);
        _efekti.Clear();
    }

    public void Premotaj(double sekunde)
    {
        if (_kanal != 0) Bass.ChannelSetPosition(_kanal, Bass.ChannelSeconds2Bytes(_kanal, sekunde));
    }

    public void Zaustavi()
    {
        if (_kanal != 0) Bass.StreamFree(_kanal);
        _kanal = 0;
        _efekti.Clear();
    }

    public void Dispose() => Zaustavi();
}
