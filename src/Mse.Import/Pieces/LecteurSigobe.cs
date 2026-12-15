using System.Globalization;
using System.Text.RegularExpressions;
using Mse.Import.Ocr;
using Mse.Import.Texte;

namespace Mse.Import.Pieces;

public sealed record SigobeLu(IReadOnlyList<MontantLu> Execution, DateOnly? DateComptable, IReadOnlyList<string> Anomalies);

/// <summary>
/// « Situation d'exécution Annexe EPN » (SIGOBE) : seule la partie « 1 Personnel » est lue, colonne « EngVisecf »
/// (engagements visés par le contrôleur financier).
/// </summary>
public static partial class LecteurSigobe
{
    [GeneratedRegex(@"^\d{6}$")] private static partial Regex CodeSix();
    [GeneratedRegex(@"COMPTABLE\s*:?\s*(\d{2}/\d{2}/\d{4})")] private static partial Regex DateComptable();

    public static SigobeLu Lire(PageLue page)
    {
        int n = page.Numero;
        var anomalies = new List<string>();
        var lignes = Lignes.Regrouper(Redressement.Redresser(page.Mots));

        DateOnly? date = null;
        foreach (var l in lignes)
            if (DateComptable().Match(Classement.Normaliser(l.Texte)) is { Success: true } m
                && DateOnly.TryParseExact(m.Groups[1].Value, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            { date = d; break; }
        if (date is null) anomalies.Add("Date comptable illisible");

        var entete = lignes.FirstOrDefault(l => l.Mots.Any(m => Classement.Normaliser(m.Texte).StartsWith("ENGVISE")));
        if (entete is null) return new([], date, [.. anomalies, "Colonne « EngVisecf » introuvable"]);
        var col = entete.Mots.First(m => Classement.Normaliser(m.Texte).StartsWith("ENGVISE"));
        int xFin = entete.Mots.Where(m => m.X > col.X + col.Largeur).Select(m => m.X).DefaultIfEmpty(col.X + 2 * col.Largeur).Min();

        var execution = new List<MontantLu>();
        bool personnel = false, personnelVu = false;
        int lignesPersonnel = 0;
        foreach (var l in lignes)
        {
            var t = Classement.Normaliser(l.Texte);
            var premier = l.Mots[0].Texte.Trim('|', '[', ']');
            if (Regex.IsMatch(t, @"^\d\s+PERSONNEL\b")) { personnel = personnelVu = true; continue; }
            if (Regex.IsMatch(t, @"^\d\s+[A-Z]")) personnel = false; // « 2 Biens et services », etc.
            if (!personnel || !CodeSix().IsMatch(premier)) continue;

            lignesPersonnel++;
            var compte = ComptesLus.VersFiche(premier);
            if (compte is null) { anomalies.Add($"Compte SIGOBE {premier} absent de la fiche budget"); continue; }
            var c = Colonnes.Montant(l, col.X - 40, xFin - 10);
            if (c.Etat == EtatCellule.Lue) execution.Add(new(compte, new ValeurLue<decimal>(c.Valeur, n, c.Confiance, null)));
            else anomalies.Add($"{premier} : exécution {(c.Etat == EtatCellule.Illisible ? "illisible" : "absente")} (page {n})");
        }
        if (!personnelVu) anomalies.Add($"Section « 1 Personnel » introuvable (page {n}) : exécution non lue");
        else if (lignesPersonnel == 0) anomalies.Add($"Section « 1 Personnel » sans compte lisible (page {n})");
        return new(execution, date, anomalies);
    }
}
