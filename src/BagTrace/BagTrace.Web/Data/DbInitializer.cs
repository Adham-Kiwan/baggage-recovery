using System.Data;
using BagTrace.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BagTrace.Web.Data;

/// <summary>Applies EF migrations (creating the database if needed) and seeds roles + the admin account.</summary>
public static class DbInitializer
{
    public static readonly string[] Roles = ["Admin", "Manager", "Staff"];

    public static async Task InitializeAsync(IServiceProvider services, bool seedDemo)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var logger = sp.GetRequiredService<ILogger<ApplicationDbContext>>();
        var db = sp.GetRequiredService<ApplicationDbContext>();

        // SQL Server in Docker can take ~20-30s to accept connections on first start.
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await db.Database.MigrateAsync();
                break;
            }
            catch (Exception ex) when (attempt < 20)
            {
                logger.LogWarning("Database not ready (attempt {Attempt}): {Error}", attempt, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles)
            if (!await roleManager.RoleExistsAsync(role))
                EnsureSuccess(await roleManager.CreateAsync(new IdentityRole(role)), role);

        var config = sp.GetRequiredService<IConfiguration>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        await SeedAccountAsync(userManager, config["Seed:AdminEmail"], config["Seed:AdminPassword"], "Admin", "BagTrace Administrator");
        if (seedDemo)
        {
            await SeedAccountAsync(userManager, "manager@bagtrace.local", config["Seed:DemoManagerPassword"], "Manager", "BagTrace Manager");
            await SeedAccountAsync(userManager, "staff@bagtrace.local", config["Seed:DemoStaffPassword"], "Staff", "BagTrace Staff");
            await DemoDataSeeder.SeedFoundBagsAsync(db);
        }

        await transaction.CommitAsync();
    }

    private static async Task SeedAccountAsync(
        UserManager<ApplicationUser> users, string? email, string? password, string role, string fullName)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || await users.FindByEmailAsync(email) != null)
            return;

        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = fullName };
        EnsureSuccess(await users.CreateAsync(user, password), role);
        EnsureSuccess(await users.AddToRoleAsync(user, role), role);
    }

    private static void EnsureSuccess(IdentityResult result, string role)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not seed {role}: {string.Join(", ", result.Errors.Select(error => error.Code))}");
    }
}
