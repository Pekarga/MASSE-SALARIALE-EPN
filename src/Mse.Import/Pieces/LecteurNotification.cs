using System.Text.RegularExpressions;
using Mse.Import.Ocr;
using Mse.Import.Texte;

namespace Mse.Import.Pieces;

public sealed record NotificationLue(IReadOnlyList<MontantLu> Montants, IReadOnlyList<string> Anomalies);

/// <summary>
/// Notification budgétaire de l'EPN (ABDEL, 16/12) : montant notifié par compte, qui donne le budget voté et le budget actuel.
/// Aucun modèle reçu : chaque ligne qui commence par un compte de la fiche (6 ou 8 chiffres) donne son dernier montant.
/// Un montant mêlé de lettres (« 6O3 ») ou absent est signalé, jamais deviné.
/// </summary>
public static partial class LecteurNotification
{
    [GeneratedRegex(@"^\d{6}(\d{2})?$")] private static partial Regex Compte();
    [GeneratedRegex(@"\d")] private static partial Regex UnChiffre();
    [GeneratedRegex(@"^[\d\s.,]+$")] private static partial Regex Numerique();

    public static NotificationLue Lire(PageLue page)
    {
        int n = page.Numero;
        var montants = new List<MontantLu>();
        var anomalies = new List<string>();
        int comptesVus = 0;
        foreach (var l in Lignes.Regrouper(Redressement.Redresser(page.Mots)))
        {
            var premier = l.Mots[0].Texte.Trim('|', '[', ']');
            if (!Compte().IsMatch(premier)) continue;
            var compte = ComptesLus.VersFiche(premier);
            if (compte is null) continue; // compte hors masse salariale
            comptesVus++;

            var suite = l with { Mots = l.Mots.Skip(1).ToList() };
            if (suite.Mots.Any(m => UnChiffre().IsMatch(m.Texte) && !Numerique().IsMatch(m.Texte)))
            {
                anomalies.Add($"Notification p. {n} : montant du compte {premier} illisible");
                continue;
            }
            var lus = Nombres.MontantsDetailles(suite);
            if (lus.Count == 0) { anomalies.Add($"Notification p. {n} : montant du compte {premier} absent"); continue; }
            var dernier = lus[^1];
            montants.Add(new(compte, new ValeurLue<decimal>(dernier.Valeur, n, dernier.Mots.Min(m => m.Confiance), null)));
        }
        if (comptesVus == 0) anomalies.Add($"Notification p. {n} : aucun compte de la masse salariale lu");
        return new(montants, anomalies);
    }
}
