using Mse.Import.Ocr;
using Mse.Import.Pieces;

namespace Mse.Import.Tests;

public class LecteurNotificationTests
{
    // Une ligne de tableau : mots placés de gauche à droite à la même hauteur.
    static IEnumerable<MotLu> Ligne(int y, params string[] mots)
    {
        int x = 100;
        foreach (var m in mots) { yield return new MotLu(m, x, y, m.Length * 14, 30, 92f); x += m.Length * 14 + 18; }
    }

    static PageLue Page(params IEnumerable<MotLu>[] lignes) => new(7, 0, lignes.SelectMany(l => l).ToList());

    [Fact]
    public void Montant_notifie_par_compte_dernier_montant_de_la_ligne()
    {
        var r = LecteurNotification.Lire(Page(
            Ligne(100, "NOTIFICATION", "BUDGETAIRE", "2026"),
            Ligne(200, "629131", "Impôts", "sur", "salaires", "7", "603", "461"),
            Ligne(260, "66110000", "Salaires", "de", "base", "120", "000", "000")));
        Assert.Empty(r.Anomalies);
        Assert.Equal(7_603_461m, r.Montants.Single(m => m.Compte == "629131").Montant.Valeur);
        Assert.Contains(r.Montants, m => m.Montant.Valeur == 120_000_000m);
        Assert.All(r.Montants, m => Assert.Equal(7, m.Montant.Page));
    }

    [Fact]
    public void Montant_douteux_ou_absent_signale_jamais_devine()
    {
        var r = LecteurNotification.Lire(Page(
            Ligne(200, "629131", "Impôts", "sur", "salaires", "7", "6O3", "461"),
            Ligne(260, "629132", "Taxe", "d'apprentissage")));
        Assert.Empty(r.Montants);
        Assert.Contains(r.Anomalies, a => a.Contains("629131") && a.Contains("illisible"));
        Assert.Contains(r.Anomalies, a => a.Contains("629132") && a.Contains("absent"));
    }

    [Fact]
    public void Page_sans_compte_signalee()
    {
        var r = LecteurNotification.Lire(Page(Ligne(100, "Le", "Directeur", "du", "Budget")));
        Assert.Contains(r.Anomalies, a => a.Contains("aucun compte"));
    }
}
