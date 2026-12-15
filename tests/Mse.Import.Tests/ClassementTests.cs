using Mse.Import.Pieces;

namespace Mse.Import.Tests;

public class ClassementTests
{
    [Theory]
    [InlineData("bulletin-agent1", TypePiece.Bulletin)]
    [InlineData("etat-glissements", TypePiece.EtatGlissements)]
    [InlineData("certificat-agent1", TypePiece.Acte)]
    [InlineData("acte-agent1", TypePiece.Acte)]
    [InlineData("projet-budget", TypePiece.ProjetBudget)]
    [InlineData("sigobe", TypePiece.EtatSigobe)]
    [InlineData("courrier", TypePiece.Autre)]
    public void Page_classee(string fixture, TypePiece attendu) => Assert.Equal(attendu, Classement.Classer(Fixtures.Page(fixture)));
}
