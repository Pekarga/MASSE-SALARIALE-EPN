using Mse.Import.Ocr;

namespace Mse.Import.Texte;

public sealed record LigneMots(int Y, IReadOnlyList<MotLu> Mots)
{
    public string Texte => string.Join(' ', Mots.Select(m => m.Texte));
}

public static class Lignes
{
    /// <summary>Regroupe les mots dont les centres verticaux sont proches (moins de 0,6 × hauteur médiane), triés par X.</summary>
    public static IReadOnlyList<LigneMots> Regrouper(IReadOnlyList<MotLu> mots)
    {
        if (mots.Count == 0) return [];
        var hauteurs = mots.Select(m => m.Hauteur).Order().ToList();
        double tolerance = 0.6 * hauteurs[hauteurs.Count / 2];
        var lignes = new List<List<MotLu>>();
        foreach (var m in mots.OrderBy(m => m.CentreY))
        {
            var derniere = lignes.LastOrDefault();
            if (derniere is not null && Math.Abs(m.CentreY - derniere.Average(x => x.CentreY)) <= tolerance)
                derniere.Add(m);
            else
                lignes.Add([m]);
        }
        return lignes.Select(l => new LigneMots((int)l.Average(x => x.CentreY), l.OrderBy(x => x.X).ToList())).ToList();
    }
}
