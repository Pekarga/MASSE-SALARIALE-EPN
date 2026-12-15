using Mse.Import.Ocr;

namespace Mse.Import.Texte;

public enum EtatCellule { Vide, Lue, Illisible }

public readonly record struct Cellule(EtatCellule Etat, decimal Valeur, float Confiance);

public static class Colonnes
{
    /// <summary>Montant de la ligne dont le premier mot commence dans [xMin, xMax[. Illisible si la zone contient du texte qui n'est pas un montant.</summary>
    public static Cellule Montant(LigneMots ligne, double xMin, double xMax)
    {
        // Bordures « | » et point final (« 42.804. ») retirés ; un mot réduit à de la ponctuation ne compte pas.
        var dans = ligne.Mots.Where(m => m.X >= xMin && m.X < xMax)
            .Select(m => m with { Texte = m.Texte.Trim('|', '[', ']', '!').TrimEnd('.', ',', ';') })
            .Where(m => m.Texte.Any(char.IsLetterOrDigit)).ToList();
        if (dans.Count == 0) return default;
        var lus = Nombres.MontantsDetailles(new LigneMots(ligne.Y, dans));
        // Un seul montant, et rien d'autre de lisible dans la cellule : sinon (« S 171 », « 5 17I ») le montant n'est que partiel.
        if (lus.Count == 1 && lus[0].Mots.Count == dans.Count)
            return new(EtatCellule.Lue, lus[0].Valeur, dans.Average(m => m.Confiance));
        return new(EtatCellule.Illisible, 0, 0);
    }
}
