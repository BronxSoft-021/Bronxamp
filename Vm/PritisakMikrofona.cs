namespace Bronxamp.Vm;

/// <summary>
/// One button and one key for two jobs. Held down, the microphone is open only while it is held: for a few
/// seconds of speech, and it cannot be forgotten. A short press leaves it open until the next press.
/// </summary>
public sealed class PritisakMikrofona
{
    public static readonly TimeSpan Drzanje = TimeSpan.FromMilliseconds(400);

    private TimeSpan _od;
    private bool _bioUkljucen;

    public bool Pritisnut { get; private set; }

    /// <returns>True when the microphone should be switched on now.</returns>
    public bool Pritisni(bool ukljucen, TimeSpan sada)
    {
        if (Pritisnut) return false;   // a held key repeats
        Pritisnut = true;
        _bioUkljucen = ukljucen;
        _od = sada;
        return !ukljucen;
    }

    /// <returns>True when the microphone should be switched off now.</returns>
    public bool Pusti(TimeSpan sada)
    {
        if (!Pritisnut) return false;
        Pritisnut = false;
        return _bioUkljucen || sada - _od >= Drzanje;
    }
}
