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

    /// <summary>Un import en cours tient le dossier ouvert : quitter perdrait la lecture déjà faite.</summary>
    public bool PeutQuitter => Courant is not DossierViewModel { ImportEnCours: true };

    partial void OnCourantChanged(object? oldValue, object newValue)
    {
        if (oldValue is DossierViewModel ancien) ancien.PropertyChanged -= SuivreImport;
        if (newValue is DossierViewModel d) d.PropertyChanged += SuivreImport;
        RetourCommand.NotifyCanExecuteChanged();
        ParametresCommand.NotifyCanExecuteChanged();
    }

    void SuivreImport(object? s, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(DossierViewModel.ImportEnCours)) return;
        RetourCommand.NotifyCanExecuteChanged();
        ParametresCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(PeutQuitter))]
    void Retour() => Courant = Accueil;

    [RelayCommand(CanExecute = nameof(PeutQuitter))]
    void Parametres()
    {
        var p = _parametres(Accueil.Exercice);
        p.Termine += () => Courant = Accueil;
        Courant = p;
    }
}
