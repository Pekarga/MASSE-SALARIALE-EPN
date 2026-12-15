using Microsoft.EntityFrameworkCore;
using Mse.Calcul.Sorties;
using Mse.Donnees;

namespace Mse.Donnees.Tests;

public sealed class PersistanceTests : IDisposable
{
    readonly string _chemin = Path.Combine(Path.GetTempPath(), $"mse-{Guid.NewGuid():N}.db");

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(_chemin);
    }

    [Fact]
    public void Dossier_relu_a_l_identique()
    {
        int id;
        using (var db = MseContext.Ouvrir(_chemin))
        {
            var epn = new Epn { Sigle = "CIT", Nom = "Côte d'Ivoire Tourisme", Section = "Tourisme", Type = "EPIC" };
            var d = new DossierEpn { Epn = epn, Annee = 2027 };
            d.Glissements.Add(new GlissementSaisi { Matricule = "251272M", Nom = "YOMAN", Categorie = "A3",
                DateEffet = new DateOnly(2026, 7, 1), AncienIndice = 1000, NouvelIndice = 1100, Its = 40000m, BrutImposable = 400000m });
            d.Sorties.Add(new SortieSaisie { Matricule = "1", Nom = "X", Categorie = "B3", Motif = MotifSortie.Deces, Mois = 12m,
                SoldeBase = 300000m, PrimesMensuelles = new() { ["663100"] = 50000m } });
            d.Budget.Add(new BudgetSaisi { Compte = "629131", BudgetActuel = 1_000_000m, DemandeEpn = 1_000_000m });
            db.Dossiers.Add(d);
            db.SaveChanges();
            id = d.Id;
        }
        using (var db = MseContext.Ouvrir(_chemin))
        {
            var d = db.Dossiers.Include(x => x.Epn).Include(x => x.Glissements).Include(x => x.Sorties).Include(x => x.Budget).Single(x => x.Id == id);
            Assert.Equal("CIT", d.Epn.Sigle);
            var g = Assert.Single(d.Glissements);
            Assert.Equal(new DateOnly(2026, 7, 1), g.DateEffet);
            Assert.Equal(40000m, g.Its);
            Assert.Equal(1_000_000m, Assert.Single(d.Budget).BudgetActuel);
            var s = Assert.Single(d.Sorties);
            Assert.Equal(MotifSortie.Deces, s.Motif);
            Assert.Equal(50000m, s.PrimesMensuelles["663100"]);
            Assert.Equal(1100, g.VersCalcul().NouvelIndice);
        }
    }

    [Fact]
    public void Referentiel_143_EPN_une_seule_fois()
    {
        using var db = MseContext.Ouvrir(_chemin);
        Assert.Equal(143, ReferentielEpn.Initialiser(db));
        Assert.Equal(0, ReferentielEpn.Initialiser(db));
        Assert.Equal(143, db.Epns.Count());
        Assert.Equal("103 PRESIDENCE DE LA REPUBLIQUE", db.Epns.Single(e => e.Sigle == "CEPICI").Section);
    }

    [Fact]
    public void Chemin_par_defaut_dans_le_profil()
        => Assert.EndsWith(Path.Combine("MasseSalarialeEpn", "mse.db"), MseContext.CheminParDefaut);
}
