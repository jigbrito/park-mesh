using ParkMesh.Domain.Parking;

namespace ParkMesh.FacilityRuntime;

/// <summary>
/// Runtime processing status for an incoming simulated sensor observation.
/// </summary>
public enum RuntimeObservationStatus
{
    Accepted = 0,
    Unchanged = 1,
    RejectedUnregisteredSensor = 2,
    RejectedSpaceMismatch = 3,
    RejectedStale = 4,
    RejectedInvalidObservation = 5
}

/// <summary>
/// Result returned by <see cref="FacilityRuntimeHost"/> after validating and processing an observation.
/// </summary>
public sealed record ObservationProcessingResult(
    RuntimeObservationStatus Status,
    OccupancyState? ResultingState,
    string Reason)
{
    public bool IsAccepted => Status is RuntimeObservationStatus.Accepted or RuntimeObservationStatus.Unchanged;
}
