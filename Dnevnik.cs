using System.IO;

namespace Bronxamp;

/// <summary>Error log. Must never throw: a failed log write cannot bring the player down.</summary>
public static class Dnevnik
{
    private static readonly object Brava = new();
    private const long NajvecaVelicina = 2 * 1024 * 1024;

    public static void Greska(string gde, Exception? ex = null)
    {
        var opis = ex switch
        {
            DirectoryNotFoundException or FileNotFoundException => $"{gde}: {ex.Message}",
            null => gde,
            _ => $"{gde}: {ex.GetType().Name}",
        };
        DnevnikRada.Upisi(VrstaZapisaRada.Greska, opis);
        Upisi(ex == null ? gde : $"{gde}: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
    }

    public static void Upisi(string poruka)
    {
        try
        {
            lock (Brava)
            {
                var fajl = new FileInfo(Putanje.Greske);
                if (fajl.Exists && fajl.Length > NajvecaVelicina)
                    File.Move(fajl.FullName, fajl.FullName + ".staro", true);
                File.AppendAllText(Putanje.Greske, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {poruka}\n");
            }
        }
        catch { }
    }
}
