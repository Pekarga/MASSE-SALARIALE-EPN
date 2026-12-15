using System.Text.RegularExpressions;

namespace Mse.Calcul.Tests;

public class VersionTests
{
    static string Racine()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "Directory.Build.props"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("Racine du dépôt introuvable.");
    }

    [Fact]
    public void Historique_contient_la_version_courante()
    {
        var racine = Racine();
        var props = File.ReadAllText(Path.Combine(racine, "Directory.Build.props"));
        var version = Regex.Match(props, @"<Version>([^<]+)</Version>").Groups[1].Value;
        Assert.NotEqual("", version);
        var historique = File.ReadAllText(Path.Combine(racine, "HISTORIQUE-DES-VERSIONS.md"));
        Assert.Matches(new Regex(@"^## " + Regex.Escape(version) + @"\b", RegexOptions.Multiline), historique);
    }
}
