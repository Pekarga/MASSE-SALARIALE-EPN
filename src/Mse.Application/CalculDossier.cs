using Mse.Calcul;
using Mse.Calcul.Comptes;
using Mse.Calcul.Fiche;
using Mse.Calcul.Glissements;
using Mse.Calcul.Primes;
using Mse.Calcul.Sorties;
using Mse.Donnees;

namespace Mse.Application;

public sealed record ResultatDossier(
    IReadOnlyList<(GlissementSaisi Saisie, ResultatGlissement Resultat)> Glissements,
    IReadOnlyList<(SortieSaisie Saisie, ResultatSortie Resultat)> Sorties,
    IReadOnlyList<(PrimeSaisie Saisie, ResultatPrime Resultat)> Primes,
    IReadOnlyDictionary<string, MontantCompte> SortiesParCompte,
    IReadOnlyDictionary<string, MontantCompte> EntreesParCompte,
    IReadOnlyList<LigneFicheCalculee> Fiche,
    IReadOnlyList<string> Erreurs);

/// <summary>
/// Calcule tout un dossier : chaque ligne, le récap par compte et la fiche budget.
/// Entrées = glissements + primes en hausse ; sorties = retraites, décès + primes en baisse (montants rendus positifs).
/// Une ligne incalculable est écartée et nommée dans Erreurs : le reste du dossier se calcule quand même.
/// </summary>
public static class CalculDossier
{
    public static ResultatDossier Calculer(DossierEpn d, ParametresExercice p)
    {
        var erreurs = new List<string>();
        var entrees = new List<MontantCompte>();
        var sorties = new List<MontantCompte>();

        var glissements = new List<(GlissementSaisi, ResultatGlissement)>();
        int rang = 0;
        foreach (var g in d.Glissements)
        {
            rang++;
            var manque = new List<string>();
            if (g.AncienIndice <= 0) manque.Add("ancien indice");
            if (g.NouvelIndice <= 0) manque.Add("nouvel indice");
            if (g.DateEffet is null) manque.Add("date d'effet");
            var quiG = Qui("Glissement", "Glissements (onglet 3)", rang, g.Matricule, g.Nom);
            if (manque.Count > 0)
            {
                erreurs.Add($"{quiG} : non calculé, {string.Join(", ", manque)} manquant(s). Complétez ou supprimez la ligne.");
                continue;
            }
            if (Essayer(erreurs, quiG, () =>
                {
                    var a = g.VersCalcul();
                    var r = CalculGlissement.Calculer(a, p);
                    entrees.AddRange(Ventilation.Glissement(a, r));
                    return r;
                }) is { } res) glissements.Add((g, res));
        }

        var sortants = new List<(SortieSaisie, ResultatSortie)>();
        int rangS = 0;
        foreach (var s in d.Sorties)
            if (Essayer(erreurs, Qui("Sortie", "Retraites et décès (onglet 4)", ++rangS, s.Matricule, s.Nom), () =>
                {
                    var a = s.VersCalcul();
                    var r = CalculSortie.Calculer(a, p);
                    sorties.AddRange(Ventilation.Sortie(a, r));
                    return r;
                }) is { } res) sortants.Add((s, res));

        var primes = new List<(PrimeSaisie, ResultatPrime)>();
        int rangP = 0;
        foreach (var pr in d.Primes)
            if (Essayer(erreurs, Qui("Prime", "Autres primes (onglet 5)", ++rangP, pr.Matricule, pr.Nom), () =>
                {
                    var l = pr.VersCalcul();
                    var r = CalculPrime.Calculer(l, p);
                    var montants = Ventilation.Prime(l, r);
                    if (r.Total >= 0) entrees.AddRange(montants);
                    else sorties.AddRange(montants.Select(m => new MontantCompte(m.Compte, -m.Rappel, -m.Encours)));
                    return r;
                }) is { } res) primes.Add((pr, res));

        var parSortie = Ventilation.Cumuler(sorties);
        var parEntree = Ventilation.Cumuler(entrees);

        var budget = new List<SaisieBudget>();
        foreach (var b in d.Budget)
        {
            if (PlanComptes.Trouver(b.Compte) is not { EstSousTotal: false }) { erreurs.Add($"Budget : compte {b.Compte} absent de la fiche, ignoré"); continue; }
            if (budget.Any(x => x.Compte == b.Compte)) { erreurs.Add($"Budget : compte {b.Compte} saisi deux fois, seule la première ligne compte"); continue; }
            budget.Add(b.VersCalcul());
        }
        var sortiesConnues = Connus(parSortie, erreurs);
        var entreesConnues = Connus(parEntree, erreurs);
        var fiche = CalculFiche.Calculer(budget, sortiesConnues, entreesConnues);
        return new(glissements, sortants, primes, sortiesConnues, entreesConnues, fiche, erreurs);
    }

    static string Qui(string matricule, string nom) => string.IsNullOrWhiteSpace(matricule) ? nom : $"{matricule} ({nom})";

    /// <summary>Nomme une ligne ; une ligne sans matricule ni nom est désignée par son onglet et son rang.</summary>
    static string Qui(string quoi, string onglet, int rang, string matricule, string nom) =>
        string.IsNullOrWhiteSpace(matricule) && string.IsNullOrWhiteSpace(nom)
            ? $"{onglet}, ligne {rang} sans matricule ni nom"
            : $"{quoi} {Qui(matricule, nom)}";

    static T? Essayer<T>(List<string> erreurs, string quoi, Func<T> calcul) where T : class
    {
        try { return calcul(); }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException or OverflowException)
        {
            erreurs.Add($"{quoi} non calculé : {e.Message}");
            return null;
        }
    }

    static IReadOnlyDictionary<string, MontantCompte> Connus(IReadOnlyDictionary<string, MontantCompte> m, List<string> erreurs)
    {
        foreach (var c in m.Keys.Where(c => PlanComptes.Trouver(c) is not { EstSousTotal: false }))
            erreurs.Add(c.Length == 0 ? "Compte non renseigné sur une ligne : montant non reporté" : $"Compte {c} absent de la fiche : montant non reporté");
        return m.Where(kv => PlanComptes.Trouver(kv.Key) is { EstSousTotal: false }).ToDictionary();
    }
}
