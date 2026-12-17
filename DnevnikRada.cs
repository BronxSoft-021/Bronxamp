namespace Bronxamp;

public enum VrstaZapisaRada { Dogadjaj, Greska, Detalj, Oznaka }

public sealed record ZapisRada(DateTimeOffset Vreme, VrstaZapisaRada Vrsta, string Opis);

/// <summary>Bounded history for the current run, shared by the player and background workers.</summary>
public static class DnevnikRada
{
    private static readonly object Brava = new();
    private static readonly Queue<ZapisRada> Zapisi = new();
    private static long _revizija;

    public static long Revizija => Interlocked.Read(ref _revizija);

    public static void Upisi(VrstaZapisaRada vrsta, string opis)
    {
        lock (Brava)
        {
            if (Zapisi.Count == 2048) Zapisi.Dequeue();
            Zapisi.Enqueue(new ZapisRada(DateTimeOffset.Now, vrsta, opis));
            Interlocked.Increment(ref _revizija);
        }
    }

    public static ZapisRada[] Snimak()
    {
        lock (Brava) return Zapisi.ToArray();
    }

    public static ZapisRada[] PoslednjihDesetMinuta(DateTimeOffset sada)
    {
        var od = sada.AddMinutes(-10);
        return Snimak().Where(z => z.Vreme >= od && z.Vreme <= sada).ToArray();
    }
}
