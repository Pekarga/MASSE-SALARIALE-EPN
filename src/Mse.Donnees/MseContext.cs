using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Mse.Donnees;

/// <summary>Base locale SQLite du poste du chargé d'étude.</summary>
public class MseContext(DbContextOptions<MseContext> options) : DbContext(options)
{
    public DbSet<Epn> Epns => Set<Epn>();
    public DbSet<DossierEpn> Dossiers => Set<DossierEpn>();
    public DbSet<ParametresSaisis> Parametres => Set<ParametresSaisis>();

    public static string CheminParDefaut => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MasseSalarialeEpn", "mse.db");

    /// <summary>Ouvre (ou crée) la base et applique les migrations.</summary>
    public static MseContext Ouvrir(string chemin)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(chemin))!);
        var options = new DbContextOptionsBuilder<MseContext>().UseSqlite($"Data Source={chemin}").Options;
        var db = new MseContext(options);
        db.Database.Migrate();
        return db;
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Epn>().HasIndex(e => e.Sigle).IsUnique();
        b.Entity<ParametresSaisis>().Property(x => x.Annee).ValueGeneratedNever();
        b.Entity<DossierEpn>().HasIndex(d => new { d.EpnId, d.Annee }).IsUnique();
        b.Entity<DossierEpn>().HasMany(d => d.Glissements).WithOne().HasForeignKey(x => x.DossierEpnId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<DossierEpn>().HasMany(d => d.Sorties).WithOne().HasForeignKey(x => x.DossierEpnId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<DossierEpn>().HasMany(d => d.Primes).WithOne().HasForeignKey(x => x.DossierEpnId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<DossierEpn>().HasMany(d => d.Budget).WithOne().HasForeignKey(x => x.DossierEpnId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<SortieSaisie>().Property(s => s.PrimesMensuelles).HasConversion(
            v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null),
            v => JsonSerializer.Deserialize<Dictionary<string, decimal>>(v, (JsonSerializerOptions?)null) ?? new(),
            new ValueComparer<Dictionary<string, decimal>>(
                (a, c) => JsonSerializer.Serialize(a, (JsonSerializerOptions?)null) == JsonSerializer.Serialize(c, (JsonSerializerOptions?)null),
                v => JsonSerializer.Serialize(v, (JsonSerializerOptions?)null).GetHashCode(),
                v => new Dictionary<string, decimal>(v)));
    }
}

/// <summary>Pour les outils EF (dotnet ef migrations).</summary>
public class MseContextFactory : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<MseContext>
{
    public MseContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<MseContext>().UseSqlite("Data Source=conception.db").Options);
}
