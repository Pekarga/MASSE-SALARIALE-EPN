using System.Text.RegularExpressions;

namespace Mse.Import.Texte;

public static partial class Matricules
{
    // 6 chiffres (éventuellement « 3 + 3 » séparés), puis une lettre, sans chiffre collé derrière.
    [GeneratedRegex(@"(?<!\d)(\d{3})[\s:]*(\d{3})\s*([A-Z])(?![A-Za-z0-9])")]
    private static partial Regex Forme();

    /// <summary>Forme canonique « 251272M » ; null si aucun matricule lisible.</summary>
    public static string? Normaliser(string texte)
    {
        var m = Forme().Match(texte.ToUpperInvariant());
        return m.Success ? m.Groups[1].Value + m.Groups[2].Value + m.Groups[3].Value : null;
    }
}
