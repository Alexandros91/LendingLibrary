using System.Globalization;

namespace LendingLibrary;

// Οι γλώσσες που υποστηρίζει η εφαρμογή, σε ένα σημείο.
public static class AppCultures
{
    public const string English = "en-GB";
    public const string Greek = "el-GR";

    public const string Default = English;

    public static readonly string[] All = { English, Greek };

    // ---- Γλώσσες για το ΠΕΡΙΕΧΟΜΕΝΟ (βιβλία), δίκοπο κλειδί στον πίνακα BookTranslations ----
    // Ο πίνακας Books κρατά το προεπιλεγμένο κείμενο (αγγλικά). Οι υπόλοιπες γλώσσες είναι μεταφράσεις.
    public const string DefaultLanguage = "en";
    public const string GreekLanguage = "el";

    // Οι γλώσσες που έχουν μετάφραση περιεχομένου (όλες εκτός της προεπιλεγμένης)
    public static readonly string[] TranslationLanguages = { GreekLanguage };

    // Η γλώσσα του τρέχοντος αιτήματος ("en" ή "el"), από το cookie που έβαλε ο διακόπτης
    public static string Language => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
}
