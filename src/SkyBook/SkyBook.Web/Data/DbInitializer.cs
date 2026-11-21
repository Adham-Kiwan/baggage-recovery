using SkyBook.Web.Data.Seed;
using SkyBook.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace SkyBook.Web.Data;

/// <summary>Applies EF migrations (creating the database if needed), seeds roles + the admin account, and (Development only) the demo data.</summary>
public static class DbInitializer
{
    public static readonly string[] Roles = ["Admin", "Passenger"];

    public static async Task InitializeAsync(IServiceProvider services)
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

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles)
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        var config = sp.GetRequiredService<IConfiguration>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        await SeedAdminAsync(config, userManager, logger);

        // Demo data (flights, demo passenger, booking, bags) only in Development, never in production.
        if (sp.GetRequiredService<IHostEnvironment>().IsDevelopment())
            await ActivatorUtilities.CreateInstance<DemoDataSeeder>(sp).SeedAsync();
    }

    private static async Task SeedAdminAsync(IConfiguration config, UserManager<ApplicationUser> userManager, ILogger logger)
    {
        var email = config["Seed:AdminEmail"];
        var password = config["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;

        if (await userManager.FindByEmailAsync(email) is null)
        {
            var admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "SkyBook Administrator" };
            var result = await userManager.CreateAsync(admin, password);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, "Admin");
            else
                logger.LogError("Admin seed failed: {Errors}", string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }
}
