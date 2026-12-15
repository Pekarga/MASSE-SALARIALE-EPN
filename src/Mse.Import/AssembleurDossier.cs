using Mse.Calcul;
using Mse.Calcul.Fiche;
using Mse.Calcul.Glissements;
using Mse.Import.Ocr;
using Mse.Import.Pieces;

namespace Mse.Import;

/// <summary>
/// Rassemble les pièces lues en une proposition d'import. Règles (ABDEL, 15/12) : un glissement par agent de l'état des
/// glissements ; ancien indice, ITS et brut imposable lus sur son bulletin ; nouvel indice et date d'effet sur son acte
/// (à défaut de date, celle du certificat de prise de service) ; l'état des glissements sert seulement au contrôle.
/// </summary>
public static class AssembleurDossier
{
    public static PropositionImport Assembler(IEnumerable<PageLue> pages, ParametresExercice p)
    {
        var classees = pages.Select(pg => (Page: pg, Type: Classement.Classer(pg))).ToList();
        var anomalies = new List<string>();

        var bulletins = classees.Where(c => c.Type == TypePiece.Bulletin).Select(c => LecteurBulletin.Lire(c.Page)).ToList();
        var actes = classees.Where(c => c.Type == TypePiece.Acte).Select(c => LecteurActe.Lire(c.Page)).ToList();
        var etats = classees.Where(c => c.Type == TypePiece.EtatGlissements).Select(c => LecteurEtatGlissements.Lire(c.Page)).ToList();
        foreach (var e in etats) anomalies.AddRange(e.Anomalies.Select(a => $"État des glissements p. {e.Page} : {a}"));

        var glissements = etats.SelectMany(e => e.Lignes.Select(l => Glissement(l, e.Page, bulletins, actes, p))).ToList();

        var budget = Budget(classees, anomalies);
        return new(glissements, budget, classees.Select(c => (c.Page.Numero, c.Type)).ToList(), anomalies);
    }

    static GlissementPropose Glissement(LigneEtatGlissement l, int pageEtat, List<BulletinLu> bulletins, List<ActeLu> actes, ParametresExercice p)
    {
        var anomalies = new List<string>();
        var pagesSource = new List<int>();
        string? matricule = l.Matricule.Valeur;
        if (matricule is null) anomalies.Add($"Matricule illisible sur l'état des glissements (p. {pageEtat})");

        var bulletin = bulletins.FirstOrDefault(b => matricule is not null && b.Matricule.Valeur == matricule)
                       ?? bulletins.FirstOrDefault(b => b.Nom.Valeur is not null && b.Nom.Valeur == l.Nom);
        if (bulletin is null) anomalies.Add("Ancien indice : bulletin introuvable dans le dossier");
        else
        {
            pagesSource.Add(bulletin.Page);
            matricule ??= bulletin.Matricule.Valeur;
            anomalies.AddRange(bulletin.Anomalies.Select(a => $"Bulletin p. {bulletin.Page} : {a}"));
        }

        var siens = actes.Where(a => matricule is not null && a.Matricules.Contains(matricule)).ToList();
        var acte = siens.Where(a => a.NouvelIndice.Valeur is not null).OrderByDescending(a => a.DateEffet.Valeur).FirstOrDefault();
        DateOnly? effet = acte?.DateEffet.Valeur;
        if (acte is null) anomalies.Add("Nouvel indice : acte introuvable dans le dossier");
        else pagesSource.Add(acte.Page);
        if (effet is null)
        {
            var certificat = siens.Where(a => a.NouvelIndice.Valeur is null && a.DateEffet.Valeur is not null)
                                  .OrderByDescending(a => a.DateEffet.Valeur).FirstOrDefault();
            if (certificat is not null)
            {
                effet = certificat.DateEffet.Valeur;
                pagesSource.Add(certificat.Page);
                anomalies.Add($"Date d'effet prise sur le certificat de prise de service (p. {certificat.Page}), à vérifier");
            }
            else anomalies.Add("Date d'effet introuvable");
        }

        int ai = bulletin?.Indice.Valeur ?? 0, ni = acte?.NouvelIndice.Valeur ?? 0;
        if (ai > 0 && ni > 0 && l.SoldeBaseAncien is { } sa && l.SoldeBaseNouveau is { } sn)
        {
            decimal calcule = (ni - ai) * p.PointIndice, etat = sn - sa;
            if (Math.Abs(calcule - etat) > 1m)
                anomalies.Add($"Contrôle : écart de {calcule - etat:N0} F entre (NI − AI) × point ({calcule:N0}) et l'état des glissements ({etat:N0})");
        }

        var agent = new AgentGlissement(
            matricule ?? "",
            bulletin?.Nom.Valeur ?? l.Nom,
            "",
            string.IsNullOrEmpty(l.CategorieNouvelle) ? bulletin?.Categorie.Valeur ?? l.CategorieAncienne : l.CategorieNouvelle,
            effet, ai, ni,
            bulletin?.Its.Valeur ?? 0,
            bulletin?.BrutImposable.Valeur ?? 0);
        return new(agent, pagesSource.Distinct().ToList(), anomalies);
    }

    static List<SaisieBudget> Budget(List<(PageLue Page, TypePiece Type)> classees, List<string> anomalies)
    {
        var vote = new Dictionary<string, decimal>();
        var actuel = new Dictionary<string, decimal>();
        var demande = new Dictionary<string, decimal>();
        var execution = new Dictionary<string, decimal>();
        foreach (var (page, type) in classees)
        {
            if (type == TypePiece.ProjetBudget)
            {
                var pb = LecteurProjetBudget.Lire(page);
                foreach (var m in pb.BudgetVote) vote[m.Compte] = m.Montant.Valeur;
                foreach (var m in pb.BudgetActuel) actuel[m.Compte] = m.Montant.Valeur;
                foreach (var m in pb.Demande) demande[m.Compte] = m.Montant.Valeur;
                anomalies.AddRange(pb.Anomalies.Select(a => $"Projet de budget p. {page.Numero} : {a}"));
            }
            else if (type == TypePiece.EtatSigobe)
            {
                var s = LecteurSigobe.Lire(page);
                foreach (var m in s.Execution) execution[m.Compte] = m.Montant.Valeur;
                anomalies.AddRange(s.Anomalies.Select(a => $"État SIGOBE p. {page.Numero} : {a}"));
            }
        }
        var comptes = vote.Keys.Concat(actuel.Keys).Concat(demande.Keys).Concat(execution.Keys).Distinct();
        return comptes.Select(c => new SaisieBudget(c,
            vote.GetValueOrDefault(c), actuel.GetValueOrDefault(c), execution.GetValueOrDefault(c), 0m,
            demande.GetValueOrDefault(c), null)).ToList();
    }
}
