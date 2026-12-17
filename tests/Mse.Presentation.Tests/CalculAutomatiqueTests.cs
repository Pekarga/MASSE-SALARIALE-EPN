using Mse.Calcul;
using Mse.Import;
using Mse.Import.Ocr;
using Mse.Import.Pdf;

namespace Mse.Presentation.Tests;

/// <summary>ABDEL, 17/12 : « automatiser les calculs après lecture des documents ».</summary>
public class CalculAutomatiqueTests : Base
{
    static PageLue Page(string nom, int n) =>
        Tsv.Lire(n, File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "cit", nom + ".tsv")));

    static PropositionImport Proposition() => AssembleurDossier.Assembler(
        [Page("projet-budget", 2), Page("sigobe", 11), Page("etat-glissements", 29), Page("certificat-agent1", 32),
         Page("acte-agent1", 35), Page("bulletin-agent1", 36), Page("courrier", 81)], ParametresExercice.Exercice2027);

    static IReadOnlyList<PageImage> Images() =>
        new[] { 2, 11, 29, 32, 35, 36, 81 }.Select(n => new PageImage(n, [(byte)n], false, null)).ToList();

    [Fact]
    public void Lecture_terminee_tout_est_calcule_sans_validation()
    {
        var d = OuvrirCit();
        d.IntegrerLecture(Proposition(), Images());

        Assert.Equal(Etape.Recap, d.Etape);
        Assert.Equal(4, d.Glissements.Count);
        Assert.True(d.Fiche.Single(l => l.Code == "629131").Entrees > 0);      // agent 1 calculé
        Assert.Equal(7_603_461m, d.Budget.Single(b => b.Compte == "629131").BudgetActuel);
        Assert.NotNull(d.Controle);                                               // pièces lues toujours consultables
    }

    [Fact]
    public void Points_douteux_restent_visibles()
    {
        var d = OuvrirCit();
        d.IntegrerLecture(Proposition(), Images());

        var agent1 = d.Glissements.Single(g => g.Matricule == "100001A");
        Assert.True(agent1.AVerifier);
        Assert.Contains("certificat", agent1.TexteAnomalies);
        Assert.Contains(d.Notifications, n => n.Contains("100001A") && n.Contains("certificat"));
        Assert.Contains(d.Notifications, n => n.Contains("non calculé"));        // agents sans indices
        Assert.True(d.Glissements.Single(g => g.Matricule == "" && g.Nom.StartsWith("AGENTTROIS")).AVerifier); // matricule illisible
    }

    [Fact]
    public void Correction_d_une_ligne_recalcule_la_fiche()
    {
        var d = OuvrirCit();
        d.IntegrerLecture(Proposition(), Images());
        var avant = d.Fiche.Single(l => l.Code == "629131").Entrees;
        var g = d.Glissements.Single(x => x.Matricule == "100002E");
        g.AncienIndice = 1000; g.NouvelIndice = 1100; g.DateEffet = new DateTime(2026, 7, 1);
        Assert.True(d.Fiche.Single(l => l.Code == "629131").Entrees > avant);
    }
}
