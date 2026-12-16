namespace ParkMesh.Domain.Financial;

/// <summary>
/// Decimal-based monetary value paired with an explicit ISO 4217 currency code.
/// </summary>
public readonly record struct Money
{
    public decimal Amount { get; }
    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);

        var normalized = currency.Trim().ToUpperInvariant();
        if (normalized.Length != 3 || !normalized.All(char.IsAsciiLetter))
        {
            throw new ArgumentException("Currency must be a 3-letter ISO currency code.", nameof(currency));
        }

        Amount = amount;
        Currency = normalized;
    }

    public override string ToString() => $"{Amount:0.00} {Currency}";
}
