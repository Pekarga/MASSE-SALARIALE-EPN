using Mse.Calcul;

namespace Mse.Presentation.Tests;

public class FenetreEtParametresTests : Base
{
    MainViewModel Principal() =>
        new(new AccueilViewModel(Depot, d => new DossierViewModel(Depot, d, null, Dialogues)), a => new ParametresViewModel(Depot, a));

    [Fact]
    public void Ouvrir_un_dossier_puis_revenir_a_la_liste()
    {
        Depot.AjouterEpn("CIT", "Côte d'Ivoire Tourisme", "", "", "EPIC");
        var m = Principal();
        Assert.IsType<AccueilViewModel>(m.Courant);
        m.Accueil.OuvrirCommand.Execute(m.Accueil.Epns[0]);
        Assert.IsType<DossierViewModel>(m.Courant);
        Assert.Contains("CIT", m.Titre);
        m.RetourCommand.Execute(null);
        Assert.IsType<AccueilViewModel>(m.Courant);
    }

    [Fact]
    public void Pas_de_retour_ni_de_parametres_pendant_un_import()
    {
        Depot.AjouterEpn("CIT", "Côte d'Ivoire Tourisme", "", "", "EPIC");
        var m = Principal();
        m.Accueil.OuvrirCommand.Execute(m.Accueil.Epns[0]);
        var d = Assert.IsType<DossierViewModel>(m.Courant);
        var signale = 0;
        m.RetourCommand.CanExecuteChanged += (_, _) => signale++;
        d.ImportEnCours = true;
        Assert.False(m.RetourCommand.CanExecute(null));
        Assert.False(m.ParametresCommand.CanExecute(null));
        Assert.True(signale > 0);
        d.ImportEnCours = false;
        Assert.True(m.RetourCommand.CanExecute(null));
    }

    [Fact]
    public void Bandeau_utilisateur_et_notifications_du_dossier()
    {
        Depot.AjouterEpn("CIT", "Côte d'Ivoire Tourisme", "", "", "EPIC");
        var m = new MainViewModel(new AccueilViewModel(Depot, d => new DossierViewModel(Depot, d, null, Dialogues)),
            a => new ParametresViewModel(Depot, a), "ABDEL", ["10h44 mercredi 16 décembre 2026"]);
        Assert.Equal("ABDEL", m.Utilisateur);
        Assert.Single(m.DernieresConnexions);
        Assert.Empty(m.Notifications);
        m.Accueil.OuvrirCommand.Execute(m.Accueil.Epns[0]);
        var d = Assert.IsType<DossierViewModel>(m.Courant);
        d.AjouterGlissementCommand.Execute(null); // ligne vide : non calculée, donc signalée
        Assert.NotEmpty(m.Notifications);
        Assert.Same(d.Notifications, m.Notifications);
        m.RetourCommand.Execute(null);
        Assert.Empty(m.Notifications);
    }

    [Fact]
    public void Parametres_modifies_et_relus()
    {
        var m = Principal();
        m.ParametresCommand.Execute(null);
        var p = Assert.IsType<ParametresViewModel>(m.Courant);
        Assert.Equal(233.456m, p.PointIndice);
        Assert.Equal(15m, p.TauxResidence); // affiché en %
        p.PointIndice = 240m;
        p.TauxResidence = 16m;
        p.EnregistrerCommand.Execute(null);
        Assert.IsType<AccueilViewModel>(m.Courant);
        Assert.Equal(240m, Depot.Parametres(2027).PointIndice);
        Assert.Equal(0.16m, Depot.Parametres(2027).TauxResidence);
    }

    [Fact]
    public void Etape_et_onglet_synchronises()
    {
        var d = OuvrirCit();
        d.EtapeIndex = 5;
        Assert.Equal(Etape.Budget, d.Etape);
    }
}
