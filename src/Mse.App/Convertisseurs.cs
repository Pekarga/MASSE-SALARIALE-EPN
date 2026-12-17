using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace Mse.App;

/// <summary>Octets d'une page scannée (JPEG ou PNG) vers une image affichable.</summary>
public sealed class OctetsVersImage : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not byte[] { Length: > 0 } octets) return null;
        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = new MemoryStream(octets);
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception e) when (e is NotSupportedException or FileFormatException or IOException) { return null; }
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>Vrai → visible ; avec le paramètre « inverse », vrai → masqué.</summary>
public sealed class BoolVersVisibilite : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool v = value is true || value is int n && n > 0 || value is not null and not bool and not int;
        if (parameter is "inverse") v = !v;
        return v ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}

/// <summary>
/// Indice ou montant à zéro affiché vide : une donnée absente ne doit pas ressembler à un vrai zéro.
/// Une cellule vidée par l'utilisateur redevient zéro.
/// </summary>
public sealed class ZeroVersVide : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        int i when i == 0 => "",
        decimal d when d == 0 => "",
        IFormattable f when parameter is string format => f.ToString(format, culture),
        _ => value,
    };

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var t = (value as string)?.Trim() ?? "";
        var cible = Nullable.GetUnderlyingType(targetType) ?? targetType;
        if (t.Length == 0) return System.Convert.ChangeType(0, cible, culture);
        // Même tolérance que la saisie habituelle : espaces de milliers (insécables compris) retirés.
        t = t.Replace(" ", "").Replace("\u00A0", "").Replace("\u202F", "");
        return System.Convert.ChangeType(decimal.Parse(t, NumberStyles.Number, culture), cible, culture);
    }
}
