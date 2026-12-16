namespace ParkMesh.Domain.Parking;

/// <summary>
/// Represents an operational vehicle parking stay.
/// Intentionally contains no monetary, tariff, or settlement state; financial obligations are owned separately.
/// </summary>
public sealed class ParkingSession
{
    public ParkingSessionId Id { get; }
    public FacilityId FacilityId { get; }
    public SpaceId SpaceId { get; }
    public DateTimeOffset StartedAt { get; }
    public DateTimeOffset? EndedAt { get; private set; }
    public bool IsActive => EndedAt is null;

    public ParkingSession(
        ParkingSessionId id,
        FacilityId facilityId,
        SpaceId spaceId,
        DateTimeOffset startedAt)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(facilityId);
        ArgumentNullException.ThrowIfNull(spaceId);

        if (startedAt == default)
        {
            throw new ArgumentException("Session start timestamp must be specified.", nameof(startedAt));
        }

        Id = id;
        FacilityId = facilityId;
        SpaceId = spaceId;
        StartedAt = startedAt;
    }

    /// <summary>
    /// Marks the operational parking stay as ended.
    /// Ending a session does not imply that any associated financial charge has been settled.
    /// </summary>
    public void End(DateTimeOffset endedAt)
    {
        if (endedAt == default)
        {
            throw new ArgumentException("Session end timestamp must be specified.", nameof(endedAt));
        }

        if (endedAt < StartedAt)
        {
            throw new ArgumentException("Session end timestamp cannot precede start timestamp.", nameof(endedAt));
        }

        if (EndedAt.HasValue)
        {
            throw new InvalidOperationException($"Parking session '{Id}' has already ended.");
        }

        EndedAt = endedAt;
    }
}
