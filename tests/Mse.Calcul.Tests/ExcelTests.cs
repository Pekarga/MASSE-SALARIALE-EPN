using Mse.Calcul;

namespace Mse.Calcul.Tests;

public class ExcelTests
{
    [Fact] public void Round_demi_vers_le_haut() { Assert.Equal(3m, Excel.Round(2.5m)); Assert.Equal(-3m, Excel.Round(-2.5m)); }
    [Fact] public void MoisDus_1er_juillet_2026_au_31_decembre_2027() => Assert.Equal(18m, Excel.MoisDus(new(2026, 7, 1), new(2027, 12, 31)));
    [Fact] public void MoisDus_15_mars_2026() => Assert.Equal(21m + 16m / 30m, Excel.MoisDus(new(2026, 3, 15), new(2027, 12, 31)));
    [Fact] public void MoisDus_sans_date() => Assert.Equal(0m, Excel.MoisDus(null, new(2027, 12, 31)));
    [Fact] public void MoisDus_date_apres_fin() => Assert.Equal(0m, Excel.MoisDus(new(2028, 2, 1), new(2027, 12, 31)));
    [Fact] public void Ratio_brut_nul() => Assert.Equal(0m, Excel.Ratio(30000m, 0m));
    [Fact] public void Ratio_normal() => Assert.Equal(0.075m, Excel.Ratio(30000m, 400000m));
    [Fact] public void Parametres_2027() { var p = ParametresExercice.Exercice2027; Assert.Equal(233.456m, p.PointIndice); Assert.Equal(new DateOnly(2027, 12, 31), p.FinExercice); }
}
