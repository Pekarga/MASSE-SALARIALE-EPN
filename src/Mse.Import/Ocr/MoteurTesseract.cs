using Mse.Import.Pdf;
using Tesseract;

namespace Mse.Import.Ocr;

/// <summary>OCR hors ligne (Tesseract 5, modèle français). Redresse les pages tournées de 90° ou 270°.</summary>
public sealed class MoteurTesseract : IMoteurOcr, IDisposable
{
    public static string DossierParDefaut => Path.Combine(AppContext.BaseDirectory, "tessdata");

    static readonly int[] Rotations = [0, 90, 270];
    readonly TesseractEngine _moteur;
    readonly object _verrou = new();

    public MoteurTesseract(string dossierTessdata)
    {
        _moteur = new TesseractEngine(dossierTessdata, "fra", EngineMode.LstmOnly);
        _moteur.DefaultPageSegMode = PageSegMode.SingleBlock;
    }

    /// <summary>Une image que Leptonica ne sait pas décoder (JBIG2, CCITT…) donne une page sans mots, signalée à l'assemblage.</summary>
    public PageLue Lire(PageImage page)
    {
        // Un moteur Tesseract ne supporte pas deux lectures en même temps.
        lock (_verrou)
        {
            try { return LireImage(page); }
            catch (Exception e) when (e is not OutOfMemoryException) { return new PageLue(page.Numero, 0, []); }
        }
    }

    PageLue LireImage(PageImage page)
    {
        using var pix = Pix.LoadFromMemory(page.Image);
        // Choix de la rotation sur une image réduite de moitié, puis lecture complète.
        using var petite = pix.Scale(0.5f, 0.5f);
        int meilleure = Rotations.MaxBy(r =>
        {
            using var t = Tourner(petite, r);
            using var p = _moteur.Process(t);
            return p.GetMeanConfidence();
        });
        using var redressee = Tourner(pix, meilleure);
        using var lu = _moteur.Process(redressee);
        return new PageLue(page.Numero, meilleure, Mots(lu));
    }

    static Pix Tourner(Pix pix, int degres) => degres switch
    {
        90 => pix.Rotate90(1),
        270 => pix.Rotate90(-1),
        _ => pix.Clone(),
    };

    static List<MotLu> Mots(Page lu)
    {
        var mots = new List<MotLu>();
        using var it = lu.GetIterator();
        it.Begin();
        do
        {
            var texte = it.GetText(PageIteratorLevel.Word)?.Trim();
            if (string.IsNullOrEmpty(texte) || !it.TryGetBoundingBox(PageIteratorLevel.Word, out var r)) continue;
            mots.Add(new MotLu(texte, r.X1, r.Y1, r.Width, r.Height, it.GetConfidence(PageIteratorLevel.Word)));
        } while (it.Next(PageIteratorLevel.Word));
        return mots;
    }

    public void Dispose() { lock (_verrou) _moteur.Dispose(); }
}
