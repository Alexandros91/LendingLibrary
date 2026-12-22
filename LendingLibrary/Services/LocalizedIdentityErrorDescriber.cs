using LendingLibrary;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Localization;

namespace LendingLibrary.Services;

/// <summary>
/// Το ASP.NET Core Identity παράγει τα μηνύματα σφαλμάτων του (π.χ. «Passwords must have at least one digit»)
/// μέσω ενός IdentityErrorDescriber, ΜΟΝΟ στα αγγλικά. Εδώ τα περνάμε από τον localizer,
/// ώστε να εμφανίζονται στη γλώσσα που έχει επιλέξει ο χρήστης.
/// </summary>
public class LocalizedIdentityErrorDescriber : IdentityErrorDescriber
{
    private readonly IStringLocalizer<SharedResource> _l;

    public LocalizedIdentityErrorDescriber(IStringLocalizer<SharedResource> localizer) => _l = localizer;

    private IdentityError Error(string code, string message) => new() { Code = code, Description = message };

    public override IdentityError DefaultError()
        => Error(nameof(DefaultError), _l["An unknown error occurred."]);

    public override IdentityError ConcurrencyFailure()
        => Error(nameof(ConcurrencyFailure), _l["Someone else changed this record. Please try again."]);

    public override IdentityError PasswordMismatch()
        => Error(nameof(PasswordMismatch), _l["Incorrect password."]);

    public override IdentityError InvalidToken()
        => Error(nameof(InvalidToken), _l["Invalid token."]);

    public override IdentityError InvalidUserName(string? userName)
        => Error(nameof(InvalidUserName), _l["The email '{0}' is invalid.", userName ?? string.Empty]);

    public override IdentityError InvalidEmail(string? email)
        => Error(nameof(InvalidEmail), _l["The email '{0}' is invalid.", email ?? string.Empty]);

    public override IdentityError DuplicateUserName(string userName)
        => Error(nameof(DuplicateUserName), _l["The email '{0}' is already registered.", userName]);

    public override IdentityError DuplicateEmail(string email)
        => Error(nameof(DuplicateEmail), _l["The email '{0}' is already registered.", email]);

    public override IdentityError PasswordTooShort(int length)
        => Error(nameof(PasswordTooShort), _l["The password must be at least {0} characters long.", length]);

    public override IdentityError PasswordRequiresNonAlphanumeric()
        => Error(nameof(PasswordRequiresNonAlphanumeric), _l["The password must contain at least one special character."]);

    public override IdentityError PasswordRequiresDigit()
        => Error(nameof(PasswordRequiresDigit), _l["The password must contain at least one digit (0-9)."]);

    public override IdentityError PasswordRequiresLower()
        => Error(nameof(PasswordRequiresLower), _l["The password must contain at least one lowercase letter (a-z)."]);

    public override IdentityError PasswordRequiresUpper()
        => Error(nameof(PasswordRequiresUpper), _l["The password must contain at least one uppercase letter (A-Z)."]);

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars)
        => Error(nameof(PasswordRequiresUniqueChars), _l["The password must contain at least {0} different characters.", uniqueChars]);
}
