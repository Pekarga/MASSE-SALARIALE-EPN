using Mse.Application;
using Mse.Donnees;

namespace Mse.Presentation.Tests;

/// <summary>Base SQLite temporaire et dialogues factices.</summary>
public abstract class Base : IDisposable
{
    readonly string _chemin = Path.Combine(Path.GetTempPath(), $"mse-{Guid.NewGuid():N}.db");
    protected readonly string Dossier = Directory.CreateTempSubdirectory("mse-export-").FullName;
    protected readonly MseContext Db;
    protected readonly DepotDossiers Depot;
    protected readonly DialoguesFactices Dialogues = new();

    protected Base() { Db = MseContext.Ouvrir(_chemin); Depot = new DepotDossiers(Db); }

    public void Dispose()
    {
        Db.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(_chemin);
        Directory.Delete(Dossier, true);
    }

    protected DossierViewModel OuvrirCit()
    {
        var epn = Depot.AjouterEpn("CIT", "Côte d'Ivoire Tourisme", "Tourisme", "", "EPIC");
        return new DossierViewModel(Depot, Depot.Ouvrir(epn.Id, 2027), null, Dialogues);
    }
}

public sealed class DialoguesFactices : IDialogues
{
    public IReadOnlyList<string> Pdfs = [];
    public string? DossierChoisi;
    public readonly List<string> Erreurs = [];
    public readonly List<string> Informations = [];
    public IReadOnlyList<string> ChoisirPdfs(string titre) => Pdfs;
    public string? ChoisirDossier() => DossierChoisi;
    public void Erreur(string message) => Erreurs.Add(message);
    public void Information(string message) => Informations.Add(message);
}
