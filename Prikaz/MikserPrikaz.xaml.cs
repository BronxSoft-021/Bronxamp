using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace Bronxamp.Prikaz;

public sealed class PojacanjeUDb : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is double db && db > 0 ? $"{20 * Math.Log10(db):0.#} dB" : "−∞ dB";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
}

public partial class MikserPrikaz : UserControl
{
    private double _poslednjaMuzika = 1;
    private double _poslednjiMaster = 1;

    public MikserPrikaz()
    {
        InitializeComponent();
        KlizacMuzike.ValueChanged += (_, _) => MuteMuzike.Content = KlizacMuzike.Value > 0 ? "\uE767" : "\uE74F";
        KlizacMastera.ValueChanged += (_, _) => MuteMastera.Content = KlizacMastera.Value > 0 ? "\uE767" : "\uE74F";
    }

    private void NaMuteMuzike(object sender, RoutedEventArgs e) => IskljuciIliVrati(KlizacMuzike, ref _poslednjaMuzika);
    private void NaMuteMastera(object sender, RoutedEventArgs e) => IskljuciIliVrati(KlizacMastera, ref _poslednjiMaster);

    private static void IskljuciIliVrati(Slider klizac, ref double prethodna)
    {
        if (klizac.Value > 0)
        {
            prethodna = klizac.Value;
            klizac.SetCurrentValue(Slider.ValueProperty, 0.0);
        }
        else klizac.SetCurrentValue(Slider.ValueProperty, prethodna);
    }
}
