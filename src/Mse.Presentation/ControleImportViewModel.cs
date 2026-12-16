using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mse.Calcul.Fiche;
using Mse.Calcul.Glissements;
using Mse.Import;
using Mse.Import.Pdf;

namespace Mse.Presentation;

/// <summary>Un glissement proposé, corrigeable avant validation.</summary>
public partial class LigneControleGlissement : ObservableObject
{
    public LigneControleGlissement(GlissementPropose g, Action modifie)
    {
        var a = g.Agent;
        (_matricule, _nom, _categorie, _ancienIndice, _nouvelIndice, _its, _brutImposable) =
            (a.Matricule, a.Nom, a.Categorie, a.AncienIndice, a.NouvelIndice, a.Its, a.BrutImposable);
        _dateEffet = a.DateEffet?.ToDateTime(TimeOnly.MinValue);
        Anomalies = g.Anomalies;
        Pages = g.Pages;
        PropertyChanged += (_, e) => { if (e.PropertyName != nameof(Complet)) { OnPropertyChanged(nameof(Complet)); modifie(); } };
    }

    [ObservableProperty] private string _matricule;
    [ObservableProperty] private string _nom;
    [ObservableProperty] private string _categorie;
    [ObservableProperty] private int _ancienIndice;
    [ObservableProperty] private int _nouvelIndice;
    [ObservableProperty] private DateTime? _dateEffet;
    [ObservableProperty] private decimal _its;
    [ObservableProperty] private decimal _brutImposable;

    public IReadOnlyList<string> Anomalies { get; }
    public string TexteAnomalies => string.Join("\n", Anomalies);
    public IReadOnlyList<int> Pages { get; }
    /// <summary>Ligne à regarder de près : au moins une anomalie à l'import.</summary>
    public bool AVerifier => Anomalies.Count > 0;
    /// <summary>Assez renseignée pour être calculée.</summary>
    public bool Complet => AncienIndice > 0 && NouvelIndice > 0 && DateEffet is not null && Matricule.Length > 0;

    public AgentGlissement VersAgent() => new(Matricule.Trim(), Nom.Trim(), "", Categorie.Trim(),
        DateEffet is { } d ? DateOnly.FromDateTime(d) : null, AncienIndice, NouvelIndice, Its, BrutImposable);
}

/// <summary>Une ligne de budget lue dans le projet de l'EPN et l'état SIGOBE ; case vide = montant non lu.</summary>
public partial class LigneControleBudget(BudgetLu b) : ObservableObject
{
    public string Compte { get; } = b.Compte;
    [ObservableProperty] private decimal? _budgetVote = b.BudgetVote;
    [ObservableProperty] private decimal? _budgetActuel = b.BudgetActuel;
    [ObservableProperty] private decimal? _execution = b.Execution;
    [ObservableProperty] private decimal? _demandeEpn = b.DemandeEpn;
    public bool AVerifier => b.AVerifier;
    public string TexteAnomalies => string.Join(" ; ", b.Anomalies);
    public BudgetLu VersLu() => b with { BudgetVote = BudgetVote, BudgetActuel = BudgetActuel, Execution = Execution, DemandeEpn = DemandeEpn };
}

/// <summary>
/// Étape 3 du parcours : la proposition d'import, page scannée à côté. Rien n'est écrit dans le dossier
/// avant « Valider », et la validation exige des glissements complets (indices et date d'effet).
/// </summary>
public partial class ControleImportViewModel : ObservableObject
{
    readonly IReadOnlyList<PageImage> _pages;
    readonly Action<IEnumerable<AgentGlissement>, IEnumerable<BudgetLu>> _valider;

    public ControleImportViewModel(PropositionImport p, IReadOnlyList<PageImage> pages,
        Action<IEnumerable<AgentGlissement>, IEnumerable<BudgetLu>> valider)
    {
        (_pages, _valider) = (pages, valider);
        foreach (var g in p.Glissements) Glissements.Add(new LigneControleGlissement(g, Actualiser));
        foreach (var b in p.Budget) Budget.Add(new LigneControleBudget(b));
        AnomaliesGenerales = p.Anomalies;
        PagesClassees = p.Pages.Select(x => $"Page {x.Page} : {Libelle(x.Type)}").ToList();
    }

    static string Libelle(Mse.Import.Pieces.TypePiece t) => t switch
    {
        Mse.Import.Pieces.TypePiece.Bulletin => "bulletin de solde",
        Mse.Import.Pieces.TypePiece.EtatGlissements => "état des glissements",
        Mse.Import.Pieces.TypePiece.Acte => "acte ou certificat",
        Mse.Import.Pieces.TypePiece.ProjetBudget => "projet de budget",
        Mse.Import.Pieces.TypePiece.EtatSigobe => "état SIGOBE",
        Mse.Import.Pieces.TypePiece.NotificationBudgetaire => "notification budgétaire",
        _ => "autre pièce (ignorée)",
    };

    public ObservableCollection<LigneControleGlissement> Glissements { get; } = [];
    public ObservableCollection<LigneControleBudget> Budget { get; } = [];
    public IReadOnlyList<string> AnomaliesGenerales { get; }
    public IReadOnlyList<string> PagesClassees { get; }

    [ObservableProperty] private LigneControleGlissement? _ligneChoisie;
    [ObservableProperty] private PageImage? _pageAffichee;

    public IReadOnlyList<int> PagesDeLaLigne => LigneChoisie?.Pages ?? [];

    partial void OnLigneChoisieChanged(LigneControleGlissement? value)
    {
        OnPropertyChanged(nameof(PagesDeLaLigne));
        AfficherPage(value?.Pages.Order().FirstOrDefault() ?? 0);
    }

    [RelayCommand]
    void AfficherPage(int numero) => PageAffichee = _pages.FirstOrDefault(p => p.Numero == numero) ?? PageAffichee;

    public bool PeutValider => Glissements.All(l => l.Complet);
    public int LignesIncompletes => Glissements.Count(l => !l.Complet);

    void Actualiser()
    {
        OnPropertyChanged(nameof(PeutValider));
        OnPropertyChanged(nameof(LignesIncompletes));
        ValiderCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(PeutValider))]
    void Valider() => _valider(Glissements.Select(l => l.VersAgent()).ToList(), Budget.Select(b => b.VersLu()).ToList());

    [RelayCommand]
    void RetirerLigne(LigneControleGlissement? l)
    {
        if (l is null) return;
        Glissements.Remove(l);
        Actualiser();
    }
}
