using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using System.Resources;

namespace LendingLibrary.Helpers;

public static class EnumExtensions
{
    // Το ίδιο .resx που χρησιμοποιεί και το IStringLocalizer<SharedResource>,
    // διαβασμένο απευθείας, γιατί μια static μέθοδος δεν έχει dependency injection.
    private static readonly ResourceManager Resources =
        new("LendingLibrary.Resources.SharedResource", typeof(SharedResource).Assembly);

    public static string GetDisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        var name = member?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();

        try
        {
            // Στα ελληνικά βρίσκει τη μετάφραση. Στα αγγλικά δεν υπάρχει .resx, οπότε μένει το όνομα.
            return Resources.GetString(name, CultureInfo.CurrentUICulture) ?? name;
        }
        catch (MissingManifestResourceException)
        {
            return name;
        }
    }
}
