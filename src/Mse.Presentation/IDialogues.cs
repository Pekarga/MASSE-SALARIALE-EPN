namespace Mse.Presentation;

/// <summary>Fenêtres de choix et messages, fournis par l'application WPF (factices dans les tests).</summary>
public interface IDialogues
{
    string? ChoisirPdf();
    string? ChoisirDossier();
    void Erreur(string message);
    void Information(string message);
}
