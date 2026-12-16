# ParkMesh

**ParkMesh** is an offline-first **.NET 8** platform for parking infrastructure built around a **deterministic append-only event-log and state-reconciliation engine**, validated through a **Parking-City Simulator**.

Many real-world parking facilities still operate on pen and paper or fragmented legacy tools that fail when connectivity drops. ParkMesh is designed so each facility operates autonomously offline—processing unreliable device signals without corrupting state—and reconciles cleanly with other facilities when links return.

---

## Implemented Functionality (Current Milestone — Foundation & Vertical Slice)

Only the foundational architecture and the first end-to-end sensor-to-facility-state vertical slice are implemented so far:

- **Core Domain (`ParkMesh.Domain`)**
  - Strongly typed operational identifiers (`FacilityId`, `SpaceId`, `SensorId`, `ParkingSessionId`).
  - `ParkingFacility`, `ParkingSpace`, `OccupancyState` (`Vacant`, `Occupied`), and `SensorObservation` with invariant enforcement (non-empty identifiers, valid states, non-default timestamps, stale-observation rejection, and unknown-space rejection).
  - Conceptual financial boundary (`Money` with `decimal` amount and explicit 3-letter ISO currency code, `ParkingSession`, `FinancialCharge`, and `ChargeSettlementStatus`) keeping operational session completion strictly decoupled from financial settlement.
- **Device Simulation (`ParkMesh.DeviceSimulation`)**
  - `SimulatedOccupancySensor` with a stable `DeviceId` and `AssignedSpaceCode` that emits `SimulatedOccupancyObservation` values without referencing or mutating domain state.
- **Facility Runtime (`ParkMesh.FacilityRuntime`)**
  - `FacilityRuntimeHost` managing a `ParkingFacility`, explicit sensor-to-space registration, validation of incoming `SimulatedOccupancyObservation` instances, translation into domain `SensorObservation` values, and deterministic state updates.
- **Vertical Slice Demo (`ParkMesh.Demo`)**
  - Minimal console entry point demonstrating facility initialization, sensor registration, observation emission, runtime processing, stale-observation rejection, and resulting state inspection.
- **Automated Tests (`ParkMesh.Tests`)**
  - Self-contained, zero-dependency .NET 8 console test runner verifying the end-to-end sensor-to-facility-state flow, sensor isolation, invalid/stale/mismatched observation rejection, and financial boundary invariants.

---

## Target Engine Design & Roadmap (Not Yet Implemented)

The sections below describe the planned architecture and verification criteria for upcoming milestones and are **not implemented yet**.

### Core Hard Problem: Offline Autonomy & Cross-Facility Reconciliation
- Each facility is the single authority for its own physical spaces and logs all operational and financial events to an **append-only event log** ordered deterministically by `(SourceId, SeqNo)` and **Hybrid Logical Clocks (HLC)** rather than trusting raw system wall-clock time.
- When facilities reconnect after a network partition, out-of-order and conflicting events must merge deterministically into identical shared state across all nodes without losing sessions, leaving phantom occupied spaces, or mutating financial history.

### Simultaneous Offline Pass / Prepaid Balance Rule
- If a cross-facility pass or prepaid balance is used at two offline facilities at the same moment, **both entries stay in the append-only log** because both gates already opened in the physical world.
- On merge, both charges apply in deterministic order: if the balance goes negative (or a single-car pass overlaps), the engine **allows the negative balance, emits an adjustment charge, and flags the account** to block further offline use until settled.
- Each facility also enforces a **small pre-synced offline allowance/cap** so worst-case offline exposure remains strictly bounded.

### Fault Model
- **Crash mid-write:** Checksummed (CRC32), length-prefixed write-ahead log (WAL) frames with disk flushes; partial tail frames from interrupted writes are safely ignored/truncated on recovery.
- **Duplicated or reordered signals:** Idempotent `(SourceId, SeqNo)` deduplication and deterministic state reduction regardless of message delivery order.
- **Faulty or lying sensors:** Sensors are treated as untrusted inputs; cross-signal plausibility checks against gate/ticket events mark suspect spaces as `Contested` instead of corrupting sessions or issuing false charges.
- **Clock drift:** Ordering depends on per-source sequence numbers and logical clocks rather than raw wall-clock timestamps.

### Parking-City Simulator & Verification Bar
- **Target scale:** A deterministic, virtual-time desktop simulator modeling **150 facilities, ~3,000 devices (sensors and gates), 5,000 cars, and ~10 million events over 3 months of virtual time** in seconds on a single machine using a fixed random seed.
- **Verification checks:**
  - **Replay-equality test:** Running a seeded simulation with crashes/partitions and replaying the recorded log (or a shuffled message order) must produce the **exact same final state hash**.
  - **Ground-truth convergence & shrinking:** Post-partition reconciled state must match the simulator's true car and balance state; any failing seed replays identically and shrinks to the minimal event sequence that triggers the failure.

---

## Current Architectural Boundaries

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

---

## Prerequisites & Offline Build / Run

- **.NET 8 SDK** (pinned via [`global.json`](global.json) to `8.0.x`).
- Zero external NuGet packages are required; the entire solution uses only the .NET 8 base class library and runs 100% locally and offline.

Restore, build, run the demo, and execute tests completely offline:

```bash
dotnet restore ParkMesh.sln --source ""
dotnet build ParkMesh.sln --configuration Release --no-restore
dotnet run --project src/ParkMesh.Demo/ParkMesh.Demo.csproj --configuration Release --no-build
dotnet run --project tests/ParkMesh.Tests/ParkMesh.Tests.csproj --configuration Release --no-build
```

> **Note on restricted/sandboxed environments:** If your environment lacks a writable user home directory or blocks MSBuild build servers, pass `DOTNET_CLI_HOME=/tmp` and `--disable-build-servers -m:1` to `dotnet` commands.

---

## Known Limitations

- **Test framework availability:** The target offline environment does not include cached NuGet packages for `xUnit`, `NUnit`, `MSTest`, or `Microsoft.NET.Test.Sdk`. Rather than introducing un-restorable NuGet dependencies, `ParkMesh.Tests` uses a minimal, zero-dependency .NET 8 console test runner.
- **In-memory only:** All facility state and sensor registrations currently live in memory; durable WAL persistence, fault injection, and multi-facility sync are planned next milestones.
- **No session auto-creation:** `ParkingSession` and `FinancialCharge` establish domain boundaries and invariants, but are not yet automatically opened or issued from occupancy transitions.

---

## Planned Milestones

1. **Durable Local Event Log & Replay:** Checksummed append-only WAL, deterministic replay, and replay-equality tests (shuffled stream produces identical state hash).
2. **Parking Operations & Gate Simulation:** Automated `ParkingSession` lifecycle, entry/exit gates, and multi-signal plausibility checks (`Contested` state on conflicting sensors).
3. **Fault Injection & Offline Allowances:** Device failures, clock drift, HLC ordering, and pre-synced per-facility offline caps with overdraft/adjustment reconciliation.
4. **Parking-City Scale Simulator:** Virtual-time multi-facility simulation (150 facilities, 5,000 cars, 3 simulated months) with invariant checks and minimal-case shrinking.
