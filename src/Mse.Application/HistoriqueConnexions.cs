using System.Globalization;

namespace Mse.Application;

/// <summary>
/// Dates d'ouverture de l'application sur ce poste, affichées dans le bandeau d'accueil (« Dernières connexions »).
/// Un fichier texte à côté de la base ; une ligne illisible est ignorée.
/// </summary>
public sealed class HistoriqueConnexions(string chemin)
{
    const int Garder = 20;
    static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");

    public void Noter(DateTime quand)
    {
        var lignes = Lire().Append(quand).OrderByDescending(d => d).Take(Garder)
            .Select(d => d.ToString("o", CultureInfo.InvariantCulture));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(chemin))!);
        File.WriteAllLines(chemin, lignes);
    }

    public IReadOnlyList<string> Dernieres(int n) =>
        Lire().OrderByDescending(d => d).Take(n).Select(d => d.ToString("HH'h'mm dddd d MMMM yyyy", Fr)).ToList();

    IEnumerable<DateTime> Lire()
    {
        if (!File.Exists(chemin)) return [];
        try
        {
            return File.ReadAllLines(chemin)
                .Select(l => DateTime.TryParse(l, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var d) ? d : (DateTime?)null)
                .OfType<DateTime>().ToList();
        }
        catch (IOException) { return []; }
    }
}
