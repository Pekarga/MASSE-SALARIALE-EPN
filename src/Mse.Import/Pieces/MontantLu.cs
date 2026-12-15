using Mse.Calcul.Comptes;

namespace Mse.Import.Pieces;

public sealed record MontantLu(string Compte, ValeurLue<decimal> Montant);

/// <summary>Ramène un compte lu (6 ou 8 chiffres) au code de la fiche budget.</summary>
public static class ComptesLus
{
    /// <param name="contractuel">Ligne du bloc « personnel non permanent » : préfixe « C- ».</param>
    /// <returns>Code de la fiche, ou null si le compte n'y figure pas.</returns>
    public static string? VersFiche(string brut, bool contractuel = false)
    {
        var chiffres = new string(brut.Where(char.IsAsciiDigit).ToArray());
        if (chiffres.Length == 8 && chiffres.EndsWith("00")) chiffres = chiffres[..6];
        if (chiffres.Length != 6) return null;
        string[] essais = contractuel
            ? ["C-" + chiffres]
            : [chiffres, Ventilation.ComptePermanent(chiffres), "C-" + chiffres];
        return essais.FirstOrDefault(c => PlanComptes.Trouver(c) is { EstSousTotal: false });
    }
}
