using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Mse.App;
using Mse.Calcul;
using Mse.Donnees;
using Mse.Import;
using Mse.Import.Ocr;
using Mse.Import.Pdf;
using Mse.Presentation;

namespace Mse.App.Tests;

/// <summary>
/// Ouvre chaque écran sur une base temporaire, vérifie qu'il s'affiche sans erreur de liaison fatale
/// et enregistre une capture (artefact CI « captures-ecrans »).
/// </summary>
public class EcransTests
{
    sealed class SansOcr : IMoteurOcr { public PageLue Lire(PageImage p) => new(p.Numero, 0, []); }

    sealed class DialoguesMuets : IDialogues
    {
        public IReadOnlyList<string> ChoisirPdfs(string titre) => [];
        public string? ChoisirDossier() => null;
        public void Erreur(string message) { }
        public void Information(string message) { }
    }

    static string Captures => Path.Combine(AppContext.BaseDirectory, "captures-ecrans");

    static void Sta(Action a)
    {
        Exception? erreur = null;
        var t = new Thread(() =>
        {
            var fr = new System.Globalization.CultureInfo("fr-FR");
            Thread.CurrentThread.CurrentCulture = Thread.CurrentThread.CurrentUICulture = fr;
            try { a(); }
            catch (Exception e) { erreur = e; }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        if (erreur is not null) throw new Xunit.Sdk.XunitException(erreur.ToString());
    }

    // Laisse WPF construire l'écran courant (une erreur XAML lève ici).
    static void Vider() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);

    static void Capturer(Window f, string nom)
    {
        f.UpdateLayout();
        Vider();
        var rendu = new RenderTargetBitmap((int)f.ActualWidth, (int)f.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        rendu.Render(f);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(rendu));
        Directory.CreateDirectory(Captures);
        using var flux = File.Create(Path.Combine(Captures, nom + ".png"));
        png.Save(flux);
    }

    static IEnumerable<DependencyObject> Descendants(DependencyObject racine)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(racine); i++)
        {
            var e = VisualTreeHelper.GetChild(racine, i);
            yield return e;
            foreach (var x in Descendants(e)) yield return x;
        }
    }

    static PageLue Page(string nom, int n) =>
        Tsv.Lire(n, File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "cit", nom + ".tsv")));

    [Fact]
    public void Tous_les_ecrans_s_affichent()
    {
        var chemin = Path.Combine(Path.GetTempPath(), $"mse-ecrans-{Guid.NewGuid():N}.db");
        Sta(() =>
        {
            if (System.Windows.Application.Current is null)
            {
                var app = new System.Windows.Application();
                app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/MasseSalarialeEpn;component/Theme.xaml") });
            }
            using var db = MseContext.Ouvrir(chemin);
            ReferentielEpn.Initialiser(db);
            var vm = App.Composer(db, new SansOcr(), new DialoguesMuets(), "ABDEL", ["10h44 mercredi 16 décembre 2026", "17h13 mardi 15 décembre 2026"]);
            var f = new MainWindow { DataContext = vm, Width = 1360, Height = 820,
                Language = System.Windows.Markup.XmlLanguage.GetLanguage("fr-FR") };
            f.Show();
            Capturer(f, "1-accueil");

            vm.ParametresCommand.Execute(null);
            Capturer(f, "2-parametres");
            vm.RetourCommand.Execute(null);

            // CIT figure dans le référentiel des 143 EPN ; sinon on l'ajoute.
            if (!vm.Accueil.Epns.Any(e => e.Sigle == "CIT"))
            {
                vm.Accueil.NouveauSigle = "CIT";
                vm.Accueil.NouveauNom = "Côte d'Ivoire Tourisme";
                vm.Accueil.AjouterEpnCommand.Execute(null);
            }
            vm.Accueil.OuvrirCommand.Execute(vm.Accueil.Epns.First(e => e.Sigle == "CIT"));
            var d = Assert.IsType<DossierViewModel>(vm.Courant);

            // Proposition d'import construite depuis les extraits OCR du dossier CIT (plan 2).
            var prop = AssembleurDossier.Assembler(
                [Page("projet-budget", 2), Page("sigobe", 11), Page("etat-glissements", 29), Page("certificat-agent1", 32),
                 Page("acte-agent1", 35), Page("bulletin-agent1", 36)], ParametresExercice.Exercice2027);
            var images = new[] { 2, 11, 29, 32, 35, 36 }.Select(n => new PageImage(n, [], false, null)).ToList();
            var controle = new ControleImportViewModel(prop, images, (g, b) =>
            {
                Mse.Application.AppliquerImport.Appliquer(db.Dossiers.Single(), g, b);
                db.SaveChanges();
            });
            d.Zones[0].Fichiers.Add(new FichierChoisi(@"C:\Dossiers\DOSSIERS MS CIT.pdf"));
            d.Zones[1].Fichiers.Add(new FichierChoisi(@"C:\Dossiers\Situation d'exécution CIT 2026.pdf"));
            d.EtapeIndex = 0;
            Capturer(f, "3a-import-zones");

            // Onglet « Contrôler l'import » sans import : seul le message s'affiche, pas l'écran de contrôle vide.
            d.EtapeIndex = 1;
            Capturer(f, "4a-controle-sans-import");
            Assert.DoesNotContain(Descendants(f).OfType<Mse.App.Vues.ControleImportVue>(), v => v.IsVisible);

            d.Controle = controle;
            controle.LigneChoisie = controle.Glissements[0];

            string[] noms = ["3-import", "4-controle", "5-glissements", "6-sorties", "7-primes", "8-budget", "9-recap-fiche", "10-export"];
            for (int i = 0; i < noms.Length; i++)
            {
                d.EtapeIndex = i;
                if (i == 2) { d.AjouterGlissementCommand.Execute(null); var g = d.Glissements[0]; g.Matricule = "100001A"; g.Categorie = "A3"; g.DateEffet = new DateTime(2023, 9, 6); g.AncienIndice = 1380; g.NouvelIndice = 1735; g.Its = 42804m; g.BrutImposable = 370465m; }
                if (i == 5) d.Budget.Single(b => b.Compte == "629131").BudgetActuel = 7_603_461m;
                Capturer(f, noms[i]);
            }
            Assert.True(d.Fiche.Single(l => l.Code == "629131").Entrees > 0);
            // Le logo du bandeau ramène à l'accueil.
            var logo = (System.Windows.Controls.Button)f.FindName("Logo");
            Assert.NotNull(logo);
            logo.Command.Execute(logo.CommandParameter);
            Assert.IsType<AccueilViewModel>(vm.Courant);
            f.Close();
        });
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(chemin);
        Assert.Equal(12, Directory.GetFiles(Captures, "*.png").Length);
    }
}
