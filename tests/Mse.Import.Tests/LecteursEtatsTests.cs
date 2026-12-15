using Mse.Import.Pieces;

namespace Mse.Import.Tests;

public class LecteursEtatsTests
{
    [Fact]
    public void Etat_glissements_apparie_les_quatre_agents()
    {
        var e = LecteurEtatGlissements.Lire(Fixtures.Page("etat-glissements", 29));
        Assert.Equal(4, e.Lignes.Count);
        var a1 = e.Lignes[0];
        Assert.Equal("100001A", a1.Matricule.Valeur);
        Assert.Equal("AGENTUN PRENOM UN", a1.Nom);
        Assert.Equal("A3", a1.CategorieAncienne);
        Assert.Equal("A3", a1.CategorieNouvelle);
        Assert.Equal(322170m, a1.SoldeBaseAncien);
        Assert.Equal(405047m, a1.SoldeBaseNouveau);
        // Agent 3 : matricule « 100 8427 » illisible, apparié par le nom ; promu B3 → A3.
        var a3 = e.Lignes[2];
        Assert.Null(a3.Matricule.Valeur);
        Assert.NotNull(a3.Matricule.Anomalie);
        Assert.Equal("B3", a3.CategorieAncienne);
        Assert.Equal("A3", a3.CategorieNouvelle);
        Assert.Equal(277813m, a3.SoldeBaseNouveau);
        // Agent 4 : la lettre « C » du matricule n'est pas la catégorie.
        Assert.Equal("100004C", e.Lignes[3].Matricule.Valeur);
        Assert.Equal("B3", e.Lignes[3].CategorieAncienne);
    }

    [Fact]
    public void Etat_glissements_sous_totaux_verifies()
    {
        var e = LecteurEtatGlissements.Lire(Fixtures.Page("etat-glissements", 29));
        Assert.Equal(1238487m, e.Lignes.Sum(l => l.SoldeBaseAncien ?? 0));
        Assert.DoesNotContain(e.Anomalies, a => a.Contains("sous-total", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Projet_de_budget_dotation_et_demande()
    {
        var p = LecteurProjetBudget.Lire(Fixtures.Page("projet-budget", 2));
        decimal? Val(IReadOnlyList<MontantLu> l, string c) => l.FirstOrDefault(m => m.Compte == c)?.Montant.Valeur;
        Assert.Equal(7603461m, Val(p.BudgetActuel, "629131"));
        Assert.Equal(7603461m, Val(p.BudgetVote, "629131"));
        Assert.Equal(10920694m, Val(p.Demande, "629131"));
        Assert.Equal(62802480m, Val(p.Demande, "629139"));
        Assert.Equal(39578664m, Val(p.Demande, "664320"));
        // 664310 : « 31 464 07 » puis « 5 » sur le scan, illisible plutôt que faux.
        Assert.Null(Val(p.Demande, "664310"));
        Assert.Contains(p.Anomalies, a => a.StartsWith("664310 : demande"));
        Assert.DoesNotContain(p.Anomalies, a => a.Contains("Sous-total Taxes", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Projet_de_budget_montant_illisible_signale()
    {
        var p = LecteurProjetBudget.Lire(Fixtures.Page("projet-budget", 2));
        // 648110 : la dotation 2026 est illisible sur le scan (« DES »).
        Assert.DoesNotContain(p.BudgetActuel, m => m.Compte == "648110" && m.Montant.Valeur != 0);
        Assert.Contains(p.Anomalies, a => a.Contains("648110"));
    }

    [Fact]
    public void Sigobe_execution_engagements_vises()
    {
        var s = LecteurSigobe.Lire(Fixtures.Page("sigobe", 11));
        Assert.Equal(new DateOnly(2026, 7, 2), s.DateComptable);
        Assert.Equal(132500000m, s.Execution.Single(m => m.Compte == "665950").Montant.Valeur);
        Assert.Equal(6989525m, s.Execution.Single(m => m.Compte == "669900-1").Montant.Valeur);
        // Hors personnel : ignoré.
        Assert.DoesNotContain(s.Execution, m => m.Compte.Contains("617400"));
        // « 7.616734 » : illisible.
        Assert.DoesNotContain(s.Execution, m => m.Compte == "663990-1");
        Assert.Contains(s.Anomalies, a => a.Contains("663990"));
    }
}
