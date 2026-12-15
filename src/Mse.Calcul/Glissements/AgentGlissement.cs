namespace Mse.Calcul.Glissements;

/// <summary>Un agent promu : données du bulletin et de l'acte de promotion.</summary>
public sealed record AgentGlissement(
    string Matricule,
    string Nom,
    string Emploi,
    string Categorie,
    DateOnly? DateEffet,
    int AncienIndice,
    int NouvelIndice,
    decimal Its,
    decimal BrutImposable);

/// <summary>Montants d'un glissement (colonnes P à Z du classeur).</summary>
public sealed record MontantsGlissement(
    decimal SoldeNet,
    decimal ResidenceNette,
    decimal CgraePatronal,
    decimal Is,
    decimal Ta,
    decimal Tfpc,
    decimal Fdfp,
    decimal CgraeSalarie,
    decimal ImpotSalarie)
{
    public static MontantsGlissement Zero { get; } = new(0, 0, 0, 0, 0, 0, 0, 0, 0);

    /// <summary>Colonne AA : FDFP exclu, comme dans le classeur.</summary>
    public decimal Total => SoldeNet + ResidenceNette + CgraePatronal + Is + Ta + Tfpc + CgraeSalarie + ImpotSalarie;
}

public sealed record ResultatGlissement(
    decimal Mois,
    MontantsGlissement Total,
    MontantsGlissement Rappel,
    MontantsGlissement Encours);
