using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mse.Import.Pieces;

namespace Mse.Presentation;

/// <summary>Un fichier déposé dans une zone de l'écran d'import.</summary>
public sealed record FichierChoisi(string Chemin)
{
    public string Nom => Chemin.Split('\\', '/')[^1];
}

/// <summary>
/// Zone d'ajout de fichiers de l'écran d'import (dossier, situation d'exécution, notifications, arrêté).
/// Type renseigné : toutes les pages des fichiers de la zone sont lues comme cette pièce, sans classement automatique.
/// </summary>
public partial class ZoneFichiers(string titre, string aide, TypePiece? type, IDialogues dialogues) : ObservableObject
{
    public string Titre { get; } = titre;
    public string Aide { get; } = aide;
    public TypePiece? Type { get; } = type;
    public ObservableCollection<FichierChoisi> Fichiers { get; } = [];

    [RelayCommand]
    void Ajouter()
    {
        foreach (var chemin in dialogues.ChoisirPdfs(Titre))
            if (Fichiers.All(f => !string.Equals(f.Chemin, chemin, StringComparison.OrdinalIgnoreCase)))
                Fichiers.Add(new FichierChoisi(chemin));
    }

    [RelayCommand]
    void Retirer(FichierChoisi? f)
    {
        if (f is not null) Fichiers.Remove(f);
    }
}
