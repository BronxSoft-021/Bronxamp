using System.Windows;
using System.Windows.Media;

namespace Bronxamp.Prikaz;

/// <summary>
/// The app palette and the console controls shared by Graphite, Studio and Console.
/// </summary>
public static class IzgledEtar
{
    public static readonly DependencyProperty GraphiteProperty = DependencyProperty.RegisterAttached(
        "Graphite", typeof(bool), typeof(IzgledEtar),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    public static bool GetGraphite(DependencyObject element) => (bool)element.GetValue(GraphiteProperty);
    public static void SetGraphite(DependencyObject element, bool value) => element.SetValue(GraphiteProperty, value);

    public static readonly DependencyProperty KonzolaProperty = DependencyProperty.RegisterAttached(
        "Konzola", typeof(bool), typeof(IzgledEtar),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

    public static bool GetKonzola(DependencyObject element) => (bool)element.GetValue(KonzolaProperty);
    public static void SetKonzola(DependencyObject element, bool value) => element.SetValue(KonzolaProperty, value);

    /// <summary>The walnut parts of the Tape recorder theme: the sidebar and the bottom bars keep light text on dark wood.</summary>
    public static readonly DependencyProperty DrvoProperty = DependencyProperty.RegisterAttached(
        "Drvo", typeof(bool), typeof(IzgledEtar), new PropertyMetadata(false, NaDrvo));

    public static bool GetDrvo(DependencyObject element) => (bool)element.GetValue(DrvoProperty);
    public static void SetDrvo(DependencyObject element, bool value) => element.SetValue(DrvoProperty, value);

    private static void NaDrvo(DependencyObject objekat, DependencyPropertyChangedEventArgs e)
    {
        if (objekat is not FrameworkElement element) return;
        element.Resources.MergedDictionaries.Clear();
        if (e.NewValue is true)
        {
            element.Resources.MergedDictionaries.Add(DrvoBoje());
            element.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "Tekst");
        }
        else element.ClearValue(System.Windows.Documents.TextElement.ForegroundProperty);
    }

    private static ResourceDictionary? _tema;

    private static ResourceDictionary GrafitneBoje() => new()
    {
        ["Pozadina"] = Kist("#1A1C1F"),
        ["Panel"] = Kist("#23272B"),
        ["Povrsina"] = Kist("#2B3036"),
        ["PovrsinaHover"] = Kist("#3A4249"),
        ["Linija"] = Kist("#414950"),
        ["Tekst"] = Kist("#F1F1EE"),
        ["Mutan"] = Kist("#BABFC3"),
        ["Bled"] = Kist("#949CA3"),
        ["Akcenat"] = Kist("#FFB642"),
        ["Istaknuto"] = Kist("#FFB642"),
        ["Krem"] = Kist("#F1E8D6"),
        ["Lcd"] = Kist("#111315"),
        ["LcdDuh"] = Kist("#3A3329"),
        ["TekucaStavka"] = Kist("#3B3020"),
        ["IzabranaStavka"] = Kist("#383127"),
        ["TekstIzabraneStavke"] = Kist("#FFE1A9"),
        ["BojaIzabraneStavke"] = Boja("#383127"),
        ["BojaTekstaIzabraneStavke"] = Boja("#FFE1A9"),
        ["IvicaMenija"] = Kist("#414950"),
        ["PodlogaHover"] = Kist("#292D33"),
        ["KlizacSkrola"] = Kist("#47515A"),
        ["KlizacSkrolaHover"] = Kist("#626F78"),
        ["KlizacSkrolaPritisnut"] = Kist("#788690"),
        ["DubinaPozadina"] = Preliv("#101215", "#1A1D20", "#252A2F"),
    };

    private static ResourceDictionary StudioBoje() => new()
    {
        ["Pozadina"] = Kist("#14171D"),
        ["Panel"] = Kist("#1B2330"),
        ["Povrsina"] = Kist("#263246"),
        ["PovrsinaHover"] = Kist("#334662"),
        ["Linija"] = Kist("#3B4D66"),
        ["Tekst"] = Kist("#EDF6FF"),
        ["Mutan"] = Kist("#B5C7DB"),
        ["Bled"] = Kist("#8CA5C0"),
        ["Akcenat"] = Kist("#6CD2FF"),
        ["Istaknuto"] = Kist("#FFD27A"),
        ["Krem"] = Kist("#DDEEFF"),
        ["Lcd"] = Kist("#0B0F15"),
        ["LcdDuh"] = Kist("#20394A"),
        ["TekucaStavka"] = Kist("#1F455B"),
        ["IzabranaStavka"] = Kist("#243D54"),
        ["TekstIzabraneStavke"] = Kist("#D8F3FF"),
        ["BojaIzabraneStavke"] = Boja("#243D54"),
        ["BojaTekstaIzabraneStavke"] = Boja("#D8F3FF"),
        ["IvicaMenija"] = Kist("#3B4D66"),
        ["PodlogaHover"] = Kist("#233044"),
        ["KlizacSkrola"] = Kist("#425B75"),
        ["KlizacSkrolaHover"] = Kist("#587997"),
        ["KlizacSkrolaPritisnut"] = Kist("#7797B7"),
        ["DubinaPozadina"] = Preliv("#0A101A", "#151E2B", "#253247"),
        ["GraphitePozadina"] = Kist("#14171D"),
        ["GraphiteLinija"] = Kist("#3D4A5E"),
        ["GraphiteJantar"] = Kist("#6CD2FF"),
        ["GraphiteLcd"] = Kist("#0B0F15"),
        ["GraphiteLcdPregled"] = Kist("#0D1118"),
        ["GraphiteSpektar"] = Kist("#2F8FC4"),
        ["GraphitePanel"] = Preliv("#2A3242", "#1E2531", "#181D27"),
        ["GraphiteDugme"] = Preliv("#4A5870", "#2B3445", "#222A38"),
    };

    /// <summary>Charcoal with orange: the theme that also has the broadcast mixer.</summary>
    private static ResourceDictionary KonzolaBoje() => new()
    {
        ["Pozadina"] = Kist("#101214"),
        ["Panel"] = Kist("#191C20"),
        ["Povrsina"] = Kist("#24282D"),
        ["PovrsinaHover"] = Kist("#343A40"),
        ["Linija"] = Kist("#30353A"),
        ["Tekst"] = Kist("#F3F4F5"),
        ["Mutan"] = Kist("#B9BEC4"),
        ["Bled"] = Kist("#858D95"),
        ["Akcenat"] = Kist("#FF9F25"),
        ["Istaknuto"] = Kist("#FF9F25"),
        ["Krem"] = Kist("#F3F4F5"),
        ["Lcd"] = Kist("#111416"),
        ["LcdDuh"] = Kist("#30291F"),
        ["TekucaStavka"] = Kist("#714511"),
        ["IzabranaStavka"] = Kist("#43301C"),
        ["TekstIzabraneStavke"] = Kist("#FFF4DD"),
        ["BojaIzabraneStavke"] = Boja("#43301C"),
        ["BojaTekstaIzabraneStavke"] = Boja("#FFF4DD"),
        ["IvicaMenija"] = Kist("#30353A"),
        ["PodlogaHover"] = Kist("#292D31"),
        ["KlizacSkrola"] = Kist("#41474D"),
        ["KlizacSkrolaHover"] = Kist("#5C636B"),
        ["KlizacSkrolaPritisnut"] = Kist("#757D85"),
        ["DubinaPozadina"] = Preliv("#141719", "#171A1D", "#1C1F23"),
        ["GraphitePozadina"] = Kist("#101214"),
        ["GraphiteLinija"] = Kist("#34393F"),
        ["GraphiteJantar"] = Kist("#FF9F25"),
        ["GraphiteLcd"] = Kist("#111416"),
        ["GraphiteLcdPregled"] = Kist("#171A1D"),
        ["GraphiteSpektar"] = Kist("#E89123"),
        ["GraphitePanel"] = Preliv("#21252A", "#191C20", "#17191C"),
        ["GraphiteDugme"] = Preliv("#353A40", "#2B3035", "#24282D"),
    };

    /// <summary>Tape recorder: cream paper with dark ink, an aluminium front panel and walnut around it.</summary>
    private static ResourceDictionary MagnetofonBoje() => new()
    {
        ["Pozadina"] = Kist("#EFE3BF"),
        ["Panel"] = Kist("#E7D9B0"),
        ["Povrsina"] = Kist("#DCCB9C"),
        ["PovrsinaHover"] = Kist("#D0BC88"),
        ["Linija"] = Kist("#C9B585"),
        ["Tekst"] = Kist("#2B2015"),
        ["Mutan"] = Kist("#5C4C30"),
        ["Bled"] = Kist("#7D6C49"),
        ["Akcenat"] = Kist("#B4551A"),
        ["Istaknuto"] = Kist("#9A4A0E"),
        ["Krem"] = Kist("#2B2015"),
        ["Lcd"] = Kist("#E4D5A8"),
        ["LcdTrake"] = Kist("#E4D5A8"),
        ["LcdDuh"] = Kist("#D3C08E"),
        ["Upozorenje"] = Kist("#8A5A00"),
        ["GreskaTekst"] = Kist("#A8321F"),
        ["TekucaStavka"] = Kist("#F0A23B"),
        ["IzabranaStavka"] = Kist("#F5C77E"),
        ["TekstIzabraneStavke"] = Kist("#2B1604"),
        ["BojaIzabraneStavke"] = Boja("#F5C77E"),
        ["BojaTekstaIzabraneStavke"] = Boja("#2B1604"),
        ["IvicaMenija"] = Kist("#B9A26C"),
        ["PodlogaHover"] = Kist("#E2D1A2"),
        ["KlizacSkrola"] = Kist("#B39C68"),
        ["KlizacSkrolaHover"] = Kist("#937E4F"),
        ["KlizacSkrolaPritisnut"] = Kist("#76633B"),
        ["DubinaPozadina"] = Preliv("#D8C48F", "#E6D7AC", "#EFE3BF"),
        ["GraphitePozadina"] = Kist("#EFE3BF"),
        ["JinglBoja"] = Kist("#1D6278"),
        ["JinglZnak"] = Kist("#1D6278"),
        ["PodlogaHita"] = Kist("#F5D9A0"),
        ["PodlogaSpremno"] = Kist("#D5E0B0"),
        ["PodlogaGreske"] = Kist("#EFC4B4"),
        ["GraphiteLinija"] = Kist("#6B4228"),
        ["GraphiteJantar"] = Kist("#A8470F"),
        ["GraphiteLcd"] = Kist("#E4D5A8"),
        ["GraphiteLcdPregled"] = Kist("#E4D5A8"),
        ["GraphiteSpektar"] = Kist("#A8470F"),
        ["GraphitePanel"] = Preliv("#D9D5CC", "#C9C5BC", "#B4B0A6"),
        ["GraphiteDugme"] = Preliv("#EDE9DF", "#D3CFC4", "#BCB8AD"),
    };

    private static ResourceDictionary DrvoBoje() => new()
    {
        ["Pozadina"] = Kist("#2A180E"),
        ["Panel"] = Kist("#35200F"),
        ["Povrsina"] = Kist("#4A2C1B"),
        ["PovrsinaHover"] = Kist("#5C3A25"),
        ["Linija"] = Kist("#5A3723"),
        ["Tekst"] = Kist("#F3E9CC"),
        ["Mutan"] = Kist("#CDBB93"),
        ["Bled"] = Kist("#A8956E"),
        ["Akcenat"] = Kist("#F0A23B"),
        ["Istaknuto"] = Kist("#F0A23B"),
        ["Krem"] = Kist("#F3E9CC"),
        ["Lcd"] = Kist("#1B100A"),
        ["LcdDuh"] = Kist("#3A2A14"),
        ["Upozorenje"] = Kist("#E8B33A"),
        ["GreskaTekst"] = Kist("#FF9D8C"),
        ["TekucaStavka"] = Kist("#714511"),
        ["IzabranaStavka"] = Kist("#5C3A1C"),
        ["TekstIzabraneStavke"] = Kist("#FFF1CF"),
        ["PodlogaHover"] = Kist("#432818"),
        ["KlizacSkrola"] = Kist("#7A5236"),
        ["KlizacSkrolaHover"] = Kist("#93694A"),
        ["KlizacSkrolaPritisnut"] = Kist("#AC8262"),
        ["GraphitePozadina"] = Kist("#2A180E"),
        ["GraphiteLinija"] = Kist("#6B4228"),
        ["GraphiteJantar"] = Kist("#F0A23B"),
        ["GraphiteLcd"] = Kist("#1B100A"),
        ["GraphitePanel"] = Preliv("#4A2C1B", "#35200F", "#2A180E"),
        ["GraphiteDugme"] = Preliv("#6B4228", "#5A3723", "#4A2C1B"),
    };

    public static void PrimeniBoje(bool graphite, bool studio, bool konzola, bool magnetofon = false)
    {
        if (Application.Current is not { } app) return;
        var recnici = app.Resources.MergedDictionaries;
        var tema = magnetofon ? MagnetofonBoje() : konzola ? KonzolaBoje() : studio ? StudioBoje() : graphite ? GrafitneBoje() : null;
        int prethodna = _tema == null ? -1 : recnici.IndexOf(_tema);
        if (prethodna >= 0 && tema != null) recnici[prethodna] = tema;
        else if (prethodna >= 0) recnici.RemoveAt(prethodna);
        else if (tema != null) recnici.Add(tema);
        _tema = tema;
    }

    private static Color Boja(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    private static SolidColorBrush Kist(string boja)
    {
        var kist = new SolidColorBrush(Boja(boja));
        kist.Freeze();
        return kist;
    }

    private static LinearGradientBrush Preliv(string gore, string sredina, string dole)
    {
        var kist = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
        kist.GradientStops.Add(new GradientStop(Boja(gore), 0));
        kist.GradientStops.Add(new GradientStop(Boja(sredina), 0.35));
        kist.GradientStops.Add(new GradientStop(Boja(dole), 1));
        kist.Freeze();
        return kist;
    }
}
