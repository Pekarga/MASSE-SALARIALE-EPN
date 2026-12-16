using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using Mse.Application;
using Mse.Donnees;
using Mse.Import.Ocr;
using Mse.Presentation;

namespace Mse.App;

public partial class App : System.Windows.Application
{
    MseContext? _db;
    OcrDiffere? _ocr;

    public static string DossierDonnees => Path.GetDirectoryName(MseContext.CheminParDefaut)!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("fr-FR");
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("fr-FR")));
        DispatcherUnhandledException += (_, a) =>
        {
            Journal.Ecrire(a.Exception);
            MessageBox.Show($"Une erreur inattendue s'est produite :\n{a.Exception.Message}\n\nLe détail est dans {Journal.Chemin}.",
                "Masse salariale EPN", MessageBoxButton.OK, MessageBoxImage.Error);
            a.Handled = true;
        };

        try
        {
            _db = MseContext.Ouvrir(MseContext.CheminParDefaut);
            ReferentielEpn.Initialiser(_db);
        }
        catch (Exception ex)
        {
            Journal.Ecrire(ex);
            MessageBox.Show($"La base de données n'a pas pu être ouverte :\n{ex.Message}", "Masse salariale EPN",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        _ocr = new OcrDiffere(MoteurTesseract.DossierParDefaut);
        var connexions = new HistoriqueConnexions(Path.Combine(DossierDonnees, "connexions.txt"));
        try { connexions.Noter(DateTime.Now); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Journal.Ecrire(ex); }
        var fenetre = new MainWindow { DataContext = Composer(_db, _ocr, new Dialogues(), Environment.UserName, connexions.Dernieres(5)) };
        MainWindow = fenetre;
        fenetre.Show();
    }

    /// <summary>Assemble les ViewModels (utilisé aussi par les tests d'écran).</summary>
    public static MainViewModel Composer(MseContext db, IMoteurOcr ocr, IDialogues dialogues,
        string utilisateur = "", IReadOnlyList<string>? connexions = null)
    {
        var depot = new DepotDossiers(db);
        var import = new ImportPdf(ocr);
        var accueil = new AccueilViewModel(depot, d => new DossierViewModel(depot, d, import, dialogues));
        return new MainViewModel(accueil, annee => new ParametresViewModel(depot, annee), utilisateur, connexions);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _ocr?.Dispose();
        _db?.Dispose();
        base.OnExit(e);
    }
}

static class Journal
{
    public static string Chemin => Path.Combine(App.DossierDonnees, "journal.txt");

    public static void Ecrire(Exception e)
    {
        try
        {
            Directory.CreateDirectory(App.DossierDonnees);
            File.AppendAllText(Chemin, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {e}\n\n");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
