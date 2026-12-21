using LendingLibrary.Data;
using LendingLibrary.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using LendingLibrary.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(Policies.AdminOnly, policy => policy.RequireRole(Roles.Admin));
    options.AddPolicy(Policies.MemberOnly, policy => policy.RequireRole(Roles.User));
});

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Admin", Policies.AdminOnly);
    options.Conventions.AuthorizePage("/Profile", Policies.MemberOnly);
    options.Conventions.AuthorizePage("/MyLoans", Policies.MemberOnly);
});

var connectionString = builder.Configuration.GetConnectionString("LibraryDb")
    ?? throw new InvalidOperationException(
        "Δεν βρέθηκε το connection string 'LibraryDb'. Έλεγξε τα User Secrets.");

var serverVersion = new MySqlServerVersion(new Version(8, 0, 46));

builder.Services.AddDbContext<LibraryDbContext>(options =>
    options.UseMySql(connectionString, serverVersion));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<LibraryDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.Configure<LibrarySettings>(
    builder.Configuration.GetSection(LibrarySettings.SectionName));

builder.Services.AddScoped<LoanService>();

builder.Services.AddScoped<MemberApprovalService>();

builder.Services.AddScoped<BookService>();

builder.Services.AddScoped<AdminSummaryService>();

builder.Services.AddHttpClient<OpenLibraryClient>(client =>
{
    client.BaseAddress = new Uri("https://openlibrary.org/");
    client.Timeout = TimeSpan.FromSeconds(10);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("LendingLibrary/1.0 (learning project)");
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    if (app.Environment.IsDevelopment())
    {
        var db = services.GetRequiredService<LibraryDbContext>();
        await db.Database.MigrateAsync();
    }

    await IdentitySeeder.SeedRolesAndAdminAsync(services, app.Configuration);

    if (app.Environment.IsDevelopment())
    {
        await IdentitySeeder.SeedDemoUsersAsync(services);
        await DbSeeder.SeedAsync(services.GetRequiredService<LibraryDbContext>());
    }
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();   
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();