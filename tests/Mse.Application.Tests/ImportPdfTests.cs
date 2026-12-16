using Mse.Calcul;
using Mse.Import.Ocr;
using Mse.Import.Pdf;
using Mse.Import.Pieces;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Mse.Application.Tests;

public sealed class ImportPdfTests : IDisposable
{
    readonly List<string> _fichiers = [];
    public void Dispose() { foreach (var f in _fichiers) File.Delete(f); }

    sealed class OcrFactice(Func<PageImage, PageLue>? lire = null) : IMoteurOcr
    {
        public int Appels;
        public PageLue Lire(PageImage page) { Appels++; return lire?.Invoke(page) ?? new PageLue(page.Numero, 0, [new MotLu("COURRIER", 10, 10, 80, 20, 90f)]); }
    }

    sealed class Progression : IProgress<(int Page, int Total)>
    {
        public readonly List<(int, int)> Recus = [];
        public void Report((int Page, int Total) v) => Recus.Add(v);
    }

    string PdfTexte()
    {
        var b = new PdfDocumentBuilder();
        var police = b.AddStandard14Font(Standard14Font.Helvetica);
        var p = b.AddPage(PageSize.A4);
        p.AddText("BULLETIN DE SOLDE", 12, new PdfPoint(50, 780), police);
        p.AddText("Matricule 100 001 A", 10, new PdfPoint(50, 740), police);
        var chemin = Path.Combine(Path.GetTempPath(), $"t-{Guid.NewGuid():N}.pdf");
        File.WriteAllBytes(chemin, b.Build());
        _fichiers.Add(chemin);
        return chemin;
    }

    static string Scanne => Path.Combine(AppContext.BaseDirectory, "Fixtures", "deux-pages.pdf");

    [Fact]
    public async Task Pdf_texte_lu_sans_ocr()
    {
        var ocr = new OcrFactice();
        var (prop, pages) = await new ImportPdf(ocr).LireAsync(PdfTexte(), ParametresExercice.Exercice2027, null, CancellationToken.None);
        Assert.Equal(0, ocr.Appels);
        Assert.Contains((1, TypePiece.Bulletin), prop.Pages);
        Assert.Single(pages);
    }

    [Fact]
    public async Task Pdf_scanne_progression_page_par_page()
    {
        var ocr = new OcrFactice();
        var prog = new Progression();
        var (prop, _) = await new ImportPdf(ocr).LireAsync(Scanne, ParametresExercice.Exercice2027, prog, CancellationToken.None);
        Assert.Equal(2, ocr.Appels);
        Assert.Equal([(1, 2), (2, 2)], prog.Recus);
        Assert.Equal(2, prop.Pages.Count);
    }

    [Fact]
    public async Task Annulation_apres_la_premiere_page()
    {
        using var cts = new CancellationTokenSource();
        var ocr = new OcrFactice(p => { cts.Cancel(); return new PageLue(p.Numero, 0, []); });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new ImportPdf(ocr).LireAsync(Scanne, ParametresExercice.Exercice2027, null, cts.Token));
        Assert.Equal(1, ocr.Appels);
    }

    [Fact]
    public async Task Page_illisible_signalee_sans_arreter_l_import()
    {
        var ocr = new OcrFactice(p => p.Numero == 1 ? throw new InvalidOperationException("image JBIG2") : new PageLue(p.Numero, 0, [new MotLu("COURRIER", 10, 10, 80, 20, 90f)]));
        var (prop, _) = await new ImportPdf(ocr).LireAsync(Scanne, ParametresExercice.Exercice2027, null, CancellationToken.None);
        Assert.Contains(prop.Anomalies, a => a.StartsWith("Page 1"));
        Assert.Equal(2, prop.Pages.Count);
    }

    [Fact]
    public async Task Plusieurs_fichiers_pages_numerotees_a_la_suite_et_type_impose()
    {
        var ocr = new OcrFactice();
        var prog = new Progression();
        var (prop, pages) = await new ImportPdf(ocr).LireAsync(
            [new FichierDossier(Scanne, null), new FichierDossier(Scanne, TypePiece.EtatSigobe), new FichierDossier(PdfTexte(), TypePiece.Acte)],
            ParametresExercice.Exercice2027, prog, CancellationToken.None);
        Assert.Equal([1, 2, 3, 4, 5], pages.Select(x => x.Numero));
        Assert.Equal([1, 2, 3, 4, 5], prop.Pages.Select(x => x.Page));
        Assert.Equal(TypePiece.Autre, prop.Pages[0].Type);       // dossier principal : classement automatique
        Assert.Equal(TypePiece.EtatSigobe, prop.Pages[2].Type);  // zone « Situation d'exécution »
        Assert.Equal(TypePiece.Acte, prop.Pages[4].Type);        // zone « Arrêté », PDF texte reconnu comme bulletin sinon
        Assert.Equal((5, 5), prog.Recus[^1]);
    }
}

