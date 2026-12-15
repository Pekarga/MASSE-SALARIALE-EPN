using System.Globalization;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using Mse.Calcul.Comptes;
using Mse.Calcul.Fiche;

namespace Mse.Etats;

/// <summary>États PDF : mêmes colonnes et mêmes règles que les états Excel, A4 paysage.</summary>
public static class ExportPdf
{
    static readonly NumberFormatInfo Format = new() { NumberGroupSeparator = " ", NumberDecimalDigits = 0, NegativeSign = "-" };

    static string Montant(decimal v) => v == 0 ? "-" : Math.Round(v, 0, MidpointRounding.AwayFromZero).ToString("N0", Format);

    public static void Fiche(string chemin, string sigle, string nom, int annee, IReadOnlyList<LigneFicheCalculee> lignes)
    {
        var (doc, section) = Nouveau($"{sigle} — {nom}", $"Projet de budget {annee} : charges de personnel");
        string[] entetes = ["Code", "Libellé", $"Budget voté {annee - 1}", $"Budget actuel {annee - 1}", $"Exécution {annee - 1}",
            "Sorties", "Entrées", "Résultat projection", "Ajustements", $"Projet de budget {annee}",
            $"Demande {annee} de l'EPN", "Écart avec la demande", "Observations"];
        double[] largeurs = [1.3, 5.2, 1.75, 1.75, 1.75, 1.55, 1.55, 1.75, 1.55, 1.75, 1.75, 1.65, 2.0];
        var t = Tableau(section, entetes, largeurs);
        foreach (var l in lignes)
        {
            var def = PlanComptes.Trouver(l.Code)!;
            decimal[] v = [l.BudgetVote, l.BudgetActuel, l.Execution, l.Sorties, l.Entrees, l.Resultat, l.Ajustement, l.Projet, l.DemandeEpn, l.Ecart];
            Ligne(t, [ExportExcel.CodeAffiche(def), l.Libelle, .. v.Select(Montant), l.Observation ?? ""], l.EstSousTotal);
        }
        Enregistrer(doc, chemin);
    }

    public static void Recap(string chemin, string sigle, string nom, int annee,
        IReadOnlyDictionary<string, MontantCompte> sorties, IReadOnlyDictionary<string, MontantCompte> entrees)
    {
        var inconnus = sorties.Keys.Concat(entrees.Keys).Where(c => PlanComptes.Trouver(c) is not { EstSousTotal: false }).Distinct().ToList();
        if (inconnus.Count > 0)
            throw new ArgumentException($"Compte(s) absent(s) de la fiche : {string.Join(", ", inconnus)}");
        var (doc, section) = Nouveau($"{sigle} — {nom}", $"Récapitulatif des entrées et sorties {annee}");
        string[] entetes = ["Code", "Libellé", "Sorties rappel", "Sorties encours", "Sorties total", "Entrées rappel", "Entrées encours", "Entrées total"];
        var t = Tableau(section, entetes, [1.5, 9.0, 2.5, 2.5, 2.5, 2.5, 2.5, 2.5]);
        var totaux = new decimal[6];
        foreach (var l in PlanComptes.Fiche.Where(l => !l.EstSousTotal))
        {
            var s = sorties.GetValueOrDefault(l.Code);
            var e = entrees.GetValueOrDefault(l.Code);
            if (s is null && e is null) continue;
            decimal[] v = [s?.Rappel ?? 0, s?.Encours ?? 0, s?.Total ?? 0, e?.Rappel ?? 0, e?.Encours ?? 0, e?.Total ?? 0];
            for (int i = 0; i < 6; i++) totaux[i] += v[i];
            Ligne(t, [ExportExcel.CodeAffiche(l), l.Libelle, .. v.Select(Montant)], false);
        }
        Ligne(t, ["", "Total", .. totaux.Select(Montant)], true);
        Enregistrer(doc, chemin);
    }

    static (Document, Section) Nouveau(string titre, string sousTitre)
    {
        Polices.Installer();
        var doc = new Document();
        var normal = doc.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = 7;
        var s = doc.AddSection();
        s.PageSetup = doc.DefaultPageSetup.Clone();
        // A4 paysage par dimensions explicites : la page est réellement plus large que haute (pas une page tournée).
        s.PageSetup.PageWidth = Unit.FromCentimeter(29.7);
        s.PageSetup.PageHeight = Unit.FromCentimeter(21);
        s.PageSetup.LeftMargin = s.PageSetup.RightMargin = Unit.FromCentimeter(1);
        s.PageSetup.TopMargin = Unit.FromCentimeter(1.2);
        s.PageSetup.BottomMargin = Unit.FromCentimeter(1.2);
        var p1 = s.AddParagraph(titre);
        p1.Format.Font.Size = 12;
        p1.Format.Font.Bold = true;
        var p2 = s.AddParagraph(sousTitre);
        p2.Format.Font.Size = 9;
        p2.Format.SpaceAfter = Unit.FromPoint(6);
        var pied = s.Footers.Primary.AddParagraph();
        pied.Format.Alignment = ParagraphAlignment.Right;
        pied.AddText("Page ");
        pied.AddPageField();
        pied.AddText(" / ");
        pied.AddNumPagesField();
        return (doc, s);
    }

    static Table Tableau(Section s, string[] entetes, double[] largeursCm)
    {
        var t = s.AddTable();
        t.Borders.Width = 0.4;
        t.Borders.Color = Colors.Gray;
        foreach (var l in largeursCm) t.AddColumn(Unit.FromCentimeter(l));
        var r = t.AddRow();
        r.HeadingFormat = true;
        r.Shading.Color = Color.FromRgb(0xDD, 0xE5, 0xEE);
        r.Format.Font.Bold = true;
        r.Format.Alignment = ParagraphAlignment.Center;
        r.VerticalAlignment = VerticalAlignment.Center;
        for (int i = 0; i < entetes.Length; i++) r.Cells[i].AddParagraph(entetes[i]);
        return t;
    }

    static void Ligne(Table t, string[] valeurs, bool gras)
    {
        var r = t.AddRow();
        r.Format.Font.Bold = gras;
        for (int i = 0; i < valeurs.Length; i++)
        {
            var p = r.Cells[i].AddParagraph(valeurs[i]);
            // Montants alignés à droite : toutes les colonnes sauf code, libellé et observations.
            bool texte = i < 2 || (valeurs.Length == 13 && i == 12);
            p.Format.Alignment = texte ? ParagraphAlignment.Left : ParagraphAlignment.Right;
        }
    }

    static void Enregistrer(Document doc, string chemin)
    {
        var rendu = new PdfDocumentRenderer { Document = doc };
        rendu.RenderDocument();
        rendu.PdfDocument.Save(chemin);
    }
}
