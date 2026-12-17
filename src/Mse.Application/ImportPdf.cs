using Mse.Calcul;
using Mse.Import;
using Mse.Import.Ocr;
using Mse.Import.Pdf;
using Mse.Import.Pieces;

namespace Mse.Application;

/// <summary>
/// Lit un dossier PDF en arrière-plan : texte natif lu directement, pages scannées passées à l'OCR.
/// Une page que l'OCR ne sait pas lire devient une page vide, signalée par l'assembleur ; l'import continue.
/// </summary>
public sealed class ImportPdf(IMoteurOcr ocr)
{
    public Task<(PropositionImport Proposition, IReadOnlyList<PageImage> Pages)> LireAsync(
        string chemin, ParametresExercice p, IProgress<(int Page, int Total)>? progression, CancellationToken annulation) =>
        LireAsync([new FichierDossier(chemin, null)], p, progression, annulation);

    /// <summary>
    /// Lit plusieurs fichiers comme un seul dossier : les pages sont numérotées à la suite, dans l'ordre des fichiers.
    /// Un fichier déposé dans une zone typée garde ce type pour toutes ses pages.
    /// </summary>
    public Task<(PropositionImport Proposition, IReadOnlyList<PageImage> Pages)> LireAsync(
        IReadOnlyList<FichierDossier> fichiers, ParametresExercice p, IProgress<(int Page, int Total)>? progression,
        CancellationToken annulation) =>
        Task.Run(() =>
        {
            var parFichier = new List<(FichierDossier Fichier, IReadOnlyList<PageImage> Images, IReadOnlyDictionary<int, PageLue> Textes, int Decalage)>();
            int decalage = 0;
            foreach (var f in fichiers)
            {
                annulation.ThrowIfCancellationRequested();
                var images = PdfScanne.Lire(f.Chemin);
                var textes = PdfTexte.Lire(f.Chemin, images.Where(i => i.ATexte).Select(i => i.Numero).ToHashSet());
                parFichier.Add((f, images, textes, decalage));
                decalage += images.Count;
            }

            var lues = new List<PageLue>();
            var toutes = new List<PageImage>();
            var types = new Dictionary<int, TypePiece>();
            foreach (var (fichier, images, textes, dec) in parFichier)
                foreach (var image in images)
                {
                    annulation.ThrowIfCancellationRequested();
                    var numero = dec + image.Numero;
                    var renumerotee = image with { Numero = numero };
                    PageLue page;
                    if (textes.TryGetValue(image.Numero, out var t)) page = t;
                    else
                    {
                        try { page = ocr.Lire(renumerotee); }
                        catch (Exception e) when (e is not OperationCanceledException and not OutOfMemoryException and not OcrIndisponibleException)
                        { page = new PageLue(numero, 0, []); }
                    }
                    lues.Add(page with { Numero = numero });
                    toutes.Add(renumerotee);
                    if (fichier.Type is { } type) types[numero] = type;
                    progression?.Report((numero, decalage));
                    annulation.ThrowIfCancellationRequested();
                }
            return (AssembleurDossier.Assembler(lues, p, types), (IReadOnlyList<PageImage>)toutes);
        }, annulation);
}

/// <summary>Un fichier du dossier ; Type renseigné quand il a été déposé dans une zone dédiée (situation d'exécution, arrêté…).</summary>
public sealed record FichierDossier(string Chemin, Mse.Import.Pieces.TypePiece? Type);
