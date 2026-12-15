using System.Reflection;

namespace Mse.Donnees;

/// <summary>Liste des 143 EPN du récap 2027 (sigle et section), embarquée dans l'appli.</summary>
public static class ReferentielEpn
{
    /// <summary>Ajoute les EPN de la liste absents de la base. Renvoie le nombre ajouté.</summary>
    public static int Initialiser(MseContext db)
    {
        var existants = db.Epns.Select(e => e.Sigle).ToHashSet();
        int ajoutes = 0;
        foreach (var (sigle, section) in Lire())
        {
            if (!existants.Add(sigle)) continue;
            db.Epns.Add(new Epn { Sigle = sigle, Nom = sigle, Section = section });
            ajoutes++;
        }
        db.SaveChanges();
        return ajoutes;
    }

    static IEnumerable<(string Sigle, string Section)> Lire()
    {
        using var flux = Assembly.GetExecutingAssembly().GetManifestResourceStream("Mse.Donnees.Ressources.epn.csv")!;
        using var lecteur = new StreamReader(flux);
        lecteur.ReadLine(); // en-tête
        while (lecteur.ReadLine() is { } ligne)
        {
            var champs = ligne.Split(';', 2);
            if (champs.Length == 2) yield return (champs[0].Trim().Trim('"'), champs[1].Trim().Trim('"'));
        }
    }
}
