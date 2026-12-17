using System.Windows.Controls;
using System.Windows.Input;
using Mse.Donnees;
using Mse.Presentation;

namespace Mse.App.Vues;

public partial class AccueilVue : UserControl
{
    public AccueilVue() => InitializeComponent();

    void Liste_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is AccueilViewModel vm && Liste.SelectedItem is Epn epn) vm.OuvrirCommand.Execute(epn);
    }
}
