using Mse.Import.Pdf;
using UglyToad.PdfPig.Writer;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Fonts.Standard14Fonts;

namespace Mse.Import.Tests;

public class PdfScanneTests
{
    [Fact]
    public void Pdf_scanne_une_image_par_page()
    {
        var pages = PdfScanne.Lire(Path.Combine(AppContext.BaseDirectory, "Fixtures", "deux-pages.pdf"));
        Assert.Equal([1, 2], pages.Select(p => p.Numero));
        Assert.All(pages, p => { Assert.NotEmpty(p.Image); Assert.False(p.ATexte); Assert.Null(p.Texte); });
        Assert.Equal(0xFF, pages[0].Image[0]); // JPEG
    }

    [Fact]
    public void Pdf_texte_natif_lu_sans_ocr()
    {
        var b = new PdfDocumentBuilder();
        var police = b.AddStandard14Font(Standard14Font.Helvetica);
        var page = b.AddPage(PageSize.A4);
        page.AddText("BULLETIN DE SOLDE 322 170", 12, new UglyToad.PdfPig.Core.PdfPoint(50, 700), police);
        var chemin = Path.Combine(Path.GetTempPath(), $"t-{Guid.NewGuid():N}.pdf");
        File.WriteAllBytes(chemin, b.Build());
        try
        {
            var p = Assert.Single(PdfScanne.Lire(chemin));
            Assert.True(p.ATexte);
            Assert.Contains("BULLETIN DE SOLDE", p.Texte);
        }
        finally { File.Delete(chemin); }
    }
}
