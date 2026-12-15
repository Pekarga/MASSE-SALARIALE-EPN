using Mse.Calcul.Glissements;
using Mse.Calcul.Primes;
using Mse.Calcul.Sorties;

namespace Mse.Calcul.Comptes;

public sealed record MontantCompte(string Compte, decimal Rappel, decimal Encours)
{
    public decimal Total => Rappel + Encours;
}

/// <summary>Répartition des montants par compte, comme les onglets « TRANSPO » des classeurs.</summary>
public static class Ventilation
{
    public const string ImpotPatronal = "629131";
    public const string TaxeApprentissage = "629132";
    public const string TaxeFormationContinue = "629133";
    public const string ImpotSalarie = "629139";
    public const string CgraeSalarie = "648110";
    public const string CgraePatronal = "648120";
    public const string Residence = "663300-1";

    /// <summary>Compte du solde de base : catégorie A, B, C ou D (seule ou suivie d'un chiffre, ex. « A3 »), sinon 661900.</summary>
    public static string CompteSolde(string? categorie)
    {
        var m = System.Text.RegularExpressions.Regex.Match((categorie ?? "").Trim().ToUpperInvariant(), @"^([ABCD])(\d|$)");
        return !m.Success ? "661900" : m.Groups[1].Value switch
        {
            "A" => "661100",
            "B" => "661200",
            "C" => "661300",
            _ => "661400",
        };
    }

    /// <summary>
    /// Numéro de compte d'une prime du bulletin d'un fonctionnaire vers la ligne « personnel permanent » de la fiche
    /// (663300, 663500, 663990 et 669900 y portent le suffixe « -1 »).
    /// </summary>
    public static string ComptePermanent(string compte) => compte switch
    {
        "663300" or "663500" or "663990" or "669900" => compte + "-1",
        _ => compte,
    };

    public static IEnumerable<MontantCompte> Glissement(AgentGlissement a, ResultatGlissement r)
    {
        MontantCompte M(string compte, Func<MontantsGlissement, decimal> champ) => new(compte, champ(r.Rappel), champ(r.Encours));
        yield return M(ImpotPatronal, m => m.Is);
        yield return M(TaxeApprentissage, m => m.Ta);
        yield return M(TaxeFormationContinue, m => m.Tfpc);
        yield return M(ImpotSalarie, m => m.ImpotSalarie);
        yield return M(CgraeSalarie, m => m.CgraeSalarie);
        yield return M(CgraePatronal, m => m.CgraePatronal);
        yield return M(CompteSolde(a.Categorie), m => m.SoldeNet);
        yield return M(Residence, m => m.ResidenceNette);
    }

    /// <summary>Une sortie porte sur les 12 mois de l'exercice : tout en encours.</summary>
    public static IEnumerable<MontantCompte> Sortie(AgentSortant a, ResultatSortie r)
    {
        yield return new(ImpotPatronal, 0m, r.Is);
        yield return new(TaxeApprentissage, 0m, r.Ta);
        yield return new(TaxeFormationContinue, 0m, r.Tfpc);
        yield return new(ImpotSalarie, 0m, r.ImpotSalarie);
        yield return new(CgraeSalarie, 0m, r.CgraeSalarie);
        yield return new(CgraePatronal, 0m, r.CgraePatronal);
        yield return new(CompteSolde(a.Categorie), 0m, r.SoldeNet);
        yield return new(Residence, 0m, r.ResidenceNette);
        foreach (var (compte, montant) in r.Primes)
            yield return new(ComptePermanent(compte), 0m, montant);
    }

    public static IEnumerable<MontantCompte> Prime(LignePrime l, ResultatPrime r)
    {
        yield return new(ComptePermanent(l.Compte), r.Rappel, r.Encours);
    }

    public static IReadOnlyDictionary<string, MontantCompte> Cumuler(IEnumerable<MontantCompte> montants) =>
        montants.GroupBy(m => m.Compte)
                .ToDictionary(g => g.Key, g => new MontantCompte(g.Key, g.Sum(m => m.Rappel), g.Sum(m => m.Encours)));
}
