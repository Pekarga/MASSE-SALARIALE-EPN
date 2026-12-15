using System.Text.RegularExpressions;

namespace Mse.Import.Texte;

public static partial class Dates
{
    static readonly string[] Mois = ["JANVIER", "FEVRIER", "MARS", "AVRIL", "MAI", "JUIN", "JUILLET", "AOUT", "SEPTEMBRE", "OCTOBRE", "NOVEMBRE", "DECEMBRE"];

    [GeneratedRegex(@"(\d{1,2})\s+(JANVIER|FEVRIER|MARS|AVRIL|MAI|JUIN|JUILLET|AOUT|SEPTEMBRE|OCTOBRE|NOVEMBRE|DECEMBRE)\s+(\d{4})")]
    private static partial Regex DateEnLettres();

    /// <summary>Première date « 06 SEPTEMBRE 2023 » dans un texte déjà normalisé (majuscules sans accents).</summary>
    public static DateOnly? EnLettres(string texte)
    {
        var m = DateEnLettres().Match(texte);
        if (!m.Success) return null;
        int jour = int.Parse(m.Groups[1].Value), mois = Array.IndexOf(Mois, m.Groups[2].Value) + 1, an = int.Parse(m.Groups[3].Value);
        return jour is >= 1 and <= 31 && an is >= 1950 and <= 2100 && jour <= DateTime.DaysInMonth(an, mois)
            ? new DateOnly(an, mois, jour) : null;
    }
}
