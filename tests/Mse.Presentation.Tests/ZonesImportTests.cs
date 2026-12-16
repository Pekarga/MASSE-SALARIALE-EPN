using Mse.Import.Pieces;

namespace Mse.Presentation.Tests;

public class ZonesImportTests : Base
{
    [Fact]
    public void Quatre_zones_dans_l_ordre_avec_leur_type()
    {
        var d = OuvrirCit();
        Assert.Equal(["Dossier de l'EPN", "Situation d'exécution", "Notifications", "Arrêté"], d.Zones.Select(z => z.Titre));
        Assert.Null(d.Zones[0].Type);
        Assert.Equal(TypePiece.EtatSigobe, d.Zones[1].Type);
        Assert.Equal(TypePiece.NotificationBudgetaire, d.Zones[2].Type);
        Assert.Equal(TypePiece.Acte, d.Zones[3].Type);
    }

    [Fact]
    public void Ajouter_plusieurs_fichiers_sans_doublon_puis_retirer()
    {
        var d = OuvrirCit();
        var z = d.Zones[3];
        Dialogues.Pdfs = [@"C:\dossier\arrete-1.pdf", @"C:\dossier\arrete-2.pdf"];
        z.AjouterCommand.Execute(null);
        z.AjouterCommand.Execute(null);
        Assert.Equal(["arrete-1.pdf", "arrete-2.pdf"], z.Fichiers.Select(f => f.Nom));
        z.RetirerCommand.Execute(z.Fichiers[0]);
        Assert.Equal(["arrete-2.pdf"], z.Fichiers.Select(f => f.Nom));
        Assert.Equal([(@"C:\dossier\arrete-2.pdf", (TypePiece?)TypePiece.Acte)],
            d.FichiersALire().Select(f => (f.Chemin, f.Type)));
    }

    [Fact]
    public void Lire_sans_fichier_affiche_un_message()
    {
        var d = OuvrirCit();
        d.LireDossierCommand.Execute(null);
        Assert.Contains(Dialogues.Erreurs, e => e.Contains("Ajoutez"));
    }
}
