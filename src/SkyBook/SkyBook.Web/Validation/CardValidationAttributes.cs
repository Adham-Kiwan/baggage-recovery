using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using SkyBook.Web.Services.Payments;

namespace SkyBook.Web.Validation;

/// <summary>Card number passes the Luhn checksum. Server: <see cref="IsValid(object?)"/>; client: "luhn" adapter in validation-adapters.js.</summary>
[AttributeUsage(AttributeTargets.Property)]
public class LuhnCardNumberAttribute : ValidationAttribute, IClientModelValidator
{
    public LuhnCardNumberAttribute() : base("Enter a valid card number.") { }

    public override bool IsValid(object? value) => value is not string s || string.IsNullOrWhiteSpace(s) || CardNumber.IsLuhnValid(s);

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-luhn", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
    }
}

/// <summary>"MM/YY" expiry in the future. Server: <see cref="IsValid(object?)"/>; client: "cardexpiry" adapter.</summary>
[AttributeUsage(AttributeTargets.Property)]
public class CardExpiryAttribute : ValidationAttribute, IClientModelValidator
{
    public CardExpiryAttribute() : base("Enter a future expiry date as MM/YY.") { }

    public override bool IsValid(object? value) =>
        value is not string s || string.IsNullOrWhiteSpace(s) || CardNumber.IsExpiryValid(s, DateTime.UtcNow);

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-cardexpiry", FormatErrorMessage(context.ModelMetadata.GetDisplayName()));
    }
}
