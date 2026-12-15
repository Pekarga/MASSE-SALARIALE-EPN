namespace Mse.Calcul.Comptes;

/// <summary>Ligne de la fiche budget : un compte, ou un sous-total de lignes précédentes.</summary>
public sealed record LigneFiche(string Code, string Libelle, bool EstSousTotal, IReadOnlyList<string> Composants);

/// <summary>
/// Plan de la fiche budget, dans l'ordre de l'onglet « OIPR_BP_2027 » du récap 2027.
/// Codes : ceux de la fiche (« 663300-1 » = personnel permanent) ; les comptes du personnel contractuel
/// sont préfixés « C- » pour les distinguer des comptes permanents de même numéro. Sous-totaux : « L&lt;ligne&gt; ».
/// </summary>
public static class PlanComptes
{
    static LigneFiche Compte(string code, string libelle) => new(code, libelle, false, []);
    static LigneFiche SousTotal(string code, string libelle, params string[] composants) => new(code, libelle, true, composants);

    public static IReadOnlyList<LigneFiche> Fiche { get; } =
    [
        SousTotal("L10", "Charges fiscales et sociales", "L15", "L20", "L26"),
        Compte("629131", "Impôts sur salaires part patronale"),
        Compte("629132", "Taxes d'apprentissage"),
        Compte("629133", "Taxes de la Formation Continue"),
        Compte("629139", "Autres taxes sur salaires"),
        SousTotal("L15", "Sous-Total Taxes et impôts directs", "629131", "629132", "629133", "629139"),
        Compte("648110", "Pensions de retraite des fonctionnaires CGRAE / Part Salarié"),
        Compte("648120", "Pensions de retraite des fonctionnaires CGRAE / Part Employeur"),
        Compte("648210", "Pensions de retraite des autres agents de l'Etat CNPS / Part Employeur"),
        Compte("648220", "Pensions de retraite des autres agents de l'Etat CNPS / Part Salarié"),
        SousTotal("L20", "Sous-Total Pensions de retraites des fonctionnaires et autres agents de l'Etat", "648110", "648120", "648210", "648220"),
        Compte("664200", "Cotisations retraite des personnels militaires"),
        Compte("664300", "Cotisations CNPS des agents contractuels et décisionnaires"),
        Compte("664310", "Cotisations CNPS des agents contractuels et décisionnaires Part Salarié"),
        Compte("664320", "Cotisations CNPS des agents contractuels et décisionnaires Part Employeur"),
        Compte("664900", "Cotisations sociales non ventilées"),
        SousTotal("L26", "Sous-Total Cotisations sociales", "664200", "664300", "664310", "664320", "664900"),
        SousTotal("L27", "Salaires et accessoires du personnel permanent", "L33", "L49", "L61", "L63", "L65"),
        Compte("661100", "Fonctionnaires de catégorie A"),
        Compte("661200", "Fonctionnaires de catégorie B"),
        Compte("661300", "Fonctionnaires de catégorie C"),
        Compte("661400", "Fonctionnaires de catégorie D"),
        Compte("661900", "Autres catégories de fonctionnaires et agents de l'Etat"),
        SousTotal("L33", "Sous-Total Traitement et salaires en espèces", "661100", "661200", "661300", "661400", "661900"),
        Compte("663100", "Indemnités de fonction"),
        Compte("663200", "Indemnités de logement"),
        Compte("663300-1", "Indemnités de résidence"),
        Compte("663400", "Indemnités de responsabilité"),
        Compte("663500-1", "Indemnités de transport"),
        Compte("663800", "Indemnités d'utilisation des véhicules personnels des agents de l'Etat"),
        Compte("663910", "Prime de recherche"),
        Compte("663920", "Prime académique"),
        Compte("663930", "Prime d'encadrement"),
        Compte("663940", "Emoluments hospitaliers"),
        Compte("663950", "Emoluments hospitaliers particuliers"),
        Compte("663960", "Différentiel santé"),
        Compte("663970", "Indemnité Para-Médicale"),
        Compte("663980", "Indemnité forfaitaire santé"),
        Compte("663990-1", "Autres primes et indemnités"),
        SousTotal("L49", "Sous-Total Primes et indemnités", "663100", "663200", "663300-1", "663400", "663500-1", "663800", "663910", "663920", "663930", "663940", "663950", "663960", "663970", "663980", "663990-1"),
        Compte("665500", "Participation aux abonnements payés aux transporteurs pour le personnel"),
        Compte("665600", "Assurances maladie en faveur du personnel"),
        Compte("665800", "Frais d'obsèques du personnel"),
        Compte("665910", "Primes de risque"),
        Compte("665920", "Primes de patrouille"),
        Compte("665930", "Indemnités de Saturnisme"),
        Compte("665940", "Primes de téléphone"),
        Compte("665950", "Primes d'intéressement"),
        Compte("665960", "Indemnités de Performance"),
        Compte("665970", "Capital décès"),
        Compte("665980", "Indemnités de judicature"),
        SousTotal("L61", "Sous-Total Avantages en nature au personnel", "665500", "665600", "665800", "665910", "665920", "665930", "665940", "665950", "665960", "665970", "665980"),
        Compte("666100", "Allocations familiales"),
        SousTotal("L63", "Sous-Total Prestations sociales", "666100"),
        Compte("669900-1", "Autres dépenses de personnel"),
        SousTotal("L65", "Sous-Total Autres Dépenses de personnel", "669900-1"),
        SousTotal("L66", "Salaires et accessoires du Personnel Contractuel", "L70", "L74", "L81", "L83"),
        Compte("C-662110", "Salaires et appointements du personnel sous contrat et des décisionnaires ivoiriens"),
        Compte("C-662200", "Rémunérations du personnel occasionnel"),
        Compte("C-662500", "Rémunérations de techniciens et experts étrangers"),
        SousTotal("L70", "Sous-Total Salaires et appointements du personnel sous contrat", "C-662110", "C-662200", "C-662500"),
        Compte("C-663300", "Indemnités de résidence"),
        Compte("C-663500", "Indemnités de transport"),
        Compte("C-663990", "Autres primes et indemnités"),
        SousTotal("L74", "Sous-Total Primes et indemnités", "C-663300", "C-663500", "C-663990"),
        Compte("C-665600", "Assurances maladie en faveur du personnel"),
        Compte("C-665800", "Frais d'obsèques du personnel"),
        Compte("C-665910", "Primes de risque"),
        Compte("C-665950", "Primes d'intéressement"),
        Compte("C-665960", "Indemnités de Performance"),
        Compte("C-666100", "Allocations familiales"),
        SousTotal("L81", "Sous-Total Avantages en nature au personnel", "C-665600", "C-665800", "C-665910", "C-665950", "C-665960", "C-666100"),
        Compte("C-669900", "Autres dépenses de personnel"),
        SousTotal("L83", "Sous-Total Autres Dépenses de personnel", "C-669900"),
        SousTotal("L84", "Total Général Charges de personnel", "L10", "L27", "L66"),
    ];

    public static LigneFiche? Trouver(string code) => Fiche.FirstOrDefault(l => l.Code == code);
}
