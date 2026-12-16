using ParkMesh.DeviceSimulation;
using ParkMesh.Domain.Financial;
using ParkMesh.Domain.Parking;
using ParkMesh.FacilityRuntime;

namespace ParkMesh.Tests;

internal static class Program
{
    private static int Main()
    {
        var tests = new (string Name, Action Run)[]
        {
            ("VerticalSlice_ValidSensorObservationTransitionsVacantSpaceToOccupied", VerticalSlice_ValidSensorObservationTransitionsVacantSpaceToOccupied),
            ("Sensor_DoesNotDirectlyMutateParkingSpaceState", Sensor_DoesNotDirectlyMutateParkingSpaceState),
            ("Architecture_DeviceSimulationDoesNotReferenceDomain", Architecture_DeviceSimulationDoesNotReferenceDomain),
            ("FacilityRuntime_RejectsUnregisteredSensorWithoutMutatingState", FacilityRuntime_RejectsUnregisteredSensorWithoutMutatingState),
            ("FacilityRuntime_RejectsSpaceMismatchWithoutMutatingState", FacilityRuntime_RejectsSpaceMismatchWithoutMutatingState),
            ("FacilityRuntime_RejectsStaleObservationWithoutCorruptingNewerState", FacilityRuntime_RejectsStaleObservationWithoutCorruptingNewerState),
            ("Domain_RejectsUnknownSpaceAndInvalidConstructionArguments", Domain_RejectsUnknownSpaceAndInvalidConstructionArguments),
            ("FinancialBoundary_SessionEndDoesNotSettleFinancialCharge", FinancialBoundary_SessionEndDoesNotSettleFinancialCharge),
            ("FinancialBoundary_MoneyAndChargeEnforceExplicitCurrencyAndInvariants", FinancialBoundary_MoneyAndChargeEnforceExplicitCurrencyAndInvariants)
        };

        var passed = 0;
        var failed = 0;

        foreach (var (name, run) in tests)
        {
            try
            {
                run();
                passed++;
                Console.WriteLine($"[PASS] {name}");
            }
            catch (Exception ex)
            {
                failed++;
                Console.Error.WriteLine($"[FAIL] {name}: {ex.Message}");
            }
        }

        Console.WriteLine();
        Console.WriteLine($"Test Summary: {passed} passed, {failed} failed, {tests.Length} total.");
        return failed == 0 ? 0 : 1;
    }

    private static void VerticalSlice_ValidSensorObservationTransitionsVacantSpaceToOccupied()
    {
        var spaceId = new SpaceId("A-01");
        var space = new ParkingSpace(spaceId);
        var facility = new ParkingFacility(new FacilityId("FAC-01"), "Central Garage", new[] { space });
        var runtime = new FacilityRuntimeHost(facility);

        var sensor = new SimulatedOccupancySensor(new DeviceId("SEN-A01"), "A-01");
        runtime.RegisterSensor(sensor, spaceId);

        Assert.Equal(OccupancyState.Vacant, runtime.GetSpaceOccupancyState(spaceId));

        var observedAt = new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.Zero);
        var simulatedObservation = sensor.Observe(SimulatedOccupancyState.Occupied, observedAt);

        var result = runtime.ProcessObservation(simulatedObservation);

        Assert.Equal(RuntimeObservationStatus.Accepted, result.Status);
        Assert.True(result.IsAccepted, "Expected valid observation to be accepted.");
        Assert.Equal(OccupancyState.Occupied, result.ResultingState);
        Assert.Equal(OccupancyState.Occupied, facility.GetSpace(spaceId).OccupancyState);
        Assert.Equal(observedAt, facility.GetSpace(spaceId).LastObservedAt);
    }

    private static void Sensor_DoesNotDirectlyMutateParkingSpaceState()
    {
        var spaceId = new SpaceId("A-02");
        var space = new ParkingSpace(spaceId);
        var facility = new ParkingFacility(new FacilityId("FAC-01"), "Central Garage", new[] { space });
        var runtime = new FacilityRuntimeHost(facility);

        var sensor = new SimulatedOccupancySensor(new DeviceId("SEN-A02"), "A-02");
        runtime.RegisterSensor(sensor, spaceId);

        var observedAt = new DateTimeOffset(2026, 12, 15, 10, 5, 0, TimeSpan.Zero);
        var observation = sensor.Observe(SimulatedOccupancyState.Occupied, observedAt);

        Assert.Equal(SimulatedOccupancyState.Occupied, observation.ObservedState);
        Assert.Equal(OccupancyState.Vacant, space.OccupancyState, "Sensor observation alone must not mutate ParkingSpace.");
        Assert.Equal((DateTimeOffset?)null, space.LastObservedAt);
    }

    private static void Architecture_DeviceSimulationDoesNotReferenceDomain()
    {
        var references = typeof(SimulatedOccupancySensor).Assembly.GetReferencedAssemblies();
        var domainAssemblyName = typeof(ParkingFacility).Assembly.GetName().Name;

        Assert.False(
            references.Any(r => string.Equals(r.Name, domainAssemblyName, StringComparison.Ordinal)),
            "ParkMesh.DeviceSimulation must remain independent of ParkMesh.Domain.");
    }

    private static void FacilityRuntime_RejectsUnregisteredSensorWithoutMutatingState()
    {
        var spaceId = new SpaceId("B-01");
        var facility = new ParkingFacility(
            new FacilityId("FAC-02"),
            "North Lot",
            new[] { new ParkingSpace(spaceId) });
        var runtime = new FacilityRuntimeHost(facility);

        var unregisteredSensor = new SimulatedOccupancySensor(new DeviceId("SEN-ROGUE"), "B-01");
        var observation = unregisteredSensor.Observe(
            SimulatedOccupancyState.Occupied,
            new DateTimeOffset(2026, 12, 15, 11, 0, 0, TimeSpan.Zero));

        var result = runtime.ProcessObservation(observation);

        Assert.Equal(RuntimeObservationStatus.RejectedUnregisteredSensor, result.Status);
        Assert.False(result.IsAccepted, "Unregistered sensor observation must be rejected.");
        Assert.Equal(OccupancyState.Vacant, facility.GetSpace(spaceId).OccupancyState);
        Assert.Equal((DateTimeOffset?)null, facility.GetSpace(spaceId).LastObservedAt);
    }

    private static void FacilityRuntime_RejectsSpaceMismatchWithoutMutatingState()
    {
        var space1 = new SpaceId("C-01");
        var space2 = new SpaceId("C-02");
        var facility = new ParkingFacility(
            new FacilityId("FAC-03"),
            "South Lot",
            new[] { new ParkingSpace(space1), new ParkingSpace(space2) });
        var runtime = new FacilityRuntimeHost(facility);

        var registeredSensor = new SimulatedOccupancySensor(new DeviceId("SEN-C01"), "C-01");
        runtime.RegisterSensor(registeredSensor, space1);

        var forgedObservation = new SimulatedOccupancyObservation(
            new DeviceId("SEN-C01"),
            "C-02",
            SimulatedOccupancyState.Occupied,
            new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero));

        var result = runtime.ProcessObservation(forgedObservation);

        Assert.Equal(RuntimeObservationStatus.RejectedSpaceMismatch, result.Status);
        Assert.False(result.IsAccepted, "Mismatched space observation must be rejected.");
        Assert.Equal(OccupancyState.Vacant, facility.GetSpace(space1).OccupancyState);
        Assert.Equal(OccupancyState.Vacant, facility.GetSpace(space2).OccupancyState);
    }

    private static void FacilityRuntime_RejectsStaleObservationWithoutCorruptingNewerState()
    {
        var spaceId = new SpaceId("D-01");
        var facility = new ParkingFacility(
            new FacilityId("FAC-04"),
            "West Garage",
            new[] { new ParkingSpace(spaceId) });
        var runtime = new FacilityRuntimeHost(facility);

        var sensor = new SimulatedOccupancySensor(new DeviceId("SEN-D01"), "D-01");
        runtime.RegisterSensor(sensor, spaceId);

        var newerTime = new DateTimeOffset(2026, 12, 15, 13, 10, 0, TimeSpan.Zero);
        var olderTime = new DateTimeOffset(2026, 12, 15, 13, 5, 0, TimeSpan.Zero);

        var firstResult = runtime.ProcessObservation(sensor.Observe(SimulatedOccupancyState.Occupied, newerTime));
        Assert.Equal(RuntimeObservationStatus.Accepted, firstResult.Status);

        var staleResult = runtime.ProcessObservation(sensor.Observe(SimulatedOccupancyState.Vacant, olderTime));
        Assert.Equal(RuntimeObservationStatus.RejectedStale, staleResult.Status);
        Assert.False(staleResult.IsAccepted, "Stale observation must be rejected.");
        Assert.Equal(OccupancyState.Occupied, facility.GetSpace(spaceId).OccupancyState);
        Assert.Equal(newerTime, facility.GetSpace(spaceId).LastObservedAt);
    }

    private static void Domain_RejectsUnknownSpaceAndInvalidConstructionArguments()
    {
        var knownSpace = new SpaceId("E-01");
        var facility = new ParkingFacility(
            new FacilityId("FAC-05"),
            "East Lot",
            new[] { new ParkingSpace(knownSpace) });

        var unknownObservation = new SensorObservation(
            new SensorId("SEN-E99"),
            new SpaceId("E-99"),
            OccupancyState.Occupied,
            new DateTimeOffset(2026, 12, 15, 14, 0, 0, TimeSpan.Zero));

        var unknownResult = facility.ApplyObservation(unknownObservation);
        Assert.Equal(ObservationApplicationStatus.RejectedUnknownSpace, unknownResult.Status);
        Assert.Equal(OccupancyState.Vacant, facility.GetSpace(knownSpace).OccupancyState);

        Assert.Throws<ArgumentException>(() => new FacilityId(" "));
        Assert.Throws<ArgumentException>(() => new SpaceId(""));
        Assert.Throws<ArgumentException>(() => new SensorObservation(
            new SensorId("SEN-1"),
            knownSpace,
            OccupancyState.Occupied,
            default));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SensorObservation(
            new SensorId("SEN-1"),
            knownSpace,
            (OccupancyState)99,
            DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentException>(() => new ParkingFacility(
            new FacilityId("FAC-EMPTY"),
            "Empty",
            Array.Empty<ParkingSpace>()));
        Assert.Throws<ArgumentException>(() => new ParkingFacility(
            new FacilityId("FAC-DUP"),
            "Dup",
            new[] { new ParkingSpace(knownSpace), new ParkingSpace(knownSpace) }));
    }

    private static void FinancialBoundary_SessionEndDoesNotSettleFinancialCharge()
    {
        var facilityId = new FacilityId("FAC-06");
        var spaceId = new SpaceId("F-01");
        var space = new ParkingSpace(spaceId);
        var facility = new ParkingFacility(facilityId, "Airport Terminal", new[] { space });
        var runtime = new FacilityRuntimeHost(facility);

        var sensor = new SimulatedOccupancySensor(new DeviceId("SEN-F01"), "F-01");
        runtime.RegisterSensor(sensor, spaceId);

        var arrival = new DateTimeOffset(2026, 12, 15, 15, 0, 0, TimeSpan.Zero);
        var departure = arrival.AddHours(2);

        runtime.ProcessObservation(sensor.Observe(SimulatedOccupancyState.Occupied, arrival));
        var session = new ParkingSession(new ParkingSessionId("SES-001"), facilityId, spaceId, arrival);
        var charge = new FinancialCharge(
            new ChargeId("CHG-001"),
            session.Id,
            new Money(15.50m, "usd"),
            departure);

        runtime.ProcessObservation(sensor.Observe(SimulatedOccupancyState.Vacant, departure));
        session.End(departure);

        Assert.Equal(OccupancyState.Vacant, facility.GetSpace(spaceId).OccupancyState);
        Assert.False(session.IsActive, "Session should be ended after departure.");
        Assert.Equal(ChargeSettlementStatus.Unsettled, charge.SettlementStatus);
        Assert.Equal((DateTimeOffset?)null, charge.SettledAt);
        Assert.Equal("USD", charge.Amount.Currency);
        Assert.Equal(15.50m, charge.Amount.Amount);

        var settledAt = departure.AddMinutes(5);
        charge.MarkSettled(settledAt);
        Assert.Equal(ChargeSettlementStatus.Settled, charge.SettlementStatus);
        Assert.Equal(settledAt, charge.SettledAt);
    }

    private static void FinancialBoundary_MoneyAndChargeEnforceExplicitCurrencyAndInvariants()
    {
        Assert.Throws<ArgumentException>(() => new Money(10m, ""));
        Assert.Throws<ArgumentException>(() => new Money(10m, "US"));
        Assert.Throws<ArgumentException>(() => new Money(10m, "12$"));

        var sessionId = new ParkingSessionId("SES-002");
        var issuedAt = new DateTimeOffset(2026, 12, 15, 16, 0, 0, TimeSpan.Zero);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new FinancialCharge(new ChargeId("CHG-NEG"), sessionId, new Money(-1m, "EUR"), issuedAt));

        var charge = new FinancialCharge(new ChargeId("CHG-OK"), sessionId, new Money(20.00m, "EUR"), issuedAt);
        Assert.Throws<ArgumentException>(() => charge.MarkSettled(issuedAt.AddMinutes(-1)));

        charge.MarkSettled(issuedAt.AddMinutes(1));
        Assert.Throws<InvalidOperationException>(() => charge.MarkSettled(issuedAt.AddMinutes(2)));
    }
}
