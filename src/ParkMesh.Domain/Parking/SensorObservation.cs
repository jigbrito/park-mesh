namespace ParkMesh.Domain.Parking;

/// <summary>
/// Domain representation of a validated occupancy observation targeting a parking space.
/// </summary>
public sealed record SensorObservation
{
    public SensorId SensorId { get; }
    public SpaceId SpaceId { get; }
    public OccupancyState ObservedState { get; }
    public DateTimeOffset ObservedAt { get; }

    public SensorObservation(
        SensorId sensorId,
        SpaceId spaceId,
        OccupancyState observedState,
        DateTimeOffset observedAt)
    {
        ArgumentNullException.ThrowIfNull(sensorId);
        ArgumentNullException.ThrowIfNull(spaceId);

        if (!Enum.IsDefined(observedState))
        {
            throw new ArgumentOutOfRangeException(nameof(observedState), observedState, "Undefined occupancy state.");
        }

        if (observedAt == default)
        {
            throw new ArgumentException("Observation timestamp must be specified.", nameof(observedAt));
        }

        SensorId = sensorId;
        SpaceId = spaceId;
        ObservedState = observedState;
        ObservedAt = observedAt;
    }
}
