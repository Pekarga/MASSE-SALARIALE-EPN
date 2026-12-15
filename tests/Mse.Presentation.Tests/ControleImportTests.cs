using Mse.Calcul;
using Mse.Calcul.Fiche;
using Mse.Calcul.Glissements;
using Mse.Import;
using Mse.Import.Ocr;
using Mse.Import.Pdf;

namespace Mse.Presentation.Tests;

public class ControleImportTests : Base
{
    static PageLue Page(string nom, int n) =>
        Tsv.Lire(n, File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "cit", nom + ".tsv")));

    static PropositionImport Proposition() => AssembleurDossier.Assembler(
        [Page("projet-budget", 2), Page("sigobe", 11), Page("etat-glissements", 29), Page("certificat-agent1", 32),
         Page("acte-agent1", 35), Page("bulletin-agent1", 36), Page("courrier", 81)], ParametresExercice.Exercice2027);

    static IReadOnlyList<PageImage> Images() =>
        new[] { 2, 11, 29, 32, 35, 36, 81 }.Select(n => new PageImage(n, [(byte)n], false, null)).ToList();

    List<AgentGlissement>? _valides;
    List<SaisieBudget>? _budget;
    ControleImportViewModel Vm() => new(Proposition(), Images(), (g, b) => { _valides = g.ToList(); _budget = b.ToList(); });

    [Fact]
    public void Quatre_agents_tous_a_verifier()
    {
        var vm = Vm();
        Assert.Equal(4, vm.Glissements.Count);
        // Agent 1 : date d'effet prise sur le certificat ; agents 2 à 4 : bulletin et acte absents.
        Assert.All(vm.Glissements, l => Assert.True(l.AVerifier));
        Assert.Contains("certificat", vm.Glissements[0].TexteAnomalies);
        Assert.Contains(vm.Budget, b => b.Compte == "629131" && b.DemandeEpn == 10_920_694m);
        Assert.NotEmpty(vm.AnomaliesGenerales);
    }

    [Fact]
    public void Validation_bloquee_tant_qu_un_indice_manque()
    {
        var vm = Vm();
        Assert.False(vm.PeutValider);
        Assert.False(vm.ValiderCommand.CanExecute(null));
        Assert.Equal(3, vm.LignesIncompletes);
        foreach (var l in vm.Glissements.Where(l => !l.Complet))
        {
            if (l.Matricule == "") l.Matricule = "100003B"; // illisible sur l'état : saisi à la main
            l.AncienIndice = l.AncienIndice == 0 ? 1000 : l.AncienIndice;
            l.NouvelIndice = l.NouvelIndice == 0 ? 1100 : l.NouvelIndice;
            l.DateEffet ??= new DateTime(2026, 7, 1);
        }
        Assert.True(vm.PeutValider);
        Assert.True(vm.ValiderCommand.CanExecute(null));
    }

    [Fact]
    public void Choisir_une_ligne_affiche_sa_page()
    {
        var vm = Vm();
        vm.LigneChoisie = vm.Glissements[0];
        Assert.Equal(32, vm.PageAffichee?.Numero); // certificat, acte, bulletin : première page source
        Assert.Contains(vm.PagesDeLaLigne, p => p == 36);
    }

    [Fact]
    public void Valider_ecrit_les_glissements_corriges()
    {
        var vm = Vm();
        foreach (var l in vm.Glissements) { if (l.Matricule == "") l.Matricule = "100003B"; if (l.AncienIndice == 0) l.AncienIndice = 1000; if (l.NouvelIndice == 0) l.NouvelIndice = 1100; l.DateEffet ??= new DateTime(2026, 7, 1); }
        vm.Glissements[1].Nom = "CORRIGÉ";
        vm.ValiderCommand.Execute(null);
        Assert.Equal(4, _valides!.Count);
        Assert.Equal("CORRIGÉ", _valides[1].Nom);
        Assert.Equal(1735, _valides[0].NouvelIndice);
        Assert.Contains(_budget!, b => b.Compte == "629131" && b.BudgetActuel == 7_603_461m);
    }

    [Fact]
    public void Validation_dans_le_dossier_puis_recalcul()
    {
        OuvrirCit();
        var dossier = Depot.Ouvrir(Db.Epns.Single(e => e.Sigle == "CIT").Id, 2027);
        Mse.Application.AppliquerImport.Appliquer(dossier, [new AgentGlissement("100001A", "A", "", "A3", new DateOnly(2023, 9, 6), 1380, 1735, 42804m, 370465m)], []);
        Depot.Enregistrer();
        var rouvert = new DossierViewModel(Depot, dossier, null, Dialogues);
        Assert.Single(rouvert.Glissements);
        Assert.True(rouvert.Fiche.Single(l => l.Code == "629131").Entrees > 0);
    }
}
