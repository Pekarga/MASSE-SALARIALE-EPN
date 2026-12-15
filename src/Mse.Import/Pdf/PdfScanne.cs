using UglyToad.PdfPig;

namespace Mse.Import.Pdf;

/// <summary>Une page du dossier : l'image scannée, ou le texte si le PDF en contient.</summary>
public sealed record PageImage(int Numero, byte[] Image, bool ATexte, string? Texte);

public static class PdfScanne
{
    /// <summary>Seuil en caractères au-delà duquel une page est considérée comme ayant du texte natif.</summary>
    const int TexteMinimal = 20;

    public static IReadOnlyList<PageImage> Lire(string chemin)
    {
        using var doc = PdfDocument.Open(chemin);
        var pages = new List<PageImage>();
        foreach (var page in doc.GetPages())
        {
            var texte = page.Text;
            if (texte.Trim().Length >= TexteMinimal)
            {
                pages.Add(new PageImage(page.Number, [], true, texte));
                continue;
            }
            var image = page.GetImages().OrderByDescending(i => i.WidthInSamples * i.HeightInSamples).FirstOrDefault();
            byte[] octets = image is null ? []
                : image.TryGetPng(out var png) && !EstJpeg(image.RawBytes.ToArray()) ? png
                : image.RawBytes.ToArray();
            pages.Add(new PageImage(page.Number, octets, false, null));
        }
        return pages;
    }

    static bool EstJpeg(byte[] b) => b.Length > 2 && b[0] == 0xFF && b[1] == 0xD8;
}
