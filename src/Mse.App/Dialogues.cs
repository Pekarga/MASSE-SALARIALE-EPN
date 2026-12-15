using System.Windows;
using Microsoft.Win32;
using Mse.Presentation;

namespace Mse.App;

sealed class Dialogues : IDialogues
{
    public string? ChoisirPdf()
    {
        var d = new OpenFileDialog { Title = "Dossier de l'EPN", Filter = "Dossier PDF (*.pdf)|*.pdf" };
        return d.ShowDialog() == true ? d.FileName : null;
    }

    public string? ChoisirDossier()
    {
        var d = new OpenFolderDialog { Title = "Dossier où enregistrer la fiche et le récap" };
        return d.ShowDialog() == true ? d.FolderName : null;
    }

    public void Erreur(string message) =>
        MessageBox.Show(message, "Masse salariale EPN", MessageBoxButton.OK, MessageBoxImage.Warning);

    public void Information(string message) =>
        MessageBox.Show(message, "Masse salariale EPN", MessageBoxButton.OK, MessageBoxImage.Information);
}
