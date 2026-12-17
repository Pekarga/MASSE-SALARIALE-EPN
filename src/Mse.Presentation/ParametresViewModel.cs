using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mse.Application;
using Mse.Calcul;

namespace Mse.Presentation;

/// <summary>Taux de l'exercice, affichés et saisis en pourcentage (15 pour 15 %).</summary>
public partial class ParametresViewModel : ObservableObject
{
    readonly DepotDossiers _depot;

    public ParametresViewModel(DepotDossiers depot, int annee)
    {
        _depot = depot;
        var p = depot.Parametres(annee);
        Annee = annee;
        (_pointIndice, _tauxResidence, _tauxCgraePatronal, _tauxCgraeSalarie, _tauxIs, _tauxTa, _tauxTfpc) =
            (p.PointIndice, p.TauxResidence * 100, p.TauxCgraePatronal * 100, p.TauxCgraeSalarie * 100, p.TauxIs * 100, p.TauxTa * 100, p.TauxTfpc * 100);
    }

    public event Action? Termine;
    public int Annee { get; }

    [ObservableProperty] private decimal _pointIndice;
    [ObservableProperty] private decimal _tauxResidence;
    [ObservableProperty] private decimal _tauxCgraePatronal;
    [ObservableProperty] private decimal _tauxCgraeSalarie;
    [ObservableProperty] private decimal _tauxIs;
    [ObservableProperty] private decimal _tauxTa;
    [ObservableProperty] private decimal _tauxTfpc;

    [RelayCommand]
    void Enregistrer()
    {
        _depot.EnregistrerParametres(new ParametresExercice(Annee, PointIndice, TauxResidence / 100, TauxCgraePatronal / 100,
            TauxCgraeSalarie / 100, TauxIs / 100, TauxTa / 100, TauxTfpc / 100));
        Termine?.Invoke();
    }

    [RelayCommand]
    void ValeursDe2027()
    {
        var p = ParametresExercice.Exercice2027;
        (PointIndice, TauxResidence, TauxCgraePatronal, TauxCgraeSalarie, TauxIs, TauxTa, TauxTfpc) =
            (p.PointIndice, p.TauxResidence * 100, p.TauxCgraePatronal * 100, p.TauxCgraeSalarie * 100, p.TauxIs * 100, p.TauxTa * 100, p.TauxTfpc * 100);
    }

    [RelayCommand]
    void Annuler() => Termine?.Invoke();
}
