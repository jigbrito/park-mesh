namespace ParkMesh.DeviceSimulation;

/// <summary>
/// Stable hardware or simulated device identity.
/// </summary>
public sealed record DeviceId
{
    public string Value { get; }

    public DeviceId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim();
    }

    public override string ToString() => Value;
}

/// <summary>
/// Device-level occupancy reading reported by a simulated sensor.
/// Intentionally separate from domain occupancy types.
/// </summary>
public enum SimulatedOccupancyState
{
    Vacant = 0,
    Occupied = 1
}

/// <summary>
/// Raw occupancy observation emitted by a simulated sensor.
/// </summary>
public sealed record SimulatedOccupancyObservation
{
    public DeviceId DeviceId { get; }
    public string AssignedSpaceCode { get; }
    public SimulatedOccupancyState ObservedState { get; }
    public DateTimeOffset ObservedAt { get; }

    public SimulatedOccupancyObservation(
        DeviceId deviceId,
        string assignedSpaceCode,
        SimulatedOccupancyState observedState,
        DateTimeOffset observedAt)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(assignedSpaceCode);

        if (!Enum.IsDefined(observedState))
        {
            throw new ArgumentOutOfRangeException(nameof(observedState), observedState, "Undefined simulated occupancy state.");
        }

        if (observedAt == default)
        {
            throw new ArgumentException("Observation timestamp must be specified.", nameof(observedAt));
        }

        DeviceId = deviceId;
        AssignedSpaceCode = assignedSpaceCode.Trim();
        ObservedState = observedState;
        ObservedAt = observedAt;
    }
}
