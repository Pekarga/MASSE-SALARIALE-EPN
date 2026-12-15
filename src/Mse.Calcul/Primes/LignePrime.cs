namespace Mse.Calcul.Primes;

/// <summary>Une ligne des tableaux « AUTRES AVANTAGES » (primes trimestrielles).</summary>
public sealed record LignePrime(
    string Matricule,
    string Nom,
    string Compte,
    decimal AncienMontant,
    decimal NouveauMontant,
    DateOnly? DateEffet);

public sealed record ResultatPrime(decimal TrimestresRappel, decimal Rappel, decimal Encours)
{
    public decimal Total => Rappel + Encours;
}
