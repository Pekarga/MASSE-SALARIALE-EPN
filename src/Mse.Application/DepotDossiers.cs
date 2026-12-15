using Microsoft.EntityFrameworkCore;
using Mse.Calcul;
using Mse.Donnees;
using Mse.Import.Pieces;

namespace Mse.Application;

/// <summary>Accès à la base locale : EPN, dossiers par exercice, paramètres.</summary>
public sealed class DepotDossiers(MseContext db)
{
    public MseContext Base => db;

    /// <summary>EPN dont le sigle, le nom ou la section contient la recherche (sans accents ni casse), triés par sigle.</summary>
    public IReadOnlyList<Epn> ListerEpn(string? recherche)
    {
        var tous = db.Epns.AsNoTracking().OrderBy(e => e.Sigle).ToList();
        if (string.IsNullOrWhiteSpace(recherche)) return tous;
        var r = Classement.Normaliser(recherche.Trim());
        return tous.Where(e => Classement.Normaliser($"{e.Sigle} {e.Nom} {e.Section}").Contains(r)).ToList();
    }

    public Epn AjouterEpn(string sigle, string nom, string section, string programme, string type)
    {
        sigle = sigle.Trim().ToUpperInvariant();
        if (sigle.Length == 0) throw new InvalidOperationException("Le sigle de l'EPN est obligatoire.");
        if (db.Epns.Any(e => e.Sigle.ToUpper() == sigle))
            throw new InvalidOperationException($"Un EPN porte déjà le sigle {sigle}.");
        var epn = new Epn { Sigle = sigle, Nom = nom.Trim(), Section = section.Trim(), Programme = programme.Trim(), Type = type.Trim() };
        db.Epns.Add(epn);
        db.SaveChanges();
        return epn;
    }

    /// <summary>Dossier de l'EPN pour l'exercice, créé vide s'il n'existe pas encore.</summary>
    public DossierEpn Ouvrir(int epnId, int annee)
    {
        var d = db.Dossiers.Include(x => x.Epn).Include(x => x.Glissements).Include(x => x.Sorties)
                  .Include(x => x.Primes).Include(x => x.Budget)
                  .SingleOrDefault(x => x.EpnId == epnId && x.Annee == annee);
        if (d is not null) return d;
        d = new DossierEpn { EpnId = epnId, Epn = db.Epns.Find(epnId)!, Annee = annee };
        db.Dossiers.Add(d);
        db.SaveChanges();
        return d;
    }

    public void Enregistrer() => db.SaveChanges();

    /// <summary>Paramètres saisis pour l'exercice ; à défaut, les valeurs 2027 appliquées à cette année.</summary>
    public ParametresExercice Parametres(int annee)
    {
        var s = db.Parametres.AsNoTracking().SingleOrDefault(x => x.Annee == annee);
        return s is null
            ? ParametresExercice.Exercice2027 with { Annee = annee }
            : new(s.Annee, s.PointIndice, s.TauxResidence, s.TauxCgraePatronal, s.TauxCgraeSalarie, s.TauxIs, s.TauxTa, s.TauxTfpc);
    }

    public void EnregistrerParametres(ParametresExercice p)
    {
        var s = db.Parametres.SingleOrDefault(x => x.Annee == p.Annee);
        if (s is null) db.Parametres.Add(s = new ParametresSaisis { Annee = p.Annee });
        (s.PointIndice, s.TauxResidence, s.TauxCgraePatronal, s.TauxCgraeSalarie, s.TauxIs, s.TauxTa, s.TauxTfpc) =
            (p.PointIndice, p.TauxResidence, p.TauxCgraePatronal, p.TauxCgraeSalarie, p.TauxIs, p.TauxTa, p.TauxTfpc);
        db.SaveChanges();
    }
}
