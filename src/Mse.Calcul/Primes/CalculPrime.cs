namespace Mse.Calcul.Primes;

public static class CalculPrime
{
    /// <summary>Trimestres d'un exercice complet (colonne K du classeur).</summary>
    public const decimal TrimestresEncours = 4m;

    public static ResultatPrime Calculer(LignePrime l, ParametresExercice p)
    {
        decimal ecart = l.NouveauMontant - l.AncienMontant;                        // G
        decimal trimestres = Excel.MoisDus(l.DateEffet, p.FinExercicePrecedent) / 3m; // I
        return new ResultatPrime(
            TrimestresRappel: trimestres,
            Rappel: Excel.Round(trimestres * ecart),                               // J
            Encours: ecart * TrimestresEncours);                                   // L
    }
}
