namespace Mse.Import.Pieces;

/// <summary>Codes poste du bulletin de solde (Direction de la Solde) et leur usage.</summary>
public static class PostesBulletin
{
    public const string SoldeBase = "124";
    public const string Its = "799";

    /// <summary>Postes de gain versés sur un compte de la fiche (montant mensuel).</summary>
    public static IReadOnlyDictionary<string, string> Comptes { get; } = new Dictionary<string, string>
    {
        ["228"] = "663500",   // Transport
        ["271"] = "663200",   // Indemnité de logement
    };

    /// <summary>Postes connus, lus pour contrôle seulement (recalculés par l'appli ou retenues).</summary>
    public static IReadOnlySet<string> Controle { get; } = new HashSet<string>
    {
        SoldeBase, Its,
        "425", // Indemnité de résidence (15 % recalculés)
        "743", // Retenue pension CGRAE
        "780", // Retenue MUGEFCI - CMU
        "973", // MUGEFCI - Ivoir Santé Plus
    };
}
