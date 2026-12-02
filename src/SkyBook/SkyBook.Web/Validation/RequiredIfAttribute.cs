using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace SkyBook.Web.Validation;

/// <summary>
/// SB-26: "required, but only when another property has a given value", e.g. the delivery address is required only when
/// the passenger chose home delivery. Server-side in <see cref="IsValid"/>, client-side through the "requiredif" adapter in
/// validation-adapters.js (which also understands radio buttons).
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class RequiredIfAttribute(string otherProperty, object requiredValue) : ValidationAttribute, IClientModelValidator
{
    public string OtherProperty { get; } = otherProperty;
    public object RequiredValue { get; } = requiredValue;

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        var other = context.ObjectType.GetProperty(OtherProperty)?.GetValue(context.ObjectInstance);
        var applies = other is not null && string.Equals(other.ToString(), RequiredValue.ToString(), StringComparison.Ordinal);
        if (applies && (value is null || value is string s && string.IsNullOrWhiteSpace(s)))
            return new ValidationResult(FormatErrorMessage(context.DisplayName), [context.MemberName!]);
        return ValidationResult.Success;
    }

    public override string FormatErrorMessage(string name) => ErrorMessage ?? $"{name} is required.";

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-requiredif", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
        context.Attributes.TryAdd("data-val-requiredif-other", OtherProperty);
        context.Attributes.TryAdd("data-val-requiredif-value", RequiredValue.ToString()!);
    }
}
