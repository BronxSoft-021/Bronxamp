using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Bronxamp.Prikaz;

/// <summary>
/// Translates the plain texts in a window or a page: every literal that is not data bound goes through the
/// dictionary, both ways, so it is enough to run it again when the language changes. Bound values are left
/// alone — those are translated where they are made (<see cref="Rec.T(string)"/>).
/// </summary>
public static class PrevodSvega
{
    public static void Primeni(DependencyObject? koren)
    {
        if (koren == null) return;

        var poseceni = new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance);
        var naRedu = new Stack<DependencyObject>();
        naRedu.Push(koren);
        while (naRedu.TryPop(out var element))
        {
            // Logical children often appear in the visual tree as well.
            if (!poseceni.Add(element) || element.GetType().Name == "LcdTekst") continue;
            PrevediJedan(element);
            foreach (var dete in LogicalTreeHelper.GetChildren(element).OfType<DependencyObject>())
                naRedu.Push(dete);
            if (element is Visual or Visual3D)
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
                    naRedu.Push(VisualTreeHelper.GetChild(element, i));
        }
    }

    private static void PrevediJedan(DependencyObject koren)
    {
        if (koren is Window prozor && !BindingOperations.IsDataBound(prozor, Window.TitleProperty))
            prozor.SetCurrentValue(Window.TitleProperty, Rec.T(prozor.Title));

        if (koren is TabItem { Header: string naslov } kartica && !BindingOperations.IsDataBound(kartica, HeaderedContentControl.HeaderProperty))
            kartica.SetCurrentValue(HeaderedContentControl.HeaderProperty, Rec.T(naslov));

        if (koren is TextBlock tb && !string.IsNullOrEmpty(tb.Text) && BindingOperations.GetBindingExpression(tb, TextBlock.TextProperty) == null)
        {
            var nov = Rec.T(tb.Text);
            if (nov != tb.Text) tb.Text = nov;
        }
        else if (koren is ContentControl { Content: string tekst } cc && BindingOperations.GetBindingExpression(cc, ContentControl.ContentProperty) == null)
        {
            var nov = Rec.T(tekst);
            if (nov != tekst) cc.Content = nov;
        }

        if (koren is FrameworkElement { ToolTip: string savet } fe && !BindingOperations.IsDataBound(fe, FrameworkElement.ToolTipProperty))
        {
            var nov = Rec.T(savet);
            if (nov != savet) fe.ToolTip = nov;
        }
    }

    /// <summary>Windows and pages call this when they load; the app calls it again when the language changes.</summary>
    public static void PrimeniNaSve()
    {
        foreach (Window prozor in Application.Current.Windows) Primeni(prozor);
    }

}
