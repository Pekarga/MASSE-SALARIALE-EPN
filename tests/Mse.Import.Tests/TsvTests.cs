using Mse.Import.Ocr;

namespace Mse.Import.Tests;

public class TsvTests
{
    const string Exemple =
        "level\tpage_num\tblock_num\tpar_num\tline_num\tword_num\tleft\ttop\twidth\theight\tconf\ttext\n" +
        "1\t1\t0\t0\t0\t0\t0\t0\t1400\t400\t-1\t\n" +
        "4\t1\t1\t1\t1\t0\t45\t69\t483\t37\t-1\t\n" +
        "5\t1\t1\t1\t1\t1\t45\t70\t221\t36\t94.95\tBULLETIN\n" +
        "5\t1\t1\t1\t1\t2\t280\t70\t60\t36\t91.5\tDE\n" +
        "5\t1\t1\t1\t1\t3\t350\t70\t130\t36\t-1\t \n" +
        "5\t1\t1\t1\t2\t1\t45\t200\t130\t36\t88\t322\n";

    [Fact]
    public void Tsv_mots_de_niveau_5_seulement()
    {
        var p = Tsv.Lire(3, Exemple);
        Assert.Equal(3, p.Numero);
        Assert.Equal(["BULLETIN", "DE", "322"], p.Mots.Select(m => m.Texte));
        var m0 = p.Mots[0];
        Assert.Equal((45, 70, 221, 36), (m0.X, m0.Y, m0.Largeur, m0.Hauteur));
        Assert.Equal(94.95f, m0.Confiance, 2);
    }
}
