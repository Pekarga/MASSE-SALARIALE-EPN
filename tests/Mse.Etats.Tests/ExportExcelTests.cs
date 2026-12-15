using ClosedXML.Excel;
using Mse.Calcul.Comptes;
using Mse.Calcul.Fiche;
using Mse.Etats;

namespace Mse.Etats.Tests;

public sealed class ExportExcelTests : IDisposable
{
    readonly string _chemin = Path.Combine(Path.GetTempPath(), $"mse-{Guid.NewGuid():N}.xlsx");
    public void Dispose() => File.Delete(_chemin);

    static readonly Dictionary<string, MontantCompte> Sorties = new() { ["629131"] = new("629131", 0m, 49_680m) };
    static readonly Dictionary<string, MontantCompte> Entrees = new() { ["629131"] = new("629131", 1_000m, 4_799m) };

    static IReadOnlyList<LigneFicheCalculee> Fiche() => CalculFiche.Calculer(
        [new SaisieBudget("629131", 1_100_000m, 1_000_000m, 450_000m, 0m, 1_000_000m, null)], Sorties, Entrees);

    static IXLCell Cellule(IXLWorksheet f, string code, string entete)
    {
        int col = f.Row(ExportExcel.LigneEntetes).CellsUsed().First(c => c.GetString() == entete).Address.ColumnNumber;
        int ligne = f.Column(1).CellsUsed().First(c => c.GetString() == code).Address.RowNumber;
        return f.Cell(ligne, col);
    }

    [Fact]
    public void Fiche_valeurs_sans_formules()
    {
        ExportExcel.Fiche(_chemin, "CIT", "Côte d'Ivoire Tourisme", 2027, Fiche());
        using var wb = new XLWorkbook(_chemin);
        var f = wb.Worksheet("Fiche budget 2027");
        Assert.Equal(956_119m, Cellule(f, "629131", "Projet de budget 2027").GetValue<decimal>());
        Assert.Equal(-43_881m, Cellule(f, "629131", "Écart avec la demande").GetValue<decimal>());
        Assert.DoesNotContain(f.CellsUsed(), c => c.HasFormula);
        Assert.Contains("CIT", f.Cell(1, 1).GetString());
        Assert.Equal("Arial", f.Cell(ExportExcel.LigneEntetes, 1).Style.Font.FontName);
    }

    [Fact]
    public void Fiche_sous_totaux_en_gras_sans_code()
    {
        ExportExcel.Fiche(_chemin, "CIT", "Côte d'Ivoire Tourisme", 2027, Fiche());
        using var wb = new XLWorkbook(_chemin);
        var f = wb.Worksheet("Fiche budget 2027");
        var st = f.Column(2).CellsUsed().First(c => c.GetString() == "Sous-Total Taxes et impôts directs");
        Assert.True(st.Style.Font.Bold);
        Assert.Equal("", f.Cell(st.Address.RowNumber, 1).GetString());
        Assert.Equal("663300", f.Column(1).CellsUsed().Last(c => c.GetString().StartsWith("6633")).GetString());
    }

    [Fact]
    public void Recap_rappel_et_encours()
    {
        ExportExcel.Recap(_chemin, "CIT", "Côte d'Ivoire Tourisme", 2027, Sorties, Entrees);
        using var wb = new XLWorkbook(_chemin);
        var f = wb.Worksheet("Récap 2027");
        Assert.Equal(49_680m, Cellule(f, "629131", "Sorties encours").GetValue<decimal>());
        Assert.Equal(1_000m, Cellule(f, "629131", "Entrées rappel").GetValue<decimal>());
        Assert.DoesNotContain(f.CellsUsed(), c => c.HasFormula);
    }
}

public class ExportRecapComptesTests
{
    [Fact]
    public void Recap_compte_hors_fiche_refuse()
        => Assert.Throws<ArgumentException>(() => ExportExcel.Recap(Path.Combine(Path.GetTempPath(), $"r-{Guid.NewGuid():N}.xlsx"), "X", "X", 2027,
            new Dictionary<string, MontantCompte> { ["999999"] = new("999999", 0m, 1m) }, new Dictionary<string, MontantCompte>()));
}
