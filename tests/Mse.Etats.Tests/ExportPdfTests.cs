using Mse.Calcul.Comptes;
using Mse.Calcul.Fiche;
using UglyToad.PdfPig;

namespace Mse.Etats.Tests;

public sealed class ExportPdfTests : IDisposable
{
    readonly string _chemin = Path.Combine(Path.GetTempPath(), $"mse-{Guid.NewGuid():N}.pdf");
    public void Dispose() => File.Delete(_chemin);

    static readonly Dictionary<string, MontantCompte> Sorties = new() { ["629131"] = new("629131", 0m, 49_680m) };
    static readonly Dictionary<string, MontantCompte> Entrees = new() { ["629131"] = new("629131", 1_000m, 4_799m), ["C-662110"] = new("C-662110", 0m, 12_000m) };

    static IReadOnlyList<LigneFicheCalculee> Fiche() => CalculFiche.Calculer(
        [new SaisieBudget("629131", 1_100_000m, 1_000_000m, 450_000m, 0m, 1_000_000m, null)], Sorties, Entrees);

    string Texte()
    {
        using var doc = PdfDocument.Open(_chemin);
        return string.Join("\n", doc.GetPages().Select(p => string.Join(" ", p.GetWords().Select(w => w.Text))));
    }

    [Fact]
    public void Fiche_pdf_lisible()
    {
        ExportPdf.Fiche(_chemin, "CIT", "Côte d'Ivoire Tourisme", 2027, Fiche());
        var t = Texte();
        Assert.Contains("629131", t);
        Assert.Contains("956", t);   // résultat 956 119
        Assert.Contains("119", t);
        Assert.Contains("CIT", t);
        Assert.Contains("662110", t);
        Assert.DoesNotContain("C-662110", t);
        using var doc = PdfDocument.Open(_chemin);
        var p = doc.GetPage(1);
        Assert.True(p.Width > p.Height); // paysage
    }

    [Fact]
    public void Recap_pdf_avec_total()
    {
        ExportPdf.Recap(_chemin, "CIT", "Côte d'Ivoire Tourisme", 2027, Sorties, Entrees);
        var t = Texte();
        Assert.Contains("Total", t);
        Assert.Contains("49", t);
        Assert.Contains("680", t);
    }

    [Fact]
    public void Recap_compte_inconnu_refuse()
    {
        var mauvais = new Dictionary<string, MontantCompte> { ["999999"] = new("999999", 0m, 1m) };
        Assert.Throws<ArgumentException>(() => ExportPdf.Recap(_chemin, "CIT", "x", 2027, mauvais, Entrees));
    }
}

public class CodeAfficheTests
{
    [Theory]
    [InlineData("663300-1", "663300")]
    [InlineData("C-663300", "663300")]
    [InlineData("629131", "629131")]
    public void Code_affiche_comme_sur_la_fiche(string code, string attendu) =>
        Assert.Equal(attendu, ExportExcel.CodeAffiche(Mse.Calcul.Comptes.PlanComptes.Trouver(code)!));
}
