using ManagedBass;
using ManagedBass.DirectX8;

namespace Bronxamp.Zvuk;

public readonly record struct OpseziZvuka(bool Ukljucen, double Bas, double Srednji, double Visoki);

internal sealed class Ekvilajzer(int prioritet)
{
    private static readonly float[] Frekvencije = [100, 1000, 6000];
    private readonly int[] _efekti = new int[Frekvencije.Length];

    public void Postavi(int kanal, OpseziZvuka opsezi)
    {
        if (kanal == 0) return;
        double[] pojacanja = [opsezi.Bas, opsezi.Srednji, opsezi.Visoki];
        for (int i = 0; i < _efekti.Length; i++)
        {
            double pojacanje = pojacanja[i];
            if (!opsezi.Ukljucen || !double.IsFinite(pojacanje) || pojacanje == 0)
            {
                if (_efekti[i] != 0) Bass.ChannelRemoveFX(kanal, _efekti[i]);
                _efekti[i] = 0;
                continue;
            }

            if (_efekti[i] == 0) _efekti[i] = Bass.ChannelSetFX(kanal, EffectType.DXParamEQ, prioritet);
            var parametri = new DXParamEQParameters
            {
                fCenter = Frekvencije[i],
                fBandwidth = 24,
                fGain = (float)Math.Clamp(pojacanje, -6, 6),
            };
            if (_efekti[i] != 0 && Bass.FXSetParameters(_efekti[i], parametri)) continue;
            Dnevnik.Upisi($"Ekvilajzer {Frekvencije[i]} Hz: {Bass.LastError}");
            if (_efekti[i] != 0) Bass.ChannelRemoveFX(kanal, _efekti[i]);
            _efekti[i] = 0;
        }
    }

    public void ZaboraviKanal() => Array.Clear(_efekti);
}
