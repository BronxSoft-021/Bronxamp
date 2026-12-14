using System.Windows;
using System.Windows.Controls;

namespace Bronxamp.Prikaz;

/// <summary>The Studio look of the On air screen: big enough to read from across the room.</summary>
public partial class StudioPrikaz : UserControl
{
    public StudioPrikaz() => InitializeComponent();

    private void NaObicanPrikaz(object sender, RoutedEventArgs e) => App.Vm.PodesiStudio(false);
}
