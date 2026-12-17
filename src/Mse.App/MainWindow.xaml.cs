using System.Windows;

namespace Mse.App;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    // Une notification cliquée mène à sa ligne : la liste se referme.
    void FermerNotifications(object sender, RoutedEventArgs e) => BoutonNotifications.IsChecked = false;
}
