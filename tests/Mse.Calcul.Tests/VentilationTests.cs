using Mse.Calcul.Comptes;
using Mse.Calcul.Glissements;
using Mse.Calcul.Primes;
using Mse.Calcul.Sorties;

namespace Mse.Calcul.Tests;

public class VentilationTests
{
    static readonly ParametresExercice P = ParametresExercice.Exercice2027;

    static (AgentGlissement, ResultatGlissement) Glissement(string categorie)
    {
        var a = new AgentGlissement("251272M", "YOMAN", "Conseiller", categorie, new(2026, 7, 1), 1000, 1100, 40000m, 400000m);
        return (a, CalculGlissement.Calculer(a, P));
    }

    [Fact]
    public void Ventilation_glissement_categorie_A()
    {
        var (a, r) = Glissement("A3");
        var c = Ventilation.Cumuler(Ventilation.Glissement(a, r));
        Assert.Equal(343194m, c["661100"].Total);
        Assert.Equal(114398m, c["661100"].Rappel);
        Assert.Equal(48325m, c["629139"].Total);
        Assert.Equal(56730m, c["663300-1"].Total);
        Assert.Equal(70051m, c["648120"].Total);
        Assert.Equal(35004m, c["648110"].Total);
        Assert.Equal(566835m, c.Values.Sum(m => m.Total));
    }

    [Theory]
    [InlineData("B3", "661200")]
    [InlineData("c1", "661300")]
    [InlineData("D", "661400")]
    [InlineData("", "661900")]
    [InlineData("Hors catégorie", "661900")]
    [InlineData("Contractuel", "661900")]
    public void Ventilation_solde_selon_categorie(string categorie, string compte)
    {
        var (a, r) = Glissement(categorie);
        Assert.Equal(343194m, Ventilation.Cumuler(Ventilation.Glissement(a, r))[compte].Total);
    }

    [Fact]
    public void Ventilation_sortie_tout_en_encours()
    {
        var a = new AgentSortant("1", "X", "E", "A3", MotifSortie.Retraite, 12m, 300000m, 30000m, 400000m,
            new Dictionary<string, decimal> { ["663100"] = 50000m });
        var c = Ventilation.Cumuler(Ventilation.Sortie(a, CalculSortie.Calculer(a, P)));
        Assert.Equal(600000m, c["663100"].Encours);
        Assert.Equal(0m, c.Values.Sum(m => m.Rappel));
        Assert.Equal(5456040m, c.Values.Sum(m => m.Total));
    }

    [Fact]
    public void Ventilation_prime()
    {
        var l = new LignePrime("1", "X", "663910", 100000m, 150000m, new(2026, 7, 1));
        var c = Ventilation.Cumuler(Ventilation.Prime(l, CalculPrime.Calculer(l, P)));
        Assert.Equal(new MontantCompte("663910", 100000m, 200000m), c["663910"]);
    }

    [Fact]
    public void Plan_de_comptes_de_la_fiche()
    {
        Assert.Equal(59, PlanComptes.Fiche.Count(l => !l.EstSousTotal));
        Assert.Equal("Total Général Charges de personnel", PlanComptes.Fiche[^1].Libelle);
        Assert.Contains(PlanComptes.Fiche, l => l.Code == "C-663300");
        Assert.Equal(PlanComptes.Fiche.Count, PlanComptes.Fiche.Select(l => l.Code).Distinct().Count());
    }
}

public class VentilationComptesBulletinTests
{
    [Theory]
    [InlineData("663300", "663300-1")]
    [InlineData("663500", "663500-1")]
    [InlineData("663990", "663990-1")]
    [InlineData("669900", "669900-1")]
    [InlineData("663100", "663100")]
    public void Compte_du_bulletin_vers_ligne_permanent(string bulletin, string fiche)
        => Assert.Equal(fiche, Ventilation.ComptePermanent(bulletin));

    [Fact]
    public void Prime_de_sortie_sur_663300_va_sur_la_ligne_permanent()
    {
        var a = new AgentSortant("1", "X", "E", "A3", MotifSortie.Retraite, 12m, 0m, 0m, 0m,
            new Dictionary<string, decimal> { ["663500"] = 10000m });
        var c = Ventilation.Cumuler(Ventilation.Sortie(a, CalculSortie.Calculer(a, ParametresExercice.Exercice2027)));
        Assert.Equal(120000m, c["663500-1"].Total);
        Assert.False(c.ContainsKey("663500"));
    }

    [Fact]
    public void Prime_saisie_sur_663990_va_sur_la_ligne_permanent()
    {
        var l = new LignePrime("1", "X", "663990", 0m, 10000m, null);
        var c = Ventilation.Cumuler(Ventilation.Prime(l, CalculPrime.Calculer(l, ParametresExercice.Exercice2027)));
        Assert.True(c.ContainsKey("663990-1"));
    }
}
