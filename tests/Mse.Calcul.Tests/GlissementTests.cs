using Mse.Calcul.Glissements;

namespace Mse.Calcul.Tests;

public class GlissementTests
{
    static readonly ParametresExercice P = ParametresExercice.Exercice2027;

    static AgentGlissement Agent(DateOnly? effet) =>
        new("251272M", "YOMAN", "Conseiller", "A3", effet, 1000, 1100, 40000m, 400000m);

    [Fact]
    public void Glissement_effet_1er_juillet_2026()
    {
        var r = CalculGlissement.Calculer(Agent(new(2026, 7, 1)), P);
        Assert.Equal(18m, r.Mois);
        Assert.Equal(343194m, r.Total.SoldeNet);
        Assert.Equal(56730m, r.Total.ResidenceNette);
        Assert.Equal(70051m, r.Total.CgraePatronal);
        Assert.Equal(5799m, r.Total.Is);
        Assert.Equal(1933m, r.Total.Ta);
        Assert.Equal(5799m, r.Total.Tfpc);
        Assert.Equal(35004m, r.Total.CgraeSalarie);
        Assert.Equal(48325m, r.Total.ImpotSalarie);
        Assert.Equal(566835m, r.Total.Total);
        Assert.Equal(114398m, r.Rappel.SoldeNet);
        Assert.Equal(188944m, r.Rappel.Total);
        Assert.Equal(r.Total.Total, r.Rappel.Total + r.Encours.Total);
    }

    [Fact]
    public void Glissement_effet_en_2027_rappel_nul()
    {
        var r = CalculGlissement.Calculer(Agent(new(2027, 3, 1)), P);
        Assert.True(r.Total.Total > 0);
        Assert.Equal(0m, r.Rappel.Total);
        Assert.Equal(r.Total.Total, r.Encours.Total);
    }

    [Fact]
    public void Glissement_sans_date_tout_a_zero()
    {
        var r = CalculGlissement.Calculer(Agent(null), P);
        Assert.Equal(0m, r.Mois);
        Assert.Equal(0m, r.Total.Total);
        Assert.Equal(0m, r.Rappel.Total + r.Encours.Total);
    }

    [Fact]
    public void Glissement_date_apres_exercice_tout_a_zero()
        => Assert.Equal(0m, CalculGlissement.Calculer(Agent(new(2028, 1, 15)), P).Total.Total);

    [Fact]
    public void Glissement_fdfp_hors_total()
    {
        var r = CalculGlissement.Calculer(Agent(new(2026, 7, 1)), P);
        Assert.True(r.Total.Fdfp > 0);
        Assert.Equal(566835m, r.Total.Total);
    }
}
