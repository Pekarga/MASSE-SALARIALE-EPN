using Mse.Import.Pieces;

namespace Mse.Import.Tests;

public class LecteursAgentTests
{
    [Fact]
    public void Bulletin_lu()
    {
        var b = LecteurBulletin.Lire(Fixtures.Page("bulletin-agent1", 36));
        Assert.Equal(36, b.Page);
        Assert.Equal("100001A", b.Matricule.Valeur);
        Assert.Equal("AGENTUN PRENOM UN", b.Nom.Valeur);
        Assert.Equal("A3", b.Categorie.Valeur);
        Assert.Equal(1380, b.Indice.Valeur);
        Assert.Equal(322170m, b.SoldeBase.Valeur);
        Assert.Equal(42804m, b.Its.Valeur);
        Assert.Equal(370465m, b.BrutImposable.Valeur);
        Assert.Equal(20000m, b.PrimesParCompte["663500"]);
    }

    [Fact]
    public void Bulletin_montant_illisible_signale()
    {
        var b = LecteurBulletin.Lire(Fixtures.Page("bulletin-agent1", 36));
        Assert.False(b.PrimesParCompte.ContainsKey("663200")); // « 50.00 » au lieu de 60.000
        Assert.Contains(b.Anomalies, a => a.Contains("271"));
    }

    [Fact]
    public void Acte_lu()
    {
        var a = LecteurActe.Lire(Fixtures.Page("acte-agent1", 35));
        Assert.Contains("100001A", a.Matricules);
        Assert.Equal(1735, a.NouvelIndice.Valeur);
    }

    [Fact]
    public void Certificat_date_de_prise_de_service()
    {
        var a = LecteurActe.Lire(Fixtures.Page("certificat-agent1", 32));
        Assert.Contains("100001A", a.Matricules);
        Assert.Equal(new DateOnly(2023, 9, 6), a.DateEffet.Valeur);
        Assert.Null(a.NouvelIndice.Valeur);
    }
}
