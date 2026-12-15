using Mse.Calcul;
using Mse.Import.Ocr;
using Mse.Import.Pieces;
using Mse.Import.Texte;

namespace Mse.Import.Tests;

/// <summary>Cas relevés par la revue finale du plan 2 : un montant douteux doit devenir une anomalie.</summary>
public class CorrectionsRevueTests
{
    static MotLu M(string t, int x, int y) => new(t, x, y, 20 * Math.Max(1, t.Length) / 2, 20, 90f);

    static PageLue Modifier(PageLue p, Func<MotLu, MotLu?> f, params MotLu[] ajouts) =>
        p with { Mots = p.Mots.Select(f).Where(m => m is not null).Select(m => m!).Concat(ajouts).ToList() };

    static PageLue Remplacer(PageLue p, string ancien, params string[] nouveaux)
    {
        var cible = p.Mots.First(m => m.Texte == ancien);
        var ajouts = nouveaux.Select((t, i) => cible with { Texte = t, X = cible.X + i * (cible.Largeur / 2 + 8), Largeur = cible.Largeur / 2 }).ToArray();
        return Modifier(p, m => m == cible ? null : m, ajouts);
    }

    [Theory]
    [InlineData("S", "171")]
    [InlineData("5", "17I")]
    [InlineData("1", "238", "48?")]
    public void C1_montant_partiel_illisible(params string[] mots)
    {
        var l = new LigneMots(100, mots.Select((t, i) => M(t, 1000 + i * 40, 100)).ToList());
        Assert.Equal(EtatCellule.Illisible, Colonnes.Montant(l, 900, 1300).Etat);
    }

    [Fact]
    public void C2_brut_imposable_mal_lu_signale()
    {
        var p = Remplacer(Fixtures.Page("bulletin-agent1", 36), "370465", "37O465");
        var b = LecteurBulletin.Lire(p);
        Assert.Equal(0m, b.BrutImposable.Valeur);
        Assert.NotNull(b.BrutImposable.Anomalie);
    }

    [Fact]
    public void C3_its_en_deux_mots()
    {
        var p = Remplacer(Fixtures.Page("bulletin-agent1", 36), "42.804.", "42", "804");
        Assert.Equal(42804m, LecteurBulletin.Lire(p).Its.Valeur);
    }

    [Fact]
    public void I1_reference_hors_colonnes_gains_retenues()
    {
        var p0 = Fixtures.Page("bulletin-agent1", 36);
        var code = p0.Mots.First(m => m.Texte == "799");
        var p = Modifier(p0, m => m, code with { Texte = "2022", X = 900, Y = code.Y + 18 });
        Assert.Equal(42804m, LecteurBulletin.Lire(p).Its.Valeur);
    }

    static PropositionImport Assembler(params PageLue[] pages) => AssembleurDossier.Assembler(pages, ParametresExercice.Exercice2027);

    [Fact]
    public void I2_acte_collectif_signale()
    {
        var acte = Fixtures.Page("acte-agent1", 35);
        var acte2 = Modifier(acte, m => m, M("200", 300, 40), M("002", 360, 40), M("B", 420, 40));
        var g = Assembler(Fixtures.Page("etat-glissements", 29), Fixtures.Page("bulletin-agent1", 36), acte2).Glissements[0];
        Assert.Contains(g.Anomalies, a => a.Contains("plusieurs agents"));
    }

    [Fact]
    public void I2_controle_impossible_signale()
    {
        var etat = Remplacer(Fixtures.Page("etat-glissements", 29), "405", "4O5");
        var g = Assembler(etat, Fixtures.Page("bulletin-agent1", 36), Fixtures.Page("acte-agent1", 35)).Glissements[0];
        Assert.Contains(g.Anomalies, a => a.Contains("contrôle impossible", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void I2_nouvel_indice_pas_superieur_signale()
    {
        var acte = Remplacer(Fixtures.Page("acte-agent1", 35), "1735", "1300");
        var g = Assembler(Fixtures.Page("etat-glissements", 29), Fixtures.Page("bulletin-agent1", 36), acte).Glissements[0];
        Assert.Contains(g.Anomalies, a => a.Contains("n'est pas supérieur"));
    }

    [Fact]
    public void I3_matricule_de_l_etat_corrige_par_le_bulletin()
    {
        var etat = Remplacer(Fixtures.Page("etat-glissements", 29), "100001A", "100007A");
        var g = Assembler(etat, Fixtures.Page("bulletin-agent1", 36), Fixtures.Page("acte-agent1", 35)).Glissements[0];
        Assert.Equal("100001A", g.Agent.Matricule);
        Assert.Equal(1735, g.Agent.NouvelIndice);
        Assert.Contains(g.Anomalies, a => a.Contains("100007A"));
    }

    [Fact]
    public void I4_categorie_illisible_signalee()
    {
        var etat = Remplacer(Fixtures.Page("etat-glissements", 29), "A4", "84");
        var e = LecteurEtatGlissements.Lire(etat);
        Assert.Contains(e.Anomalies, a => a.Contains("catégorie", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void I5_page_commencant_au_bloc_nouvel_indice()
    {
        var etat = Modifier(Fixtures.Page("etat-glissements", 29), m => m.Y is > 220 and < 480 ? null : m);
        var e = LecteurEtatGlissements.Lire(etat);
        Assert.Empty(e.Lignes);
        Assert.Contains(e.Anomalies, a => a.Contains("absent du bloc « ancien indice »"));
    }

    [Fact]
    public void I5_etat_en_double_dedoublonne()
    {
        var etat = Fixtures.Page("etat-glissements", 29);
        var p = Assembler(etat, etat with { Numero = 30 });
        Assert.Equal(4, p.Glissements.Count);
        Assert.Contains(p.Anomalies, a => a.Contains("plusieurs fois"));
    }

    [Fact]
    public void I6_sigobe_sans_section_personnel_signale()
    {
        var s = LecteurSigobe.Lire(Modifier(Fixtures.Page("sigobe", 11), m => m.Texte == "Personnel" ? null : m));
        Assert.Contains(s.Anomalies, a => a.Contains("Personnel"));
    }

    [Fact]
    public void I8_page_vide_ou_peu_fiable_signalee()
    {
        var floue = new PageLue(5, 0, [new MotLu("xx", 10, 10, 20, 20, 20f), new MotLu("yy", 50, 10, 20, 20, 25f)]);
        var vide = new PageLue(6, 0, []);
        var p = Assembler(floue, vide);
        Assert.Contains(p.Anomalies, a => a.StartsWith("Page 5"));
        Assert.Contains(p.Anomalies, a => a.StartsWith("Page 6"));
    }
}
