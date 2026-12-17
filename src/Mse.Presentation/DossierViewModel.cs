using Mse.Import.Pdf;
using Mse.Import;
using Mse.Import.Pieces;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mse.Application;
using Mse.Calcul;
using Mse.Calcul.Comptes;
using Mse.Calcul.Fiche;
using Mse.Donnees;
using Mse.Etats;

namespace Mse.Presentation;

public enum Etape { Import, Controle, Glissements, Sorties, AutresPrimes, Budget, Recap, Export }

/// <summary>
/// Un EPN pour un exercice : les étapes 2 à 7 du parcours. Toute modification recalcule le dossier entier et
/// l'enregistre sur le poste.
/// </summary>
public partial class DossierViewModel : ObservableObject
{
    readonly DepotDossiers _depot;
    readonly DossierEpn _d;
    readonly ImportPdf? _import;
    readonly IDialogues _dialogues;
    bool _chargement;

    public DossierViewModel(DepotDossiers depot, DossierEpn d, ImportPdf? import, IDialogues dialogues)
    {
        (_depot, _d, _import, _dialogues) = (depot, d, import, dialogues);
        Zones =
        [
            new("Dossier de l'EPN", "Le dossier complet (scanné ou non) : chaque page est lue et classée automatiquement.", null, dialogues),
            new("Situation d'exécution", "L'état SIGOBE d'exécution du budget, s'il est à part.", TypePiece.EtatSigobe, dialogues),
            new("Notifications", "La notification budgétaire : ses montants par compte donnent le budget voté et le budget actuel.", TypePiece.NotificationBudgetaire, dialogues),
            new("Arrêté", "Les arrêtés et actes de promotion, s'ils sont à part : nouvel indice et date d'effet.", TypePiece.Acte, dialogues),
        ];
        Parametres = depot.Parametres(d.Annee);
        _chargement = true;
        foreach (var g in d.Glissements) Glissements.Add(new LigneGlissement(g, Recalculer));
        foreach (var s in d.Sorties) Sorties.Add(new LigneSortie(s, Recalculer));
        foreach (var p in d.Primes) Primes.Add(new LignePrime(p, Recalculer));
        foreach (var c in PlanComptes.Fiche.Where(l => !l.EstSousTotal)) Budget.Add(new LigneBudget(c, d, Recalculer));
        _chargement = false;
        Recalculer();
    }

    public string Titre => $"{_d.Epn?.Sigle} — {_d.Epn?.Nom} — exercice {_d.Annee}";
    public string Sigle => _d.Epn?.Sigle ?? "";
    public int Annee => _d.Annee;
    public ParametresExercice Parametres { get; private set; }

    [ObservableProperty] private Etape _etape = Etape.Import;

    /// <summary>Onglet sélectionné : les onglets suivent l'ordre de <see cref="Etape"/>.</summary>
    public int EtapeIndex { get => (int)Etape; set => Etape = (Etape)value; }
    partial void OnEtapeChanged(Etape value) => OnPropertyChanged(nameof(EtapeIndex));
    [ObservableProperty] private ControleImportViewModel? _controle;
    [ObservableProperty] private bool _importEnCours;
    [ObservableProperty] private string _progression = "";
    CancellationTokenSource? _annulation;

    public ObservableCollection<LigneGlissement> Glissements { get; } = [];
    public ObservableCollection<LigneSortie> Sorties { get; } = [];
    public ObservableCollection<LignePrime> Primes { get; } = [];
    public ObservableCollection<LigneBudget> Budget { get; } = [];
    public ObservableCollection<string> Erreurs { get; } = [];
    /// <summary>Bouton « Notifications » : lignes non calculées, puis points à vérifier de la dernière lecture.</summary>
    public ObservableCollection<string> Notifications { get; } = [];
    IReadOnlyList<string> _anomaliesLecture = [];
    Dictionary<string, string> _anomaliesParAgent = [];
    public ObservableCollection<LigneFicheCalculee> Fiche { get; } = [];
    public ObservableCollection<LigneRecap> Recap { get; } = [];
    public ResultatDossier? Resultat { get; private set; }

    /// <summary>Recalcule tout le dossier, met à jour chaque ligne, la fiche et le récap, puis enregistre.</summary>
    public void Recalculer()
    {
        if (_chargement) return;
        var r = Resultat = CalculDossier.Calculer(_d, Parametres);
        foreach (var l in Glissements) l.Afficher(r.Glissements.FirstOrDefault(x => ReferenceEquals(x.Saisie, l.Entite)).Resultat);
        foreach (var l in Sorties) l.Afficher(r.Sorties.FirstOrDefault(x => ReferenceEquals(x.Saisie, l.Entite)).Resultat);
        foreach (var l in Primes) l.Afficher(r.Primes.FirstOrDefault(x => ReferenceEquals(x.Saisie, l.Entite)).Resultat);
        foreach (var l in Budget) l.Afficher(r.Fiche.FirstOrDefault(f => f.Code == l.Compte));
        Remplacer(Erreurs, r.Erreurs);
        Remplacer(Notifications, r.Erreurs.Concat(_anomaliesLecture));
        Remplacer(Fiche, r.Fiche);
        Remplacer(Recap, PlanComptes.Fiche.Where(c => !c.EstSousTotal)
            .Select(c => (c, s: r.SortiesParCompte.GetValueOrDefault(c.Code), e: r.EntreesParCompte.GetValueOrDefault(c.Code)))
            .Where(x => x.s is not null || x.e is not null)
            .Select(x => new LigneRecap(ExportExcel.CodeAffiche(x.c), x.c.Libelle,
                x.s?.Rappel ?? 0, x.s?.Encours ?? 0, x.s?.Total ?? 0, x.e?.Rappel ?? 0, x.e?.Encours ?? 0, x.e?.Total ?? 0)));
        _depot.Enregistrer();
    }

    static void Remplacer<T>(ObservableCollection<T> c, IEnumerable<T> valeurs)
    {
        c.Clear();
        foreach (var v in valeurs) c.Add(v);
    }

    /// <summary>Après modification des paramètres de l'exercice.</summary>
    public void RechargerParametres()
    {
        Parametres = _depot.Parametres(_d.Annee);
        OnPropertyChanged(nameof(Parametres));
        Recalculer();
    }

    [RelayCommand]
    void AjouterGlissement()
    {
        var e = new GlissementSaisi();
        _d.Glissements.Add(e);
        Glissements.Add(new LigneGlissement(e, Recalculer));
        Recalculer();
    }

    [RelayCommand]
    void SupprimerGlissement(LigneGlissement? l)
    {
        if (l is null) return;
        _d.Glissements.Remove(l.Entite);
        Glissements.Remove(l);
        Recalculer();
    }

    [RelayCommand]
    void AjouterSortie()
    {
        var e = new SortieSaisie();
        _d.Sorties.Add(e);
        Sorties.Add(new LigneSortie(e, Recalculer));
        Recalculer();
    }

    [RelayCommand]
    void SupprimerSortie(LigneSortie? l)
    {
        if (l is null) return;
        _d.Sorties.Remove(l.Entite);
        Sorties.Remove(l);
        Recalculer();
    }

    [RelayCommand]
    void AjouterPrime()
    {
        var e = new PrimeSaisie();
        _d.Primes.Add(e);
        Primes.Add(new LignePrime(e, Recalculer));
        Recalculer();
    }

    [RelayCommand]
    void SupprimerPrime(LignePrime? l)
    {
        if (l is null) return;
        _d.Primes.Remove(l.Entite);
        Primes.Remove(l);
        Recalculer();
    }

    /// <summary>Zones d'ajout de l'écran d'import, dans l'ordre affiché.</summary>
    public IReadOnlyList<ZoneFichiers> Zones { get; }

    /// <summary>Les fichiers de toutes les zones, dans l'ordre des zones, avec le type imposé par leur zone.</summary>
    public IReadOnlyList<Mse.Application.FichierDossier> FichiersALire() =>
        Zones.SelectMany(z => z.Fichiers.Select(f => new Mse.Application.FichierDossier(f.Chemin, z.Type))).ToList();

    /// <summary>Étape 2 : lire les fichiers déposés en arrière-plan, puis passer au contrôle de l'import.</summary>
    [RelayCommand]
    async Task LireDossier()
    {
        if (ImportEnCours) return;
        var fichiers = FichiersALire();
        if (fichiers.Count == 0) { _dialogues.Erreur("Ajoutez au moins un fichier dans une des zones avant de lancer la lecture."); return; }
        if (_import is null) return;
        ImportEnCours = true;
        _annulation = new CancellationTokenSource();
        try
        {
            var prog = new Progress<(int Page, int Total)>(p => Progression = $"Lecture de la page {p.Page} sur {p.Total}…");
            var (proposition, pages) = await _import.LireAsync(fichiers, Parametres, prog, _annulation.Token);
            IntegrerLecture(proposition, pages);
        }
        catch (OperationCanceledException) { Progression = "Import annulé."; }
        catch (Mse.Import.Ocr.OcrIndisponibleException e) { _dialogues.Erreur(e.Message); }
        catch (Exception e) when (e is IOException or InvalidOperationException or UnauthorizedAccessException)
        {
            _dialogues.Erreur($"Le fichier n'a pas pu être lu : {e.Message}");
        }
        finally
        {
            ImportEnCours = false;
            _annulation.Dispose();
            _annulation = null;
        }
    }

    [RelayCommand]
    void AnnulerImport() => _annulation?.Cancel();

    /// <summary>
    /// Lecture terminée (ABDEL, 17/12 : calcul automatique) : tout ce qui a été lu entre dans le dossier et le calcul
    /// s'enchaîne. Les lignes incomplètes ne sont pas calculées et sont signalées ; les points douteux restent en ambre
    /// et dans Notifications. L'onglet de contrôle garde les pièces lues, page scannée à côté, pour corriger.
    /// </summary>
    public void IntegrerLecture(PropositionImport proposition, IReadOnlyList<PageImage> pages)
    {
        Controle = new ControleImportViewModel(proposition, pages, ValiderImport);
        _anomaliesParAgent = proposition.Glissements.Where(g => g.Anomalies.Count > 0)
            .GroupBy(g => Cle(g.Agent.Matricule, g.Agent.Nom)).ToDictionary(x => x.Key, x => string.Join(" ; ", x.SelectMany(g => g.Anomalies)));
        _anomaliesLecture =
        [
            .. proposition.Glissements.Where(g => g.Anomalies.Count > 0)
                .Select(g => $"À vérifier, agent {(g.Agent.Matricule != "" ? g.Agent.Matricule : g.Agent.Nom)} : {string.Join(" ; ", g.Anomalies)}"),
            .. proposition.Budget.Where(b => b.AVerifier).Select(b => $"À vérifier, compte {b.Compte} : {string.Join(" ; ", b.Anomalies)}"),
            .. proposition.Anomalies.Select(a => $"À vérifier : {a}"),
        ];
        Appliquer(proposition.Glissements.Select(g => g.Agent), proposition.Budget);
    }

    static string Cle(string matricule, string nom) => matricule != "" ? matricule : "nom:" + nom.Trim();

    /// <summary>Corrections faites dans l'onglet de contrôle : réappliquées au dossier.</summary>
    void ValiderImport(IEnumerable<Mse.Calcul.Glissements.AgentGlissement> glissements, IEnumerable<BudgetLu> budget) =>
        Appliquer(glissements, budget);

    void Appliquer(IEnumerable<Mse.Calcul.Glissements.AgentGlissement> glissements, IEnumerable<BudgetLu> budget)
    {
        AppliquerImport.Appliquer(_d, glissements, budget);
        _chargement = true;
        Glissements.Clear();
        foreach (var g in _d.Glissements)
            Glissements.Add(new LigneGlissement(g, Recalculer)
            {
                TexteAnomalies = g.Origine == AppliquerImport.OrigineImport ? _anomaliesParAgent.GetValueOrDefault(Cle(g.Matricule, g.Nom), "") : "",
            });
        _chargement = false;
        Recalculer();
        Progression = "";
        Etape = Etape.Recap;
    }

    /// <summary>Étape 7 : fiche et récap, en Excel et en PDF, dans le dossier choisi.</summary>
    [RelayCommand]
    void Exporter()
    {
        var dossier = _dialogues.ChoisirDossier();
        if (dossier is null || Resultat is null) return;
        var nom = _d.Epn?.Nom ?? "";
        string Chemin(string quoi, string ext) => Path.Combine(dossier, $"{quoi} {Sigle} {Annee}.{ext}");
        try
        {
            ExportExcel.Fiche(Chemin("Fiche budget", "xlsx"), Sigle, nom, Annee, Resultat.Fiche);
            ExportPdf.Fiche(Chemin("Fiche budget", "pdf"), Sigle, nom, Annee, Resultat.Fiche);
            ExportExcel.Recap(Chemin("Récap", "xlsx"), Sigle, nom, Annee, Resultat.SortiesParCompte, Resultat.EntreesParCompte);
            ExportPdf.Recap(Chemin("Récap", "pdf"), Sigle, nom, Annee, Resultat.SortiesParCompte, Resultat.EntreesParCompte);
            var avert = Resultat.Erreurs.Count > 0 ? $"\n\nAttention : {Resultat.Erreurs.Count} ligne(s) non calculée(s), voir la liste des erreurs." : "";
            _dialogues.Information($"Fiche et récap enregistrés dans {dossier}.{avert}");
        }
        catch (IOException e) { _dialogues.Erreur($"Export impossible : {e.Message} (fichier ouvert dans Excel ?)"); }
        catch (UnauthorizedAccessException e) { _dialogues.Erreur($"Export impossible : {e.Message}"); }
    }
}
