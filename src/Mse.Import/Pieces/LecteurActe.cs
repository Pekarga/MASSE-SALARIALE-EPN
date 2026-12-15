using System.Text.RegularExpressions;
using Mse.Import.Ocr;
using Mse.Import.Texte;

namespace Mse.Import.Pieces;

public sealed record ActeLu(int Page, IReadOnlyList<string> Matricules, ValeurLue<int?> NouvelIndice, ValeurLue<DateOnly?> DateEffet);

/// <summary>
/// Arrêtés, décisions et certificats de prise de service. Le nouvel indice est le dernier « INDICE n » du texte ;
/// la date d'effet est celle qui suit « A COMPTER DU » après ce dernier indice, sinon la date de prise de service.
/// Toujours à vérifier à l'écran : ces pièces sont du texte libre.
/// </summary>
public static partial class LecteurActe
{
    [GeneratedRegex(@"INDICE\s*:?\s*(\d{3,4})\b")] private static partial Regex Indice();
    [GeneratedRegex(@"(?<!\d)\d{3}\s*\d{3}\s*[A-Z](?![A-Z0-9])")] private static partial Regex Matricule();

    public static ActeLu Lire(PageLue page)
    {
        int n = page.Numero;
        string t = Classement.Normaliser(string.Join(' ', Lignes.Regrouper(page.Mots).Select(l => l.Texte)));
        float conf = page.Mots.Count == 0 ? 0 : page.Mots.Average(m => m.Confiance);

        var matricules = Matricule().Matches(t).Select(m => Texte.Matricules.Normaliser(m.Value)!).Distinct().ToList();

        var indices = Indice().Matches(t);
        ValeurLue<int?> indice = indices.Count == 0
            ? new(null, n, 0, null)
            : new(int.Parse(indices[^1].Groups[1].Value), n, conf, null);

        DateOnly? date = null;
        if (indices.Count > 0)
        {
            var apres = t[indices[^1].Index..];
            int k = apres.IndexOf("A COMPTER DU", StringComparison.Ordinal);
            if (k >= 0) date = Dates.EnLettres(apres[k..Math.Min(apres.Length, k + 40)]);
        }
        int ps = t.IndexOf("PRIS SERVICE LE", StringComparison.Ordinal);
        if (date is null && ps >= 0) date = Dates.EnLettres(t[ps..Math.Min(t.Length, ps + 45)]);
        var dateLue = date is null ? new ValeurLue<DateOnly?>(null, n, 0, "Date d'effet illisible") : new ValeurLue<DateOnly?>(date, n, conf, null);

        return new ActeLu(n, matricules, indice, dateLue);
    }
}
