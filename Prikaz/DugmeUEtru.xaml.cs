using System.Windows;
using System.Windows.Controls;
using Bronxamp.Vm;

namespace Bronxamp.Prikaz;

/// <summary>Shows whether the programme is on air and switches the broadcast. One click either way, no questions.</summary>
public partial class DugmeUEtru : UserControl
{
    public DugmeUEtru() => InitializeComponent();

    /// <summary>Shows the red lamp of the Tape recorder theme in place of the button.</summary>
    public bool Lampa
    {
        get => Dugme.Style == (Style)Resources["Lampa"];
        set { if (value) Dugme.Style = (Style)Resources["Lampa"]; }
    }

    private void NaKlik(object sender, RoutedEventArgs e)
    {
        if (DataContext is GlavniVm { Plejer: { } plejer }) plejer.UkljuciEmitovanjeCommand.Execute(null);
    }

    private PlejerVm? Plejer => (DataContext as GlavniVm)?.Plejer;

    private void NaMikrofonDole(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        e.Handled = true;
        Mikrofon.CaptureMouse();
        Plejer?.MikrofonPritisnut();
    }

    private void NaMikrofonGore(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        e.Handled = true;
        Plejer?.MikrofonPusten();
        Mikrofon.ReleaseMouseCapture();
    }

    // Another window took over while the button was held: count it as let go.
    private void NaMikrofonIzgubljen(object sender, System.Windows.Input.MouseEventArgs e) => Plejer?.MikrofonPusten();
}
