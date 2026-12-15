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

public class PrimePeriodiciteTests
{
    static readonly ParametresExercice P = ParametresExercice.Exercice2027;

    [Fact]
    public void Indemnite_logement_mensuelle()
    {
        var r = CalculPrime.Calculer(new("1", "X", "663200", 0m, 50000m, new(2026, 7, 1)), P);
        Assert.Equal(300000m, r.Rappel);   // 6 mois × 50 000
        Assert.Equal(600000m, r.Encours);  // 12 × 50 000
    }

    [Fact]
    public void Prime_interessement_mois_en_rappel_trimestres_en_encours()
    {
        var r = CalculPrime.Calculer(new("1", "X", "665950", 0m, 50000m, new(2026, 7, 1)), P);
        Assert.Equal(300000m, r.Rappel);
        Assert.Equal(200000m, r.Encours);
    }

    [Fact]
    public void Prime_effet_dans_l_exercice_encours_au_prorata()
    {
        var r = CalculPrime.Calculer(new("1", "X", "663910", 100000m, 150000m, new(2027, 7, 1)), P);
        Assert.Equal(0m, r.Rappel);
        Assert.Equal(100000m, r.Encours);  // 6 mois = 2 trimestres × 50 000
        var m = CalculPrime.Calculer(new("1", "X", "663200", 0m, 50000m, new(2027, 10, 1)), P);
        Assert.Equal(150000m, m.Encours);  // 3 mois
    }

    [Fact]
    public void Prime_effet_apres_l_exercice_rien()
        => Assert.Equal(0m, CalculPrime.Calculer(new("1", "X", "663200", 0m, 50000m, new(2028, 1, 1)), P).Total);
}
