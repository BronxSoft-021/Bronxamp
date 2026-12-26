using System.Collections.ObjectModel;
using Bronxamp.Prikaz;
using Bronxamp.Sistem;
using Bronxamp.Zvuk;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Bronxamp.Vm;

/// <summary>One button of the jingle palette.</summary>
public sealed partial class DugmePalete(int mesto) : ObservableObject
{
    public int Mesto { get; } = mesto;
    public string Taster => $"F{Mesto + 2}";
    public string Putanja { get; set; } = "";
    public bool Prazno => Putanja.Length == 0;

    [ObservableProperty] private string _naziv = "";
    [ObservableProperty] private string _opis = "";
    [ObservableProperty] private bool _svira;

    internal void OsveziPolja()
    {
        OnPropertyChanged(nameof(Prazno));
        var ime = Path.GetFileNameWithoutExtension(Putanja);
        // Every jingle of the radio starts with "Jingle - ", which would be all a narrow button shows.
        int crta = ime.IndexOf(" - ", StringComparison.Ordinal);
        if (ime.StartsWith("Jingle", StringComparison.OrdinalIgnoreCase) && crta > 0) ime = ime[(crta + 3)..];
        Naziv = Prazno ? Rec.T("+ dodaj") : ime;
        if (!Svira) Opis = Prazno || File.Exists(Putanja) ? "" : Rec.T("nema fajla");
    }
}

public sealed partial class PlejerVm
{
    public const int DugmadiPalete = 7;
    private ObservableCollection<DugmePalete>? _paleta;
    private DugmePalete? _jinglNaRedu;

    public ObservableCollection<DugmePalete> Paleta
    {
        get
        {
            if (_paleta != null) return _paleta;
            _paleta = [];
            for (int i = 0; i < DugmadiPalete; i++)
            {
                var dugme = new DugmePalete(i) { Putanja = _podesavanja.JinglPaleta.ElementAtOrDefault(i) ?? "" };
                dugme.OsveziPolja();
                _paleta.Add(dugme);
            }
            return _paleta;
        }
    }

    public bool PaletaSakrivena
    {
        get => _podesavanja.JinglPaletaSakrivena;
        set
        {
            if (_podesavanja.JinglPaletaSakrivena == value) return;
            _podesavanja.JinglPaletaSakrivena = value;
            _podesavanja.Sacuvaj();
            OnPropertyChanged();
        }
    }

    public string FolderPalete => _podesavanja.FolderJinglovi;
    public bool JinglSvira => _jinglNaRedu != null;

    public void PostaviDugme(int mesto, string putanja)
    {
        var dugme = Paleta[mesto];
        if (dugme.Svira) ZaustaviJingl();
        dugme.Putanja = putanja;
        dugme.OsveziPolja();
        _podesavanja.JinglPaleta = Paleta.Select(d => d.Putanja).ToList();
        _podesavanja.Sacuvaj();
    }

    /// <summary>The button or its key: starts the jingle over the music, and stops it when pressed again.</summary>
    public void PritisniPaletu(int mesto)
    {
        var dugme = Paleta[mesto];
        bool isti = _jinglNaRedu == dugme;
        ZaustaviJingl();
        if (isti || dugme.Prazno) return;
        _jinglNaRedu = dugme;
        _ = PustiJinglPalete(dugme);
    }

    private async Task PustiJinglPalete(DugmePalete dugme)
    {
        var putanja = dugme.Putanja;
        var (jacina, vrh) = _katalog?.Glasnoca(putanja) ?? (null, null);
        var obrada = _obrada;
        double db = Glasnoca.PojacanjeDb(jacina, vrh, obrada.Normalizuj, obrada.CiljLufs, obrada.PragDb);
        var semplovi = await Task.Run(() => _zvuk.UcitajJingl(putanja, db));
        // Stopped or replaced while the file was being read.
        if (_jinglNaRedu != dugme) return;
        if (semplovi == null || !_zvuk.PustiJingl(semplovi))
        {
            _jinglNaRedu = null;
            Poruka?.Invoke(Rec.T("Jingl ne može da se pusti: {0}", Path.GetFileName(putanja)));
            return;
        }
        dugme.Svira = true;
        DnevnikRada.Upisi(VrstaZapisaRada.Dogadjaj, Rec.T("Jingl sa palete: {0}", dugme.Naziv));
        OsveziPaletu();
    }

    public void ZaustaviJingl()
    {
        if (_jinglNaRedu is not { } dugme) return;
        _jinglNaRedu = null;
        _zvuk.ZaustaviJingl();
        dugme.Svira = false;
        dugme.OsveziPolja();
    }

    private void OsveziPaletu()
    {
        if (_jinglNaRedu is not { Svira: true } dugme) return;
        double ostalo = _zvuk.OstaloJingla;
        if (ostalo <= 0) ZaustaviJingl();
        else dugme.Opis = Rec.T("svira {0}", $"{(int)ostalo / 60}:{(int)ostalo % 60:00}");
    }
}
