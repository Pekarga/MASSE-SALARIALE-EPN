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
    [GeneratedRegex(@"BRUT IMPOSABLE\s*:?\s*([\d .]+)")] private static partial Regex BrutImposable();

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
        var brut = Chercher<decimal?>("Brut imposable", t => BrutImposable().Match(t) is { Success: true } m ? Nombres.Montant(m.Groups[1].Value.Trim()) : null);

        ValeurLue<decimal> solde = ValeurLue<decimal>.Absente(n, "Solde de base illisible"), its = ValeurLue<decimal>.Absente(n, "ITS illisible");
        var primes = new Dictionary<string, decimal>();
        foreach (var (code, mot) in MontantsParPoste(page))
        {
            bool connu = PostesBulletin.Comptes.ContainsKey(code) || PostesBulletin.Controle.Contains(code);
            if (!connu) { anomalies.Add($"Poste {code} non reconnu"); continue; }
            var montant = mot is null ? null : Nombres.Montant(mot.Texte.Trim('|', '.', ',', ';', ')', '(', '!'));
            if (montant is null) { anomalies.Add($"Poste {code} : montant illisible"); continue; }
            var v = new ValeurLue<decimal>(montant.Value, n, mot!.Confiance, null);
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
    /// Associe chaque code poste (colonne de gauche) au montant le plus proche dans les colonnes Gains/Retenues.
    /// Le scan étant souvent de biais, un montant appartient au dernier code situé au-dessus de son centre
    /// (tolérance d'une demi-hauteur). Un code sans montant donne null (montant absent ou illisible).
    /// </summary>
    static IEnumerable<(string Code, MotLu? Montant)> MontantsParPoste(PageLue page)
    {
        var mots = page.Mots;
        if (mots.Count == 0) yield break;
        float largeur = mots.Max(m => m.X + m.Largeur);
        var codes = mots.Where(m => m.X < largeur * 0.2f && Regex.IsMatch(m.Texte.Trim('|', '.'), @"^\d{3}$"))
                        .OrderBy(m => m.CentreY).ToList();
        // On ne garde que le bloc de codes contigus qui commence au solde de base.
        int debut = codes.FindIndex(c => c.Texte.Trim('|', '.') == PostesBulletin.SoldeBase);
        if (debut < 0) yield break;
        var bloc = new List<MotLu> { codes[debut] };
        for (int i = debut + 1; i < codes.Count && codes[i].CentreY - bloc[^1].CentreY < 3 * codes[i].Hauteur; i++) bloc.Add(codes[i]);

        float minX = bloc.Min(c => c.X) + largeur * 0.4f, ecart = (float)bloc.Average(c => c.Hauteur) * 0.5f;
        float bas = bloc[^1].CentreY + 2.5f * bloc[^1].Hauteur;
        var montants = mots.Where(m => m.X > minX && m.CentreY >= bloc[0].CentreY - ecart && m.CentreY <= bas && m.Texte.Any(char.IsDigit)).ToList();

        // Une boîte OCR anormalement haute (« 42.804. » sur deux lignes) fausserait son centre : on prend le haut + une demi-ligne.
        float Centre(MotLu m) => m.Y + Math.Min(m.Hauteur, 2 * ecart) / 2;
        var parCode = bloc.ToDictionary(c => c, _ => (MotLu?)null);
        foreach (var m in montants)
        {
            var proprietaire = bloc.LastOrDefault(c => c.CentreY <= Centre(m) + ecart);
            if (proprietaire is null) continue;
            if (parCode[proprietaire] is not { } actuel || Math.Abs(Centre(actuel) - proprietaire.CentreY) > Math.Abs(Centre(m) - proprietaire.CentreY))
                parCode[proprietaire] = m;
        }
        foreach (var c in bloc) yield return (c.Texte.Trim('|', '.'), parCode[c]);
    }
}
