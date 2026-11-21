using System.ComponentModel.DataAnnotations;
using SkyBook.Web.Data.Configurations;

namespace SkyBook.Web.Models.ViewModels;

/// <summary>One ownership question (and the passenger's answer) on the report page (SB-14).</summary>
public class VerificationViewModel
{
    public Guid VerificationId { get; init; }
    public string Question { get; init; } = "";
    public DateTime AskedAtUtc { get; init; }
    public string? Answer { get; init; }
    public DateTime? AnsweredAtUtc { get; init; }

    /// <summary>This is the question the passenger can answer right now.</summary>
    public bool IsAnswerable { get; init; }

    public bool IsAnswered => Answer is not null;
}

/// <summary>The answer form (SB-14). Publishes VerificationAnswered.</summary>
public class AnswerVerificationViewModel
{
    public Guid ReportId { get; set; }
    public Guid VerificationId { get; set; }

    [Required(ErrorMessage = "Type your answer.")]
    [StringLength(VerificationLimits.AnswerMaxLength, MinimumLength = VerificationLimits.AnswerMinLength,
        ErrorMessage = "Your answer must be between {2} and {1} characters.")]
    [Display(Name = "Your answer")]
    public string? Answer { get; set; }
}
