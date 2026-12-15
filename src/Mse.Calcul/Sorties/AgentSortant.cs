namespace Mse.Calcul.Sorties;

public enum MotifSortie { Retraite, Deces }

/// <summary>Agent qui quitte l'EPN dans l'exercice. Les primes mensuelles sont indexées par numéro de compte.</summary>
public sealed record AgentSortant(
    string Matricule,
    string Nom,
    string Emploi,
    string Categorie,
    MotifSortie Motif,
    decimal Mois,
    decimal SoldeBase,
    decimal Its,
    decimal BrutImposable,
    IReadOnlyDictionary<string, decimal> PrimesMensuelles);

/// <summary>Colonnes L à V et primes annuelles des feuilles « CALCUL RETRAITES / DECES ».</summary>
public sealed record ResultatSortie(
    decimal SoldeNet,
    decimal ResidenceNette,
    decimal CgraePatronal,
    decimal Is,
    decimal Ta,
    decimal Tfpc,
    decimal CgraeSalarie,
    decimal ImpotSalarie,
    IReadOnlyDictionary<string, decimal> Primes)
{
    /// <summary>Colonne W.</summary>
    public decimal TotalSalaire => SoldeNet + ResidenceNette + CgraePatronal + Is + Ta + Tfpc + CgraeSalarie + ImpotSalarie;

    /// <summary>Colonne BR = W + somme des primes annuelles.</summary>
    public decimal Total => TotalSalaire + Primes.Values.Sum();
}
