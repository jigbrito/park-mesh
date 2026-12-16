using ParkMesh.DeviceSimulation;
using ParkMesh.Domain.Parking;
using ParkMesh.FacilityRuntime;

var facilityId = new FacilityId("FAC-01");
var spaceId = new SpaceId("A-01");
var space = new ParkingSpace(spaceId);
var facility = new ParkingFacility(facilityId, "Central Garage", new[] { space });
var runtime = new FacilityRuntimeHost(facility);

Console.WriteLine($"1. Initialized facility '{facility.Name}' ({facility.Id}) with space '{space.Id}' -> State: {space.OccupancyState}");

var sensor = new SimulatedOccupancySensor(new DeviceId("SEN-A01"), "A-01");
runtime.RegisterSensor(sensor, spaceId);
Console.WriteLine($"2. Registered simulated sensor '{sensor.Id}' for space '{sensor.AssignedSpaceCode}'.");

var observedAt = new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);
var observation = sensor.Observe(SimulatedOccupancyState.Occupied, observedAt);
Console.WriteLine($"3. Sensor '{observation.DeviceId}' emitted observation: {observation.ObservedState} at {observation.ObservedAt:O}");
Console.WriteLine($"   Domain space '{space.Id}' before runtime processing -> State: {space.OccupancyState} (sensor does not mutate domain state)");

var result = runtime.ProcessObservation(observation);
Console.WriteLine($"4. Runtime processed observation -> Status: {result.Status}, Reason: {result.Reason}");
Console.WriteLine($"5. Inspected facility state -> Space '{space.Id}' State: {runtime.GetSpaceOccupancyState(spaceId)}, LastObservedAt: {facility.GetSpace(spaceId).LastObservedAt:O}");

var staleObservation = sensor.Observe(SimulatedOccupancyState.Vacant, observedAt.AddMinutes(-5));
var staleResult = runtime.ProcessObservation(staleObservation);
Console.WriteLine($"6. Stale observation ({staleObservation.ObservedState} at {staleObservation.ObservedAt:O}) -> Status: {staleResult.Status}");
Console.WriteLine($"   Space '{space.Id}' remained: {runtime.GetSpaceOccupancyState(spaceId)}");
