using CommunityToolkit.Mvvm.ComponentModel;
using Mse.Calcul.Comptes;
using Mse.Calcul.Fiche;
using Mse.Calcul.Glissements;
using Mse.Calcul.Primes;
using Mse.Calcul.Sorties;
using Mse.Donnees;

namespace Mse.Presentation;

/// <summary>Ligne éditable : chaque modification est écrite dans l'entité puis déclenche le recalcul du dossier.</summary>
public abstract class LigneEditable(Action modifie) : ObservableObject
{
    protected void Ecrire<T>(T ancien, T valeur, Action<T> ecrire, [System.Runtime.CompilerServices.CallerMemberName] string? nom = null)
    {
        if (EqualityComparer<T>.Default.Equals(ancien, valeur)) return;
        ecrire(valeur);
        OnPropertyChanged(nom);
        modifie();
    }

    protected void Signaler() => modifie();

    protected static DateTime? VersDate(DateOnly? d) => d?.ToDateTime(TimeOnly.MinValue);
    protected static DateOnly? DeDate(DateTime? d) => d is { } v ? DateOnly.FromDateTime(v) : null;
}

public sealed class LigneGlissement(GlissementSaisi e, Action modifie) : LigneEditable(modifie)
{
    public GlissementSaisi Entite => e;
    public string Origine => e.Origine == "import" ? "Import" : "Saisie";

    string _anomalies = "";
    /// <summary>Points relevés à la dernière lecture des pièces (non enregistrés) : la ligne s'affiche en ambre.</summary>
    public string TexteAnomalies { get => _anomalies; set { if (SetProperty(ref _anomalies, value)) OnPropertyChanged(nameof(AVerifier)); } }
    public bool AVerifier => _anomalies.Length > 0;
    public string Matricule { get => e.Matricule; set => Ecrire(e.Matricule, value, v => e.Matricule = v); }
    public string Nom { get => e.Nom; set => Ecrire(e.Nom, value, v => e.Nom = v); }
    public string Emploi { get => e.Emploi; set => Ecrire(e.Emploi, value, v => e.Emploi = v); }
    public string Categorie { get => e.Categorie; set => Ecrire(e.Categorie, value, v => e.Categorie = v); }
    public DateTime? DateEffet { get => VersDate(e.DateEffet); set => Ecrire(e.DateEffet, DeDate(value), v => e.DateEffet = v); }
    public int AncienIndice { get => e.AncienIndice; set => Ecrire(e.AncienIndice, value, v => e.AncienIndice = v); }
    public int NouvelIndice { get => e.NouvelIndice; set => Ecrire(e.NouvelIndice, value, v => e.NouvelIndice = v); }
    public decimal Its { get => e.Its; set => Ecrire(e.Its, value, v => e.Its = v); }
    public decimal BrutImposable { get => e.BrutImposable; set => Ecrire(e.BrutImposable, value, v => e.BrutImposable = v); }

    ResultatGlissement? _r;
    public decimal? Mois => _r?.Mois;
    public decimal? Rappel => _r?.Rappel.Total;
    public decimal? Encours => _r?.Encours.Total;
    public decimal? Total => _r?.Total.Total;
    internal void Afficher(ResultatGlissement? r) { _r = r; OnPropertyChanged(nameof(Mois)); OnPropertyChanged(nameof(Rappel)); OnPropertyChanged(nameof(Encours)); OnPropertyChanged(nameof(Total)); }
}

static class Montants
{
    /// <summary>Montant écrit à la française (« 50 000 », « 50 000,50 ») ; null si douteux, jamais deviné.</summary>
    public static decimal? Lire(string texte)
    {
        var t = texte.Replace('\u00A0', ' ').Replace('\u202F', ' ').Trim();
        if (!System.Text.RegularExpressions.Regex.IsMatch(t, @"^\d{1,3}( ?\d{3})*(,\d{1,2})?$")) return null;
        return decimal.Parse(t.Replace(" ", ""), System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.GetCultureInfo("fr-FR"));
    }
}

public sealed class LigneSortie(SortieSaisie e, Action modifie) : LigneEditable(modifie)
{
    public SortieSaisie Entite => e;
    public IReadOnlyList<MotifSortie> Motifs { get; } = [MotifSortie.Retraite, MotifSortie.Deces];
    public MotifSortie Motif { get => e.Motif; set => Ecrire(e.Motif, value, v => e.Motif = v); }
    public string Matricule { get => e.Matricule; set => Ecrire(e.Matricule, value, v => e.Matricule = v); }
    public string Nom { get => e.Nom; set => Ecrire(e.Nom, value, v => e.Nom = v); }
    public string Categorie { get => e.Categorie; set => Ecrire(e.Categorie, value, v => e.Categorie = v); }
    public decimal Mois { get => e.Mois; set => Ecrire(e.Mois, value, v => e.Mois = v); }
    public decimal SoldeBase { get => e.SoldeBase; set => Ecrire(e.SoldeBase, value, v => e.SoldeBase = v); }
    public decimal Its { get => e.Its; set => Ecrire(e.Its, value, v => e.Its = v); }
    public decimal BrutImposable { get => e.BrutImposable; set => Ecrire(e.BrutImposable, value, v => e.BrutImposable = v); }

    /// <summary>Primes mensuelles du bulletin, sous la forme « 663100 = 50 000 ; 663500 = 20 000 ».</summary>
    public string Primes
    {
        get => string.Join(" ; ", e.PrimesMensuelles.Select(kv => $"{kv.Key} = {kv.Value:N0}"));
        set
        {
            var lues = new Dictionary<string, decimal>();
            foreach (var part in (value ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var kv = part.Split('=', 2, StringSplitOptions.TrimEntries);
                if (kv.Length != 2 || kv[0].Length != 6 || !kv[0].All(char.IsAsciiDigit) || Montants.Lire(kv[1]) is not { } montant)
                    throw new FormatException($"« {part} » : écrire « compte = montant », par exemple 663100 = 50 000.");
                lues[kv[0]] = montant;
            }
            e.PrimesMensuelles = lues;
            OnPropertyChanged();
            Signaler();
        }
    }

    ResultatSortie? _r;
    public decimal? Total => _r?.Total;
    internal void Afficher(ResultatSortie? r) { _r = r; OnPropertyChanged(nameof(Total)); }
}

public sealed class LignePrime(PrimeSaisie e, Action modifie) : LigneEditable(modifie)
{
    public PrimeSaisie Entite => e;
    public string Matricule { get => e.Matricule; set => Ecrire(e.Matricule, value, v => e.Matricule = v); }
    public string Nom { get => e.Nom; set => Ecrire(e.Nom, value, v => e.Nom = v); }
    public string Compte { get => e.Compte; set => Ecrire(e.Compte, value, v => e.Compte = v); }
    public decimal AncienMontant { get => e.AncienMontant; set => Ecrire(e.AncienMontant, value, v => e.AncienMontant = v); }
    public decimal NouveauMontant { get => e.NouveauMontant; set => Ecrire(e.NouveauMontant, value, v => e.NouveauMontant = v); }
    public DateTime? DateEffet { get => VersDate(e.DateEffet); set => Ecrire(e.DateEffet, DeDate(value), v => e.DateEffet = v); }

    ResultatPrime? _r;
    public string Sens => _r is null ? "" : _r.Total >= 0 ? "Entrée" : "Sortie";
    public decimal? Rappel => _r?.Rappel;
    public decimal? Encours => _r?.Encours;
    internal void Afficher(ResultatPrime? r) { _r = r; OnPropertyChanged(nameof(Sens)); OnPropertyChanged(nameof(Rappel)); OnPropertyChanged(nameof(Encours)); }
}

/// <summary>Une ligne de compte de la fiche ; la saisie n'est créée dans le dossier qu'au premier montant saisi.</summary>
public sealed class LigneBudget(LigneFiche compte, DossierEpn d, Action modifie) : LigneEditable(modifie)
{
    BudgetSaisi? Saisie => d.Budget.FirstOrDefault(b => b.Compte == compte.Code);
    BudgetSaisi Creer()
    {
        var b = Saisie;
        if (b is null) d.Budget.Add(b = new BudgetSaisi { Compte = compte.Code });
        return b;
    }

    public string Compte => compte.Code;
    public string CodeAffiche => Mse.Etats.ExportExcel.CodeAffiche(compte);
    public string Libelle => compte.Libelle;
    public decimal BudgetVote { get => Saisie?.BudgetVote ?? 0; set => Ecrire(BudgetVote, value, v => Creer().BudgetVote = v); }
    public decimal BudgetActuel { get => Saisie?.BudgetActuel ?? 0; set => Ecrire(BudgetActuel, value, v => Creer().BudgetActuel = v); }
    public decimal Execution { get => Saisie?.Execution ?? 0; set => Ecrire(Execution, value, v => Creer().Execution = v); }
    public decimal Ajustement { get => Saisie?.Ajustement ?? 0; set => Ecrire(Ajustement, value, v => Creer().Ajustement = v); }
    public decimal DemandeEpn { get => Saisie?.DemandeEpn ?? 0; set => Ecrire(DemandeEpn, value, v => Creer().DemandeEpn = v); }
    public string Observation { get => Saisie?.Observation ?? ""; set => Ecrire(Observation, value, v => Creer().Observation = v.Length == 0 ? null : v); }

    LigneFicheCalculee? _r;
    public decimal Sorties => _r?.Sorties ?? 0;
    public decimal Entrees => _r?.Entrees ?? 0;
    public decimal Resultat => _r?.Resultat ?? 0;
    public decimal Projet => _r?.Projet ?? 0;
    public decimal Ecart => _r?.Ecart ?? 0;
    internal void Afficher(LigneFicheCalculee? r)
    {
        _r = r;
        foreach (var p in new[] { nameof(Sorties), nameof(Entrees), nameof(Resultat), nameof(Projet), nameof(Ecart),
                                  nameof(BudgetVote), nameof(BudgetActuel), nameof(Execution), nameof(Ajustement), nameof(DemandeEpn), nameof(Observation) })
            OnPropertyChanged(p);
    }
}

/// <summary>Ligne du récap des entrées et sorties.</summary>
public sealed record LigneRecap(string Code, string Libelle, decimal SortiesRappel, decimal SortiesEncours, decimal SortiesTotal,
    decimal EntreesRappel, decimal EntreesEncours, decimal EntreesTotal);
