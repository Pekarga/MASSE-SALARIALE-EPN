using System.Text.RegularExpressions;
using Mse.Import.Ocr;
using Mse.Import.Texte;

namespace Mse.Import.Pieces;

public sealed record BulletinLu(
    int Page,
    ValeurLue<string> Matricule,
    ValeurLue<string> Nom,
    ValeurLue<string> Categorie,
    ValeurLue<int> Indice,
    ValeurLue<decimal> SoldeBase,
    ValeurLue<decimal> Its,
    ValeurLue<decimal> BrutImposable,
    IReadOnlyDictionary<string, decimal> PrimesParCompte,
    IReadOnlyList<string> Anomalies);

public static partial class LecteurBulletin
{
    [GeneratedRegex(@"CATEGORIE\s*:?\s*([A-D]\d?)\b")] private static partial Regex Categorie();
    [GeneratedRegex(@"INDICE\s*:?\s*(\d{3,4})\b")] private static partial Regex Indice();
    [GeneratedRegex(@"\b(MLLE|MME|MR|M\.)\s+(.+)$")] private static partial Regex Civilite();
    [GeneratedRegex(@"^\W*(\d{3})\b")] private static partial Regex CodePoste();
    [GeneratedRegex(@"BRUT IMPOSABLE\s*:?\s*([^|:]+)")] private static partial Regex BrutImposable();

    public static BulletinLu Lire(PageLue page)
    {
        int n = page.Numero;
        var lignes = Lignes.Regrouper(page.Mots).Select(l => (Ligne: l, Texte: Classement.Normaliser(l.Texte))).ToList();
        var anomalies = new List<string>();

        ValeurLue<T> Chercher<T>(string quoi, Func<string, T?> lire)
        {
            foreach (var (l, t) in lignes)
                if (lire(t) is { } v) return new ValeurLue<T>(v, n, l.Mots.Average(m => m.Confiance), null);
            anomalies.Add($"{quoi} illisible");
            return ValeurLue<T>.Absente(n, $"{quoi} illisible");
        }

        var matricule = Chercher("Matricule", t => t.Contains("MATRICULE") ? Matricules.Normaliser(t) : null);
        var nom = Chercher("Nom", t => t.Contains("AFFECTATION") && Civilite().Match(t) is { Success: true } m
            ? Regex.Replace(m.Groups[2].Value, @"[^A-Z\- ]", "").Trim() : null);
        var categorie = Chercher("Catégorie", t => Categorie().Match(t) is { Success: true } m ? m.Groups[1].Value : null);
        var indice = Chercher<int?>("Indice", t => Indice().Match(t) is { Success: true } m ? int.Parse(m.Groups[1].Value) : null);
        // Tout le texte jusqu'au séparateur : une lettre dans le nombre (« 37O465 ») le rend illisible au lieu de le tronquer.
        var brut = Chercher<decimal?>("Brut imposable", t => BrutImposable().Match(t) is { Success: true } m ? Nombres.Montant(m.Groups[1].Value.Trim().TrimEnd('.')) : null);

        ValeurLue<decimal> solde = ValeurLue<decimal>.Absente(n, "Solde de base illisible"), its = ValeurLue<decimal>.Absente(n, "ITS illisible");
        var primes = new Dictionary<string, decimal>();
        foreach (var (code, cellule) in MontantsParPoste(page))
        {
            bool connu = PostesBulletin.Comptes.ContainsKey(code) || PostesBulletin.Controle.Contains(code);
            if (!connu) { anomalies.Add($"Poste {code} non reconnu"); continue; }
            if (cellule.Etat != EtatCellule.Lue) { anomalies.Add($"Poste {code} : montant illisible"); continue; }
            decimal? montant = cellule.Valeur;
            var v = new ValeurLue<decimal>(montant.Value, n, cellule.Confiance, null);
            if (code == PostesBulletin.SoldeBase) solde = v;
            else if (code == PostesBulletin.Its) its = v;
            else if (PostesBulletin.Comptes.TryGetValue(code, out var compte)) primes[compte] = montant.Value;
        }
        if (solde.Anomalie is not null) anomalies.Add(solde.Anomalie);
        if (its.Anomalie is not null) anomalies.Add(its.Anomalie);

        return new BulletinLu(n, matricule!, nom!,
            categorie!, new ValeurLue<int>(indice.Valeur ?? 0, n, indice.Confiance, indice.Anomalie),
            solde, its, new ValeurLue<decimal>(brut.Valeur ?? 0, n, brut.Confiance, brut.Anomalie),
            primes, anomalies);
    }

    /// <summary>
    /// Associe chaque code poste (colonne de gauche) aux mots des colonnes Gains/Retenues qui lui appartiennent.
    /// La page est d'abord redressée (scan de biais), puis chaque mot va au code le plus proche verticalement. Les mots d'un même code sont lus ensemble : « 42 » + « 804 » = 42 804 ; deux montants ou du
    /// texte en plus = illisible.
    /// </summary>
    static IEnumerable<(string Code, Cellule Montant)> MontantsParPoste(PageLue page)
    {
        var mots = Redressement.Redresser(page.Mots);
        if (mots.Count == 0) yield break;
        float largeur = mots.Max(m => m.X + m.Largeur);
        var codes = mots.Where(m => m.X < largeur * 0.2f && Regex.IsMatch(m.Texte.Trim('|', '.'), @"^\d{3}$"))
                        .OrderBy(m => m.CentreY).ToList();
        int debut = codes.FindIndex(c => c.Texte.Trim('|', '.') == PostesBulletin.SoldeBase);
        if (debut < 0) yield break;
        var bloc = new List<MotLu> { codes[debut] };
        for (int i = debut + 1; i < codes.Count && codes[i].CentreY - bloc[^1].CentreY < 3 * codes[i].Hauteur; i++) bloc.Add(codes[i]);

        // Colonnes Gains et Retenues : à droite de l'en-tête « Gains » (à défaut, au-delà de 55 % de la largeur).
        var gains = mots.FirstOrDefault(m => Classement.Normaliser(m.Texte) == "GAINS" && m.CentreY < bloc[0].CentreY);
        float minX = gains is not null ? gains.X - 40 : largeur * 0.55f;
        float ecart = (float)bloc.Average(c => c.Hauteur) * 0.5f;
        float bas = bloc[^1].CentreY + 2.5f * bloc[^1].Hauteur;
        static float Centre(MotLu m) => m.CentreY;
        var parCode = bloc.ToDictionary(c => c, _ => new List<MotLu>());
        foreach (var m in mots.Where(m => m.X >= minX && Centre(m) >= bloc[0].CentreY - ecart && Centre(m) <= bas))
        {
            var proprietaire = bloc.MinBy(c => Math.Abs(c.CentreY - Centre(m)))!;
            if (Math.Abs(proprietaire.CentreY - Centre(m)) <= 4 * ecart) parCode[proprietaire].Add(m);
        }
        foreach (var c in bloc)
        {
            var siens = parCode[c].OrderBy(m => m.X).ToList();
            var cellule = siens.Count == 0 ? default : Colonnes.Montant(new LigneMots(c.CentreY, siens), minX, largeur + 1);
            yield return (c.Texte.Trim('|', '.'), cellule);
        }
    }
}
