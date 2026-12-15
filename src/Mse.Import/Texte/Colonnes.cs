using Mse.Import.Ocr;

namespace Mse.Import.Texte;

public enum EtatCellule { Vide, Lue, Illisible }

public readonly record struct Cellule(EtatCellule Etat, decimal Valeur, float Confiance);

public static class Colonnes
{
    /// <summary>Montant de la ligne dont le premier mot commence dans [xMin, xMax[. Illisible si la zone contient du texte qui n'est pas un montant.</summary>
    public static Cellule Montant(LigneMots ligne, double xMin, double xMax)
    {
        var dans = ligne.Mots.Where(m => m.X >= xMin && m.X < xMax).ToList();
        var lus = Nombres.MontantsDe(ligne).Where(v => v.X >= xMin && v.X < xMax).ToList();
        if (lus.Count == 1) return new(EtatCellule.Lue, lus[0].Valeur, dans.Count == 0 ? 0 : dans.Average(m => m.Confiance));
        bool texte = dans.Any(m => m.Texte.Count(char.IsLetterOrDigit) >= 1);
        return new(texte || lus.Count > 1 ? EtatCellule.Illisible : EtatCellule.Vide, 0, 0);
    }
}
