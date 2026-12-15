using Mse.Import.Ocr;
using Mse.Import.Pdf;

namespace Mse.Import.Tests;

/// <summary>Moteur réel : binaires Tesseract Windows x64. Lancé par la CI Windows ; en local Linux : --filter Categorie!=Ocr.</summary>
[Trait("Categorie", "Ocr")]
public class MoteurTesseractTests
{
    [Fact]
    public void Page_tournee_redressee_et_lue()
    {
        var image = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "texte-tourne-90.png"));
        using var moteur = new MoteurTesseract(MoteurTesseract.DossierParDefaut);
        var page = moteur.Lire(new PageImage(1, image, false, null));
        Assert.Equal(90, page.Rotation);
        var mots = page.Mots.Select(m => m.Texte).ToList();
        Assert.Contains("BULLETIN", mots);
        Assert.Contains("322", mots);
        Assert.Contains("170", mots);
    }
}
