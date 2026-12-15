using Mse.Calcul.Fiche;
using Mse.Calcul.Glissements;
using Mse.Import.Pieces;

namespace Mse.Import;

/// <summary>Un glissement proposé à la validation, avec les pages d'où viennent ses valeurs et ce qui reste à vérifier.</summary>
public sealed record GlissementPropose(AgentGlissement Agent, IReadOnlyList<int> Pages, IReadOnlyList<string> Anomalies);

/// <summary>
/// Résultat de la lecture d'un dossier : rien n'est enregistré tant que le chargé d'étude ne l'a pas validé à l'écran.
/// </summary>
public sealed record PropositionImport(
    IReadOnlyList<GlissementPropose> Glissements,
    IReadOnlyList<SaisieBudget> Budget,
    IReadOnlyList<(int Page, TypePiece Type)> Pages,
    IReadOnlyList<string> Anomalies);
