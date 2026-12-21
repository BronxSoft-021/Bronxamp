using System.IO;

namespace Bronxamp.Sistem;

/// <summary>
/// Files the program cannot do without after a power cut: the settings and the running day. Each write reaches the
/// disk before it takes the old file's place, and the previous good version stays beside it as a backup.
/// </summary>
public static class SiguranFajl
{
    public static string Rezerva(string putanja) => putanja + ".rezerva";

    /// <summary>The new version on its way in. It is left behind only when saving was cut off.</summary>
    public static string Novi(string putanja) => putanja + ".novo";

    /// <summary>
    /// Saves the file; the previous version becomes the backup. With <paramref name="iRezervu"/> the backup gets this
    /// version too, for a change that must never be undone by a repair (a day that was stopped must stay stopped).
    /// </summary>
    public static void Upisi(string putanja, string tekst, bool iRezervu = false)
    {
        var novi = Novi(putanja);
        UpisiDoDiska(novi, tekst);
        bool zamenjen = false;
        if (File.Exists(putanja))
        {
            try
            {
                File.Replace(novi, putanja, Rezerva(putanja), ignoreMetadataErrors: true);
                zamenjen = true;
            }
            catch (IOException)
            {
                // Some disks cannot swap files with a backup. The new version still has to be saved.
            }
        }
        if (!zamenjen) File.Move(novi, putanja, true);
        if (iRezervu) UpisiDoDiska(Rezerva(putanja), tekst);
    }

    private static void UpisiDoDiska(string putanja, string tekst)
    {
        using var tok = new FileStream(putanja, FileMode.Create, FileAccess.Write, FileShare.None);
        tok.Write(System.Text.Encoding.UTF8.GetBytes(tekst));
        tok.Flush(flushToDisk: true);
    }

    /// <summary>
    /// Reads the file. One that is damaged, or missing because saving was cut off, is put back from the new version
    /// left on the way in or else from the backup, so the next save does not push the good version out. Null when
    /// there was never a file; the error of the damaged file when nothing good is left.
    /// </summary>
    public static T? Procitaj<T>(string putanja, Func<string, T?> izTeksta) where T : class
    {
        if (!File.Exists(putanja))
            return Popravi(putanja, izTeksta, "Fajl {0} je nedostajao i vraćen je iz rezervne kopije.");
        try
        {
            var procitano = izTeksta(File.ReadAllText(putanja));
            NapraviRezervu(putanja);
            return procitano;
        }
        catch (System.Text.Json.JsonException)
        {
            var iz = Popravi(putanja, izTeksta, "Fajl {0} je bio oštećen i vraćen je iz rezervne kopije.");
            if (iz != null) return iz;
            throw;
        }
    }

    /// <summary>The newest good copy, put in the file's place. The one saved last comes first: a cut-off save is newer than the backup.</summary>
    private static T? Popravi<T>(string putanja, Func<string, T?> izTeksta, string poruka) where T : class
    {
        foreach (var kopija in new[] { Novi(putanja), Rezerva(putanja) })
        {
            if (!File.Exists(kopija)) continue;
            T? iz;
            try
            {
                iz = izTeksta(File.ReadAllText(kopija));
            }
            catch (System.Text.Json.JsonException)
            {
                continue;
            }
            if (iz == null) continue;
            File.Copy(kopija, putanja, true);
            if (kopija == Novi(putanja)) File.Delete(kopija);
            Dnevnik.Upisi(string.Format(poruka, Path.GetFileName(putanja)));
            DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Prikaz.Rec.T(poruka, Path.GetFileName(putanja)));
            return iz;
        }
        return null;
    }

    /// <summary>A file from an older version, or one saved only once, has no backup yet. Without one the file still works.</summary>
    private static void NapraviRezervu(string putanja)
    {
        if (File.Exists(Rezerva(putanja))) return;
        try
        {
            File.Copy(putanja, Rezerva(putanja));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Dnevnik.Greska("Rezervna kopija", ex);
        }
    }

    /// <summary>The copies go first: a file left on its own is never one that should have been gone.</summary>
    public static void Obrisi(string putanja)
    {
        File.Delete(Novi(putanja));
        File.Delete(Rezerva(putanja));
        File.Delete(putanja);
    }
}
