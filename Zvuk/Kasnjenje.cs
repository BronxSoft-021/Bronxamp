using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Http;
using ManagedBass;

namespace Bronxamp.Zvuk;

/// <summary>
/// How long the sound takes from the desk to a listener. Nothing is added to the broadcast: the loudness of what goes
/// to the encoder is noted, the listener address is recorded, and the two curves are slid over each other.
/// </summary>
public static class Kasnjenje
{
    /// <summary>Length of one point of a curve, in seconds.</summary>
    public const double Korak = 0.02;
    /// <summary>The curve of what was sent is collected this long before listening, then listening lasts this long.</summary>
    public const int Priprema = 45, Slusanje = 30;
    private const double NajmanjiPreklop = 15, NajvecePomeranje = 75, Prag = 0.7, Razlika = 0.05;

    /// <summary>Seconds from a sound leaving to it being heard; null when the two curves do not clearly match.</summary>
    /// <param name="poslato">The curve of the sent sound, its first point at <paramref name="poslatoOd"/> seconds.</param>
    /// <param name="primljeno">The curve of the received sound, its first point at <paramref name="primljenoOd"/>.</param>
    public static double? Uporedi(IReadOnlyList<float> poslato, double poslatoOd, IReadOnlyList<float> primljeno, double primljenoOd)
    {
        int najmanje = (int)(NajmanjiPreklop / Korak), pomaka = (int)(NajvecePomeranje / Korak);
        int razmak = (int)Math.Round((primljenoOd - poslatoOd) / Korak);
        var ocene = new double[pomaka];
        for (int k = 0; k < pomaka; k++)
        {
            // Received point i was sent as point i + razmak - k.
            int pocetak = Math.Max(0, k - razmak), kraj = Math.Min(primljeno.Count, poslato.Count - razmak + k);
            ocene[k] = kraj - pocetak < najmanje ? -1 : Slicnost(poslato, pocetak + razmak - k, primljeno, pocetak, kraj - pocetak);
        }
        int najbolji = Array.IndexOf(ocene, ocene.Max());
        if (ocene[najbolji] < Prag) return null;
        // A tune that repeats itself matches in two places, and then there is nothing to tell.
        int okolina = (int)(1 / Korak);
        for (int k = 0; k < pomaka; k++)
            if (Math.Abs(k - najbolji) > okolina && ocene[k] > ocene[najbolji] - Razlika) return null;
        return najbolji * Korak;
    }

    private static double Slicnost(IReadOnlyList<float> a, int odA, IReadOnlyList<float> b, int odB, int duzina)
    {
        double sa = 0, sb = 0;
        for (int i = 0; i < duzina; i++) { sa += a[odA + i]; sb += b[odB + i]; }
        sa /= duzina;
        sb /= duzina;
        double zajedno = 0, qa = 0, qb = 0;
        for (int i = 0; i < duzina; i++)
        {
            double x = a[odA + i] - sa, y = b[odB + i] - sb;
            zajedno += x * y;
            qa += x * x;
            qb += y * y;
        }
        return qa <= 0 || qb <= 0 ? -1 : zajedno / Math.Sqrt(qa * qb);
    }

    /// <summary>Collects stereo float samples into the loudness curve, in decibels with a floor.</summary>
    public sealed class Kriva(int frekvencija)
    {
        private readonly int _uKoraku = (int)(frekvencija * Korak) * 2;
        private double _zbir;
        private int _broj;
        public List<float> Tacke { get; } = [];

        public void Dodaj(ReadOnlySpan<float> uzorci)
        {
            foreach (var u in uzorci)
            {
                _zbir += u * u;
                if (++_broj < _uKoraku) continue;
                Tacke.Add((float)Math.Max(-50, 10 * Math.Log10(_zbir / _broj + 1e-12)));
                _zbir = 0;
                _broj = 0;
            }
        }
    }

    public static unsafe Kriva? KrivaFajla(string putanja)
    {
        int kanal = Bass.CreateStream(putanja, 0, 0, BassFlags.Decode | BassFlags.Float);
        if (kanal == 0) return null;
        try
        {
            var info = Bass.ChannelGetInfo(kanal);
            if (info.Channels is < 1 or > 2) return null;
            // A mono station is counted as two equal sides.
            var kriva = new Kriva(info.Frequency);
            var deo = new float[8192];
            var dvojno = new float[deo.Length * 2];
            int bajtova;
            while ((bajtova = Bass.ChannelGetData(kanal, deo, deo.Length * sizeof(float) | (int)DataFlags.Float)) > 0)
            {
                int n = bajtova / sizeof(float);
                if (info.Channels == 2) kriva.Dodaj(deo.AsSpan(0, n));
                else
                {
                    for (int i = 0; i < n; i++) dvojno[2 * i] = dvojno[2 * i + 1] = deo[i];
                    kriva.Dodaj(dvojno.AsSpan(0, 2 * n));
                }
            }
            return kriva;
        }
        finally
        {
            Bass.StreamFree(kanal);
        }
    }

    private static readonly HttpClient Http = new()
    {
        DefaultRequestHeaders = { UserAgent = { new System.Net.Http.Headers.ProductInfoHeaderValue("Bronxamp", Verzije.BrojPrograma) } },
    };

    /// <summary>
    /// The whole measurement, about 75 seconds. It only reads: the mixer gets a listener after the encoder, and the
    /// station one more listener.
    /// </summary>
    /// <param name="mikser">The mixer that is being broadcast; a new one in the middle spoils the measurement.</param>
    /// <param name="preostalo">Seconds still to go.</param>
    public static async Task<double?> Izmeri(Func<int> mikser, int frekvencija, Uri adresa, Action<int> preostalo, CancellationToken otkazivanje,
        int priprema = Priprema, int slusanje = Slusanje)
    {
        int kanal = mikser();
        if (kanal == 0) return null;
        var sat = Stopwatch.StartNew();
        var komadi = new ConcurrentQueue<(double Kada, float[] Uzorci)>();
        long preostaloUzoraka = 2L * frekvencija * (priprema + slusanje + 15);
        DSPProcedure slusac = (_, _, bafer, bajtova, _) =>
        {
            if (Interlocked.Add(ref preostaloUzoraka, -(bajtova / sizeof(float))) < 0) return;
            var uzorci = new float[bajtova / sizeof(float)];
            System.Runtime.InteropServices.Marshal.Copy(bafer, uzorci, 0, uzorci.Length);
            komadi.Enqueue((sat.Elapsed.TotalSeconds, uzorci));
        };
        // Just after the encoder (-1000) and before the loudness of the speakers, so this is what leaves.
        int dsp = Bass.ChannelSetDSP(kanal, slusac, IntPtr.Zero, -1001);
        if (dsp == 0) return null;
        string? putanja = null;
        try
        {
            putanja = Path.GetTempFileName();
            for (int s = priprema; s > 0; s--)
            {
                preostalo(s + slusanje);
                await Task.Delay(1000, otkazivanje);
            }
            double prviBajt = 0;
            using (var rok = CancellationTokenSource.CreateLinkedTokenSource(otkazivanje))
            {
                rok.CancelAfter(TimeSpan.FromSeconds(slusanje + 10));
                using var fajl = File.Create(putanja);
                try
                {
                    using var odgovor = await Http.GetAsync(adresa, HttpCompletionOption.ResponseHeadersRead, rok.Token);
                    odgovor.EnsureSuccessStatusCode();
                    using var strim = await odgovor.Content.ReadAsStreamAsync(rok.Token);
                    var deo = new byte[16 * 1024];
                    int javljeno = -1, n;
                    while ((n = await strim.ReadAsync(deo, rok.Token)) > 0 && fajl.Length < 8 * 1024 * 1024)
                    {
                        if (prviBajt == 0) prviBajt = sat.Elapsed.TotalSeconds;
                        fajl.Write(deo, 0, n);
                        int ostalo = slusanje - (int)(sat.Elapsed.TotalSeconds - prviBajt);
                        if (ostalo <= 0) break;
                        if (ostalo != javljeno) preostalo(javljeno = ostalo);
                    }
                }
                catch (OperationCanceledException) when (!otkazivanje.IsCancellationRequested) { }
            }
            Bass.ChannelRemoveDSP(kanal, dsp);
            dsp = 0;
            if (prviBajt == 0 || mikser() != kanal) return null;

            var poslata = new Kriva(frekvencija);
            var pocetci = new List<double>();
            long uzoraka = 0;
            foreach (var (kada, uzorci) in komadi)
            {
                uzoraka += uzorci.Length / 2;
                pocetci.Add(kada - (double)uzoraka / frekvencija);
                poslata.Dodaj(uzorci);
            }
            if (pocetci.Count == 0) return null;
            pocetci.Sort();
            var primljena = await Task.Run(() => KrivaFajla(putanja), otkazivanje);
            return primljena == null ? null
                : await Task.Run(() => Uporedi(poslata.Tacke, pocetci[pocetci.Count / 2], primljena.Tacke, prviBajt), otkazivanje);
        }
        finally
        {
            if (dsp != 0) Bass.ChannelRemoveDSP(kanal, dsp);
            GC.KeepAlive(slusac);
            try { if (putanja != null) File.Delete(putanja); }
            catch (IOException) { }
        }
    }
}
