using ParkMesh.DeviceSimulation;
using ParkMesh.Domain.Parking;

namespace ParkMesh.FacilityRuntime;

/// <summary>
/// Coordinates local operational execution for a single <see cref="ParkingFacility"/>.
/// Validates incoming device observations and translates them into domain state updates.
/// </summary>
public sealed class FacilityRuntimeHost
{
    private readonly Dictionary<string, SpaceId> _sensorBindings = new(StringComparer.Ordinal);

    public ParkingFacility Facility { get; }

    public FacilityRuntimeHost(ParkingFacility facility)
    {
        ArgumentNullException.ThrowIfNull(facility);
        Facility = facility;
    }

    public void RegisterSensor(SimulatedOccupancySensor sensor, SpaceId targetSpaceId)
    {
        ArgumentNullException.ThrowIfNull(sensor);
        ArgumentNullException.ThrowIfNull(targetSpaceId);

        if (!Facility.TryGetSpace(targetSpaceId, out _))
        {
            throw new InvalidOperationException(
                $"Cannot bind sensor '{sensor.Id}' to unknown space '{targetSpaceId}' in facility '{Facility.Id}'.");
        }

        if (!string.Equals(sensor.AssignedSpaceCode, targetSpaceId.Value, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Sensor '{sensor.Id}' is configured for space '{sensor.AssignedSpaceCode}' and cannot be bound to '{targetSpaceId}'.");
        }

        if (_sensorBindings.TryGetValue(sensor.Id.Value, out var existingSpace))
        {
            throw new InvalidOperationException(
                $"Sensor '{sensor.Id}' is already registered to space '{existingSpace}'.");
        }

        _sensorBindings.Add(sensor.Id.Value, targetSpaceId);
    }

    public ObservationProcessingResult ProcessObservation(SimulatedOccupancyObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);

        if (!_sensorBindings.TryGetValue(observation.DeviceId.Value, out var boundSpaceId))
        {
            return new ObservationProcessingResult(
                RuntimeObservationStatus.RejectedUnregisteredSensor,
                ResultingState: null,
                $"Sensor '{observation.DeviceId}' is not registered with facility '{Facility.Id}'.");
        }

        if (!string.Equals(observation.AssignedSpaceCode, boundSpaceId.Value, StringComparison.Ordinal))
        {
            return new ObservationProcessingResult(
                RuntimeObservationStatus.RejectedSpaceMismatch,
                Facility.GetSpace(boundSpaceId).OccupancyState,
                $"Observation from sensor '{observation.DeviceId}' targeted '{observation.AssignedSpaceCode}', expected '{boundSpaceId}'.");
        }

        if (!TryMapOccupancyState(observation.ObservedState, out var domainState))
        {
            return new ObservationProcessingResult(
                RuntimeObservationStatus.RejectedInvalidObservation,
                Facility.GetSpace(boundSpaceId).OccupancyState,
                $"Unsupported simulated occupancy state '{observation.ObservedState}'.");
        }

        var domainObservation = new SensorObservation(
            new SensorId(observation.DeviceId.Value),
            boundSpaceId,
            domainState,
            observation.ObservedAt);

        var applicationResult = Facility.ApplyObservation(domainObservation);

        return applicationResult.Status switch
        {
            ObservationApplicationStatus.Applied => new ObservationProcessingResult(
                RuntimeObservationStatus.Accepted,
                applicationResult.ResultingState,
                applicationResult.Reason),
            ObservationApplicationStatus.Unchanged => new ObservationProcessingResult(
                RuntimeObservationStatus.Unchanged,
                applicationResult.ResultingState,
                applicationResult.Reason),
            ObservationApplicationStatus.RejectedStale => new ObservationProcessingResult(
                RuntimeObservationStatus.RejectedStale,
                applicationResult.ResultingState,
                applicationResult.Reason),
            _ => new ObservationProcessingResult(
                RuntimeObservationStatus.RejectedInvalidObservation,
                applicationResult.ResultingState,
                applicationResult.Reason)
        };
    }

    public OccupancyState GetSpaceOccupancyState(SpaceId spaceId) =>
        Facility.GetSpace(spaceId).OccupancyState;

    private static bool TryMapOccupancyState(SimulatedOccupancyState simulatedState, out OccupancyState domainState)
    {
        switch (simulatedState)
        {
            case SimulatedOccupancyState.Vacant:
                domainState = OccupancyState.Vacant;
                return true;
            case SimulatedOccupancyState.Occupied:
                domainState = OccupancyState.Occupied;
                return true;
            default:
                domainState = default;
                return false;
        }
    }
}
