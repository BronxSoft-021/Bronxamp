using System.Windows;
using System.Windows.Media;

namespace Bronxamp.Prikaz;

/// <summary>
/// The skin of the On air screen. Classic is the plain look; Graphite and Studio share one layout and the same
/// sizes (the "Graphite" switch below turns the skin on), and differ only in their palette.
/// </summary>
public static class IzgledEtar
{
    public static readonly DependencyProperty GraphiteProperty = DependencyProperty.RegisterAttached(
        "Graphite", typeof(bool), typeof(IzgledEtar),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    public static bool GetGraphite(DependencyObject element) => (bool)element.GetValue(GraphiteProperty);
    public static void SetGraphite(DependencyObject element, bool value) => element.SetValue(GraphiteProperty, value);

    /// <summary>Studio palette: blue-black panels, ice-blue digits. Keys match the Graphite ones in Stilovi.xaml.</summary>
    private static Dictionary<string, Brush> StudioBoje() => new()
    {
        ["GraphitePozadina"] = Kist("#14171D"),
        ["GraphiteLinija"] = Kist("#3D4A5E"),
        ["GraphiteJantar"] = Kist("#6CD2FF"),
        ["GraphiteLcd"] = Kist("#0B0F15"),
        ["GraphiteLcdPregled"] = Kist("#0D1118"),
        ["GraphiteSpektar"] = Kist("#2F8FC4"),
        ["GraphitePanel"] = Preliv("#2A3242", "#1E2531", "#181D27"),
        ["GraphiteDugme"] = Preliv("#4A5870", "#2B3445", "#222A38"),
    };

    /// <summary>Puts the Studio palette over the Graphite one, or takes it away again.</summary>
    public static void PrimeniBoje(bool studio)
    {
        if (Application.Current is not { } app) return;
        foreach (var (kljuc, kist) in StudioBoje())
        {
            if (studio) app.Resources[kljuc] = kist;
            else app.Resources.Remove(kljuc);
        }
    }

    private static SolidColorBrush Kist(string boja)
    {
        var kist = new SolidColorBrush((Color)ColorConverter.ConvertFromString(boja));
        kist.Freeze();
        return kist;
    }

    private static LinearGradientBrush Preliv(string gore, string sredina, string dole)
    {
        var kist = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        kist.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(gore), 0));
        kist.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(sredina), 0.35));
        kist.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(dole), 1));
        kist.Freeze();
        return kist;
    }
}
