using Mse.Import.Ocr;
using Mse.Import.Texte;

namespace Mse.Import.Tests;

public class TexteTests
{
    [Theory]
    [InlineData("1 238 487", 1238487)]
    [InlineData("322.170", 322170)]
    [InlineData("48 325", 48325)]
    [InlineData("7004", 7004)]
    [InlineData("-43 881", -43881)]
    public void Montant_lisible(string texte, int attendu) => Assert.Equal(attendu, Nombres.Montant(texte));

    [Theory]
    [InlineData("SAT")]
    [InlineData("5O0")]
    [InlineData("")]
    [InlineData("49.87")] // taux, pas un montant en francs
    public void Montant_illisible(string texte) => Assert.Null(Nombres.Montant(texte));

    [Theory]
    [InlineData("251 272 M", "251272M")]
    [InlineData("251272M", "251272M")]
    [InlineData("251: 272M", "251272M")]
    [InlineData("(MLE 2843518)", null)]
    [InlineData("323 8427", null)]
    [InlineData("Matricule 251272M),", "251272M")]
    public void Matricule_normalise(string texte, string? attendu) => Assert.Equal(attendu, Matricules.Normaliser(texte));

    static MotLu M(string t, int x, int y = 290, int l = 30, int h = 14) => new(t, x, y, l, h, 90f);

    [Fact]
    public void Lignes_regroupees_et_triees()
    {
        var lignes = Lignes.Regrouper([M("B", 200, 292), M("A", 100, 289), M("C", 100, 317)]);
        Assert.Equal(2, lignes.Count);
        Assert.Equal("A B", lignes[0].Texte);
        Assert.Equal("C", lignes[1].Texte);
    }

    [Fact]
    public void Montants_d_une_ligne_selon_les_ecarts()
    {
        var l = Lignes.Regrouper([M("A3", 610), M("225", 733, l: 31), M("525", 771), M("322", 868), M("170", 906, l: 29),
                                  M("SAT", 1000), M("4446", 1935, l: 45)])[0];
        var montants = Nombres.MontantsDe(l);
        Assert.Equal([225525m, 322170m, 4446m], montants.Select(m => m.Valeur));
        Assert.Equal(733, montants[0].X);
    }
}
