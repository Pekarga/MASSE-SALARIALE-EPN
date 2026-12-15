using Mse.Import.Ocr;

namespace Mse.Import.Tests;

static class Fixtures
{
    public static PageLue Page(string nom, int numero = 1) =>
        Tsv.Lire(numero, File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "cit", nom + ".tsv")));
}
