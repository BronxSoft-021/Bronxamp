using ManagedBass;

namespace Bronxamp.Zvuk;

/// <summary>
/// Peak limiter for the mixer's interleaved stereo float samples. Both channels share the gain.
/// </summary>
public sealed class Limiter
{
    private static readonly float Prag = (float)Math.Pow(10, -1.5 / 20);
    private readonly float _otpust;
    private float _pojacanje = 1f;

    private Limiter(int frekvencija) => _otpust = (float)Math.Exp(-1 / (0.060 * frekvencija));

    public static int Postavi(int mikser, int frekvencija)
    {
        if (mikser == 0) return 0;
        var limiter = new Limiter(frekvencija);
        return Bass.ChannelSetDSP(mikser, limiter.Obradi, IntPtr.Zero, 1);
    }

    private unsafe void Obradi(int efekat, int kanal, IntPtr bafer, int bajtova, IntPtr korisnik)
    {
        var semplovi = new Span<float>(bafer.ToPointer(), bajtova / sizeof(float));
        float pojacanje = _pojacanje;
        for (int i = 0; i + 1 < semplovi.Length; i += 2)
        {
            float vrh = Math.Max(Math.Abs(semplovi[i]), Math.Abs(semplovi[i + 1]));
            float granica = vrh > Prag ? Prag / vrh : 1f;
            pojacanje = Math.Min(granica, 1f - (1f - pojacanje) * _otpust);
            semplovi[i] *= pojacanje;
            semplovi[i + 1] *= pojacanje;
        }
        _pojacanje = pojacanje;
    }
}
