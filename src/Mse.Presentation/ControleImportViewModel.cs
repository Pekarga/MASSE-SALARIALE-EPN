namespace Mse.Presentation;
public partial class ControleImportViewModel
{
    public ControleImportViewModel(Mse.Import.PropositionImport p, IReadOnlyList<Mse.Import.Pdf.PageImage> pages,
        Action<IEnumerable<Mse.Calcul.Glissements.AgentGlissement>, IEnumerable<Mse.Calcul.Fiche.SaisieBudget>> valider) { }
}
