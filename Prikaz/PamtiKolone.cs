using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Bronxamp.Prikaz;

/// <summary>
/// Remembers how the user arranged the columns of a list: their order, and the widths of those dragged.
/// The first column stays first; <paramref name="zadnjaStoji"/> keeps the buttons last.
/// </summary>
internal sealed class PamtiKolone
{
    private readonly ListView _lista;
    private readonly string _ime;
    private readonly Dictionary<GridViewColumn, string> _kljucevi = [];
    private readonly Dictionary<GridViewColumn, double> _sirine = [];
    private readonly List<GridViewColumn> _izvorne;
    private readonly bool _zadnjaStoji;
    private readonly Action _posle;
    private bool _vraceno, _sam;
    private readonly Action<ContextMenu>? _dodatak;

    // What "basic columns" leaves: when, who, what and how long.
    private static readonly string[] Osnovne = ["rb", "pocetak", "izvodjac", "naslov", "trajanje", "alati"];

    private static Podaci.Podesavanja Podesavanja => App.Vm.Podesavanja;
    private GridViewColumnCollection Kolone => ((GridView)_lista.View).Columns;

    /// <param name="kljucevi">One name for each column, in the order of the XAML.</param>
    /// <param name="dodatak">Adds what else the list offers to the columns menu, with the quick choices.</param>
    public PamtiKolone(ListView lista, string ime, string[] kljucevi, bool zadnjaStoji, Action? posle = null,
        Action<ContextMenu>? dodatak = null)
    {
        _dodatak = dodatak;
        (_lista, _ime, _zadnjaStoji, _posle) = (lista, ime, zadnjaStoji, posle ?? (() => { }));
        var grid = (GridView)lista.View;
        grid.AllowsColumnReorder = true;
        _izvorne = [.. grid.Columns];
        for (int i = 0; i < _izvorne.Count; i++)
        {
            _kljucevi[_izvorne[i]] = kljucevi[i];
            _sirine[_izvorne[i]] = _izvorne[i].Width;
        }
        lista.Loaded += (_, _) => Vrati();
        lista.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler(NaKrajPovlacenja), true);
        grid.Columns.CollectionChanged += NaPomeranje;
        var meni = new ContextMenu();
        // WPF does not open an empty menu, so it is filled now, and again on every opening to show
        // the headers as they are then, in the chosen language.
        lista.Loaded += (_, _) => Popuni(meni);
        meni.Opened += (_, _) => Popuni(meni);
        grid.ColumnHeaderContextMenu = meni;
    }

    public bool Skrivena(GridViewColumn kolona) =>
        Podesavanja.SkriveneKolone.Contains($"{_ime}:{_kljucevi[kolona]}");

    private void Popuni(ContextMenu meni)
    {
        meni.Items.Clear();
        foreach (var kolona in _izvorne.Where(k => k.Header is string))
        {
            var kljuc = $"{_ime}:{_kljucevi[kolona]}";
            var stavka = new MenuItem
            {
                Header = kolona.Header, IsCheckable = true, StaysOpenOnClick = true, IsChecked = !Skrivena(kolona) && kolona.Width >= 1,
                // Without the titles the list says nothing.
                IsEnabled = _kljucevi[kolona] != "naslov",
            };
            stavka.Click += (_, _) => Prikazi(kolona, stavka.IsChecked);
            meni.Items.Add(stavka);
        }
        meni.Items.Add(new Separator());
        if (_dodatak != null)
        {
            meni.Items.Add(KontekstMeni.Stavka(Rec.T("Samo osnovne kolone"), () => PrikaziSamo(k => Osnovne.Contains(k))));
            meni.Items.Add(KontekstMeni.Stavka(Rec.T("Sve kolone"), () => PrikaziSamo(_ => true)));
        }
        meni.Items.Add(KontekstMeni.Stavka(Rec.T("Vrati podrazumevane kolone"), Podrazumevano));
        _dodatak?.Invoke(meni);
    }

    private void PrikaziSamo(Func<string, bool> vidi)
    {
        foreach (var k in _izvorne) Prikazi(k, vidi(_kljucevi[k]));
    }

    private void Prikazi(GridViewColumn kolona, bool vidi)
    {
        var kljuc = $"{_ime}:{_kljucevi[kolona]}";
        Podesavanja.SkriveneKolone.Remove(kljuc);
        if (!vidi) Podesavanja.SkriveneKolone.Add(kljuc);
        // A column asked for is shown even where the program would leave it out for lack of room.
        else if (kolona.Width < 1)
            Podesavanja.SirineListi[kljuc] = _sirine[kolona] is > 0 and var s ? s : 100;
        Podesavanja.Sacuvaj();
        kolona.Width = vidi ? Zadata(kolona) ?? _sirine[kolona] : 0;
        _posle();
    }

    /// <summary>The width the user gave this column, if any.</summary>
    public double? Zadata(GridViewColumn kolona) =>
        Podesavanja.SirineListi.TryGetValue($"{_ime}:{_kljucevi[kolona]}", out var sirina) ? sirina : null;

    private void Vrati()
    {
        if (_vraceno) return;
        _vraceno = true;
        if (Podesavanja.RedosledListi.TryGetValue(_ime, out var redosled))
        {
            int mesto = 1;
            foreach (var kljuc in redosled)
                if (_izvorne.Skip(1).FirstOrDefault(k => _kljucevi[k] == kljuc) is { } k && mesto < Kolone.Count)
                    Premesti(k, mesto++);
            DrziKrajeve();
        }
        foreach (var k in _izvorne)
            if (Skrivena(k)) k.Width = 0;
            else if (Zadata(k) is { } sirina) k.Width = sirina;
        _posle();
    }

    private void Premesti(GridViewColumn kolona, int mesto)
    {
        _sam = true;
        Kolone.Move(Kolone.IndexOf(kolona), mesto);
        _sam = false;
    }

    private void DrziKrajeve()
    {
        Premesti(_izvorne[0], 0);
        if (_zadnjaStoji) Premesti(_izvorne[^1], Kolone.Count - 1);
    }

    private void NaPomeranje(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_sam || e.Action != NotifyCollectionChangedAction.Move) return;
        // The collection does not allow changes while it reports one.
        _lista.Dispatcher.BeginInvoke(() =>
        {
            DrziKrajeve();
            Podesavanja.RedosledListi[_ime] = [.. Kolone.Select(k => _kljucevi[k])];
            Podesavanja.Sacuvaj();
        });
    }

    private void NaKrajPovlacenja(object sender, DragCompletedEventArgs e)
    {
        if (e.OriginalSource is not Thumb { TemplatedParent: GridViewColumnHeader { Column: { } kolona } }
            || !_kljucevi.TryGetValue(kolona, out var kljuc)) return;
        if (Skrivena(kolona)) { kolona.Width = 0; return; }
        Podesavanja.SirineListi[$"{_ime}:{kljuc}"] = kolona.ActualWidth;
        Podesavanja.Sacuvaj();
        _posle();
    }

    private void Podrazumevano()
    {
        Podesavanja.RedosledListi.Remove(_ime);
        foreach (var kljuc in _kljucevi.Values) Podesavanja.SirineListi.Remove($"{_ime}:{kljuc}");
        Podesavanja.SkriveneKolone.RemoveAll(k => k.StartsWith(_ime + ":", StringComparison.Ordinal));
        Podesavanja.Sacuvaj();
        for (int i = 0; i < _izvorne.Count; i++) Premesti(_izvorne[i], i);
        foreach (var k in _izvorne) k.Width = _sirine[k];
        _posle();
    }
}
