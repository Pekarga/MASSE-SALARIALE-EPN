namespace Mse.Calcul;

/// <summary>Équivalents exacts des fonctions Excel utilisées par les classeurs.</summary>
public static class Excel
{
    /// <summary>ROUND(x;0) d'Excel : demi vers l'extérieur.</summary>
    public static decimal Round(decimal x) => Math.Round(x, 0, MidpointRounding.AwayFromZero);

    /// <summary>DATEDIF(debut;fin;"M") + (JOUR(fin) − JOUR(debut)) / 30 ; 0 sans date ou si debut &gt; fin.</summary>
    public static decimal MoisDus(DateOnly? debut, DateOnly fin)
    {
        if (debut is not { } d || d > fin) return 0m;
        int mois = (fin.Year - d.Year) * 12 + fin.Month - d.Month;
        if (fin.Day < d.Day) mois--;
        return mois + (fin.Day - d.Day) / 30m;
    }

    /// <summary>Ratio d'impôt salarié = ITS ÷ brut imposable ; 0 si le brut est nul.</summary>
    public static decimal Ratio(decimal its, decimal brutImposable) =>
        brutImposable == 0m ? 0m : its / brutImposable;
}
