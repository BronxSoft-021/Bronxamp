using System.Net.Http;
using Bronxamp.Sistem;
using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;

namespace Bronxamp.Podaci;

public static class GoogleIcal
{
    private static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(30),
        MaxResponseContentBufferSize = 16 * 1024 * 1024,
    };

    private static string PutanjaAdrese => Path.Combine(Putanje.Podaci, "google-ical.dat");

    public static string UcitajAdresu()
    {
        try { return File.Exists(PutanjaAdrese) ? Zastita.Desifruj(File.ReadAllText(PutanjaAdrese)) : ""; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return ""; }
    }

    public static void SacuvajAdresu(string adresa)
    {
        if (string.IsNullOrWhiteSpace(adresa))
        {
            File.Delete(PutanjaAdrese);
            return;
        }
        _ = Adresa(adresa);
        string privremena = PutanjaAdrese + ".tmp";
        File.WriteAllText(privremena, Zastita.Sifruj(adresa.Trim()));
        File.Move(privremena, PutanjaAdrese, overwrite: true);
    }

    private static Uri Adresa(string adresa)
    {
        if (!Uri.TryCreate(adresa.Trim(), UriKind.Absolute, out var url)
            || url.Scheme != Uri.UriSchemeHttps || url.Host != "calendar.google.com"
            || !url.IsDefaultPort || url.UserInfo.Length != 0 || url.Query.Length != 0 || url.Fragment.Length != 0
            || !url.AbsolutePath.StartsWith("/calendar/ical/", StringComparison.Ordinal)
            || !url.AbsolutePath.EndsWith("/basic.ics", StringComparison.OrdinalIgnoreCase))
            throw new FormatException();

        return url;
    }

    public static async Task Proveri(string adresa, CancellationToken otkaz)
    {
        var tekst = await Http.GetStringAsync(Adresa(adresa), otkaz);
        await Task.Run(() => Procitaj(tekst), otkaz);
    }

    public static async Task<List<GoogleTermin>> Ucitaj(string adresa, DateTime datum, CancellationToken otkaz)
    {
        string tekst = await Http.GetStringAsync(Adresa(adresa), otkaz);
        return await Task.Run(() => Termini(tekst, datum), otkaz);
    }

    private static Calendar Procitaj(string tekst) => Calendar.Load(tekst) ?? throw new FormatException();

    public static List<GoogleTermin> Termini(string tekst, DateTime datum)
    {
        var kalendar = Procitaj(tekst);
        // The programme of a date runs into the night, so its slots go up to the start of the next one.
        var pocetakPrograma = datum.Date + SlaganjeDana.PocetakPrograma;
        var krajPrograma = datum.Date.AddDays(1) + SlaganjeDana.PocetakPrograma;
        var od = new CalDateTime(pocetakPrograma.ToUniversalTime(), "UTC");
        var doVremena = new CalDateTime(krajPrograma.ToUniversalTime(), "UTC");
        var termini = new List<GoogleTermin>();

        foreach (var pojava in kalendar.GetOccurrences(od).TakeWhileBefore(doVremena))
        {
            if (pojava.Source is not CalendarEvent e || e.IsAllDay
                || string.Equals(e.Status, "CANCELLED", StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(e.Summary)
                || e.Summary.TrimStart().StartsWith("AUTO DJ", StringComparison.OrdinalIgnoreCase)) continue;
            var kraj = pojava.Period.EffectiveEndTime;
            if (kraj == null) continue;
            var pocetak = Lokalno(pojava.Period.StartTime);
            var krajLokalno = Lokalno(kraj);
            if (SlaganjeDana.DatumPrograma(pocetak) == datum.Date && krajLokalno > pocetak && krajLokalno <= krajPrograma)
                termini.Add(new(e.Summary.Trim(), pocetak, krajLokalno));
        }

        return termini.Distinct().OrderBy(t => t.Pocetak).ToList();
    }

    private static DateTime Lokalno(CalDateTime vreme) =>
        vreme.TzId == null ? vreme.Value : vreme.AsUtc.ToLocalTime();
}
