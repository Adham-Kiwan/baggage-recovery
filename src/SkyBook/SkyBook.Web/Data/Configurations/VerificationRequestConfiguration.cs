using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkyBook.Web.Models.Entities;

namespace SkyBook.Web.Data.Configurations;

public class VerificationRequestConfiguration : IEntityTypeConfiguration<VerificationRequest>
{
    public void Configure(EntityTypeBuilder<VerificationRequest> e)
    {
        e.ToTable("VerificationRequests");
        e.Property(v => v.Question).HasMaxLength(500).IsRequired();
        e.Property(v => v.Answer).HasMaxLength(VerificationLimits.AnswerMaxLength);
        e.Property(v => v.AskedAtUtc).HasConversion<UtcDateTimeConverter>();
        e.Property(v => v.AnsweredAtUtc).HasConversion<UtcDateTimeConverter>();
        e.Ignore(v => v.IsAnswered);

        // One row per BagTrace question: a second message with the same VerificationId is recognised and ignored.
        e.HasIndex(v => v.VerificationId).IsUnique();
        e.HasIndex(v => new { v.ReportId, v.AskedAtUtc });

        e.HasOne(v => v.Report).WithMany(r => r.Verifications)
            .HasForeignKey(v => v.ReportId).OnDelete(DeleteBehavior.Cascade);
    }
}

/// <summary>Limits shared by the DB column, the form validation and the message (one place to change them).</summary>
public static class VerificationLimits
{
    public const int AnswerMinLength = 2;
    public const int AnswerMaxLength = 500;
    public const int QuestionMaxLength = 500;
}
