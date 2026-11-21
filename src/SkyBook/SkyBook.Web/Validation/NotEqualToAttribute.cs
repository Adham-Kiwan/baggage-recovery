using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SkyBook.Web.Validation;

/// <summary>
/// Validates that a string property differs from another one (case-insensitive), e.g. Destination != Origin.
/// Server-side in <see cref="IsValid"/>, client-side through the "notequalto" adapter in validation-adapters.js.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class NotEqualToAttribute(string otherProperty) : ValidationAttribute, IClientModelValidator
{
    public string OtherProperty { get; } = otherProperty;

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        var otherValue = context.ObjectType.GetProperty(OtherProperty)?.GetValue(context.ObjectInstance) as string;
        if (value is string current && otherValue is not null
            && string.Equals(current.Trim(), otherValue.Trim(), StringComparison.OrdinalIgnoreCase))
            return new ValidationResult(FormatErrorMessage(context.DisplayName), [context.MemberName!]);
        return ValidationResult.Success;
    }

    public override string FormatErrorMessage(string name) =>
        ErrorMessage ?? $"{name} must be different from {OtherProperty}.";

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-notequalto", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
        context.Attributes.TryAdd("data-val-notequalto-other", OtherProperty);
    }
}
