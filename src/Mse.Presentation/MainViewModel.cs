using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Mse.Presentation;

/// <summary>Fenêtre principale : la liste des EPN, un dossier ouvert, ou les paramètres de l'exercice.</summary>
public partial class MainViewModel : ObservableObject
{
    readonly Func<int, ParametresViewModel> _parametres;

    public MainViewModel(AccueilViewModel accueil, Func<int, ParametresViewModel> parametres,
        string utilisateur = "", IReadOnlyList<string>? dernieresConnexions = null)
    {
        (Accueil, _parametres) = (accueil, parametres);
        (Utilisateur, DernieresConnexions) = (utilisateur, dernieresConnexions ?? []);
        _courant = accueil;
        accueil.DossierOuvert += d => Courant = d;
    }

    public AccueilViewModel Accueil { get; }

    /// <summary>Bandeau d'accueil : session Windows et dernières ouvertures de l'application sur ce poste.</summary>
    public string Utilisateur { get; }
    public IReadOnlyList<string> DernieresConnexions { get; }

    static readonly System.Collections.ObjectModel.ObservableCollection<string> Aucune = [];

    /// <summary>Bouton « Notifications » : les lignes non calculées ou ignorées du dossier ouvert.</summary>
    public System.Collections.ObjectModel.ObservableCollection<string> Notifications =>
        Courant is DossierViewModel d ? d.Notifications : Aucune;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Titre), nameof(HorsAccueil), nameof(Notifications))]
    private object _courant;

    public bool HorsAccueil => Courant is not AccueilViewModel;

    public string Titre => Courant switch
    {
        DossierViewModel d => d.Titre,
        ParametresViewModel p => $"Paramètres de l'exercice {p.Annee}",
        _ => "Liste des EPN",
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
