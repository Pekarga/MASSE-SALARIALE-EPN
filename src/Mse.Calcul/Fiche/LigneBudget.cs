namespace Mse.Calcul.Fiche;

/// <summary>Montants saisis ou lus dans le dossier de l'EPN, par compte.</summary>
public sealed record SaisieBudget(
    string Compte,
    decimal BudgetVote,
    decimal BudgetActuel,
    decimal Execution,
    decimal Ajustement,
    decimal DemandeEpn,
    string? Observation);

/// <summary>Une ligne de la fiche budget N+1, colonnes ( a ) à ( j ) de l'onglet « OIPR_BP_2027 ».</summary>
public sealed record LigneFicheCalculee(
    string Code,
    string Libelle,
    bool EstSousTotal,
    decimal BudgetVote,
    decimal BudgetActuel,
    decimal Execution,
    decimal Sorties,
    decimal Entrees,
    decimal Resultat,
    decimal Ajustement,
    decimal Projet,
    decimal DemandeEpn,
    decimal Ecart,
    string? Observation);
