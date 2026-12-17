using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mse.Application;
using Mse.Donnees;

namespace Mse.Presentation;

/// <summary>Étape 1 du parcours : choisir l'EPN (ou l'ajouter) et l'exercice.</summary>
public partial class AccueilViewModel : ObservableObject
{
    readonly DepotDossiers _depot;
    readonly Func<DossierEpn, DossierViewModel> _fabrique;

    public AccueilViewModel(DepotDossiers depot, Func<DossierEpn, DossierViewModel> fabrique)
    {
        (_depot, _fabrique) = (depot, fabrique);
        Rafraichir();
    }

    public event Action<DossierViewModel>? DossierOuvert;

    public ObservableCollection<Epn> Epns { get; } = [];

    [ObservableProperty] private string _recherche = "";
    [ObservableProperty] private int _exercice = 2027;
    [ObservableProperty] private string _nouveauSigle = "";
    [ObservableProperty] private string _nouveauNom = "";
    [ObservableProperty] private string _nouvelleSection = "";
    [ObservableProperty] private string _nouveauProgramme = "";
    [ObservableProperty] private string _nouveauType = "EPA";
    [ObservableProperty] private string? _messageErreur;

    public IReadOnlyList<string> Types { get; } = ["EPA", "EPIC", "Autre"];

    partial void OnRechercheChanged(string value) => Rafraichir();

    void Rafraichir()
    {
        Epns.Clear();
        foreach (var e in _depot.ListerEpn(Recherche)) Epns.Add(e);
    }

    [RelayCommand]
    void AjouterEpn()
    {
        try
        {
            var epn = _depot.AjouterEpn(NouveauSigle, NouveauNom, NouvelleSection, NouveauProgramme, NouveauType);
            MessageErreur = null;
            NouveauSigle = NouveauNom = NouvelleSection = NouveauProgramme = "";
            Rafraichir();
            Ouvrir(epn);
        }
        catch (InvalidOperationException e) { MessageErreur = e.Message; }
    }

    [RelayCommand]
    void Ouvrir(Epn? epn)
    {
        if (epn is null) return;
        DossierOuvert?.Invoke(_fabrique(_depot.Ouvrir(epn.Id, Exercice)));
    }
}
