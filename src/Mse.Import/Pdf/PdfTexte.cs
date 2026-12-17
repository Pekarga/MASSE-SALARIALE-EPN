using Mse.Import.Ocr;
using UglyToad.PdfPig;

namespace Mse.Import.Pdf;

/// <summary>
/// Pages d'un PDF qui contient du texte (dossier non scanné) : les mots et leurs positions sont lus directement,
/// à l'échelle d'un scan 300 dpi pour que les lecteurs de pièces s'appliquent tels quels.
/// </summary>
public static class PdfTexte
{
    const double Echelle = 300.0 / 72.0;

    /// <summary>Pages numérotées à partir de 1 ; seules celles dont le numéro est demandé sont lues.</summary>
    public static IReadOnlyDictionary<int, PageLue> Lire(string chemin, IReadOnlySet<int> numeros)
    {
        var res = new Dictionary<int, PageLue>();
        if (numeros.Count == 0) return res;
        using var doc = PdfDocument.Open(chemin);
        foreach (var n in numeros)
        {
            var page = doc.GetPage(n);
            var mots = page.GetWords().Where(w => !string.IsNullOrWhiteSpace(w.Text)).Select(w =>
            {
                var b = w.BoundingBox;
                return new MotLu(w.Text,
                    (int)Math.Round(b.Left * Echelle), (int)Math.Round((page.Height - b.Top) * Echelle),
                    (int)Math.Max(1, Math.Round(b.Width * Echelle)), (int)Math.Max(1, Math.Round(b.Height * Echelle)), 100f);
            }).ToList();
            res[n] = new PageLue(n, 0, mots);
        }
        return res;
    }
}
