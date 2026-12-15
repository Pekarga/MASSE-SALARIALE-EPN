using System.Text.RegularExpressions;
using Mse.Import.Ocr;
using Mse.Import.Texte;

namespace Mse.Import.Pieces;

public sealed record ProjetBudgetLu(
    IReadOnlyList<MontantLu> BudgetVote,
    IReadOnlyList<MontantLu> BudgetActuel,
    IReadOnlyList<MontantLu> Demande,
    IReadOnlyList<string> Anomalies);

/// <summary>
/// « Projet de masse salariale N+1 — tableau récapitulatif » de l'EPN. Colonnes : a Dotation N, b Exécution, c Estimation,
/// d Sortie, e Entrée, f Dotation après mutations, g Demande N+1 de l'EPN. On lit a (budget voté = budget actuel, le
/// tableau n'en donne qu'un) et g. Les sous-totaux imprimés sont recomparés aux lignes.
/// </summary>
public static partial class LecteurProjetBudget
{
    [GeneratedRegex(@"^\d{8}$")] private static partial Regex CodeHuit();

    public static ProjetBudgetLu Lire(PageLue page)
    {
        int n = page.Numero;
        var anomalies = new List<string>();
        var mots = Redressement.Redresser(page.Mots);
        var lignes = Lignes.Regrouper(mots);
        float largeur = mots.Count == 0 ? 1 : mots.Max(m => m.X + m.Largeur);

        // Bornes de colonnes : « Exécution » ouvre la colonne b, « Demande » la colonne g ; à défaut, proportions de la page.
        int xExec = mots.Where(m => Classement.Normaliser(m.Texte).StartsWith("EXECUTION")).Select(m => m.X).DefaultIfEmpty((int)(largeur * 0.4)).Min();
        int xDemande = mots.Where(m => Classement.Normaliser(m.Texte) == "DEMANDE").Select(m => m.X).DefaultIfEmpty((int)(largeur * 0.88)).Max();

        // Une rangée commence à une ligne « code à 8 chiffres » ou « Sous-Total » ; les montants, centrés dans des cellules
        // hautes, tombent sur les lignes suivantes : chaque ligne appartient à la dernière rangée ouverte au-dessus d'elle.
        var rangees = new List<(LigneMots Tete, List<LigneMots> Lignes)>();
        foreach (var l in lignes)
        {
            var t = Classement.Normaliser(l.Texte);
            bool tete = CodeHuit().IsMatch(l.Mots[0].Texte.Trim('|', '[', ']')) || t.StartsWith("SOUS-TOTAL") || t.StartsWith("SOUS TOTAL");
            if (tete) rangees.Add((l, [l]));
            else if (rangees.Count > 0) rangees[^1].Lignes.Add(l);
            if (t.Contains("NON PERMANENT") || t.StartsWith("PERSONNEL CONTRACTUEL")) rangees.Add((l, [])); // rupture de section
        }

        var dotations = new List<MontantLu>();
        var demandes = new List<MontantLu>();
        var bloc = new List<(decimal? Dot, decimal? Dem)>();
        bool contractuel = false;
        double xDot = largeur * 0.3;

        foreach (var (tete, contenu) in rangees)
        {
            var t = Classement.Normaliser(tete.Texte);
            if (contenu.Count == 0) { contractuel = true; continue; }
            var dot = Cellule(contenu, xDot, xExec - 10);
            var dem = Cellule(contenu, xDemande - 30, largeur + 1);
            if (t.StartsWith("SOUS"))
            {
                Verifier(anomalies, string.Join(' ', tete.Mots.Take(4).Select(m => m.Texte)), bloc, dot, dem);
                bloc.Clear();
                continue;
            }
            var premier = tete.Mots[0].Texte.Trim('|', '[', ']');
            var compte = ComptesLus.VersFiche(premier, contractuel);
            if (compte is null) { anomalies.Add($"Compte {premier} absent de la fiche budget"); continue; }
            bloc.Add((Ajouter(dotations, anomalies, compte, dot, n, "dotation"), Ajouter(demandes, anomalies, compte, dem, n, "demande")));
        }
        return new(dotations, dotations, demandes, anomalies);
    }

    /// <summary>Une seule valeur lue dans la colonne sur l'ensemble des lignes de la rangée ; plusieurs ou du texte : illisible.</summary>
    static Cellule Cellule(List<LigneMots> lignes, double xMin, double xMax)
    {
        var cellules = lignes.Select(l => Colonnes.Montant(l, xMin, xMax)).Where(c => c.Etat != EtatCellule.Vide).ToList();
        var lues = cellules.Where(c => c.Etat == EtatCellule.Lue).ToList();
        if (lues.Count == 1) return lues[0];
        return cellules.Count == 0 ? default : new Cellule(EtatCellule.Illisible, 0, 0);
    }

    static decimal? Ajouter(List<MontantLu> liste, List<string> anomalies, string compte, Cellule c, int page, string quoi)
    {
        switch (c.Etat)
        {
            case EtatCellule.Lue:
                liste.Add(new(compte, new ValeurLue<decimal>(c.Valeur, page, c.Confiance, null)));
                return c.Valeur;
            case EtatCellule.Illisible:
                anomalies.Add($"{compte} : {quoi} illisible (page {page})");
                return null;
            default:
                anomalies.Add($"{compte} : {quoi} absente (page {page}), à vérifier");
                return null;
        }
    }

    static void Verifier(List<string> anomalies, string libelle, List<(decimal? Dot, decimal? Dem)> bloc, Cellule dot, Cellule dem)
    {
        if (bloc.Count == 0) return;
        Comparer(anomalies, libelle, "dotation", bloc.Select(b => b.Dot).ToList(), dot);
        Comparer(anomalies, libelle, "demande", bloc.Select(b => b.Dem).ToList(), dem);
    }

    static void Comparer(List<string> anomalies, string libelle, string quoi, List<decimal?> valeurs, Cellule imprime)
    {
        if (imprime.Etat != EtatCellule.Lue || valeurs.Any(v => v is null)) return; // déjà signalé ligne à ligne
        var somme = valeurs.Sum(v => v!.Value);
        if (somme != imprime.Valeur) anomalies.Add($"{libelle} ({quoi}) : {imprime.Valeur:N0} imprimé, {somme:N0} lu ligne à ligne");
    }
}
