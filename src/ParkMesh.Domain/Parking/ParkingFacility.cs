namespace ParkMesh.Domain.Parking;

/// <summary>
/// Aggregate root representing a parking facility and its managed parking spaces.
/// </summary>
public sealed class ParkingFacility
{
    private readonly Dictionary<SpaceId, ParkingSpace> _spaces = new();

    public FacilityId Id { get; }
    public string Name { get; }
    public IReadOnlyCollection<ParkingSpace> Spaces => _spaces.Values;

    public ParkingFacility(FacilityId id, string name, IEnumerable<ParkingSpace> spaces)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(spaces);

        Id = id;
        Name = name.Trim();

        foreach (var space in spaces)
        {
            ArgumentNullException.ThrowIfNull(space);

            if (!_spaces.TryAdd(space.Id, space))
            {
                throw new ArgumentException($"Duplicate parking space '{space.Id}' in facility '{Id}'.", nameof(spaces));
            }
        }

        if (_spaces.Count == 0)
        {
            throw new ArgumentException("A parking facility must be initialized with at least one parking space.", nameof(spaces));
        }
    }

    public bool TryGetSpace(SpaceId spaceId, out ParkingSpace? space)
    {
        ArgumentNullException.ThrowIfNull(spaceId);
        return _spaces.TryGetValue(spaceId, out space);
    }

    public ParkingSpace GetSpace(SpaceId spaceId)
    {
        ArgumentNullException.ThrowIfNull(spaceId);

        if (!_spaces.TryGetValue(spaceId, out var space))
        {
            throw new KeyNotFoundException($"Space '{spaceId}' does not exist in facility '{Id}'.");
        }

        return space;
    }

    public ObservationApplicationResult ApplyObservation(SensorObservation observation)
    {
        ArgumentNullException.ThrowIfNull(observation);

        if (!_spaces.TryGetValue(observation.SpaceId, out var space))
        {
            return new ObservationApplicationResult(
                ObservationApplicationStatus.RejectedUnknownSpace,
                ResultingState: null,
                $"Space '{observation.SpaceId}' does not belong to facility '{Id}'.");
        }

        return space.ApplyObservation(observation);
    }
}
