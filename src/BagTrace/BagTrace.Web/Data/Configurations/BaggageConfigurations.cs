using BagTrace.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BagTrace.Web.Data.Configurations;

internal sealed class LostCaseConfiguration : IEntityTypeConfiguration<LostCase>
{
    public void Configure(EntityTypeBuilder<LostCase> builder)
    {
        builder.HasIndex(x => x.ReportId).IsUnique();
        builder.HasIndex(x => new { x.Status, x.CreatedAtUtc });
        builder.Property(x => x.TagNumber).HasMaxLength(32);
        builder.Property(x => x.PassengerName).HasMaxLength(200);
        builder.Property(x => x.PassengerEmail).HasMaxLength(256);
        builder.Property(x => x.PassengerPhone).HasMaxLength(50);
        builder.Property(x => x.FlightNumber).HasMaxLength(16);
        builder.Property(x => x.Origin).HasMaxLength(3);
        builder.Property(x => x.Destination).HasMaxLength(3);
        builder.Property(x => x.Color).HasMaxLength(80);
        builder.Property(x => x.Brand).HasMaxLength(100);
        builder.Property(x => x.LastSeenLocation).HasMaxLength(200);
        builder.Property(x => x.DeliveryAddress).HasMaxLength(300);
        builder.Property(x => x.DeliveryContactPhone).HasMaxLength(50);
        builder.Property(x => x.DeliveryProblem).HasMaxLength(500);
        builder.HasMany(x => x.StatusHistory).WithOne().HasForeignKey(x => x.LostCaseId);
    }
}

internal sealed class CaseStatusHistoryConfiguration : IEntityTypeConfiguration<CaseStatusHistory>
{
    public void Configure(EntityTypeBuilder<CaseStatusHistory> builder)
    {
        builder.HasIndex(x => new { x.LostCaseId, x.ChangedAtUtc });
        builder.Property(x => x.ChangedBy).HasMaxLength(256);
    }
}

internal sealed class PendingReportChangeConfiguration : IEntityTypeConfiguration<PendingReportChange>
{
    public void Configure(EntityTypeBuilder<PendingReportChange> builder)
    {
        builder.HasKey(item => item.ReportId);
        builder.Property(item => item.Color).HasMaxLength(80);
        builder.Property(item => item.Brand).HasMaxLength(100);
        builder.Property(item => item.LastSeenLocation).HasMaxLength(200);
    }
}

internal sealed class ExpectedBagConfiguration : IEntityTypeConfiguration<ExpectedBag>
{
    public void Configure(EntityTypeBuilder<ExpectedBag> builder)
    {
        builder.HasIndex(x => x.TagNumber).IsUnique();
        builder.HasIndex(x => new { x.FlightNumber, x.DepartureUtc });
        builder.Property(x => x.TagNumber).HasMaxLength(32);
        builder.Property(x => x.PassengerName).HasMaxLength(200);
        builder.Property(x => x.FlightNumber).HasMaxLength(16);
        builder.Property(x => x.Origin).HasMaxLength(3);
        builder.Property(x => x.Destination).HasMaxLength(3);
        builder.Property(x => x.Color).HasMaxLength(80);
        builder.Property(x => x.WeightKg).HasPrecision(6, 2);
    }
}

internal sealed class FoundBagConfiguration : IEntityTypeConfiguration<FoundBag>
{
    public void Configure(EntityTypeBuilder<FoundBag> builder)
    {
        builder.HasIndex(x => x.Reference).IsUnique();
        builder.HasIndex(x => x.FoundAtUtc);
        builder.HasIndex(x => x.TagNumber);
        builder.Property(x => x.Reference).HasMaxLength(40);
        builder.Property(x => x.Location).HasMaxLength(200);
        builder.Property(x => x.Color).HasMaxLength(80);
        builder.Property(x => x.Brand).HasMaxLength(100);
        builder.Property(x => x.TagNumber).HasMaxLength(32);
        builder.Property(x => x.Marks).HasMaxLength(1000);
        builder.Property(x => x.PhotoFileName).HasMaxLength(40);
        builder.Property(x => x.RowVersion).IsRowVersion();
    }
}

internal sealed class MatchCandidateConfiguration : IEntityTypeConfiguration<MatchCandidate>
{
    public void Configure(EntityTypeBuilder<MatchCandidate> builder)
    {
        builder.HasIndex(x => new { x.LostCaseId, x.FoundBagId }).IsUnique();
        builder.HasOne<LostCase>().WithMany().HasForeignKey(x => x.LostCaseId);
        builder.HasIndex(x => x.FoundBagId).IsUnique().HasFilter("[Decision] = 1");
        builder.HasIndex(x => x.LostCaseId).IsUnique().HasFilter("[Decision] = 1");
        builder.HasOne<FoundBag>().WithMany().HasForeignKey(x => x.FoundBagId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table => table.HasCheckConstraint("CK_MatchCandidates_Score", "[Score] BETWEEN 0 AND 100"));
    }
}

internal sealed class VerificationConfiguration : IEntityTypeConfiguration<Verification>
{
    public void Configure(EntityTypeBuilder<Verification> builder)
    {
        builder.HasOne<LostCase>().WithMany().HasForeignKey(x => x.LostCaseId);
        builder.HasIndex(x => new { x.LostCaseId, x.RequestedAtUtc });
        builder.Property(x => x.ReviewedBy).HasMaxLength(256);
        builder.HasOne<MatchCandidate>().WithMany().HasForeignKey(x => x.MatchCandidateId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class DeliveryQuoteConfiguration : IEntityTypeConfiguration<DeliveryQuote>
{
    public void Configure(EntityTypeBuilder<DeliveryQuote> builder)
    {
        builder.HasOne<LostCase>().WithMany().HasForeignKey(x => x.LostCaseId);
        builder.HasIndex(x => new { x.LostCaseId, x.IssuedAtUtc });
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.Currency).HasMaxLength(3).IsUnicode(false);
    }
}

internal sealed class DeliveryConfiguration : IEntityTypeConfiguration<Delivery>
{
    public void Configure(EntityTypeBuilder<Delivery> builder)
    {
        builder.HasOne<LostCase>().WithMany().HasForeignKey(x => x.LostCaseId);
        builder.HasIndex(x => x.QuoteId).IsUnique();
        builder.HasIndex(x => x.LostCaseId).IsUnique();
        builder.HasIndex(x => x.TransactionId).IsUnique();
        builder.Property(x => x.TransactionId).HasMaxLength(128);
        builder.Property(x => x.Address).HasMaxLength(500);
        builder.Property(x => x.ContactPhone).HasMaxLength(50);
        builder.Property(x => x.CourierName).HasMaxLength(200);
        builder.Property(x => x.Fee).HasPrecision(18, 2);
        builder.Property(x => x.Currency).HasMaxLength(3).IsUnicode(false);
    }
}
