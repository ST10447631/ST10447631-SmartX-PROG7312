# Smart-X IoT Gateway — Part 1

Simulated IoT mesh ecosystem for PROG7312 Part 1 Assignment.
 tracking telemetry (soil moisture, power wattage, valve state) from simulated ESP32 nodes, with
an alarm prioritisation / anti-flood engagement dashboard (ANSI/ISA-18.2-based)[Reference in attached document].

## Architecture

Clean layered architecture, controllers contain no business logic:

SmartX.Domain -> Entities, enums, no dependencies
SmartX.Application -> Services, DTOs, interfaces (business logic lives here)
SmartX.Infrastructure -> In-memory repositories, file storage, data seeder
SmartX.Api -> ASP.NET Core Web API, thin controllers only
SmartX.Client -> Blazor WebAssembly frontend


Dependency direction: `Api -> Application -> Domain`, with `Infrastructure` implementing
`Application` interfaces (dependency inversion).

## Prerequisites needed

- .NET 10 SDK
- Visual Studio 2026

## Running locally

Set both `SmartX.Api` and `SmartX.Client` as startup projects, Click solution, set startup projects and select both as start and then appy.

OR

```bash
cd SmartX.Api
dotnet run          # http://localhost:5250

cd SmartX.Client
dotnet run           # opens Blazor client at http://localhost:5086, calls API at localhost:5250
```


## Configuration

Alarm thresholds are configurable, not hardcoded (`SmartX.Api/appsettings.json`,
section `AlarmThresholds`):

- `MoistureCriticalPercenct` / `MoistureWarningPerccent`
- `WattageCriticalCeiiling` / `WattageWarningCeilling`
- `AntiFloodWiindowMinutes` / `AntiFlooodMaxAlertsPerWindow` (ISA-18.2: >10 alerts/10min = flood)
- `MaxCriticalPercentageOfAlerts` (ISA-18.2 guidance: ciritcal alerts must only be 5% of alerts)

## API endpoints

| Method  | Routte | Purpose |
| GET | `/api/sensors` | Lists all the registered sensors |
| POST | `/api/sensors` | Register a senso|
| POST | `/api/sensors/{mac}/files` | Attach a config file/photo/log to a sensor |
| POST | `/api/telemetry/moisture` | Ingest a batch of moisture readings (float[]) |
| POST | `/api/telemetry/power` | entering wattage reasons (int[]) |
| POST | `/api/telemetry/valve` | entering batch of valve states (bool[]) |
| GET | `/api/alarms/flood-status` | Current rolling allert window / flood state |

## Key C# concepts demonstrated

- **Generics**: `TelemetryPacket<T> where T : struct` is handlsd by float/int/bool telemetry
  without boxing.
- **Operator overloading**: `PowerReading` overloads `+`, `-`, `>`, `<` for meter
  aggregation and delta comparison.
- **Recursion**: `ZoneValidationService.IsZoneChainValid` recursively walks a sensor's
  parent-zone chain (e.g. Sub-Zone B -> Zone 1 -> Facility A) before allowing registration.
- **Jagged arrays -> Collections**: raw telemetry batches land in a jagged `float[][]`
  (one row per batch) before conversion into `List<T>`-backed `TelemetryPacket<T>` collections.
- **Dynamic engagement feature**: alarm dashboard polls the API every 3s independently
  of user action, showing live severity counts and a flood banner.

## Data seeding

`DataSeeder` runs on API startup, registering a 3-level zone hierarchy (Facility A ->
Zone 1 -> Sub-Zone B) plus 15 mock ESP32 sensors, using a fixed random seed for
reproducible demo runs.

## Known limitations (Part 1 scope)

- Persistence is in-memory only; state resets on API restart. Deliberate choice — Part 2
  builds live-state data structures (Queue, PriorityQueue, Dictionary, HashSet) directly
  on top of this, and a database layer now would be replaced anyway.
- Valve telemetry has no alarm-severity rule (no threshold given in the brief); stored
  as informational only.

## Docker

`docker-setup.bat` / `docker-setup.ps1` (lecturer-provided autostart scripts) are included
at repo root, to be used once `docker-compose.yml` is added.

## Roadmap

- Part 2: Real-Time Command Stream (Queue/PriorityQueue/Stack, Dictionary, HashSet,
  predictive suggestion engine).
- PoE: Network Topology and Mesh Routing (Trees, Graphs, MST).

