namespace Bronxamp.Zvuk;

public enum PromenaVeze { Pukla, NijeUspela, Vratila }

/// <summary>
/// Decides when a broken broadcast is worth a word outside the window. A drop that mends itself within
/// <see cref="Strpljenje"/> stays quiet, and the return is told only to someone who was told about the drop.
/// </summary>
public sealed class CuvarVeze
{
    public static readonly TimeSpan Strpljenje = TimeSpan.FromSeconds(10);

    private DateTime? _bezVezeOd;
    private bool _bioPovezan, _javljeno;

    /// <param name="ukljuceno">The user wants to be on air.</param>
    /// <param name="cekaZvuk">Nothing plays, so there is no connection on purpose.</param>
    public PromenaVeze? Proveri(DateTime sada, bool ukljuceno, bool povezan, bool cekaZvuk)
    {
        if (!ukljuceno)
        {
            _bezVezeOd = null;
            _bioPovezan = _javljeno = false;
            return null;
        }
        if (povezan)
        {
            _bezVezeOd = null;
            _bioPovezan = true;
            if (!_javljeno) return null;
            _javljeno = false;
            return PromenaVeze.Vratila;
        }
        if (cekaZvuk)
        {
            _bezVezeOd = null;
            return null;
        }
        _bezVezeOd ??= sada;
        if (_javljeno || sada - _bezVezeOd < Strpljenje) return null;
        _javljeno = true;
        return _bioPovezan ? PromenaVeze.Pukla : PromenaVeze.NijeUspela;
    }
}
