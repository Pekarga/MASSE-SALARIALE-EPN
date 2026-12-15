using Mse.Calcul;
using Mse.Import;
using Mse.Import.Ocr;
using Mse.Import.Pdf;

namespace Mse.Application;

/// <summary>
/// Lit un dossier PDF en arrière-plan : texte natif lu directement, pages scannées passées à l'OCR.
/// Une page que l'OCR ne sait pas lire devient une page vide, signalée par l'assembleur ; l'import continue.
/// </summary>
public sealed class ImportPdf(IMoteurOcr ocr)
{
    public Task<(PropositionImport Proposition, IReadOnlyList<PageImage> Pages)> LireAsync(
        string chemin, ParametresExercice p, IProgress<(int Page, int Total)>? progression, CancellationToken annulation) =>
        Task.Run(() =>
        {
            var images = PdfScanne.Lire(chemin);
            var textes = PdfTexte.Lire(chemin, images.Where(i => i.ATexte).Select(i => i.Numero).ToHashSet());
            var lues = new List<PageLue>();
            foreach (var image in images)
            {
                annulation.ThrowIfCancellationRequested();
                PageLue page;
                if (textes.TryGetValue(image.Numero, out var t)) page = t;
                else
                {
                    try { page = ocr.Lire(image); }
                    catch (Exception e) when (e is not OperationCanceledException and not OutOfMemoryException and not OcrIndisponibleException)
                    { page = new PageLue(image.Numero, 0, []); }
                }
                lues.Add(page);
                progression?.Report((image.Numero, images.Count));
                annulation.ThrowIfCancellationRequested();
            }
            return (AssembleurDossier.Assembler(lues, p), (IReadOnlyList<PageImage>)images);
        }, annulation);
}
