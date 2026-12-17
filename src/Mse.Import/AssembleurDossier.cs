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
    /// <summary>Confiance OCR moyenne (0 à 100) en dessous de laquelle une page est signalée.</summary>
    public const float ConfianceMinimale = 60f;

    /// <param name="typesImposes">Pages déposées dans une zone typée (situation d'exécution, arrêté…) : leur type n'est pas deviné.</param>
    public static PropositionImport Assembler(IEnumerable<PageLue> pages, ParametresExercice p,
        IReadOnlyDictionary<int, TypePiece>? typesImposes = null)
    {
        var anomalies = new List<string>();
        var classees = pages.Select(pg => (Page: pg,
            Type: typesImposes is not null && typesImposes.TryGetValue(pg.Numero, out var t) ? t : Classement.Classer(pg))).ToList();
        // L'état SIGOBE des recettes peut arriver dans la zone « Situation d'exécution » : seules les dépenses
        // de personnel servent ici, la page est écartée et signalée une fois.
        for (int i = 0; i < classees.Count; i++)
        {
            var (pg, type) = classees[i];
            if (type != TypePiece.EtatSigobe) continue;
            var texte = Classement.Normaliser(string.Join(" ", pg.Mots.Select(m => m.Texte)));
            if (texte.Contains("RECETTE") && !texte.Contains("PERSONNEL"))
            {
                classees[i] = (pg, TypePiece.Autre);
                anomalies.Add($"Page {pg.Numero} : état des recettes, non utilisé (seules les dépenses de personnel comptent)");
            }
        }
        foreach (var (pg, _) in classees)
        {
            if (pg.Mots.Count == 0) anomalies.Add($"Page {pg.Numero} : aucun texte lu (page blanche ou image illisible)");
            else if (pg.Mots.Average(m => m.Confiance) < ConfianceMinimale)
                anomalies.Add($"Page {pg.Numero} : lecture peu fiable ({pg.Mots.Average(m => m.Confiance):0} %), à vérifier sur le scan");
        }

        var bulletins = classees.Where(c => c.Type == TypePiece.Bulletin).Select(c => LecteurBulletin.Lire(c.Page)).ToList();
        var actes = classees.Where(c => c.Type == TypePiece.Acte).Select(c => LecteurActe.Lire(c.Page)).ToList();
        var etats = classees.Where(c => c.Type == TypePiece.EtatGlissements).Select(c => LecteurEtatGlissements.Lire(c.Page)).ToList();
        foreach (var e in etats) anomalies.AddRange(e.Anomalies.Select(a => $"État des glissements p. {e.Page} : {a}"));

        var glissements = new List<GlissementPropose>();
        foreach (var g in etats.SelectMany(e => e.Lignes.Select(l => Glissement(l, e.Page, bulletins, actes, p))))
        {
            // Un même agent repris deux fois (état en double, état sur deux pages) ne doit compter qu'une fois.
            static string Cle(GlissementPropose x) => x.Agent.Matricule != "" ? x.Agent.Matricule : "nom:" + x.Agent.Nom;
            if (glissements.Any(x => Cle(x) == Cle(g)))
            {
                anomalies.Add($"Agent {(g.Agent.Matricule != "" ? g.Agent.Matricule : g.Agent.Nom)} présent plusieurs fois dans l'état des glissements : repris une seule fois");
                continue;
            }
            glissements.Add(g);
        }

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
            if (bulletin.Matricule.Valeur is { } mb && mb != matricule)
            {
                if (matricule is not null)
                    anomalies.Add($"Matricule lu {matricule} sur l'état et {mb} sur le bulletin (même nom) : celui du bulletin est retenu");
                matricule = mb;
            }
            anomalies.AddRange(bulletin.Anomalies.Select(a => $"Bulletin p. {bulletin.Page} : {a}"));
        }

        var siens = actes.Where(a => matricule is not null && a.Matricules.Contains(matricule)).ToList();
        var acte = siens.Where(a => a.NouvelIndice.Valeur is not null).OrderByDescending(a => a.DateEffet.Valeur).FirstOrDefault();
        DateOnly? effet = acte?.DateEffet.Valeur;
        if (acte is null) anomalies.Add("Nouvel indice : acte introuvable dans le dossier");
        else
        {
            pagesSource.Add(acte.Page);
            if (acte.Matricules.Count > 1)
                anomalies.Add($"L'acte p. {acte.Page} concerne plusieurs agents : vérifier que l'indice {acte.NouvelIndice.Valeur} est bien le sien");
        }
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
        if (ai > 0 && ni > 0 && ni <= ai)
            anomalies.Add($"Le nouvel indice {ni} n'est pas supérieur à l'ancien {ai} : acte ou bulletin à vérifier");
        if (ai > 0 && ni > 0 && (l.SoldeBaseAncien is null || l.SoldeBaseNouveau is null))
            anomalies.Add("Contrôle impossible : solde de base illisible sur l'état des glissements");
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

    static List<BudgetLu> Budget(List<(PageLue Page, TypePiece Type)> classees, List<string> anomalies)
    {
        var vote = new Dictionary<string, ValeurLue<decimal>>();
        var actuel = new Dictionary<string, ValeurLue<decimal>>();
        var demande = new Dictionary<string, ValeurLue<decimal>>();
        var execution = new Dictionary<string, ValeurLue<decimal>>();
        var notifie = new Dictionary<string, ValeurLue<decimal>>();
        foreach (var (page, type) in classees)
        {
            if (type == TypePiece.ProjetBudget)
            {
                var pb = LecteurProjetBudget.Lire(page);
                foreach (var m in pb.BudgetVote) vote[m.Compte] = m.Montant;
                foreach (var m in pb.BudgetActuel) actuel[m.Compte] = m.Montant;
                foreach (var m in pb.Demande) demande[m.Compte] = m.Montant;
                anomalies.AddRange(pb.Anomalies.Select(a => $"Projet de budget p. {page.Numero} : {a}"));
            }
            else if (type == TypePiece.NotificationBudgetaire)
            {
                // Le budget notifié fait foi pour le voté et l'actuel (ABDEL, 16/12) ; la demande reste celle du projet.
                var nb = LecteurNotification.Lire(page);
                foreach (var m in nb.Montants) notifie[m.Compte] = m.Montant;
                anomalies.AddRange(nb.Anomalies);
            }
            else if (type == TypePiece.EtatSigobe)
            {
                var s = LecteurSigobe.Lire(page);
                foreach (var m in s.Execution) execution[m.Compte] = m.Montant;
                anomalies.AddRange(s.Anomalies.Select(a => $"État SIGOBE p. {page.Numero} : {a}"));
            }
        }
        foreach (var (c, v) in notifie) { vote[c] = v; actuel[c] = v; }
        var comptes = vote.Keys.Concat(actuel.Keys).Concat(demande.Keys).Concat(execution.Keys).Distinct();
        return comptes.Select(c =>
        {
            var notes = new List<string>();
            decimal? Lu(Dictionary<string, ValeurLue<decimal>> d, string quoi)
            {
                if (!d.TryGetValue(c, out var v)) { notes.Add($"{quoi} non lu(e)"); return null; }
                if (v.Anomalie is { } an) notes.Add($"{quoi} : {an}");
                return v.Valeur;
            }
            return new BudgetLu(c, Lu(vote, "budget voté"), Lu(actuel, "budget actuel"), Lu(execution, "exécution"),
                Lu(demande, "demande"), notes);
        }).ToList();
    }
}
