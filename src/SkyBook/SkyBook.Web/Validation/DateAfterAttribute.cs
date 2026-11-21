using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SkyBook.Web.Validation;

/// <summary>
/// Validates that a DateTime property is later than another property on the same model
/// (e.g. ArrivalUtc after DepartureUtc). Works on the server (IsValid) AND in the browser:
/// <see cref="AddValidation"/> emits data-val-dateafter-* attributes that wwwroot/js/validation-adapters.js reads.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class DateAfterAttribute(string otherProperty) : ValidationAttribute, IClientModelValidator
{
    public string OtherProperty { get; } = otherProperty;

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        var otherValue = context.ObjectType.GetProperty(OtherProperty)?.GetValue(context.ObjectInstance);
        if (value is DateTime current && otherValue is DateTime other && current <= other)
            return new ValidationResult(FormatErrorMessage(context.DisplayName), [context.MemberName!]);
        return ValidationResult.Success;
    }

    public override string FormatErrorMessage(string name) =>
        ErrorMessage ?? $"{name} must be after {OtherProperty}.";

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-dateafter", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
        context.Attributes.TryAdd("data-val-dateafter-other", OtherProperty);
    }
}
