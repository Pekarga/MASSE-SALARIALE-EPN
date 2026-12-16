using System.Windows;
using Microsoft.Win32;
using Mse.Presentation;

namespace Mse.App;

sealed class Dialogues : IDialogues
{
    public IReadOnlyList<string> ChoisirPdfs(string titre)
    {
        var d = new OpenFileDialog { Title = titre, Filter = "Fichiers PDF (*.pdf)|*.pdf", Multiselect = true };
        return d.ShowDialog() == true ? d.FileNames : [];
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
