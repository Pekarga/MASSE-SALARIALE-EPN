using Mse.Calcul;
using Mse.Calcul.Sorties;
using Mse.Donnees;

namespace Mse.Application.Tests;

public class CalculDossierTests
{
    static DossierEpn Dossier()
    {
        var d = new DossierEpn { Annee = 2027 };
        d.Glissements.Add(new GlissementSaisi
        {
            Matricule = "100001A", Nom = "AGENT UN", Categorie = "A3", DateEffet = new DateOnly(2026, 7, 1),
            AncienIndice = 1000, NouvelIndice = 1100, Its = 40000m, BrutImposable = 400000m,
        });
        d.Sorties.Add(new SortieSaisie
        {
            Matricule = "200002B", Nom = "RETRAITE", Categorie = "A3", Motif = MotifSortie.Retraite,
            SoldeBase = 300000m, Its = 30000m, BrutImposable = 400000m,
        });
        d.Primes.Add(new PrimeSaisie { Matricule = "300003C", Nom = "PRIME", Compte = "663910", AncienMontant = 100000m, NouveauMontant = 60000m });
        d.Budget.Add(new BudgetSaisi { Compte = "629131", BudgetActuel = 1_000_000m, DemandeEpn = 1_000_000m });
        return d;
    }

    [Fact]
    public void Glissement_en_entree_et_dans_la_fiche()
    {
        var r = CalculDossier.Calculer(Dossier(), ParametresExercice.Exercice2027);
        Assert.Empty(r.Erreurs);
        Assert.Equal(5799m, r.EntreesParCompte["629131"].Total);
        var l = r.Fiche.Single(x => x.Code == "629131");
        Assert.Equal(5799m, l.Entrees);
        Assert.Equal(1_000_000m - l.Sorties + 5799m, l.Resultat);
        Assert.Single(r.Glissements);
    }

    [Fact]
    public void Retraite_et_baisse_de_prime_en_sortie()
    {
        var r = CalculDossier.Calculer(Dossier(), ParametresExercice.Exercice2027);
        Assert.True(r.SortiesParCompte["661100"].Total > 0);
        Assert.True(r.SortiesParCompte["663910"].Total > 0);
        Assert.False(r.EntreesParCompte.ContainsKey("663910"));
    }

    [Fact]
    public void Glissement_incomplet_exclu_et_nomme()
    {
        var d = Dossier();
        d.Glissements.Add(new GlissementSaisi { Matricule = "100002E", Nom = "AGENT DEUX", Categorie = "A4", AncienIndice = 0, NouvelIndice = 1200 });
        var r = CalculDossier.Calculer(d, ParametresExercice.Exercice2027);
        Assert.Single(r.Glissements);
        Assert.Contains(r.Erreurs, e => e.Contains("100002E"));
        Assert.Equal(5799m, r.EntreesParCompte["629131"].Total);
    }

    [Fact]
    public void Compte_budget_hors_fiche_signale_sans_exception()
    {
        var d = Dossier();
        d.Budget.Add(new BudgetSaisi { Compte = "999999", BudgetActuel = 5m });
        var r = CalculDossier.Calculer(d, ParametresExercice.Exercice2027);
        Assert.Contains(r.Erreurs, e => e.Contains("999999"));
        Assert.NotEmpty(r.Fiche);
    }

    [Fact]
    public void Prime_sur_compte_vide_exclue_des_montants_par_compte()
    {
        var d = Dossier();
        d.Primes.Add(new PrimeSaisie { Matricule = "400004D", Nom = "VIDE", Compte = "", AncienMontant = 0m, NouveauMontant = 10000m });
        var r = CalculDossier.Calculer(d, ParametresExercice.Exercice2027);
        Assert.DoesNotContain("", r.EntreesParCompte.Keys);
        Assert.DoesNotContain("", r.SortiesParCompte.Keys);
        Assert.NotEmpty(r.Erreurs);
        Mse.Etats.ExportExcel.Recap(Path.GetTempFileName() + ".xlsx", "X", "X", 2027, r.SortiesParCompte, r.EntreesParCompte);
    }

    [Fact]
    public void Ligne_vide_nommee_par_son_rang_et_son_onglet()
    {
        var d = Dossier();
        d.Glissements.Add(new GlissementSaisi());
        var r = CalculDossier.Calculer(d, ParametresExercice.Exercice2027);
        Assert.Contains(r.Erreurs, e => e.StartsWith("Glissements (onglet 3), ligne 2 sans matricule ni nom :"));
    }
}

