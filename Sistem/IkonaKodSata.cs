using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Media;
using Bronxamp.Vm;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace Bronxamp.Sistem;

/// <summary>
/// The icon next to the clock while the window is hidden. Its text follows what plays and how the broadcast is
/// doing, and a frame in the colour of the broadcast bar shows the connection. No frame: broadcasting is off.
/// </summary>
public sealed class IkonaKodSata : IDisposable
{
    /// <summary>Windows takes no more than this; a longer text throws.</summary>
    private const int NajduziTekst = 127;

    private readonly PlejerVm _plejer;
    private readonly DanStrana _dan;
    private readonly Forms.NotifyIcon _ikona;
    private readonly Drawing.Icon _osnovna;
    private readonly bool _svojaOsnovna;
    private readonly Dictionary<Color, Drawing.Icon> _uOkviru = [];

    public IkonaKodSata(PlejerVm plejer, DanStrana dan, Action klik)
    {
        _plejer = plejer;
        _dan = dan;
        var izPrograma = Environment.ProcessPath is { } putanja
            ? Drawing.Icon.ExtractIcon(putanja, 0, Forms.SystemInformation.SmallIconSize.Width) : null;
        _svojaOsnovna = izPrograma != null;
        _osnovna = izPrograma ?? Drawing.SystemIcons.Application;
        _ikona = new Forms.NotifyIcon();
        _ikona.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) klik();
        };
        _ikona.BalloonTipClicked += (_, _) => klik();
        _plejer.PropertyChanged += NaPromenu;
        _dan.PropertyChanged += NaPromenu;
    }

    public string Tekst => _ikona.Text;
    public Color? Okvir { get; private set; }

    public bool Vidljiva
    {
        get => _ikona.Visible;
        set
        {
            if (value) Osvezi();
            _ikona.Visible = value;
        }
    }

    /// <summary>
    /// A Windows notification. It hangs on the icon, so for a minimized window the icon comes out as well; it
    /// leaves when the window is back (<see cref="Vidljiva"/>).
    /// </summary>
    public void Obavesti(string naslov, string tekst, bool greska)
    {
        Vidljiva = true;
        _ikona.ShowBalloonTip(10_000, naslov, tekst, greska ? Forms.ToolTipIcon.Warning : Forms.ToolTipIcon.Info);
        PoslednjeObavestenje = $"{naslov}\n{tekst}";
    }

    public string? PoslednjeObavestenje { get; private set; }

    private void NaPromenu(object? sender, PropertyChangedEventArgs e)
    {
        if (!_ikona.Visible) return;
        if (e.PropertyName is nameof(PlejerVm.Tekuca) or nameof(PlejerVm.Svira)
            or nameof(PlejerVm.OznakaCilja) or nameof(PlejerVm.EmitovanjeUToku) or nameof(PlejerVm.StatusEmitovanja)
            or nameof(PlejerVm.BojaEmitovanja) or nameof(DanStrana.Ceka) or nameof(DanStrana.Stanje)
            or nameof(DanStrana.KarticaZadato))
            Osvezi();
    }

    private void Osvezi()
    {
        var prvi = _plejer.Tekuca is { } p && !_plejer.Stoji ? (p.Izvodjac.Length > 0 ? $"{p.Naslov} - {p.Izvodjac}" : p.Naslov)
            : _dan.Ceka ? (_dan.KarticaZadato is { } sta ? $"{sta} · {_dan.Stanje}" : _dan.Stanje)
            : PlejerVm.ImePrograma;
        var drugi = _plejer.EmitovanjeUToku ? $"{_plejer.OznakaCilja}: {_plejer.StatusEmitovanja}" : _plejer.StatusEmitovanja;
        var tekst = Sastavi(prvi, drugi);
        if (_ikona.Text != tekst) _ikona.Text = tekst;

        Color? okvir = _plejer.EmitovanjeUToku && _plejer.BojaEmitovanja is SolidColorBrush cetka ? cetka.Color : null;
        if (_ikona.Icon != null && okvir == Okvir) return;
        Okvir = okvir;
        _ikona.Icon = okvir is { } boja ? UOkviru(boja) : _osnovna;
    }

    /// <summary>Two lines that fit; a long title gives way, the state of the broadcast stays whole.</summary>
    public static string Sastavi(string prvi, string drugi)
    {
        drugi = Skrati(drugi, NajduziTekst / 2);
        return Skrati(prvi, NajduziTekst - drugi.Length - 1) + "\n" + drugi;
    }

    private static string Skrati(string tekst, int najvise) =>
        tekst.Length <= najvise ? tekst : tekst[..(najvise - 1)].TrimEnd() + "…";

    private Drawing.Icon UOkviru(Color boja)
    {
        if (_uOkviru.TryGetValue(boja, out var gotova)) return gotova;
        using var slika = Nacrtaj(_osnovna, boja, Forms.SystemInformation.SmallIconSize.Width);
        return _uOkviru[boja] = Drawing.Icon.FromHandle(slika.GetHicon());
    }

    public static Drawing.Bitmap Nacrtaj(Drawing.Icon osnovna, Color boja, int velicina)
    {
        var slika = new Drawing.Bitmap(velicina, velicina);
        using var g = Drawing.Graphics.FromImage(slika);
        g.InterpolationMode = Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        int debljina = Math.Max(2, velicina / 8);
        using (var izvor = osnovna.ToBitmap())
            g.DrawImage(izvor, new Drawing.Rectangle(0, 0, velicina, velicina));
        using var cetka = new Drawing.SolidBrush(Drawing.Color.FromArgb(boja.R, boja.G, boja.B));
        g.FillRectangle(cetka, 0, 0, velicina, debljina);
        g.FillRectangle(cetka, 0, velicina - debljina, velicina, debljina);
        g.FillRectangle(cetka, 0, 0, debljina, velicina);
        g.FillRectangle(cetka, velicina - debljina, 0, debljina, velicina);
        return slika;
    }

    public void Dispose()
    {
        _plejer.PropertyChanged -= NaPromenu;
        _dan.PropertyChanged -= NaPromenu;
        _ikona.Visible = false;
        _ikona.Dispose();
        foreach (var ikona in _uOkviru.Values) DestroyIcon(ikona.Handle);   // FromHandle does not own the handle
        _uOkviru.Clear();
        if (_svojaOsnovna) _osnovna.Dispose();
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr ikona);
}
