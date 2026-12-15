using System.Globalization;
using System.Text;
using Mse.Import.Ocr;
using Mse.Import.Texte;

namespace Mse.Import.Pieces;

public static class Classement
{
    public static TypePiece Classer(PageLue page)
    {
        string t = Normaliser(string.Join(' ', page.Mots.Select(m => m.Texte)));
        if (t.Contains("BULLETIN DE SOLDE")) return TypePiece.Bulletin;
        if (t.Contains("ETAT DES GLISSEMENTS")) return TypePiece.EtatGlissements;
        if (t.Contains("PROJET DE MASSE SALARIALE") && t.Contains("RECAPITULATIF")) return TypePiece.ProjetBudget;
        if (t.Contains("SITUATION D'EXECUTION") && t.Contains("EPN")) return TypePiece.EtatSigobe;
        bool acte = t.Contains("CERTIFICAT DE PRISE DE SERVICE") || t.Contains("ARRETE") || t.Contains("DECISION");
        if (acte && Matricules.Normaliser(t) is not null) return TypePiece.Acte;
        return TypePiece.Autre;
    }

    /// <summary>Majuscules sans accents, apostrophes typographiques ramenées à « ' ».</summary>
    public static string Normaliser(string texte)
    {
        var d = texte.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var c in d)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c is '’' or '‘' ? '\'' : c);
        return sb.ToString().ToUpperInvariant();
    }
}
