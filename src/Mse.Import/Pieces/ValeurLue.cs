namespace Mse.Import.Pieces;

/// <summary>Valeur lue sur une page, avec sa confiance ; Anomalie renseignée quand la lecture est incertaine ou impossible.</summary>
public sealed record ValeurLue<T>(T? Valeur, int Page, float Confiance, string? Anomalie)
{
    public static ValeurLue<T> Absente(int page, string anomalie) => new(default, page, 0f, anomalie);
}
