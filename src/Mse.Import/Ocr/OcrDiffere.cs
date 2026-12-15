using Mse.Import.Pdf;

namespace Mse.Import.Ocr;

/// <summary>Le module OCR est absent ou inutilisable sur ce poste : l'import d'un scan ne peut pas se faire.</summary>
public sealed class OcrIndisponibleException(string message, Exception? cause = null) : Exception(message, cause);

/// <summary>
/// Crée le moteur Tesseract à la première page scannée seulement (un dossier en texte natif n'en a pas besoin).
/// Si le moteur ne peut pas démarrer, chaque lecture lève <see cref="OcrIndisponibleException"/>.
/// </summary>
public sealed class OcrDiffere(string dossierTessdata) : IMoteurOcr, IDisposable
{
    readonly Lazy<MoteurTesseract> _moteur = new(() => Creer(dossierTessdata), LazyThreadSafetyMode.ExecutionAndPublication);

    static MoteurTesseract Creer(string dossier)
    {
        if (!File.Exists(Path.Combine(dossier, "fra.traineddata")))
            throw new OcrIndisponibleException($"Le modèle de lecture français est introuvable ({dossier}). Réinstallez l'application.");
        try { return new MoteurTesseract(dossier); }
        catch (Exception e) when (e is not OcrIndisponibleException)
        {
            throw new OcrIndisponibleException($"Le module de lecture des scans n'a pas pu démarrer : {e.Message}", e);
        }
    }

    public PageLue Lire(PageImage page) => _moteur.Value.Lire(page);

    public void Dispose()
    {
        if (_moteur.IsValueCreated) _moteur.Value.Dispose();
    }
}
