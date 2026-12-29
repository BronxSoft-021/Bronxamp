using System.Windows;
using System.Windows.Controls;
using Bronxamp.Vm;

namespace Bronxamp.Prikaz;

public partial class PodkastiPrikaz : UserControl
{
    public PodkastiPrikaz()
    {
        InitializeComponent();
        Loaded += (_, _) => PrevodSvega.Primeni(this);
    }

    private PodkastiStrana? Strana => DataContext as PodkastiStrana;

    private static T? Red<T>(object sender) where T : class => (sender as FrameworkElement)?.DataContext as T;

    private void NaPodkast(object sender, RoutedEventArgs e)
    {
        if (Red<PodkastIzbor>(sender) is { } p) _ = Strana?.Izaberi(p);
    }

    private void NaUklanjanje(object sender, RoutedEventArgs e)
    {
        if (Red<PodkastIzbor>(sender) is { } p && Window.GetWindow(this) is { } prozor
            && Potvrda.Pitaj(prozor, Rec.T("Ukloniti podkast „{0}“?", p.Naziv), Rec.T("Skinute epizode ostaju na disku."), Rec.T("Ukloni")))
            Strana?.Ukloni(p);
    }

    private void NaNovi(object sender, RoutedEventArgs e)
    {
        Strana?.PocniDodavanje();
        Dispatcher.BeginInvoke(() => Adresa.Focus());
    }

    private void NaProveru(object sender, RoutedEventArgs e) => _ = Strana?.Proveri();
    private void NaDodavanje(object sender, RoutedEventArgs e) => Strana?.Dodaj();
    private void NaOsvezavanje(object sender, RoutedEventArgs e) => _ = Strana?.Osvezi();

    private void NaPrikaz(object sender, RoutedEventArgs e)
    {
        if (Strana is not { } strana) return;
        var meni = new ContextMenu { PlacementTarget = DugmePrikaz, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        void Napuni()
        {
            meni.Items.Clear();
            meni.Items.Add(Naslov("Emisije koje se vide"));
            foreach (var emisija in strana.Emisije)
                // A menu reads "_" in a text as the key to press, so it is doubled.
                meni.Items.Add(Kvacica($"{emisija.Naziv.Replace("_", "__")}  ({emisija.Broj})", emisija.Vidi,
                    v => strana.PrikaziEmisiju(emisija.Kljuc, v)));
            meni.Items.Add(KontekstMeni.Stavka(Rec.T("Sve emisije"), () => strana.PrikaziSveEmisije(true)));
            meni.Items.Add(KontekstMeni.Stavka(Rec.T("Nijedna"), () => strana.PrikaziSveEmisije(false)));
            meni.Items.Add(new Separator());
            meni.Items.Add(Naslov("Uz epizodu"));
            meni.Items.Add(Kvacica(Rec.T("Opis"), strana.VidiOpis, v => strana.VidiOpis = v));
            meni.Items.Add(Kvacica(Rec.T("Datum"), strana.VidiDatum, v => strana.VidiDatum = v));
            meni.Items.Add(Kvacica(Rec.T("Trajanje"), strana.VidiTrajanje, v => strana.VidiTrajanje = v));
            meni.Items.Add(new Separator());
            meni.Items.Add(Kvacica(Rec.T("Samo skinute"), strana.SamoSkinute, v => strana.SamoSkinute = v));
        }
        Napuni();
        meni.IsOpen = true;
    }

    private static MenuItem Naslov(string tekst) => new() { Header = Rec.T(tekst), IsEnabled = false };

    private static MenuItem Kvacica(string naziv, bool ukljuceno, Action<bool> promena)
    {
        var stavka = new MenuItem { Header = naziv, IsCheckable = true, StaysOpenOnClick = true, IsChecked = ukljuceno };
        stavka.Click += (_, _) => promena(stavka.IsChecked);
        return stavka;
    }

    private void NaSeriju(object sender, RoutedEventArgs e)
    {
        if (Red<SerijaIzbor>(sender) is { } s) Strana?.IzaberiSeriju(s);
    }

    private void NaSlusanje(object sender, RoutedEventArgs e)
    {
        if (Red<EpizodaRed>(sender) is { } r) Strana?.Poslusaj(r);
    }

    private void NaUProgram(object sender, RoutedEventArgs e)
    {
        if (Red<EpizodaRed>(sender) is { } r) Strana?.OtvoriZaProgram(r);
    }

    private void NaSkidanje(object sender, RoutedEventArgs e) => _ = Strana?.SkiniIDodaj();

    private void NaOdustajanje(object sender, RoutedEventArgs e)
    {
        if (Strana is { } s) s.ZaProgram = null;
    }
}
