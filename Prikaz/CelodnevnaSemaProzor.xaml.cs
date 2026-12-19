using System.Windows;
using System.Windows.Controls;
using Bronxamp.Podaci;
using Bronxamp.Vm;
using Microsoft.Win32;

namespace Bronxamp.Prikaz;

public partial class CelodnevnaSemaProzor : Window
{
    private sealed record Red(TerminPregleda Termin, string Naslov, string Opis);

    private readonly DanStrana _strana;
    private List<FajlDana> _predlog = [];

    public CelodnevnaSemaProzor(DanStrana strana)
    {
        _strana = strana;
        InitializeComponent();
        Datum.Text = $"{_strana.DatumPregleda:dd.MM.yyyy}";
        Osvezi();
    }

    private TerminPregleda? Izabrani => (Termini.SelectedItem as Red)?.Termin;

    private string Sat(DateTime vreme) => vreme == _strana.DatumPregleda.Date.AddDays(1)
        ? "24:00"
        : vreme.ToString(vreme.Date > _strana.DatumPregleda.Date
            ? (vreme.Second == 0 ? "dd.MM. HH:mm" : "dd.MM. HH:mm:ss")
            : (vreme.Second == 0 ? "HH:mm" : "HH:mm:ss"));

    private void Osvezi(int izbor = 0)
    {
        Termini.ItemsSource = _strana.CelodnevniPregled().Select(t =>
        {
            string opis = $"{Sat(t.Pocetak)} – {Sat(t.Kraj)}";
            if (t.MozeDopuna) opis += "  ·  " + Rec.T("Fali {0}", Vreme.Dugo(t.Rupa));
            return new Red(t, t.Naziv, opis);
        }).ToList();
        Termini.SelectedIndex = Math.Min(izbor, Termini.Items.Count - 1);
    }

    private void NaIzborTermina(object sender, SelectionChangedEventArgs e)
    {
        _predlog = [];
        Pesme.ItemsSource = null;
        Pesme.Visibility = Primeni.Visibility = Visibility.Collapsed;
        Predlog.Text = "";
        if (Izabrani is not { } t) return;
        Naslov.Text = t.Naziv;
        Vremena.Text = t.Poslednji == null
            ? $"{Sat(t.Pocetak)} – {Sat(t.Kraj)}"
            : Rec.T("Planirani početak  {0}\nPočetak po šemi  {1}\nKraj sadržaja  {2}\nGranica termina  {3}",
                t.Zadato is { } zadato ? Sat(zadato) : "—", Sat(t.Pocetak), Sat(t.Kraj), Sat(t.Granica));
        StanjeDopune.Text = t.MozeDopuna || t.Poslednji != null && t.Rupa >= 5 ? Rec.T("Fali {0}", Vreme.Dugo(t.Rupa)) : "";
        Biraj.Visibility = t.MozeDopuna ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void NaDopunu(object sender, RoutedEventArgs e)
    {
        if (Izabrani is not { } termin) return;
        var dijalog = new OpenFileDialog
        {
            Title = Rec.T("Izaberi pesme za dopunu"), Filter = DanPrikaz.FilterMuzike,
            InitialDirectory = _strana.FolderSema, Multiselect = true
        };
        if (dijalog.ShowDialog(this) != true) return;

        Biraj.IsEnabled = Primeni.IsEnabled = false;
        try
        {
            var kandidati = await Task.Run(() => dijalog.FileNames.Select(_strana.ProcitajPesmu).ToList());
            if (Izabrani != termin || !IsVisible) return;
            _predlog = _strana.PredloziDopunu(termin, kandidati);
            double ukupno = _predlog.Sum(p => p.Trajanje);
            Predlog.Text = _predlog.Count == 0 ? Rec.T("Nijedna izabrana pesma ne staje u ovaj termin.")
                : Rec.T("{0} · ukupno {1} · preostaje približno {2}", Rec.Pesama(_predlog.Count),
                    Vreme.Dugo(ukupno), Vreme.Dugo(termin.Rupa - ukupno));
            Pesme.ItemsSource = _predlog.Select(p => $"{Vreme.Kratko(p.Trajanje)}   {p.Izvodjac} — {p.Naslov}").ToList();
            Pesme.Visibility = Primeni.Visibility = _predlog.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        finally
        {
            Biraj.IsEnabled = Primeni.IsEnabled = true;
        }
    }

    private void NaPrimenu(object sender, RoutedEventArgs e)
    {
        if (Izabrani is not { } termin) return;
        bool izmenjeno = _strana.PrimeniDopunu(termin, _predlog);
        Osvezi(Termini.SelectedIndex);
        Predlog.Text = Rec.T(izmenjeno ? "Pesme su dodate u šemu." : "Šema se promenila. Ponovo izaberi pesme.");
    }
}
