using Mse.Calcul.Sorties;

namespace Mse.Calcul.Tests;

public class SortieTests
{
    static readonly ParametresExercice P = ParametresExercice.Exercice2027;

    static AgentSortant Agent(MotifSortie motif) => new("284351E", "TETCHY", "Documentaliste", "A4", motif, 12m,
        300000m, 30000m, 400000m, new Dictionary<string, decimal> { ["663100"] = 50000m });

    [Theory]
    [InlineData(MotifSortie.Retraite)]
    [InlineData(MotifSortie.Deces)]
    public void Sortie_sur_12_mois(MotifSortie motif)
    {
        var r = CalculSortie.Calculer(Agent(motif), P);
        Assert.Equal(3030120m, r.SoldeNet);
        Assert.Equal(499500m, r.ResidenceNette);
        Assert.Equal(600120m, r.CgraePatronal);
        Assert.Equal(49680m, r.Is);
        Assert.Equal(16560m, r.Ta);
        Assert.Equal(49680m, r.Tfpc);
        Assert.Equal(299880m, r.CgraeSalarie);
        Assert.Equal(310500m, r.ImpotSalarie);
        Assert.Equal(4856040m, r.TotalSalaire);
        Assert.Equal(600000m, r.Primes["663100"]);
        Assert.Equal(5456040m, r.Total);
    }

    [Fact]
    public void Sortie_brut_nul_ratio_zero()
    {
        var r = CalculSortie.Calculer(Agent(MotifSortie.Retraite) with { BrutImposable = 0m }, P);
        Assert.Equal(0m, r.ImpotSalarie);
    }
}
