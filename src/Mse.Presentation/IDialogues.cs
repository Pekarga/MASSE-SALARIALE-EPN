namespace Mse.Presentation;

/// <summary>Fenêtres de choix et messages, fournis par l'application WPF (factices dans les tests).</summary>
public interface IDialogues
{
    /// <summary>Un ou plusieurs PDF ; liste vide si l'utilisateur annule.</summary>
    IReadOnlyList<string> ChoisirPdfs(string titre);
    string? ChoisirDossier();
    void Erreur(string message);
    void Information(string message);
}
