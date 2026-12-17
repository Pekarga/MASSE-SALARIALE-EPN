using Mse.Calcul.Fiche;
using Mse.Calcul.Glissements;
using Mse.Donnees;
using Mse.Import;

namespace Mse.Application;

/// <summary>Écrit dans le dossier une proposition d'import validée par le chargé d'étude.</summary>
public static class AppliquerImport
{
    public const string OrigineImport = "import";

    /// <summary>
    /// Les glissements d'un import précédent sont remplacés ; ceux saisis à la main restent. Pour le budget, voté,
    /// actuel, exécution et demande lus sont mis à jour (un montant non lu laisse la valeur en place) ; ajustement et observation saisis restent.
    /// </summary>
    public static void Appliquer(DossierEpn d, IEnumerable<AgentGlissement> glissementsValides, IEnumerable<BudgetLu> budgetValide)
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
            if (s.BudgetVote is { } vote) b.BudgetVote = vote;
            if (s.BudgetActuel is { } actuel) b.BudgetActuel = actuel;
            if (s.Execution is { } execution) b.Execution = execution;
            if (s.DemandeEpn is { } demande) b.DemandeEpn = demande;
        }
    }
}
