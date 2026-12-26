using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using Bronxamp.Podaci;
using Bronxamp.Sistem;

namespace Bronxamp.Prikaz;

/// <summary>Who is signed in from a phone, and the accounts they sign in with.</summary>
public sealed class TelefoniProzor : TamniDijalog
{
    private readonly ServerTelefona _server;
    private readonly StackPanel _uredjaji = new();
    private readonly StackPanel _nalozi = new();
    private static readonly (string Uloga, string Naziv)[] Uloge = [("editor", "Urednik"), ("admin", "Admin"), ("author", "Autor"), ("viewer", "Posmatrač")];
    private readonly ComboBox _uloga = new() { Margin = new Thickness(8, 0, 0, 0), MinWidth = 120 };
    private readonly TextBox _ime = Polje();
    private readonly TextBox _lozinka = Polje();
    private readonly TextBlock _poruka = Tekst("", 12.5, "Mutan");

    public TelefoniProzor(ServerTelefona server, Podesavanja podesavanja) : base(660)
    {
        _server = server;
        var sve = new StackPanel { Margin = new Thickness(24) };
        sve.Children.Add(Tekst(Rec.T("Telefoni"), 18, bold: true));
        sve.Children.Add(Naslov("Prijavljeni uređaji"));
        sve.Children.Add(new ScrollViewer { MaxHeight = 210, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _uredjaji });
        sve.Children.Add(Naslov("Nalozi"));
        sve.Children.Add(new ScrollViewer { MaxHeight = 140, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _nalozi });
        sve.Children.Add(Naslov("Novi nalog ili nova lozinka"));
        var novi = new Grid();
        foreach (var sirina in new[] { new GridLength(1, GridUnitType.Star), new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto })
            novi.ColumnDefinitions.Add(new ColumnDefinition { Width = sirina });
        _ime.ToolTip = Rec.T("Email adresa");
        _uloga.Style = (Style)Application.Current.FindResource("PadajuciSpisak");
        foreach (var u in Uloge) _uloga.Items.Add(Rec.T(u.Naziv));
        _uloga.SelectedIndex = 0;
        _lozinka.ToolTip = Rec.T("Lozinka: najmanje 8 znakova");
        _lozinka.Margin = new Thickness(8, 0, 0, 0);
        var sacuvaj = Dugme(Rec.T("Sačuvaj nalog"), true, async (_, _) => await SacuvajNalog());
        Grid.SetColumn(_lozinka, 1);
        Grid.SetColumn(_uloga, 2);
        Grid.SetColumn(sacuvaj, 3);
        sacuvaj.Margin = new Thickness(8, 0, 0, 0);
        novi.Children.Add(_uloga);
        novi.Children.Add(_ime);
        novi.Children.Add(_lozinka);
        novi.Children.Add(sacuvaj);
        sve.Children.Add(novi);
        sve.Children.Add(Tekst(Rec.T("Email, lozinka od najmanje 8 znakova i uloga. Komande mogu samo admin i urednik. Ako je neko ušao sa strane, promeni lozinku ili obriši nalog: svi telefoni s tim nalogom se odjavljuju."), 12.5, "Mutan"));
        var komande = new CheckBox { Content = Rec.T("Dozvoli komande sa telefona (Play, Pauza, Stop)"), IsChecked = podesavanja.TelefonKomande, Margin = new Thickness(0, 14, 0, 0) };
        komande.Click += (_, _) =>
        {
            podesavanja.TelefonKomande = komande.IsChecked == true;
            podesavanja.Sacuvaj();
        };
        sve.Children.Add(komande);
        _poruka.Margin = new Thickness(0, 10, 0, 0);
        sve.Children.Add(_poruka);
        var dole = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 14, 0, 0) };
        dole.Children.Add(Dugme(Rec.T("Osveži"), false, async (_, _) => await Osvezi()));
        var zatvori = Dugme(Rec.T("Zatvori"), false, (_, _) => Close());
        dole.Children.Add(zatvori);
        sve.Children.Add(dole);
        Content = sve;
        Loaded += async (_, _) => await Osvezi();
    }

    private static TextBox Polje() => new()
    {
        Style = (Style)Application.Current.FindResource("PoljeZaUnos"),
        Padding = new Thickness(8, 5, 8, 5),
    };

    private static TextBlock Naslov(string tekst)
    {
        var t = Tekst(Rec.T(tekst), 13, bold: true);
        t.Margin = new Thickness(0, 16, 0, 6);
        return t;
    }

    private static DockPanel Red(string prvi, string drugi, string dugme, Func<Task> radnja)
    {
        var red = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        var b = Dugme(Rec.T(dugme), false, async (_, _) => await radnja());
        b.IsDefault = false;
        DockPanel.SetDock(b, Dock.Right);
        red.Children.Add(b);
        var tekst = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        tekst.Children.Add(Tekst(prvi, 13));
        if (drugi.Length > 0) tekst.Children.Add(Tekst(drugi, 12, "Mutan"));
        red.Children.Add(tekst);
        return red;
    }

    private async Task Osvezi()
    {
        await Uradi(async () =>
        {
            var uredjaji = await _server.Uredjaji();
            var nalozi = await _server.Nalozi();
            _uredjaji.Children.Clear();
            foreach (var u in uredjaji)
                _uredjaji.Children.Add(Red($"{u.Email} · {u.Device}",
                    Rec.T("{0} · prijavljen {1} · poslednji put {2}", u.Ip, $"{u.Created.ToLocalTime():dd.MM. HH:mm}", $"{u.Seen.ToLocalTime():dd.MM. HH:mm}"),
                    "Izbaci", () => Uradi(() => _server.Izbaci(u.Id), osvezi: true)));
            if (uredjaji.Count == 0) _uredjaji.Children.Add(Tekst(Rec.T("Nijedan telefon nije prijavljen."), 13, "Mutan"));
            _nalozi.Children.Clear();
            foreach (var (ime, uloga) in nalozi.Select(n => (n.Email, n.Role)))
                _nalozi.Children.Add(Red(ime, Rec.T(Uloge.FirstOrDefault(u => u.Uloga == uloga).Naziv ?? uloga), "Obriši nalog", async () =>
                {
                    if (!Potvrda.Pitaj(this, Rec.T("Obrisati nalog „{0}“?", ime), Rec.T("Telefoni s tim nalogom se odjavljuju."), Rec.T("Obriši"))) return;
                    await Uradi(() => _server.ObrisiNalog(ime), osvezi: true);
                }));
            if (nalozi.Count == 0) _nalozi.Children.Add(Tekst(Rec.T("Još nema naloga."), 13, "Mutan"));
        });
    }

    private async Task SacuvajNalog()
    {
        var ime = _ime.Text.Trim().ToLowerInvariant();
        if (!ime.Contains('@') || _lozinka.Text.Length is > 0 and < 8)
        {
            _poruka.Text = Rec.T("Upiši email i lozinku od najmanje 8 znakova.");
            return;
        }
        await Uradi(async () =>
        {
            // An empty password changes only the role of an existing account.
            await _server.SacuvajNalog(ime, _lozinka.Text.Length == 0 ? null : _lozinka.Text, Uloge[_uloga.SelectedIndex].Uloga);
            _ime.Text = _lozinka.Text = "";
        }, osvezi: true);
    }

    private async Task Uradi(Func<Task> radnja, bool osvezi = false)
    {
        try
        {
            _poruka.Text = "";
            await radnja();
            if (osvezi) await Osvezi();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            _poruka.Text = Greska(ex);
        }
    }

    public static string Greska(Exception ex) =>
        ex is HttpRequestException { StatusCode: System.Net.HttpStatusCode.Unauthorized }
            ? Rec.T("Server ne prihvata token računara.")
            : ex is HttpRequestException { StatusCode: System.Net.HttpStatusCode.BadRequest }
            ? Rec.T("Server je odbio: proveri email i lozinku.")
            : Rec.T("Server se ne javlja.");
}
