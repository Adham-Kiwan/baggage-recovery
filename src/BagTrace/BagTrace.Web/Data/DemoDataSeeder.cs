using BaggageRecovery.Contracts;
using BagTrace.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace BagTrace.Web.Data;

internal static class DemoDataSeeder
{
    public static async Task SeedFoundBagsAsync(ApplicationDbContext db)
    {
        var today = DateTime.UtcNow.Date;
        FoundBag[] fixtures =
        [
            new()
            {
                Reference = "FB-001", Location = "LHR, belt 5", FoundAtUtc = today.AddDays(-2).AddHours(15.5),
                BagType = BagType.Suitcase, Color = "Black", Brand = "Samsonite", Marks = "Red ribbon on the handle"
            },
            new()
            {
                Reference = "FB-002", Location = "LHR, terminal 2", FoundAtUtc = today.AddDays(-1).AddHours(10),
                BagType = BagType.Duffel, Color = "Blue", Brand = "Adidas", Marks = "Sports stickers"
            },
            new()
            {
                Reference = "FB-003", Location = "BEY, arrivals hall", FoundAtUtc = today.AddDays(-1).AddHours(18),
                BagType = BagType.Backpack, Color = "Green", TagNumber = "SB999999"
            }
        ];
        var references = fixtures.Select(bag => bag.Reference).ToArray();
        var existing = await db.FoundBags.Where(bag => references.Contains(bag.Reference))
            .Select(bag => bag.Reference).ToListAsync();
        db.FoundBags.AddRange(fixtures.Where(bag => !existing.Contains(bag.Reference)));
        await db.SaveChangesAsync();
    }
}
