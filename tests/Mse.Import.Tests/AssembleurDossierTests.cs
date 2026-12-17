using Mse.Calcul;
using Mse.Import.Pieces;

namespace Mse.Import.Tests;

public class AssembleurDossierTests
{
    static PropositionImport Dossier() => AssembleurDossier.Assembler(
    [
        Fixtures.Page("projet-budget", 2),
        Fixtures.Page("sigobe", 11),
        Fixtures.Page("etat-glissements", 29),
        Fixtures.Page("certificat-agent1", 32),
        Fixtures.Page("acte-agent1", 35),
        Fixtures.Page("bulletin-agent1", 36),
        Fixtures.Page("courrier", 81),
    ], ParametresExercice.Exercice2027);

    [Fact]
    public void Un_glissement_par_agent_de_l_etat()
    {
        var p = Dossier();
        Assert.Equal(4, p.Glissements.Count);
        var g = p.Glissements[0];
        Assert.Equal("100001A", g.Agent.Matricule);
        Assert.Equal(1380, g.Agent.AncienIndice);   // bulletin
        Assert.Equal(1735, g.Agent.NouvelIndice);   // acte
        Assert.Equal(42804m, g.Agent.Its);
        Assert.Equal(370465m, g.Agent.BrutImposable);
        Assert.Equal("A3", g.Agent.Categorie);
        Assert.Equal(new DateOnly(2023, 9, 6), g.Agent.DateEffet); // certificat, l'acte étant illisible
        Assert.Equal([32, 35, 36], g.Pages.Order());
        Assert.DoesNotContain(g.Anomalies, a => a.Contains("introuvable") || a.Contains("écart"));
    }

    [Fact]
    public void Pieces_manquantes_signalees()
    {
        var p = Dossier();
        var g = p.Glissements.Single(x => x.Agent.Matricule == "100002E");
        Assert.Contains(g.Anomalies, a => a.Contains("bulletin introuvable"));
        Assert.Contains(g.Anomalies, a => a.Contains("acte introuvable"));
        Assert.Equal(0, g.Agent.AncienIndice);
    }

    [Fact]
    public void Budget_rempli_depuis_projet_et_sigobe()
    {
        var p = Dossier();
        var b = p.Budget.Single(x => x.Compte == "629131");
        Assert.Equal(7603461m, b.BudgetVote);
        Assert.Equal(7603461m, b.BudgetActuel);
        Assert.Equal(10920694m, b.DemandeEpn);
        Assert.Equal(132500000m, p.Budget.Single(x => x.Compte == "665950").Execution);
    }

    [Fact]
    public void Montant_de_budget_illisible_non_lu_et_signale()
    {
        var b = Dossier().Budget.Single(x => x.Compte == "664310");
        Assert.Null(b.DemandeEpn);
        Assert.Contains(b.Anomalies, a => a.Contains("demande"));
        Assert.True(b.AVerifier);
    }

    [Fact]
    public void Sans_etat_sigobe_l_execution_reste_non_lue()
    {
        var p = AssembleurDossier.Assembler([Fixtures.Page("projet-budget", 2)], ParametresExercice.Exercice2027);
        var b = p.Budget.Single(x => x.Compte == "629131");
        Assert.Null(b.Execution);
        Assert.Equal(7603461m, b.BudgetVote);
        Assert.Contains(b.Anomalies, a => a.Contains("exécution"));
    }

    [Fact]
    public void Notification_budgetaire_donne_le_budget_vote_et_actuel()
    {
        var mots = new List<Mse.Import.Ocr.MotLu>();
        int x = 100;
        foreach (var m in new[] { "629131", "Impôts", "sur", "salaires", "8", "000", "000" })
        { mots.Add(new(m, x, 200, m.Length * 14, 30, 92f)); x += m.Length * 14 + 18; }
        var notification = new Mse.Import.Ocr.PageLue(90, 0, mots);
        var p = AssembleurDossier.Assembler([Fixtures.Page("projet-budget", 2), Fixtures.Page("sigobe", 11), notification],
            ParametresExercice.Exercice2027, new Dictionary<int, TypePiece> { [90] = TypePiece.NotificationBudgetaire });
        var b = p.Budget.Single(x => x.Compte == "629131");
        Assert.Equal(8_000_000m, b.BudgetVote);
        Assert.Equal(8_000_000m, b.BudgetActuel);
        Assert.Equal(10920694m, b.DemandeEpn); // la demande reste celle du projet de l'EPN
        Assert.Contains((90, TypePiece.NotificationBudgetaire), p.Pages);
    }

    [Fact]
    public void Etat_des_recettes_dans_la_zone_execution_ecarte_sans_fausse_alerte()
    {
        var mots = new List<Mse.Import.Ocr.MotLu>();
        int x = 100;
        foreach (var m in new[] { "SITUATION", "D'EXECUTION", "DES", "RECETTES", "EPN", "2026" })
        { mots.Add(new(m, x, 100, m.Length * 14, 30, 92f)); x += m.Length * 14 + 18; }
        var p = AssembleurDossier.Assembler([new Mse.Import.Ocr.PageLue(5, 0, mots)], ParametresExercice.Exercice2027,
            new Dictionary<int, TypePiece> { [5] = TypePiece.EtatSigobe });
        Assert.Contains((5, TypePiece.Autre), p.Pages);
        Assert.DoesNotContain(p.Anomalies, a => a.Contains("Personnel"));
        Assert.Contains(p.Anomalies, a => a.Contains("recettes") && a.Contains("5"));
    }

    [Fact]
    public void Pages_classees_et_page_autre_ignoree()
    {
        var p = Dossier();
        Assert.Contains((81, TypePiece.Autre), p.Pages);
        Assert.Contains((2, TypePiece.ProjetBudget), p.Pages);
        Assert.Contains((36, TypePiece.Bulletin), p.Pages);
        Assert.Contains(p.Anomalies, a => a.Contains("648110"));
    }
}
