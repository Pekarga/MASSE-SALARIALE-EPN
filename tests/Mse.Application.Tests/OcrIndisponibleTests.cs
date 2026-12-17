using Mse.Calcul;
using Mse.Import.Ocr;
using Mse.Import.Pdf;

namespace Mse.Application.Tests;

public class OcrIndisponibleTests
{
    sealed class SansOcr : IMoteurOcr
    {
        public PageLue Lire(PageImage page) => throw new OcrIndisponibleException("Le module de lecture des scans est absent.");
    }

    [Fact]
    public async Task Ocr_absent_arrete_l_import_avec_un_message()
    {
        var e = await Assert.ThrowsAsync<OcrIndisponibleException>(() => new ImportPdf(new SansOcr())
            .LireAsync(Path.Combine(AppContext.BaseDirectory, "Fixtures", "deux-pages.pdf"), ParametresExercice.Exercice2027, null, CancellationToken.None));
        Assert.Contains("absent", e.Message);
    }

    [Fact]
    public void Moteur_differe_signale_un_dossier_tessdata_absent()
    {
        var ocr = new OcrDiffere(Path.Combine(Path.GetTempPath(), "pas-de-tessdata-" + Guid.NewGuid()));
        Assert.Throws<OcrIndisponibleException>(() => ocr.Lire(new PageImage(1, [1, 2], false, null)));
    }
}
