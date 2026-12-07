// Ši klasė nesukuria naujos paskyros. Ji suteikia admin teises jau egzistuojančiai paskyrai.

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using LicenseManager.Web.Services;

public static class AdminSetup
{
    // Metodas, priskiriantis naudotojui Admin rolę:
    public static async Task AssignAsync(IServiceProvider services, string email)
    {
        using IServiceScope scope = services.CreateScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<IdentityUser>>(); // Gauna objektą, skirtą naudotojų valdymui

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>(); // Gauna objektą, skirtą rolių valdymui
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var audit = scope.ServiceProvider.GetRequiredService<AuditService>();
        await using var transaction = await db.Database.BeginTransactionAsync();

        IdentityUser? user = await userManager.FindByEmailAsync(email.Trim());

        if (user is null) // Patikrina, ar naudotojas buvo rastas
        {
            throw new InvalidOperationException(
                "Account not found. Check the email address.");
        }

        if (!await roleManager.RoleExistsAsync("Admin")) // Jei Admin rolė neegzistuoja, ji sukuriama
        {
            IdentityResult createResult = await roleManager.CreateAsync(new IdentityRole("Admin")); // Sukuria Admin rolę, jei jos nėra

            CheckResult(createResult);
        }

        if (!await userManager.IsInRoleAsync(user, "Admin")) // Jei naudotojas dar nėra administratorius, priskiriama Admin rolė
        {
            IdentityResult assignResult = await userManager.AddToRoleAsync(user, "Admin"); // Priskiria naudotojui Admin rolę

            CheckResult(assignResult);
            audit.Record("Role.AdminAssigned", "User", user.Id, "Admin role assigned through the Development CLI",
                "Admin=false", "Admin=true", "System:AdminSetup");
            await db.SaveChangesAsync();
        }
        await transaction.CommitAsync();
    }

    private static void CheckResult(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            string errors = string.Join(
                "; ",
                result.Errors.Select(error => error.Description));

            throw new InvalidOperationException(errors);
        }
    }
}
