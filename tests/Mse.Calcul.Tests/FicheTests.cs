using Mse.Calcul.Comptes;
using Mse.Calcul.Fiche;

namespace Mse.Calcul.Tests;

public class FicheTests
{
    static IReadOnlyDictionary<string, MontantCompte> D(params MontantCompte[] m) => m.ToDictionary(x => x.Compte);

    static IReadOnlyList<LigneFicheCalculee> Fiche() => CalculFiche.Calculer(
        [new SaisieBudget("629131", 1_100_000m, 1_000_000m, 450_000m, 0m, 1_000_000m, null),
         new SaisieBudget("629132", 0m, 300_000m, 0m, 10_000m, 0m, "à revoir")],
        D(new MontantCompte("629131", 0m, 49_680m)),
        D(new MontantCompte("629131", 1_000m, 4_799m)));

    [Fact]
    public void Fiche_ligne_compte()
    {
        var l = Fiche().Single(x => x.Code == "629131");
        Assert.Equal(49_680m, l.Sorties);
        Assert.Equal(5_799m, l.Entrees);
        Assert.Equal(956_119m, l.Resultat);
        Assert.Equal(956_119m, l.Projet);
        Assert.Equal(-43_881m, l.Ecart);
    }

    [Fact]
    public void Fiche_sous_total_taxes()
    {
        var f = Fiche();
        var st = f.Single(x => x.Libelle == "Sous-Total Taxes et impôts directs");
        Assert.Equal(1_300_000m, st.BudgetActuel);
        Assert.Equal(956_119m + 310_000m, st.Projet);
        Assert.Equal(st.Projet, f[^1].Projet); // total général = seul bloc renseigné
        Assert.Equal(st.Projet, f[0].Projet);  // « Charges fiscales et sociales » somme des sous-totaux suivants
    }

    [Fact]
    public void Fiche_compte_absent_a_zero()
    {
        var l = Fiche().Single(x => x.Code == "661100");
        Assert.Equal(0m, l.Projet);
        Assert.Equal(0m, l.BudgetActuel);
    }

    [Fact]
    public void Fiche_montant_sur_compte_hors_plan_refuse()
        => Assert.Throws<ArgumentException>(() => CalculFiche.Calculer([], D(new MontantCompte("999999", 0m, 1m)), D()));
}
