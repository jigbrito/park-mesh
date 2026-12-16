namespace ParkMesh.Domain.Parking;

/// <summary>
/// Strongly typed identifier for a parking facility.
/// </summary>
public sealed record FacilityId
{
    public string Value { get; }

    public FacilityId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    public override string ToString() => Value;
}

/// <summary>
/// Strongly typed identifier for a parking space within a facility.
/// </summary>
public sealed record SpaceId
{
    public string Value { get; }

    public SpaceId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    public override string ToString() => Value;
}

/// <summary>
/// Strongly typed identifier for an occupancy sensor known to the parking domain.
/// </summary>
public sealed record SensorId
{
    public string Value { get; }

    public SensorId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    public override string ToString() => Value;
}

/// <summary>
/// Strongly typed identifier for an operational parking session.
/// </summary>
public sealed record ParkingSessionId
{
    public string Value { get; }

    public ParkingSessionId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    public override string ToString() => Value;
}
