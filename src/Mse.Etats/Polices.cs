using System.Reflection;
using PdfSharp.Fonts;

namespace Mse.Etats;

/// <summary>Fournit Liberation Sans (équivalent libre d'Arial) à PDFsharp, quelle que soit la police demandée.</summary>
sealed class Polices : IFontResolver
{
    static readonly object Verrou = new();
    static bool _installe;

    public static void Installer()
    {
        lock (Verrou)
        {
            if (_installe) return;
            if (GlobalFontSettings.FontResolver is null) GlobalFontSettings.FontResolver = new Polices();
            _installe = true;
        }
    }

    public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
        new(isBold ? "LiberationSans-Bold" : "LiberationSans-Regular");

    public byte[] GetFont(string faceName)
    {
        using var flux = Assembly.GetExecutingAssembly().GetManifestResourceStream($"Mse.Etats.Polices.{faceName}.ttf")
                         ?? throw new InvalidOperationException($"Police {faceName} absente");
        using var m = new MemoryStream();
        flux.CopyTo(m);
        return m.ToArray();
    }
}
