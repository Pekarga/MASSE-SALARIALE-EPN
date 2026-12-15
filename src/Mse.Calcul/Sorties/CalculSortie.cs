namespace Mse.Calcul.Sorties;

/// <summary>Reproduit « CALCUL RETRAITES 2027 » et « CALCUL DECES 2027 » (aucun arrondi dans ces feuilles).</summary>
public static class CalculSortie
{
    public static ResultatSortie Calculer(AgentSortant a, ParametresExercice p)
    {
        decimal ratio = Excel.Ratio(a.Its, a.BrutImposable);
        decimal k = a.Mois * a.SoldeBase;
        decimal m = k * p.TauxResidence;
        decimal o = k + m;
        var primes = a.PrimesMensuelles.ToDictionary(kv => kv.Key, kv => kv.Value * a.Mois);
        return new ResultatSortie(
            SoldeNet: k * (1 - (p.TauxCgraeSalarie + ratio)),
            ResidenceNette: m * (1 - ratio),
            CgraePatronal: k * p.TauxCgraePatronal,
            Is: o * p.TauxIs,
            Ta: o * p.TauxTa,
            Tfpc: o * p.TauxTfpc,
            CgraeSalarie: k * p.TauxCgraeSalarie,
            ImpotSalarie: o * ratio,
            Primes: primes);
    }
}
