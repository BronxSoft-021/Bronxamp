using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace Bronxamp.Prikaz;

/// <summary>A tape reel: the pack of tape shrinks on the left and grows on the right, and both turn while the music plays.</summary>
public sealed class Kolut : FrameworkElement
{
    public static readonly DependencyProperty OdnosProperty = DependencyProperty.Register(
        nameof(Odnos), typeof(double), typeof(Kolut), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty AktivanProperty = DependencyProperty.Register(
        nameof(Aktivan), typeof(bool), typeof(Kolut), new PropertyMetadata(false, (d, _) => ((Kolut)d).Podesi()));

    /// <summary>How much of the song has played.</summary>
    public double Odnos { get => (double)GetValue(OdnosProperty); set => SetValue(OdnosProperty, value); }
    public bool Aktivan { get => (bool)GetValue(AktivanProperty); set => SetValue(AktivanProperty, value); }
    /// <summary>The take-up reel fills as the song goes on.</summary>
    public bool Prima { get; set; }

    private readonly RotateTransform _okret = new();
    private readonly DispatcherTimer _sat = new() { Interval = TimeSpan.FromMilliseconds(40) };

    private static readonly Brush Metal = Zamrzni(new LinearGradientBrush(Color.FromRgb(0xE8, 0xE5, 0xDE), Color.FromRgb(0x8D, 0x89, 0x81), 60));
    private static readonly Brush Traka = Zamrzni(new SolidColorBrush(Color.FromRgb(0x4A, 0x2C, 0x1B)));
    private static readonly Brush Tamno = Zamrzni(new SolidColorBrush(Color.FromRgb(0x2B, 0x26, 0x20)));
    private static readonly Pen Obod = Zamrzni(new Pen(new SolidColorBrush(Color.FromRgb(0x6A, 0x66, 0x5E)), 1.5));

    private static T Zamrzni<T>(T x) where T : Freezable
    {
        x.Freeze();
        return x;
    }

    public Kolut()
    {
        RenderTransform = _okret;
        RenderTransformOrigin = new Point(0.5, 0.5);
        _sat.Tick += (_, _) => _okret.Angle = (_okret.Angle + 4.5) % 360;
        IsVisibleChanged += (_, _) => Podesi();
    }

    private void Podesi() => _sat.IsEnabled = Aktivan && IsVisible;

    protected override void OnRender(DrawingContext dc)
    {
        var sredina = new Point(ActualWidth / 2, ActualHeight / 2);
        double r = Math.Min(ActualWidth, ActualHeight) / 2 - 1;
        if (r <= 8) return;
        dc.DrawEllipse(Metal, Obod, sredina, r, r);
        double udeo = Math.Clamp(Prima ? Odnos : 1 - Odnos, 0, 1);
        double namotano = r * (0.36 + 0.54 * Math.Sqrt(udeo));
        dc.DrawEllipse(Traka, null, sredina, namotano, namotano);
        // Three spokes over the tape; the holes between them are what makes the turning visible.
        var pero = new Pen(Metal, r * 0.2);
        for (int i = 0; i < 3; i++)
        {
            var (sin, cos) = Math.SinCos(i * 2 * Math.PI / 3);
            dc.DrawLine(pero, sredina, new Point(sredina.X + (r - 2) * sin, sredina.Y - (r - 2) * cos));
        }
        dc.DrawEllipse(null, new Pen(Metal, r * 0.09), sredina, r - r * 0.06, r - r * 0.06);
        dc.DrawEllipse(Metal, Obod, sredina, r * 0.3, r * 0.3);
        dc.DrawEllipse(Tamno, null, sredina, r * 0.11, r * 0.11);
    }
}

/// <summary>A needle meter for one channel of the output, quick up and slow down like the real one.</summary>
public sealed class VuIgla : FrameworkElement
{
    public static readonly DependencyProperty AktivanProperty = DependencyProperty.Register(
        nameof(Aktivan), typeof(bool), typeof(VuIgla), new PropertyMetadata(false, (d, _) => ((VuIgla)d).Podesi()));

    public bool Aktivan { get => (bool)GetValue(AktivanProperty); set => SetValue(AktivanProperty, value); }
    public bool Desni { get; set; }

    private readonly DispatcherTimer _sat = new() { Interval = TimeSpan.FromMilliseconds(40) };
    private double _otklon;

    private static readonly Brush Lice = Zamrzni(new SolidColorBrush(Color.FromRgb(0xF4, 0xEA, 0xC8)));
    private static readonly Brush Mastilo = Zamrzni(new SolidColorBrush(Color.FromRgb(0x2B, 0x26, 0x20)));
    private static readonly Brush Crveno = Zamrzni(new SolidColorBrush(Color.FromRgb(0xD9, 0x40, 0x2F)));

    private static T Zamrzni<T>(T x) where T : Freezable
    {
        x.Freeze();
        return x;
    }

    public VuIgla()
    {
        _sat.Tick += (_, _) => Otkucaj();
        IsVisibleChanged += (_, _) => Podesi();
    }

    private void Podesi() => _sat.IsEnabled = IsVisible && (Aktivan || _otklon > 0.005);

    private void Otkucaj()
    {
        double cilj = 0, levo = 0, desno = 0;
        if (Aktivan && NivoMetar.Izvor?.Invoke(out levo, out desno) == true)
        {
            double nivo = Desni ? desno : levo;
            if (nivo > 0) cilj = Math.Clamp((20 * Math.Log10(nivo) + 40) / 40, 0, 1);
        }
        PostaviOtklon(_otklon + (cilj - _otklon) * (cilj > _otklon ? 0.45 : 0.14));
        Podesi();
    }

    public double Otklon => _otklon;

    /// <summary>0 = needle at rest, 1 = full scale.</summary>
    public void PostaviOtklon(double otklon)
    {
        _otklon = Math.Clamp(otklon, 0, 1);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        double s = ActualWidth, v = ActualHeight;
        if (s < 30 || v < 30) return;
        dc.DrawRoundedRectangle(Lice, new Pen(Mastilo, 2.5), new Rect(1, 1, s - 2, v - 2), 5, 5);
        var osovina = new Point(s / 2, v - 8);
        double r = v - 20;
        Point Na(double deo, double poluprecnik)
        {
            var (sin, cos) = Math.SinCos((deo - 0.5) * Math.PI / 2);
            return new Point(osovina.X + poluprecnik * sin, osovina.Y - poluprecnik * cos);
        }
        for (int i = 0; i <= 10; i++)
            dc.DrawLine(new Pen(i >= 8 ? Crveno : Mastilo, i >= 8 ? 2 : 1), Na(i / 10.0, r), Na(i / 10.0, r + (i % 5 == 0 ? 6 : 4)));
        var natpis = new FormattedText(Desni ? "VU D" : "VU L", CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI"), 9.5, Mastilo, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        dc.DrawText(natpis, new Point(5, v - natpis.Height - 2));
        dc.DrawLine(new Pen(Mastilo, 1.5), osovina, Na(_otklon, r + 3));
        dc.DrawEllipse(Mastilo, null, osovina, 3.5, 3.5);
    }
}
