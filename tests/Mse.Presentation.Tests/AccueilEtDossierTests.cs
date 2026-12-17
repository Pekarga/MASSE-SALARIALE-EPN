namespace Mse.Presentation.Tests;

public class AccueilEtDossierTests : Base
{
    [Fact]
    public void Recherche_filtre_la_liste()
    {
        Depot.AjouterEpn("CIT", "Côte d'Ivoire Tourisme", "Tourisme", "", "EPIC");
        Depot.AjouterEpn("OIPR", "Office ivoirien des parcs et réserves", "Eaux et forêts", "", "EPA");
        var vm = new AccueilViewModel(Depot, d => new DossierViewModel(Depot, d, null, Dialogues));
        Assert.Equal(2, vm.Epns.Count);
        vm.Recherche = "parcs";
        Assert.Equal(["OIPR"], vm.Epns.Select(e => e.Sigle));
    }

    [Fact]
    public void Ajouter_un_epn_l_ouvre()
    {
        var vm = new AccueilViewModel(Depot, d => new DossierViewModel(Depot, d, null, Dialogues));
        DossierViewModel? ouvert = null;
        vm.DossierOuvert += d => ouvert = d;
        vm.NouveauSigle = "ANStat";
        vm.NouveauNom = "Agence nationale de la statistique";
        vm.AjouterEpnCommand.Execute(null);
        Assert.NotNull(ouvert);
        Assert.Contains("ANSTAT", ouvert!.Titre);
        Assert.Equal(2027, ouvert.Annee);
    }

    [Fact]
    public void Sigle_en_double_affiche_un_message()
    {
        Depot.AjouterEpn("CIT", "Côte d'Ivoire Tourisme", "", "", "EPIC");
        var vm = new AccueilViewModel(Depot, d => new DossierViewModel(Depot, d, null, Dialogues));
        vm.NouveauSigle = "cit";
        vm.AjouterEpnCommand.Execute(null);
        Assert.Contains("CIT", vm.MessageErreur);
    }

    [Fact]
    public void Modifier_un_indice_recalcule_la_fiche()
    {
        var d = OuvrirCit();
        d.AjouterGlissementCommand.Execute(null);
        var g = d.Glissements[0];
        g.Matricule = "100001A";
        g.Categorie = "A3";
        g.DateEffet = new DateTime(2026, 7, 1);
        g.AncienIndice = 1000;
        g.Its = 40000m;
        g.BrutImposable = 400000m;
        Assert.Contains(d.Erreurs, e => e.Contains("nouvel indice"));
        g.NouvelIndice = 1100;
        Assert.Empty(d.Erreurs);
        Assert.Equal(5799m, d.Fiche.Single(l => l.Code == "629131").Entrees);
        Assert.Equal(566835m, g.Total);
    }

    [Fact]
    public void Budget_saisi_reporte_dans_la_fiche_et_enregistre()
    {
        var d = OuvrirCit();
        var b = d.Budget.Single(l => l.Compte == "629131");
        b.BudgetActuel = 1_000_000m;
        b.Ajustement = 10_000m;
        Assert.Equal(1_010_000m, d.Fiche.Single(l => l.Code == "629131").Projet);
        Assert.Equal(1_010_000m, b.Projet);
        Assert.Single(Db.Dossiers.SelectMany(x => x.Budget).Where(x => x.Compte == "629131" && x.Ajustement == 10_000m));
    }

    [Fact]
    public void Exporter_ecrit_quatre_fichiers()
    {
        var d = OuvrirCit();
        d.Budget.Single(l => l.Compte == "629131").BudgetActuel = 1_000_000m;
        Dialogues.DossierChoisi = Dossier;
        d.ExporterCommand.Execute(null);
        Assert.Equal(4, Directory.GetFiles(Dossier).Length);
        Assert.True(File.Exists(Path.Combine(Dossier, "Fiche budget CIT 2027.pdf")));
        Assert.True(File.Exists(Path.Combine(Dossier, "Récap CIT 2027.xlsx")));
    }

    [Fact]
    public void Export_annule_n_ecrit_rien()
    {
        var d = OuvrirCit();
        Dialogues.DossierChoisi = null;
        d.ExporterCommand.Execute(null);
        Assert.Empty(Directory.GetFiles(Dossier));
        Assert.Empty(Dialogues.Erreurs);
    }
}
