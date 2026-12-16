namespace Mse.Application.Tests;

public class HistoriqueConnexionsTests : IDisposable
{
    readonly string _chemin = Path.Combine(Path.GetTempPath(), $"connexions-{Guid.NewGuid():N}.txt");
    public void Dispose() => File.Delete(_chemin);

    [Fact]
    public void Cinq_dernieres_connexions_les_plus_recentes_d_abord()
    {
        var h = new HistoriqueConnexions(_chemin);
        for (int i = 0; i < 7; i++) h.Noter(new DateTime(2026, 12, 15, 10 + i, 12, 0));
        var d = new HistoriqueConnexions(_chemin).Dernieres(5);
        Assert.Equal(5, d.Count);
        Assert.Equal("16h12 mardi 15 décembre 2026", d[0]);
        Assert.Equal("12h12 mardi 15 décembre 2026", d[4]);
    }

    [Fact]
    public void Fichier_absent_ou_illisible_sans_erreur()
    {
        Assert.Empty(new HistoriqueConnexions(_chemin).Dernieres(5));
        File.WriteAllText(_chemin, "n'importe quoi\n");
        Assert.Empty(new HistoriqueConnexions(_chemin).Dernieres(5));
    }
}
