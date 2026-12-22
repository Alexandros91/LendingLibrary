using LendingLibrary.Enums;
using LendingLibrary.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LendingLibrary.Data;

public static class IdentitySeeder
{
    private const string DemoPassword = "user123";

    // FullName = null σημαίνει «λογαριασμός χωρίς προφίλ μέλους»
    private static readonly (string Email, string? FullName, string? Address, string? Phone, ApprovalStatus Status)[] DemoUsers =
    {
        // Βρετανικά demo στοιχεία. Οι αριθμοί 07700 900xxx είναι δεσμευμένοι από την Ofcom για χρήση σε παραδείγματα
        ("emily@library.local",    "Emily Carter",       "14 Elm Street, Bristol BS1 4DJ",     "07700 900123", ApprovalStatus.Approved),
        ("james@library.local",    "James Wilson",       "22 Baker Road, Manchester M1 2AB",   "07700 900456", ApprovalStatus.Approved),
        ("maria@library.local",    "Μαρία Παπαδοπούλου", "Πατησίων 12, Αθήνα",                 "6901234567",   ApprovalStatus.Approved),
        ("sophie@library.local",   "Sophie Evans",       "5 High Street, Cardiff CF10 1AA",    "07700 900789", ApprovalStatus.Pending),
        ("daniel@library.local",   "Daniel Hughes",      "9 Castle Road, Edinburgh EH1 2NG",   "07700 900321", ApprovalStatus.Rejected),
        ("nikos@library.local",    null,                 null,                                 null,           ApprovalStatus.Approved),
    };

    // ---------- ΡΟΛΟΙ + ADMIN (τρέχει πάντα) ----------
    public static async Task SeedRolesAndAdminAsync(IServiceProvider services, IConfiguration config)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                Log(await roleManager.CreateAsync(new IdentityRole(role)), $"role {role}");
        }

        var email = config["AdminSeed:Email"];
        var password = config["AdminSeed:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            Console.WriteLine("[Seeder] No AdminSeed found in User Secrets, so no admin was created.");
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                ApprovalStatus = ApprovalStatus.Approved
            };

            var created = await userManager.CreateAsync(admin, password);
            Log(created, $"admin {email}");
            if (!created.Succeeded) return;
        }

        if (!await userManager.IsInRoleAsync(admin, Roles.Admin))
            Log(await userManager.AddToRoleAsync(admin, Roles.Admin), $"Admin role for {email}");
    }

    // ---------- DEMO ΧΡΗΣΤΕΣ + ΠΡΟΦΙΛ (μόνο σε Development) ----------
    public static async Task SeedDemoUsersAsync(IServiceProvider services)
    {
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var db = services.GetRequiredService<LibraryDbContext>();

        foreach (var (email, fullName, address, phone, status) in DemoUsers)
        {
            var user = await userManager.FindByEmailAsync(email);

            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    PhoneNumber = phone,
                    ApprovalStatus = status
                };

                var created = await userManager.CreateAsync(user, DemoPassword);
                Log(created, $"user {email}");
                if (!created.Succeeded) continue;

                Log(await userManager.AddToRoleAsync(user, Roles.User), $"User role for {email}");
            }

            if (fullName is not null && !await db.Members.AnyAsync(m => m.UserId == user.Id))
            {
                db.Members.Add(new Member { UserId = user.Id, FullName = fullName, Address = address });
            }
        }

        await db.SaveChangesAsync();
    }

    private static void Log(IdentityResult result, string what)
    {
        if (result.Succeeded)
            Console.WriteLine($"[Seeder] OK: {what}");
        else
            Console.WriteLine($"[Seeder] FAILED: {what} -> " +
                              string.Join(", ", result.Errors.Select(e => e.Description)));
    }
}