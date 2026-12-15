namespace Mse.Calcul;

/// <summary>Taux et valeurs d'un exercice, repris des classeurs DCB. Modifiables par exercice.</summary>
public sealed record ParametresExercice(
    int Annee,
    decimal PointIndice,
    decimal TauxResidence,
    decimal TauxCgraePatronal,
    decimal TauxCgraeSalarie,
    decimal TauxIs,
    decimal TauxTa,
    decimal TauxTfpc)
{
    /// <summary>Taux affiché à titre indicatif (TA + TFPC), jamais compté dans les totaux.</summary>
    public decimal TauxFdfp => TauxTa + TauxTfpc;

    public DateOnly FinExercice => new(Annee, 12, 31);
    public DateOnly FinExercicePrecedent => new(Annee - 1, 12, 31);

    /// <summary>Valeurs des classeurs 2027 de la DCB.</summary>
    public static ParametresExercice Exercice2027 { get; } = new(
        Annee: 2027,
        PointIndice: 233.456m,
        TauxResidence: 0.15m,
        TauxCgraePatronal: 0.1667m,
        TauxCgraeSalarie: 0.0833m,
        TauxIs: 0.012m,
        TauxTa: 0.004m,
        TauxTfpc: 0.012m);
}
