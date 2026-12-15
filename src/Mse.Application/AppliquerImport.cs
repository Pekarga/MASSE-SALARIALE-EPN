using Mse.Calcul.Fiche;
using Mse.Calcul.Glissements;
using Mse.Donnees;

namespace Mse.Application;

/// <summary>Écrit dans le dossier une proposition d'import validée par le chargé d'étude.</summary>
public static class AppliquerImport
{
    public const string OrigineImport = "import";

    /// <summary>
    /// Les glissements d'un import précédent sont remplacés ; ceux saisis à la main restent. Pour le budget, voté,
    /// actuel, exécution et demande sont mis à jour ; ajustement et observation saisis restent.
    /// </summary>
    public static void Appliquer(DossierEpn d, IEnumerable<AgentGlissement> glissementsValides, IEnumerable<SaisieBudget> budgetValide)
    {
        d.Glissements.RemoveAll(g => g.Origine == OrigineImport);
        foreach (var a in glissementsValides)
            d.Glissements.Add(new GlissementSaisi
            {
                Matricule = a.Matricule, Nom = a.Nom, Emploi = a.Emploi, Categorie = a.Categorie, DateEffet = a.DateEffet,
                AncienIndice = a.AncienIndice, NouvelIndice = a.NouvelIndice, Its = a.Its, BrutImposable = a.BrutImposable,
                Origine = OrigineImport,
            });

        foreach (var s in budgetValide)
        {
            var b = d.Budget.FirstOrDefault(x => x.Compte == s.Compte);
            if (b is null) d.Budget.Add(b = new BudgetSaisi { Compte = s.Compte });
            (b.BudgetVote, b.BudgetActuel, b.Execution, b.DemandeEpn) = (s.BudgetVote, s.BudgetActuel, s.Execution, s.DemandeEpn);
        }
    }
}
