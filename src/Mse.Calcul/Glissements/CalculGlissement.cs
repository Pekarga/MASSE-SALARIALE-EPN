namespace Mse.Calcul.Glissements;

/// <summary>Reproduit les feuilles « CALCUL GLIS. 2027 », « … RAPPEL » et « … ENCOURS ».</summary>
public static class CalculGlissement
{
    public static ResultatGlissement Calculer(AgentGlissement a, ParametresExercice p)
    {
        decimal g = Excel.MoisDus(a.DateEffet, p.FinExercice);
        if (g == 0m)
            return new(0m, MontantsGlissement.Zero, MontantsGlissement.Zero, MontantsGlissement.Zero);

        decimal ratio = Excel.Ratio(a.Its, a.BrutImposable);
        decimal ecartSalaire = (a.NouvelIndice - a.AncienIndice) * p.PointIndice;   // K
        decimal o = ecartSalaire * g;                                               // O
        decimal q = o * p.TauxResidence;                                            // Q
        decimal s = Excel.Round(o + q);                                             // S

        var total = new MontantsGlissement(
            SoldeNet: Excel.Round(o * (1 - (p.TauxCgraeSalarie + ratio))),          // P
            ResidenceNette: Excel.Round(q * (1 - ratio)),                           // R
            CgraePatronal: Excel.Round(o * p.TauxCgraePatronal),                    // T
            Is: Excel.Round(s * p.TauxIs),                                          // U
            Ta: Excel.Round(s * p.TauxTa),                                          // V
            Tfpc: Excel.Round(s * p.TauxTfpc),                                      // W
            Fdfp: s * p.TauxFdfp,                                                   // X (hors total)
            CgraeSalarie: Excel.Round(o * p.TauxCgraeSalarie),                      // Y
            ImpotSalarie: Excel.Round(s * ratio));                                  // Z

        decimal moisRappel = Math.Max(0m, g - 12m);
        decimal Rappel(decimal m) => Excel.Round(m / g * moisRappel);
        var rappel = new MontantsGlissement(
            Rappel(total.SoldeNet), Rappel(total.ResidenceNette), Rappel(total.CgraePatronal),
            Rappel(total.Is), Rappel(total.Ta), Rappel(total.Tfpc), total.Fdfp / g * moisRappel,
            Rappel(total.CgraeSalarie), Rappel(total.ImpotSalarie));
        // L'encours prend le reste : rappel + encours = total, au franc près.
        var encours = new MontantsGlissement(
            total.SoldeNet - rappel.SoldeNet, total.ResidenceNette - rappel.ResidenceNette,
            total.CgraePatronal - rappel.CgraePatronal, total.Is - rappel.Is, total.Ta - rappel.Ta,
            total.Tfpc - rappel.Tfpc, total.Fdfp - rappel.Fdfp,
            total.CgraeSalarie - rappel.CgraeSalarie, total.ImpotSalarie - rappel.ImpotSalarie);

        return new(g, total, rappel, encours);
    }
}
