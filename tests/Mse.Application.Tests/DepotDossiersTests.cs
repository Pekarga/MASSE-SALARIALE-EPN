using Mse.Import;
using Mse.Calcul;
using Mse.Calcul.Fiche;
using Mse.Calcul.Glissements;
using Mse.Donnees;

namespace Mse.Application.Tests;

public sealed class DepotDossiersTests : IDisposable
{
    readonly string _chemin = Path.Combine(Path.GetTempPath(), $"mse-{Guid.NewGuid():N}.db");
    readonly MseContext _db;
    readonly DepotDossiers _depot;

    public DepotDossiersTests() { _db = MseContext.Ouvrir(_chemin); _depot = new DepotDossiers(_db); }

    public void Dispose()
    {
        _db.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(_chemin);
    }

    [Fact]
    public void Recherche_sans_accents_ni_casse()
    {
        _depot.AjouterEpn("CIT", "Côte d'Ivoire Tourisme", "Ministère du Tourisme", "", "EPIC");
        _depot.AjouterEpn("OIPR", "Office ivoirien des parcs et réserves", "Eaux et forêts", "", "EPA");
        Assert.Equal(["CIT"], _depot.ListerEpn("cote d'ivoire TOURISME").Select(e => e.Sigle));
        Assert.Equal(2, _depot.ListerEpn(null).Count);
    }

    [Fact]
    public void Sigle_en_double_refuse()
    {
        _depot.AjouterEpn("CIT", "Côte d'Ivoire Tourisme", "", "", "EPIC");
        var e = Assert.Throws<InvalidOperationException>(() => _depot.AjouterEpn("cit", "Autre", "", "", "EPA"));
        Assert.Contains("CIT", e.Message);
    }

    [Fact]
    public void Ouvrir_deux_fois_rend_le_meme_dossier()
    {
        var epn = _depot.AjouterEpn("CIT", "Côte d'Ivoire Tourisme", "", "", "EPIC");
        var d1 = _depot.Ouvrir(epn.Id, 2027);
        _depot.Enregistrer();
        Assert.Equal(d1.Id, _depot.Ouvrir(epn.Id, 2027).Id);
    }

    static AgentGlissement Agent(string m) => new(m, "AGENT", "", "A3", new DateOnly(2026, 7, 1), 1000, 1100, 40000m, 400000m);
    static BudgetLu Budget() => new("629131", 7_603_461m, 7_603_461m, 2_383_700m, 10_920_694m, []);

    [Fact]
    public void Montant_non_lu_ne_remplace_pas_la_valeur_saisie()
    {
        var epn = _depot.AjouterEpn("CIT", "Côte d'Ivoire Tourisme", "", "", "EPIC");
        var d = _depot.Ouvrir(epn.Id, 2027);
        AppliquerImport.Appliquer(d, [], [Budget()]);
        AppliquerImport.Appliquer(d, [], [Budget() with { Execution = null, DemandeEpn = 11_000_000m }]);
        var b = Assert.Single(d.Budget);
        Assert.Equal(2_383_700m, b.Execution);
        Assert.Equal(11_000_000m, b.DemandeEpn);
    }

    [Fact]
    public void Reimport_remplace_l_import_et_garde_la_saisie()
    {
        var epn = _depot.AjouterEpn("CIT", "Côte d'Ivoire Tourisme", "", "", "EPIC");
        var d = _depot.Ouvrir(epn.Id, 2027);
        d.Glissements.Add(new GlissementSaisi { Matricule = "999999Z", Nom = "SAISI A LA MAIN" });
        AppliquerImport.Appliquer(d, [Agent("100001A"), Agent("100002E")], [Budget()]);
        d.Budget.Single(b => b.Compte == "629131").Ajustement = 1_000_000m;
        d.Budget.Single(b => b.Compte == "629131").Observation = "vu";
        _depot.Enregistrer();

        AppliquerImport.Appliquer(d, [Agent("100001A"), Agent("100002E")], [Budget() with { DemandeEpn = 11_000_000m }]);
        _depot.Enregistrer();

        var relu = _depot.Ouvrir(epn.Id, 2027);
        Assert.Equal(3, relu.Glissements.Count);
        Assert.Contains(relu.Glissements, g => g.Matricule == "999999Z" && g.Origine == "saisie");
        var b = Assert.Single(relu.Budget);
        Assert.Equal(1_000_000m, b.Ajustement);
        Assert.Equal("vu", b.Observation);
        Assert.Equal(11_000_000m, b.DemandeEpn);
    }

    [Fact]
    public void Parametres_par_defaut_puis_modifies()
    {
        Assert.Equal(ParametresExercice.Exercice2027, _depot.Parametres(2027));
        _depot.EnregistrerParametres(ParametresExercice.Exercice2027 with { PointIndice = 240m });
        Assert.Equal(240m, _depot.Parametres(2027).PointIndice);
        Assert.Equal(2028, _depot.Parametres(2028).Annee);
    }
}
