namespace ParkMesh.Domain.Parking;

/// <summary>
/// Outcome of attempting to apply a sensor observation to a facility or space.
/// </summary>
public enum ObservationApplicationStatus
{
    Applied = 0,
    Unchanged = 1,
    RejectedStale = 2,
    RejectedUnknownSpace = 3
}

/// <summary>
/// Explicit result of applying a <see cref="SensorObservation"/> to domain state.
/// </summary>
public sealed record ObservationApplicationResult(
    ObservationApplicationStatus Status,
    OccupancyState? ResultingState,
    string Reason);

/// <summary>
/// Represents an individual parking space within a facility and enforces occupancy transition invariants.
/// </summary>
public sealed class ParkingSpace
{
    public SpaceId Id { get; }
    public OccupancyState OccupancyState { get; private set; }
    public DateTimeOffset? LastObservedAt { get; private set; }

    public ParkingSpace(SpaceId id, OccupancyState initialState = OccupancyState.Vacant)
    {
        ArgumentNullException.ThrowIfNull(id);

        if (!Enum.IsDefined(initialState))
        {
            throw new ArgumentOutOfRangeException(nameof(initialState), initialState, "Undefined occupancy state.");
        }

        Id = id;
        OccupancyState = initialState;
    }

    internal ObservationApplicationResult ApplyObservation(SensorObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);

        if (observation.SpaceId != Id)
        {
            throw new InvalidOperationException(
                $"Observation for space '{observation.SpaceId}' cannot be applied to space '{Id}'.");
        }

        // Reject out-of-order observations so delayed readings never overwrite newer facility state.
        if (LastObservedAt.HasValue && observation.ObservedAt < LastObservedAt.Value)
        {
            return new ObservationApplicationResult(
                ObservationApplicationStatus.RejectedStale,
                OccupancyState,
                $"Observation timestamp {observation.ObservedAt:O} precedes last recorded observation {LastObservedAt.Value:O}.");
        }

        var previousState = OccupancyState;
        OccupancyState = observation.ObservedState;
        LastObservedAt = observation.ObservedAt;

        var status = previousState == OccupancyState
            ? ObservationApplicationStatus.Unchanged
            : ObservationApplicationStatus.Applied;

        return new ObservationApplicationResult(
            status,
            OccupancyState,
            status == ObservationApplicationStatus.Applied
                ? $"Space '{Id}' transitioned from {previousState} to {OccupancyState}."
                : $"Space '{Id}' remained {OccupancyState}.");
    }
}
