using Mse.Donnees;

namespace Mse.Presentation.Tests;

public class PrimesSaisiesTests
{
    static LigneSortie Ligne() => new(new SortieSaisie(), () => { });

    [Theory]
    [InlineData("663100 = 50 000", 50000)]
    [InlineData("663100 = 50 000,00", 50000)]
    [InlineData("663100 = 50 000,50", 50000.50)]
    [InlineData("663100 = 50000", 50000)]
    public void Montant_lu_en_francais(string texte, double attendu)
    {
        var s = new SortieSaisie();
        new LigneSortie(s, () => { }).Primes = texte;
        Assert.Equal((decimal)attendu, s.PrimesMensuelles["663100"]);
    }

    [Theory]
    [InlineData("663100 = 50.000,00")]
    [InlineData("663100 = 5O 000")]
    [InlineData("663100 = -100")]
    public void Montant_douteux_refuse(string texte)
    {
        var l = Ligne();
        Assert.Throws<FormatException>(() => l.Primes = texte);
    }
}
