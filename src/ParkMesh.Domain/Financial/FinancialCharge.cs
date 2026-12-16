using ParkMesh.Domain.Parking;

namespace ParkMesh.Domain.Financial;

/// <summary>
/// Strongly typed identifier for a financial charge.
/// </summary>
public sealed record ChargeId
{
    public string Value { get; }

    public ChargeId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    public override string ToString() => Value;
}

/// <summary>
/// Settlement status of a financial obligation, kept independent of parking session completion or space occupancy.
/// </summary>
public enum ChargeSettlementStatus
{
    Unsettled = 0,
    Settled = 1
}

/// <summary>
/// Architectural boundary representing a financial obligation linked to a parking session by identifier only.
/// </summary>
public sealed class FinancialCharge
{
    public ChargeId Id { get; }
    public ParkingSessionId SessionId { get; }
    public Money Amount { get; }
    public ChargeSettlementStatus SettlementStatus { get; private set; }
    public DateTimeOffset IssuedAt { get; }
    public DateTimeOffset? SettledAt { get; private set; }

    public FinancialCharge(
        ChargeId id,
        ParkingSessionId sessionId,
        Money amount,
        DateTimeOffset issuedAt)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(sessionId);

        if (string.IsNullOrEmpty(amount.Currency))
        {
            throw new ArgumentException("Charge amount must include an explicit currency.", nameof(amount));
        }

        if (amount.Amount < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount.Amount, "Financial charge amount cannot be negative.");
        }

        if (issuedAt == default)
        {
            throw new ArgumentException("Issue timestamp must be specified.", nameof(issuedAt));
        }

        Id = id;
        SessionId = sessionId;
        Amount = amount;
        IssuedAt = issuedAt;
        SettlementStatus = ChargeSettlementStatus.Unsettled;
    }

    public void MarkSettled(DateTimeOffset settledAt)
    {
        if (settledAt == default)
        {
            throw new ArgumentException("Settlement timestamp must be specified.", nameof(settledAt));
        }

        if (settledAt < IssuedAt)
        {
            throw new ArgumentException("Settlement timestamp cannot precede issue timestamp.", nameof(settledAt));
        }

        if (SettlementStatus == ChargeSettlementStatus.Settled)
        {
            throw new InvalidOperationException($"Charge '{Id}' is already settled.");
        }

        SettlementStatus = ChargeSettlementStatus.Settled;
        SettledAt = settledAt;
    }
}
