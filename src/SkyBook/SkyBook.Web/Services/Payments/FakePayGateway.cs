namespace SkyBook.Web.Services.Payments;

/// <summary>What the gateway decided. Contains only display-safe card data (last 4 + brand).</summary>
public sealed record GatewayResult(bool Approved, string? DeclineReason, string Last4, string Brand);

/// <summary>
/// FakePay, the dummy payment gateway (requirement 13, D-008). In a real system this would be an HTTP call to the
/// provider; here the decision is made from published-style TEST card numbers so the flow can be demonstrated.
/// </summary>
public interface IFakePayGateway
{
    /// <summary>"Charges" the card. The card number and CVC are only used inside this call and never stored or logged.</summary>
    GatewayResult Charge(string cardNumber, string expiry, string cvc, decimal amount, string currency);
}

public class FakePayGateway : IFakePayGateway
{
    public const string SuccessCard = "4242424242424242";
    public const string DeclinedCard = "4000000000000002";

    public GatewayResult Charge(string cardNumber, string expiry, string cvc, decimal amount, string currency)
    {
        var digits = CardNumber.Normalize(cardNumber);
        var last4 = CardNumber.Last4(digits);
        var brand = CardNumber.Brand(digits);

        // A real gateway re-validates everything it receives, whatever the merchant's page checked.
        if (!CardNumber.IsLuhnValid(digits)) return new(false, "The card number is not valid.", last4, brand);
        if (!CardNumber.IsExpiryValid(expiry, DateTime.UtcNow)) return new(false, "The card has expired.", last4, brand);
        if (cvc.Length != 3 || !cvc.All(char.IsAsciiDigit)) return new(false, "The security code is not valid.", last4, brand);
        if (amount <= 0) return new(false, "Invalid amount.", last4, brand);

        return digits switch
        {
            SuccessCard => new(true, null, last4, brand),
            DeclinedCard => new(false, "Your card was declined by the bank.", last4, brand),
            _ => new(false, "Unsupported test card. Use 4242 4242 4242 4242 (success) or 4000 0000 0000 0002 (declined).", last4, brand)
        };
    }
}
