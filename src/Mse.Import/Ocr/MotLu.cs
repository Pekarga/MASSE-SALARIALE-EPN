namespace Mse.Import.Ocr;

/// <summary>Un mot reconnu, avec sa boîte en pixels (page redressée) et sa confiance (0 à 100).</summary>
public sealed record MotLu(string Texte, int X, int Y, int Largeur, int Hauteur, float Confiance)
{
    public int CentreY => Y + Hauteur / 2;
}

/// <summary>Page lue : rotation appliquée (degrés, sens horaire) et mots.</summary>
public sealed record PageLue(int Numero, int Rotation, IReadOnlyList<MotLu> Mots);

public interface IMoteurOcr
{
    PageLue Lire(Pdf.PageImage page);
}
