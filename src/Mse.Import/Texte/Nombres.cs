using System.Text.RegularExpressions;
using Mse.Import.Ocr;

namespace Mse.Import.Texte;

public static partial class Nombres
{
    [GeneratedRegex(@"^-?\d{1,3}([ .,]\d{3})*$|^-?\d+$")]
    private static partial Regex FormeMontant();

    /// <summary>Montant entier en francs (« 1 238 487 », « 322.170 ») ; null si un caractère douteux apparaît.</summary>
    public static decimal? Montant(string texte)
    {
        var t = texte.Trim();
        if (!FormeMontant().IsMatch(t)) return null;
        var chiffres = t.Replace(" ", "").Replace(".", "").Replace(",", "");
        return decimal.TryParse(chiffres, out var v) ? v : null;
    }

    /// <summary>
    /// Montants d'une ligne : un mot numérique suivi de groupes de 3 chiffres proches (écart &lt; 0,8 × hauteur)
    /// forme un seul montant. Les mots non numériques séparent les montants.
    /// </summary>
    public static IReadOnlyList<(decimal Valeur, int X)> MontantsDe(LigneMots ligne) =>
        MontantsDetailles(ligne).Select(m => (m.Valeur, m.X)).ToList();

    /// <summary>Comme <see cref="MontantsDe"/>, avec les mots qui composent chaque montant.</summary>
    public static IReadOnlyList<(decimal Valeur, int X, IReadOnlyList<MotLu> Mots)> MontantsDetailles(LigneMots ligne)
    {
        var res = new List<(decimal, int, IReadOnlyList<MotLu>)>();
        var mots = ligne.Mots;
        int i = 0;
        while (i < mots.Count)
        {
            if (Montant(mots[i].Texte) is null) { i++; continue; }
            int debut = i;
            string texte = mots[i].Texte;
            while (i + 1 < mots.Count
                   && mots[i + 1].Texte.Length == 3 && mots[i + 1].Texte.All(char.IsAsciiDigit)
                   && mots[i + 1].X - (mots[i].X + mots[i].Largeur) < 0.8 * mots[i].Hauteur)
            {
                texte += " " + mots[++i].Texte;
            }
            // « 1238 487 » : un premier groupe de 4 chiffres collés par l'OCR reste un seul montant.
            var valeur = Montant(texte) ?? Montant(texte.Replace(" ", ""));
            if (valeur is not null) res.Add((valeur.Value, mots[debut].X, mots.Skip(debut).Take(i - debut + 1).ToList()));
            i++;
        }
        return res;
    }
}
