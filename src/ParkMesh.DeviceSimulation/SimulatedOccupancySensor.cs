namespace ParkMesh.DeviceSimulation;

/// <summary>
/// Simulated parking occupancy sensor that emits observations without mutating domain state.
/// </summary>
public sealed class SimulatedOccupancySensor
{
    public DeviceId Id { get; }
    public string AssignedSpaceCode { get; }
    public SimulatedOccupancyObservation? LastObservation { get; private set; }

    public SimulatedOccupancySensor(DeviceId id, string assignedSpaceCode)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(assignedSpaceCode);

        Id = id;
        AssignedSpaceCode = assignedSpaceCode.Trim();
    }

    public SimulatedOccupancyObservation Observe(SimulatedOccupancyState observedState, DateTimeOffset observedAt)
    {
        var observation = new SimulatedOccupancyObservation(Id, AssignedSpaceCode, observedState, observedAt);
        LastObservation = observation;
        return observation;
    }
}
