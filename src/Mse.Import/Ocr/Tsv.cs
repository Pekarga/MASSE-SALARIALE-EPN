using System.Globalization;

namespace Mse.Import.Ocr;

/// <summary>Lecture du format TSV de Tesseract (sortie « tesseract image out tsv »).</summary>
public static class Tsv
{
    public static PageLue Lire(int numero, string contenu, int rotation = 0)
    {
        var mots = new List<MotLu>();
        foreach (var ligne in contenu.Split('\n').Skip(1))
        {
            var c = ligne.TrimEnd('\r').Split('\t');
            if (c.Length < 12 || c[0] != "5") continue;
            var texte = c[11].Trim();
            float conf = float.Parse(c[10], CultureInfo.InvariantCulture);
            if (texte.Length == 0 || conf < 0) continue;
            mots.Add(new MotLu(texte, int.Parse(c[6]), int.Parse(c[7]), int.Parse(c[8]), int.Parse(c[9]), conf));
        }
        return new PageLue(numero, rotation, mots);
    }
}
