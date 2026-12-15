using Mse.Import.Ocr;

namespace Mse.Import.Texte;

/// <summary>Corrige l'inclinaison d'un scan : les lignes d'un tableau penché montent ou descendent de gauche à droite.</summary>
public static class Redressement
{
    /// <summary>
    /// Pente médiane (dy/dx) entre mots de hauteur normale distants de 200 à 800 px et quasi alignés (|dy| ≤ 6 % de dx).
    /// Les mots de lignes voisines sont presque tous écartés par ce filtre ; la médiane écarte le reste.
    /// </summary>
    public static double Pente(IReadOnlyList<MotLu> mots)
    {
        if (mots.Count < 2) return 0;
        var h = mots.Select(m => m.Hauteur).Order().ElementAt(mots.Count / 2);
        var normaux = mots.Where(m => m.Hauteur < 1.5 * h).ToList();
        var pentes = new List<double>();
        foreach (var a in normaux)
            foreach (var b in normaux)
            {
                int dx = b.X - a.X;
                if (dx is < 200 or > 800) continue;
                double dy = b.CentreY - a.CentreY;
                if (Math.Abs(dy) <= 0.06 * dx) pentes.Add(dy / dx);
            }
        if (pentes.Count == 0) return 0;
        pentes.Sort();
        return pentes[pentes.Count / 2];
    }

    /// <summary>Mots replacés comme si le scan était droit (Y corrigé selon X).</summary>
    public static IReadOnlyList<MotLu> Redresser(IReadOnlyList<MotLu> mots)
    {
        double pente = Pente(mots);
        return pente == 0 ? mots : mots.Select(m => m with { Y = (int)Math.Round(m.Y - pente * m.X) }).ToList();
    }
}
