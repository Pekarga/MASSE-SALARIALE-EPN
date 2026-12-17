namespace Mse.Presentation.Tests;

/// <summary>Revue de design du 17/12 : fil d'Ariane, raccourcis d'étape, anomalies qui mènent à leur ligne.</summary>
public class NavigationTests : Base
{
    [Fact]
    public void Titre_sans_repetition_du_sigle()
    {
        var d = OuvrirCit();
        Assert.Equal("CIT · Côte d'Ivoire Tourisme · exercice 2027", d.Titre);

        var epn = Depot.AjouterEpn("AIP", "AIP", "Communication", "", "EPA");
        var d2 = new DossierViewModel(Depot, Depot.Ouvrir(epn.Id, 2027), null, Dialogues);
        Assert.Equal("AIP · exercice 2027", d2.Titre);
    }

    [Theory]
    [InlineData(1, Etape.Import)]
    [InlineData(3, Etape.Glissements)]
    [InlineData(8, Etape.Export)]
    public void Raccourci_Ctrl_chiffre_ouvre_l_etape(int n, Etape attendue)
    {
        var d = OuvrirCit();
        d.AllerEtapeCommand.Execute(n.ToString());
        Assert.Equal(attendue, d.Etape);
    }

    [Fact]
    public void Anomalie_de_glissement_ouvre_l_onglet_et_choisit_la_ligne()
    {
        var d = OuvrirCit();
        d.AjouterGlissementCommand.Execute(null);
        d.AjouterGlissementCommand.Execute(null);
        d.Glissements[1].Matricule = "100002E";
        d.Glissements[1].Nom = "AGENTDEUX";

        var message = d.Erreurs.Single(e => e.Contains("100002E"));
        d.AllerAnomalieCommand.Execute(message);

        Assert.Equal(Etape.Glissements, d.Etape);
        Assert.Same(d.Glissements[1], d.GlissementChoisi);

        var sansNom = d.Erreurs.Single(e => e.Contains("ligne 1 sans matricule"));
        d.AllerAnomalieCommand.Execute(sansNom);
        Assert.Same(d.Glissements[0], d.GlissementChoisi);
    }

    [Theory]
    [InlineData("Sortie 1 (X) non calculé : test", Etape.Sorties)]
    [InlineData("Prime 1 (X) non calculé : test", Etape.AutresPrimes)]
    [InlineData("Budget : compte 999 absent de la fiche, ignoré", Etape.Budget)]
    [InlineData("À vérifier, compte 629131 : montant douteux", Etape.Budget)]
    [InlineData("À vérifier : page 12 illisible", Etape.Controle)]
    public void Anomalie_ouvre_le_bon_onglet(string message, Etape attendue)
    {
        var d = OuvrirCit();
        d.AllerAnomalieCommand.Execute(message);
        Assert.Equal(attendue, d.Etape);
    }
}
