using System.Windows;

namespace Bronxamp.Prikaz;

public static class IzgledEtar
{
    public static readonly DependencyProperty GraphiteProperty = DependencyProperty.RegisterAttached(
        "Graphite", typeof(bool), typeof(IzgledEtar),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    public static bool GetGraphite(DependencyObject element) => (bool)element.GetValue(GraphiteProperty);
    public static void SetGraphite(DependencyObject element, bool value) => element.SetValue(GraphiteProperty, value);
}
