using System.Text.RegularExpressions;
using Mse.Import.Ocr;
using Mse.Import.Texte;

namespace Mse.Import.Pieces;

public sealed record LigneEtatGlissement(
    ValeurLue<string> Matricule, string Nom,
    string CategorieAncienne, string CategorieNouvelle,
    decimal? SoldeBaseAncien, decimal? SoldeBaseNouveau);

public sealed record EtatGlissementsLu(int Page, IReadOnlyList<LigneEtatGlissement> Lignes, IReadOnlyList<string> Anomalies);

/// <summary>
/// État des glissements catégoriels de l'EPN : bloc « ancien indice » puis bloc « NOUVEAU INDICE », mêmes colonnes.
/// Sert au contrôle : le calcul part des bulletins et des actes.
/// </summary>
public static partial class LecteurEtatGlissements
{
    [GeneratedRegex(@"^[A-D]\d?$")] private static partial Regex FormeCategorie();
    [GeneratedRegex(@"^S.?T[O0]TAL")] private static partial Regex SousTotal();

    sealed record Brute(ValeurLue<string> Matricule, string Nom, string Categorie, decimal? Solde);

    public static EtatGlissementsLu Lire(PageLue page)
    {
        int n = page.Numero;
        var anomalies = new List<string>();
        var lignes = Lignes.Regrouper(Redressement.Redresser(page.Mots));
        int iEntete = -1;
        for (int i = 0; i < lignes.Count && iEntete < 0; i++)
            if (Classement.Normaliser(lignes[i].Texte).Contains("MATRICULE")) iEntete = i;
        if (iEntete < 0) return new(n, [], ["En-tête de l'état des glissements introuvable"]);

        // Colonnes repérées sur l'en-tête : matricule, catégorie, puis le 2e « solde » (solde de base) jusqu'à « ind » (indemnité de résidence).
        var entete = lignes[iEntete].Mots.Select(m => (m.X, T: Classement.Normaliser(m.Texte))).ToList();
        int xMat = entete.First(e => e.T.Contains("MATRICULE")).X;
        int xCat = entete.FirstOrDefault(e => e.T.StartsWith("CATEG")).X;
        var soldes = entete.Where(e => e.T == "SOLDE").Select(e => e.X).ToList();
        if (xCat == 0 || soldes.Count < 2) return new(n, [], ["Colonnes de l'état des glissements introuvables"]);
        int xSolde = soldes[1];
        int xFinSolde = entete.Where(e => e.X > xSolde + 60 && e.T != "DE").Select(e => e.X).DefaultIfEmpty(xSolde + 200).Min();

        // Bloc 0 : ancien indice ; bloc 1 : nouvel indice (une page peut commencer directement au bloc 1).
        var blocs = new List<Brute>[] { [], [] };
        var sousTotaux = new decimal?[2];
        var sousTotalVu = new bool[2];
        int iBloc = 0;
        foreach (var l in lignes.Skip(iEntete + 1))
        {
            var t = Classement.Normaliser(l.Texte);
            if (t.Contains("NOUVEAU INDICE")) { iBloc = 1; continue; }
            var debut = Classement.Normaliser(l.Mots[0].Texte);
            var solde = Colonnes.Montant(l, xSolde - 40, xFinSolde - 10);
            if (SousTotal().IsMatch(debut) || l.Mots.Take(3).Any(m => SousTotal().IsMatch(Classement.Normaliser(m.Texte))))
            {
                sousTotaux[iBloc] = solde.Etat == EtatCellule.Lue ? solde.Valeur : null;
                sousTotalVu[iBloc] = true;
                continue;
            }
            var cat = l.Mots.FirstOrDefault(m => m.X >= xCat - 10 && m.X < soldes[0] - 10 && FormeCategorie().IsMatch(m.Texte.Trim('|', '[', ']')));
            var texteMat = string.Join(' ', l.Mots.Where(m => m.X >= xMat - 40 && m.X < xCat - 10).Select(m => m.Texte));
            var mat = Matricules.Normaliser(texteMat);
            if (cat is null)
            {
                // Une ligne d'agent (matricule ou solde lisible) sans catégorie lisible ne doit pas disparaître sans trace.
                if (mat is not null || solde.Etat == EtatCellule.Lue)
                    anomalies.Add($"Ligne « {l.Texte} » : catégorie illisible, ligne non reprise");
                continue;
            }
            var nom = string.Join(' ', l.Mots.Where(m => m.X < xMat - 40)
                .Select(m => Regex.Replace(Classement.Normaliser(m.Texte), @"[^A-Z\-]", "").Trim('-'))
                .Where(s => s.Length > 0));
            blocs[iBloc].Add(new(
                mat is null ? ValeurLue<string>.Absente(n, $"Matricule illisible (« {texteMat} »)") : new(mat, n, l.Mots.Average(m => m.Confiance), null),
                nom, cat.Texte.Trim('|', '[', ']'),
                solde.Etat == EtatCellule.Lue ? solde.Valeur : null));
        }

        var anciens = blocs[0];
        var nouveaux = blocs[1];
        for (int b = 0; b < 2; b++)
        {
            if (!sousTotalVu[b] || blocs[b].Count == 0) continue;
            var somme = blocs[b].Sum(x => x.Solde ?? 0);
            string bloc = b == 0 ? "ancien" : "nouveau";
            if (sousTotaux[b] is null) anomalies.Add($"Sous-total {bloc} illisible");
            else if (blocs[b].Any(x => x.Solde is null)) anomalies.Add($"Sous-total {bloc} non vérifiable : un solde de base est illisible");
            else if (somme != sousTotaux[b]) anomalies.Add($"Sous-total {bloc} : {sousTotaux[b]:N0} imprimé, {somme:N0} lu ligne à ligne");
        }

        var res = new List<LigneEtatGlissement>();
        var restants = nouveaux.ToList();
        foreach (var a in anciens)
        {
            var nv = restants.FirstOrDefault(x => a.Matricule.Valeur is not null && x.Matricule.Valeur == a.Matricule.Valeur)
                     ?? restants.FirstOrDefault(x => x.Nom == a.Nom);
            if (nv is null) { anomalies.Add($"{a.Nom} : absent du bloc « nouvel indice »"); }
            else
            {
                restants.Remove(nv);
                if (a.Matricule.Valeur is not null && nv.Matricule.Valeur is not null && a.Matricule.Valeur != nv.Matricule.Valeur)
                    anomalies.Add($"{a.Nom} : matricule lu {a.Matricule.Valeur} puis {nv.Matricule.Valeur}");
            }
            var matricule = a.Matricule.Valeur is null && nv?.Matricule.Valeur is not null ? nv.Matricule : a.Matricule;
            res.Add(new(matricule, a.Nom, a.Categorie, nv?.Categorie ?? "", a.Solde, nv?.Solde));
        }
        foreach (var r in restants) anomalies.Add($"{r.Nom} : absent du bloc « ancien indice »");
        return new(n, res, anomalies);
    }
}
