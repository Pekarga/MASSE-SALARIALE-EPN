using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Mse.Presentation;

/// <summary>Fenêtre principale : la liste des EPN, un dossier ouvert, ou les paramètres de l'exercice.</summary>
public partial class MainViewModel : ObservableObject
{
    readonly Func<int, ParametresViewModel> _parametres;

    public MainViewModel(AccueilViewModel accueil, Func<int, ParametresViewModel> parametres)
    {
        (Accueil, _parametres) = (accueil, parametres);
        _courant = accueil;
        accueil.DossierOuvert += d => Courant = d;
    }

    public AccueilViewModel Accueil { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Titre), nameof(HorsAccueil))]
    private object _courant;

    public bool HorsAccueil => Courant is not AccueilViewModel;

    public string Titre => Courant switch
    {
        DossierViewModel d => d.Titre,
        ParametresViewModel p => $"Paramètres de l'exercice {p.Annee}",
        _ => "Masse salariale des EPN : choisir un EPN",
    };

    [RelayCommand]
    void Retour() => Courant = Accueil;

    [RelayCommand]
    void Parametres()
    {
        var p = _parametres(Accueil.Exercice);
        p.Termine += () => Courant = Accueil;
        Courant = p;
    }
}
