using System.Windows.Controls;

namespace Mse.App.Vues;

public partial class DossierVue : UserControl
{
    public DossierVue()
    {
        InitializeComponent();
        // Une anomalie cliquée choisit sa ligne : la grille la fait défiler jusqu'à l'écran.
        foreach (var g in new[] { GrilleGlissements, GrilleSorties, GrillePrimes })
            g.SelectionChanged += (_, _) => { if (g.SelectedItem is { } l) g.ScrollIntoView(l); };
    }
}
