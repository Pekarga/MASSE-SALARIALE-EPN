using Mse.Calcul.Fiche;
using Mse.Calcul.Glissements;
using Mse.Import.Pieces;

namespace Mse.Import;

/// <summary>Un glissement proposé à la validation, avec les pages d'où viennent ses valeurs et ce qui reste à vérifier.</summary>
public sealed record GlissementPropose(AgentGlissement Agent, IReadOnlyList<int> Pages, IReadOnlyList<string> Anomalies);

/// <summary>
/// Une ligne de budget lue dans le projet de l'EPN et l'état SIGOBE. Un montant à null n'a pas été lu :
/// il n'est jamais remplacé par zéro, et la validation laisse alors la valeur déjà saisie.
/// </summary>
public sealed record BudgetLu(string Compte, decimal? BudgetVote, decimal? BudgetActuel, decimal? Execution, decimal? DemandeEpn,
    IReadOnlyList<string> Anomalies)
{
    public bool AVerifier => Anomalies.Count > 0;
}

/// <summary>
/// Résultat de la lecture d'un dossier : rien n'est enregistré tant que le chargé d'étude ne l'a pas validé à l'écran.
/// </summary>
public sealed record PropositionImport(
    IReadOnlyList<GlissementPropose> Glissements,
    IReadOnlyList<BudgetLu> Budget,
    IReadOnlyList<(int Page, TypePiece Type)> Pages,
    IReadOnlyList<string> Anomalies);
