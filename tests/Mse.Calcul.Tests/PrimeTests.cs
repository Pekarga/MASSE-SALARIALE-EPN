using Mse.Calcul.Primes;

namespace Mse.Calcul.Tests;

public class PrimeTests
{
    static readonly ParametresExercice P = ParametresExercice.Exercice2027;

    [Fact]
    public void Prime_effet_1er_juillet_2026()
    {
        var r = CalculPrime.Calculer(new("251272M", "YOMAN", "663910", 100000m, 150000m, new(2026, 7, 1)), P);
        Assert.Equal(2m, r.TrimestresRappel);
        Assert.Equal(100000m, r.Rappel);
        Assert.Equal(200000m, r.Encours);
    }

    [Fact]
    public void Prime_sans_date_pas_de_rappel()
    {
        var r = CalculPrime.Calculer(new("1", "X", "663910", 0m, 30000m, null), P);
        Assert.Equal(0m, r.Rappel);
        Assert.Equal(120000m, r.Encours);
    }
}
