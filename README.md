# ParkMesh

ParkMesh is an offline-capable .NET 8 software platform for managing and coordinating parking infrastructure.

## Long-Term Architectural Vision

ParkMesh is designed to evolve into a distributed operating platform capable of coordinating independent devices and autonomous parking facilities, including:

- Parking occupancy sensors, entry/exit gates, and lane controllers.
- Autonomous local facility runtimes that operate reliably even when disconnected from central services.
- Resilient communication capable of handling delayed, duplicated, or out-of-order messages and device failures.
- Explicit separation between operational parking lifecycles and financial operations (tariffs, charges, payments, refunds, reconciliation, and facility profitability).

## Implemented Functionality (Current Milestone)

Only the initial foundation and first vertical slice are implemented in this repository:

- **Core Domain (`ParkMesh.Domain`)**
  - Strongly typed operational identifiers (`FacilityId`, `SpaceId`, `SensorId`, `ParkingSessionId`).
  - `ParkingFacility`, `ParkingSpace`, `OccupancyState` (`Vacant`, `Occupied`), and `SensorObservation` with invariant enforcement (non-empty identifiers, valid states, non-default timestamps, stale-observation protection, and unknown-space rejection).
  - Conceptual financial boundary (`Money` with `decimal` amount and explicit 3-letter ISO currency code, `ParkingSession`, `FinancialCharge`, and `ChargeSettlementStatus`) keeping operational session completion strictly decoupled from financial settlement.
- **Device Simulation (`ParkMesh.DeviceSimulation`)**
  - `SimulatedOccupancySensor` with a stable `DeviceId` and `AssignedSpaceCode` that produces `SimulatedOccupancyObservation` values without referencing or mutating domain state.
- **Facility Runtime (`ParkMesh.FacilityRuntime`)**
  - `FacilityRuntimeHost` managing a `ParkingFacility`, explicit sensor-to-space registration, validation of incoming `SimulatedOccupancyObservation` instances, translation into domain `SensorObservation` values, and deterministic state updates.
- **Automated Tests (`ParkMesh.Tests`)**
  - Self-contained, zero-dependency .NET 8 console test runner verifying the end-to-end sensor-to-facility-state flow, sensor isolation, invalid/stale/mismatched observation rejection, and financial boundary invariants.
- **Vertical Slice Demo (`ParkMesh.Demo`)**
  - Minimal console entry point demonstrating facility initialization, sensor registration, observation emission, runtime processing, and resulting state inspection.

## Planned Functionality (Not Yet Implemented)

The following capabilities are part of the long-term vision and are intentionally **not** implemented yet:

- Entry/exit gate and lane controller simulation or integrations.
- Physical hardware protocols and real sensor integrations.
- Failure injection, network partitions, message brokers, deduplication, and offline-to-central synchronization.
- Persistence/databases, web APIs, dashboards, authentication, tariffs, payment processing, refunds, and financial ledgers.

## Architectural Boundaries

```
ParkMesh.DeviceSimulation          ParkMesh.Domain
 (sensors & raw readings)    (facility, spaces, session/charge boundary)
            \                            /
             \                          /
              v                        v
                ParkMesh.FacilityRuntime
         (validation, translation, orchestration)
```

- `ParkMesh.DeviceSimulation` has **zero project dependencies** on `ParkMesh.Domain`. Sensors only emit observations; they cannot directly mutate `ParkingSpace` state.
- `ParkMesh.Domain` owns operational invariants and establishes the separation between `ParkingSession` (operational stay) and `FinancialCharge` (monetary obligation using `decimal` and explicit currency).
- `ParkMesh.FacilityRuntime` coordinates a facility, validates sensor registrations and bindings, translates device observations into domain observations, and returns explicit `ObservationProcessingResult` outcomes.

## Prerequisites & Offline Build / Run

- **.NET 8 SDK** (pinned via [`global.json`](global.json) to `8.0.x`).
- Zero external NuGet packages are required; the entire solution uses only the .NET 8 base class library.

Restore, build, and run tests completely offline:

```bash
dotnet restore ParkMesh.sln --source ""
dotnet build ParkMesh.sln --configuration Release --no-restore
dotnet run --project src/ParkMesh.Demo/ParkMesh.Demo.csproj --configuration Release --no-build
dotnet run --project tests/ParkMesh.Tests/ParkMesh.Tests.csproj --configuration Release --no-build
```

> **Note on restricted/sandboxed environments:** If your environment lacks a writable user home directory or blocks MSBuild build servers, pass `DOTNET_CLI_HOME=/tmp` and `--disable-build-servers -m:1` to `dotnet` commands.

## Known Limitations

- **Test framework availability:** The target offline environment does not include cached NuGet packages for `xUnit`, `NUnit`, `MSTest`, or `Microsoft.NET.Test.Sdk`. Rather than introducing un-restorable NuGet dependencies, `ParkMesh.Tests` uses a minimal, zero-dependency .NET 8 console test runner.
- **In-memory only:** All facility state and sensor registrations live in memory; there is no persistence or multi-facility coordination yet.
- **No session auto-creation:** `ParkingSession` and `FinancialCharge` establish domain boundaries and invariants, but are not yet automatically opened or issued from occupancy transitions.

## Suggested Next Milestones

1. **Automated Parking Session Lifecycle:** Derive `ParkingSession` start/end transitions from validated space occupancy changes and simulated entry/exit gate events.
2. **Simulated Unreliable Communication & Device Faults:** Introduce delayed, duplicated, dropped, and out-of-order device messages plus deterministic fault simulation in `ParkMesh.DeviceSimulation`.
3. **Facility Event Log & Recovery:** Persist local facility state/events to durable local storage (e.g., append-only log or SQLite when offline packages allow) to survive process restarts.
4. **Tariff & Charge Issuance:** Introduce explicit tariff rules in a financial module that issues `FinancialCharge` records without coupling settlement to vehicle departure.
