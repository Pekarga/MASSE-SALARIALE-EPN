namespace Mse.Calcul.Primes;

/// <summary>Rythme de paiement d'une prime dans les tableaux « AUTRES AVANTAGES ».</summary>
/// <param name="MoisParPeriodeRappel">Diviseur des mois de rappel (colonne I) : 3 si la prime est trimestrielle, sinon 1.</param>
/// <param name="PeriodesEncours">Colonne K : périodes payées sur un exercice complet.</param>
public sealed record Periodicite(decimal MoisParPeriodeRappel, decimal PeriodesEncours)
{
    /// <summary>Tableaux 1 à 7 : primes de recherche, académique et d'encadrement.</summary>
    public static Periodicite Trimestrielle { get; } = new(3m, 4m);
    /// <summary>Tableaux 8 et suivants : indemnités et primes mensuelles.</summary>
    public static Periodicite Mensuelle { get; } = new(1m, 12m);
    /// <summary>Tableau 18 : rappel compté en mois, encours en 4 trimestres.</summary>
    public static Periodicite Interessement { get; } = new(1m, 4m);

    public static Periodicite Du(string compte) => compte switch
    {
        "663910" or "663920" or "663930" => Trimestrielle,
        "665950" => Interessement,
        _ => Mensuelle,
    };
}

public static class CalculPrime
{
    public static ResultatPrime Calculer(LignePrime l, ParametresExercice p)
    {
        var per = Periodicite.Du(l.Compte);
        decimal ecart = l.NouveauMontant - l.AncienMontant;                                     // G
        if (l.DateEffet is { } d && d > p.FinExercicePrecedent)
        {
            // Effet dans l'exercice : le classeur affiche #NOMBRE! ; on compte seulement les mois restants.
            decimal periodes = Excel.MoisDus(d, p.FinExercice) * per.PeriodesEncours / 12m;
            return new ResultatPrime(0m, 0m, Excel.Round(periodes * ecart));
        }
        decimal rappel = Excel.MoisDus(l.DateEffet, p.FinExercicePrecedent) / per.MoisParPeriodeRappel; // I
        return new ResultatPrime(
            TrimestresRappel: rappel,
            Rappel: Excel.Round(rappel * ecart),                                                // J
            Encours: ecart * per.PeriodesEncours);                                              // L
    }
}
