using ClosedXML.Excel;
using Mse.Calcul.Comptes;
using Mse.Calcul.Fiche;

namespace Mse.Etats;

/// <summary>États Excel : valeurs seules, aucune formule ni lien vers un autre fichier.</summary>
public static class ExportExcel
{
    public const int LigneEntetes = 4;
    const string Police = "Arial";
    const string FormatMontant = "#,##0;-#,##0;\"-\"";

    /// <summary>Code affiché : celui de la fiche d'origine (préfixe « C- » des contractuels et suffixe « -1 » des permanents retirés).</summary>
    public static string CodeAffiche(LigneFiche l) =>
        l.EstSousTotal ? "" : l.Code.StartsWith("C-") ? l.Code[2..] : l.Code.EndsWith("-1") ? l.Code[..^2] : l.Code;

    public static void Fiche(string chemin, string sigle, string nom, int annee, IReadOnlyList<LigneFicheCalculee> lignes)
    {
        using var wb = new XLWorkbook();
        var f = wb.Worksheets.Add($"Fiche budget {annee}");
        Titre(f, $"{sigle} — {nom}", $"Projet de budget {annee} : charges de personnel");

        string[] entetes = ["Code", "Libellé", $"Budget voté {annee - 1}", $"Budget actuel {annee - 1}", $"Exécution {annee - 1}",
            "Sorties", "Entrées", "Résultat projection", "Ajustements", $"Projet de budget {annee}",
            $"Demande {annee} de l'EPN", "Écart avec la demande", "Observations"];
        Entetes(f, entetes);

        int r = LigneEntetes + 1;
        foreach (var l in lignes)
        {
            var def = PlanComptes.Trouver(l.Code)!;
            f.Cell(r, 1).Value = CodeAffiche(def);
            f.Cell(r, 2).Value = l.Libelle;
            decimal[] v = [l.BudgetVote, l.BudgetActuel, l.Execution, l.Sorties, l.Entrees, l.Resultat, l.Ajustement, l.Projet, l.DemandeEpn, l.Ecart];
            for (int i = 0; i < v.Length; i++) f.Cell(r, 3 + i).Value = v[i];
            f.Cell(r, 13).Value = l.Observation ?? "";
            if (l.EstSousTotal) f.Range(r, 1, r, entetes.Length).Style.Font.Bold = true;
            r++;
        }
        Finir(f, entetes.Length, r - 1);
        wb.SaveAs(chemin);
    }

    public static void Recap(string chemin, string sigle, string nom, int annee,
        IReadOnlyDictionary<string, MontantCompte> sorties, IReadOnlyDictionary<string, MontantCompte> entrees)
    {
        var inconnus = sorties.Keys.Concat(entrees.Keys).Where(c => PlanComptes.Trouver(c) is not { EstSousTotal: false }).Distinct().ToList();
        if (inconnus.Count > 0)
            throw new ArgumentException($"Compte(s) absent(s) de la fiche : {string.Join(", ", inconnus)}");
        using var wb = new XLWorkbook();
        var f = wb.Worksheets.Add($"Récap {annee}");
        Titre(f, $"{sigle} — {nom}", $"Récapitulatif des entrées et sorties {annee}");
        string[] entetes = ["Code", "Libellé", "Sorties rappel", "Sorties encours", "Sorties total",
            "Entrées rappel", "Entrées encours", "Entrées total"];
        Entetes(f, entetes);

        int r = LigneEntetes + 1;
        foreach (var l in PlanComptes.Fiche.Where(l => !l.EstSousTotal))
        {
            var s = sorties.GetValueOrDefault(l.Code);
            var e = entrees.GetValueOrDefault(l.Code);
            if (s is null && e is null) continue;
            f.Cell(r, 1).Value = CodeAffiche(l);
            f.Cell(r, 2).Value = l.Libelle;
            decimal[] v = [s?.Rappel ?? 0, s?.Encours ?? 0, s?.Total ?? 0, e?.Rappel ?? 0, e?.Encours ?? 0, e?.Total ?? 0];
            for (int i = 0; i < v.Length; i++) f.Cell(r, 3 + i).Value = v[i];
            r++;
        }
        f.Cell(r, 2).Value = "Total";
        for (int c = 3; c <= entetes.Length; c++)
            f.Cell(r, c).Value = Enumerable.Range(LigneEntetes + 1, r - LigneEntetes - 1).Sum(i => f.Cell(i, c).GetValue<decimal>());
        f.Range(r, 1, r, entetes.Length).Style.Font.Bold = true;
        Finir(f, entetes.Length, r);
        wb.SaveAs(chemin);
    }

    static void Titre(IXLWorksheet f, string ligne1, string ligne2)
    {
        f.Cell(1, 1).Value = ligne1;
        f.Cell(2, 1).Value = ligne2;
        f.Range(1, 1, 2, 1).Style.Font.Bold = true;
        f.Cell(1, 1).Style.Font.FontSize = 13;
    }

    static void Entetes(IXLWorksheet f, string[] entetes)
    {
        for (int i = 0; i < entetes.Length; i++) f.Cell(LigneEntetes, i + 1).Value = entetes[i];
        var r = f.Range(LigneEntetes, 1, LigneEntetes, entetes.Length);
        r.Style.Font.Bold = true;
        r.Style.Alignment.WrapText = true;
        r.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        r.Style.Fill.BackgroundColor = XLColor.FromHtml("#DDE5EE");
    }

    static void Finir(IXLWorksheet f, int nbColonnes, int derniereLigne)
    {
        var tout = f.Range(1, 1, Math.Max(derniereLigne, LigneEntetes), nbColonnes);
        tout.Style.Font.FontName = Police;
        f.Range(LigneEntetes + 1, 3, Math.Max(derniereLigne, LigneEntetes + 1), nbColonnes).Style.NumberFormat.Format = FormatMontant;
        f.Range(LigneEntetes, 1, Math.Max(derniereLigne, LigneEntetes), nbColonnes).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        f.Range(LigneEntetes, 1, Math.Max(derniereLigne, LigneEntetes), nbColonnes).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        f.Column(1).Width = 11;
        f.Column(2).Width = 55;
        for (int c = 3; c <= nbColonnes; c++) f.Column(c).Width = 16;
        f.Row(LigneEntetes).Height = 32;
        f.SheetView.FreezeRows(LigneEntetes);
        f.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        f.PageSetup.FitToPages(1, 0);
    }
}
