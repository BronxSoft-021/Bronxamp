using System.Net.Http;
using System.Net.Http.Headers;

namespace Bronxamp.Zvuk;

public enum RezultatStrima { Zvuk, Tisina, NemaAudioPodataka, Nedostupan, Isteklo }

public static class ProveraStrima
{
    private static readonly HttpClient Http = new()
    {
        DefaultRequestHeaders = { UserAgent = { new ProductInfoHeaderValue("Bronxamp", Verzije.BrojPrograma) } },
    };

    public static bool ProbajAdresu(string? tekst, out Uri adresa)
    {
        if (Uri.TryCreate(tekst?.Trim(), UriKind.Absolute, out var uri)
            && uri.Scheme is "http" or "https" && uri.UserInfo.Length == 0)
        {
            adresa = uri;
            return true;
        }
        adresa = null!;
        return false;
    }

    public static async Task<RezultatStrima> Proveri(Uri adresa, CancellationToken otkazivanje)
    {
        using var rok = CancellationTokenSource.CreateLinkedTokenSource(otkazivanje);
        rok.CancelAfter(TimeSpan.FromSeconds(12));
        var uzorak = new byte[64 * 1024];
        int ukupno = 0;
        try
        {
            using var odgovor = await Http.GetAsync(adresa, HttpCompletionOption.ResponseHeadersRead, rok.Token).ConfigureAwait(false);
            if (!odgovor.IsSuccessStatusCode) return RezultatStrima.Nedostupan;
            using var strim = await odgovor.Content.ReadAsStreamAsync(rok.Token).ConfigureAwait(false);
            while (ukupno < uzorak.Length)
            {
                int procitano = await strim.ReadAsync(uzorak.AsMemory(ukupno), rok.Token).ConfigureAwait(false);
                if (procitano == 0) break;
                ukupno += procitano;
            }
        }
        catch (OperationCanceledException) when (!otkazivanje.IsCancellationRequested)
        {
            if (ukupno < 8192) return RezultatStrima.Isteklo;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            return RezultatStrima.Nedostupan;
        }

        if (ukupno == 0) return RezultatStrima.NemaAudioPodataka;
        var putanja = Path.GetTempFileName();
        try
        {
            await File.WriteAllBytesAsync(putanja, uzorak.AsMemory(0, ukupno), otkazivanje).ConfigureAwait(false);
            var nivo = await Task.Run(() => Glasnoca.Izmeri(putanja, otkazivanje), otkazivanje).ConfigureAwait(false);
            if (nivo == null) return RezultatStrima.NemaAudioPodataka;
            return nivo.Value.VrhDb <= Glasnoca.Najtisa ? RezultatStrima.Tisina : RezultatStrima.Zvuk;
        }
        finally
        {
            File.Delete(putanja);
        }
    }
}
