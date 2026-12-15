using Mse.Calcul.Fiche;
using Mse.Calcul.Glissements;
using Mse.Calcul.Primes;
using Mse.Calcul.Sorties;

namespace Mse.Donnees;

public class Epn
{
    public int Id { get; set; }
    public required string Sigle { get; set; }
    public string Nom { get; set; } = "";
    public string Section { get; set; } = "";
    public string Programme { get; set; } = "";
    public string Type { get; set; } = "";
}

/// <summary>Le dossier d'un EPN pour un exercice : tout ce que le chargé d'étude a importé ou saisi.</summary>
public class DossierEpn
{
    public int Id { get; set; }
    public int EpnId { get; set; }
    public Epn Epn { get; set; } = null!;
    public int Annee { get; set; }
    public List<GlissementSaisi> Glissements { get; } = [];
    public List<SortieSaisie> Sorties { get; } = [];
    public List<PrimeSaisie> Primes { get; } = [];
    public List<BudgetSaisi> Budget { get; } = [];
}

public class GlissementSaisi
{
    public int Id { get; set; }
    public int DossierEpnId { get; set; }
    public string Matricule { get; set; } = "";
    public string Nom { get; set; } = "";
    public string Emploi { get; set; } = "";
    public string Categorie { get; set; } = "";
    public DateOnly? DateEffet { get; set; }
    public int AncienIndice { get; set; }
    public int NouvelIndice { get; set; }
    public decimal Its { get; set; }
    public decimal BrutImposable { get; set; }
    /// <summary>« import » (remplacé à chaque nouvel import du dossier) ou « saisie » (ajouté à la main, conservé).</summary>
    public string Origine { get; set; } = "saisie";

    public AgentGlissement VersCalcul() =>
        new(Matricule, Nom, Emploi, Categorie, DateEffet, AncienIndice, NouvelIndice, Its, BrutImposable);
}

public class SortieSaisie
{
    public int Id { get; set; }
    public int DossierEpnId { get; set; }
    public string Matricule { get; set; } = "";
    public string Nom { get; set; } = "";
    public string Emploi { get; set; } = "";
    public string Categorie { get; set; } = "";
    public MotifSortie Motif { get; set; }
    public decimal Mois { get; set; } = 12m;
    public decimal SoldeBase { get; set; }
    public decimal Its { get; set; }
    public decimal BrutImposable { get; set; }
    /// <summary>Primes du bulletin, montant mensuel par numéro de compte.</summary>
    public Dictionary<string, decimal> PrimesMensuelles { get; set; } = [];

    public AgentSortant VersCalcul() =>
        new(Matricule, Nom, Emploi, Categorie, Motif, Mois, SoldeBase, Its, BrutImposable, PrimesMensuelles);
}

public class PrimeSaisie
{
    public int Id { get; set; }
    public int DossierEpnId { get; set; }
    public string Matricule { get; set; } = "";
    public string Nom { get; set; } = "";
    public string Compte { get; set; } = "";
    public decimal AncienMontant { get; set; }
    public decimal NouveauMontant { get; set; }
    public DateOnly? DateEffet { get; set; }

    public LignePrime VersCalcul() => new(Matricule, Nom, Compte, AncienMontant, NouveauMontant, DateEffet);
}

public class BudgetSaisi
{
    public int Id { get; set; }
    public int DossierEpnId { get; set; }
    public string Compte { get; set; } = "";
    public decimal BudgetVote { get; set; }
    public decimal BudgetActuel { get; set; }
    public decimal Execution { get; set; }
    public decimal Ajustement { get; set; }
    public decimal DemandeEpn { get; set; }
    public string? Observation { get; set; }

    public SaisieBudget VersCalcul() => new(Compte, BudgetVote, BudgetActuel, Execution, Ajustement, DemandeEpn, Observation);
}

/// <summary>Paramètres d'un exercice modifiés par le chargé d'étude (sinon ceux de 2027 s'appliquent).</summary>
public class ParametresSaisis
{
    [System.ComponentModel.DataAnnotations.Key]
    public int Annee { get; set; }
    public decimal PointIndice { get; set; }
    public decimal TauxResidence { get; set; }
    public decimal TauxCgraePatronal { get; set; }
    public decimal TauxCgraeSalarie { get; set; }
    public decimal TauxIs { get; set; }
    public decimal TauxTa { get; set; }
    public decimal TauxTfpc { get; set; }
}
