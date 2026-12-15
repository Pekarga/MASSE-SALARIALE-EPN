using Mse.Calcul.Comptes;

namespace Mse.Calcul.Fiche;

public static class CalculFiche
{
    /// <summary>
    /// Résultat = budget actuel − sorties + entrées ; Projet = résultat + ajustement ; Écart = projet − demande de l'EPN.
    /// Les sous-totaux additionnent leurs composants colonne par colonne.
    /// </summary>
    /// <exception cref="ArgumentException">Un montant porte sur un compte absent de la fiche.</exception>
    public static IReadOnlyList<LigneFicheCalculee> Calculer(
        IEnumerable<SaisieBudget> budget,
        IReadOnlyDictionary<string, MontantCompte> sorties,
        IReadOnlyDictionary<string, MontantCompte> entrees)
    {
        var saisies = budget.ToDictionary(b => b.Compte);
        var inconnus = saisies.Keys.Concat(sorties.Keys).Concat(entrees.Keys)
            .Where(c => PlanComptes.Trouver(c) is not { EstSousTotal: false }).Distinct().ToList();
        if (inconnus.Count > 0)
            throw new ArgumentException($"Compte(s) absent(s) de la fiche : {string.Join(", ", inconnus)}");

        var calculees = new Dictionary<string, LigneFicheCalculee>();
        LigneFicheCalculee Ligne(LigneFiche l)
        {
            if (calculees.TryGetValue(l.Code, out var deja)) return deja;
            LigneFicheCalculee r;
            if (!l.EstSousTotal)
            {
                var s = saisies.GetValueOrDefault(l.Code);
                decimal so = sorties.GetValueOrDefault(l.Code)?.Total ?? 0m;
                decimal en = entrees.GetValueOrDefault(l.Code)?.Total ?? 0m;
                decimal actuel = s?.BudgetActuel ?? 0m, ajust = s?.Ajustement ?? 0m, demande = s?.DemandeEpn ?? 0m;
                decimal resultat = actuel - so + en, projet = resultat + ajust;
                r = new(l.Code, l.Libelle, false, s?.BudgetVote ?? 0m, actuel, s?.Execution ?? 0m,
                        so, en, resultat, ajust, projet, demande, projet - demande, s?.Observation);
            }
            else
            {
                var c = l.Composants.Select(code => Ligne(PlanComptes.Trouver(code)!)).ToList();
                r = new(l.Code, l.Libelle, true, c.Sum(x => x.BudgetVote), c.Sum(x => x.BudgetActuel),
                        c.Sum(x => x.Execution), c.Sum(x => x.Sorties), c.Sum(x => x.Entrees), c.Sum(x => x.Resultat),
                        c.Sum(x => x.Ajustement), c.Sum(x => x.Projet), c.Sum(x => x.DemandeEpn), c.Sum(x => x.Ecart), null);
            }
            return calculees[l.Code] = r;
        }
        return PlanComptes.Fiche.Select(Ligne).ToList();
    }
}
