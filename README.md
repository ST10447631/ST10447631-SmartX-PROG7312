# Smart-X IoT Gateway — Part 2

## Part 2 YouTube Link
- https://youtu.be/9XM56DAK5wQ

Simulated IoT mesh ecosystem for PROG7312 Part 2 Assignment.
The application after part 1 tracked telemetry (soil moisture, power wattage, valve state) from simulated ESP32 nodes, with
an alarm prioritisation / anti-flood engagement dashboard (ANSI/ISA-18.2-based)[Reference Below].
Part 2 added real-time command stream, with a live telemetry pipeline , a device registery, manual overide commands with undo and finally for this part a predictiave suggested actions engine.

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
- Docker Desktop (for docker run)

## Running locally

Set both `SmartX.Api` and `SmartX.Client` as startup projects, Click solution, set startup projects and select both as start and then appy.

OR

```bash
cd SmartX.Api
dotnet run          # http://localhost:5250

cd SmartX.Client
dotnet run           # opens Blazor client at http://localhost:5086, calls API at localhost:5250
```
## Running via docker

Docker desktop running on pc

on repo root
```bash
docker compose up --build
```

- Client: `http://localhost:8080` (use `localhost`, not `127.0.0.1`, or CORS will block it and you wont be able to access it)
- API Swagger: `http://localhost:5250/swagger` use exact root or it wont be assceable 
- Stop with `docker compose down`
- The client calls the API at `http://localhost:5250/`, so that port must stay published
- Everything is in memory and resets when the API container restarts, which gives a clean demo each time

**Real-Time Command Stream and History (Part 2)**

- Live device table with search, category filter and active-errors-only filter
- Actuator controls (On/Off) with Undo, and a command history
- Device timeline chart, sorted by timestamp
- Sugsgested Actions from the prediction enginee
- Data Structure Diagnostics panel with live counters, and Demo Controls

**Network Topology and Mesh Routing (Final PoE)**

- Visible in the menu but disabled until the final PoeE

 Naviigating between pages keeps your state (search text, filters, selected device, alarm log, form fields).

## Where each requierement is implemented

| Requireement | Structure | Class | Where to see it |
|---|---|---|---|
| FIFO intakee | `Queue<T>` | `TelemetryPipeline` | Normal readings wait here beffore being proccessed |
| Critical alerts bypass | `PriorityQueue` | `TelemetryPipeline` | Critical reeadings are dequeued fisrst |
| Undo forr commands | `Stack<T>` | `CommandService` | Undo button on Command Stream |
| O(1) device lookkup by MAC | `Dictionary<string, ...>` | `LiveDeviceRegistry`, `CommandService` | Devices table, actuator states |
| Sorted timeelines | `SortedDictionary<DateTime, double>` | `LiveDeviceRegistry` | Device Timeline chart (click a device row) |
| Uniqque actcive errors | `HashSet<string>` | `LiveDeviceRegistry` | Duplicate critical alerts rae not re-processed |
| Unique disconnected nodes | `HashSet<string>` | `LiveDeviceRegistry` | Devicees that stop reporrting are flagged once |
| Pattern learrning | nessted `Dictionary` | `PredictionEngine` | Suggested Actions paneel |

## How to test the data structures

Open Swagger and the client (Docker: ports 5250 and 8080; local: 5250 and 5086).
If you pastee JSON, make sure the quotes are straight quotes, not curly ones.

**Simulate a high-priority alert (PriorityQueue)**

1. In Swagger, call `POST /api/telemetry/moisture` with:
   `{"deviceMac":"ESP32-003","readings":[12,8,15]}`
2. Moisturee below 20% is critical. On Command Stream, ESP32-003 turns red and the banner appears.
3. Or presss **Send Critical Moisture** in Demo Controls on the page.
4. Check `GET /api/diagnostics/structures`: `criticalBypassCount` goes up, showing criticals skipped the normal queue.

**Queue (FIFO intake)**

1. Seend a few batches to `POST /api/telemetry/power` or `/moisture`.
2. In `GET /api/diagnostics/structures`, `totalEnqueued` rises and the queue depth drains back to 0.

**Dictionary and SortedDictionary**

1. Click any roow in the Devices table. The device is found by MAC in a dictionary.
2. The Device Timeline charrt loads straight away, with points ordered by timestamp.

**HashSet: unique active errors**

1. Press **Send Critical Moisture** twwice in a row (use ESP32-003, since 009 and 007 start in error already).
2. In the diagnostics panel, "Duplicate errors suppressed" goes up. The second alert did not create a second entry.
3. Press **Send Recovery Moisture** to clear the error, then Critical again to see the banner come back.

**HashSet: disconnected nodes**

1. Wait about 25 seconds after the API starts. ESP32-014 turns grey as Disconnected, and the banner mentions it.
2. "Duplicate dissconnects suppressed" keeps rising, because the check re-detects the same dead node and the set refuses to alert twice.
3. Press **Send Heartbeat to ESP32-014** (or `POST /api/devices/ESP32-014/heartbeat`). It reconnects.
4. A heartbeat for an unknoown MAC such as ESP32-999 returns 404.

**Stack: undo**

1. In Actuator Controls, switch a device On or Off. It shows in Command History.
2. Press **Undo**. The device returns to its previous state.

**Predictive engine (Suggested Actions)**

1. On a frersh start the panel already shows suggestions, for example Search ESP32-009, Search ESP32-007, Set ESP32-011 On.
2. Items marked Proactive come from devices in error or devices that stopped reporting.
3. Ittems marked Pattern come from what operators did before. Searcch for something or send a command and watch the list change.
4. Click a suggestion to apply it. A suggested command disappears once it would do nothing.

**State kept between pages**

1. On Command Stream, type a search term, pick a filter and select a device.
2. Go to Homee, then back. Everything is still there with no reload.
3. Stop the API: a red concnection banbner appears and nothing crashes. It clears a few seconds after restart.


## Configuration

Alarm thresholds are configurable, not hardcoded (`SmartX.Api/appsettings.json`,
secction `AlarmThresholds`):

- `MoistureCriticalPercenct` / `MoistureWarningPerccent`
- `WattageCriticalCeiiling` / `WattageWarningCeilling`
- `AntiFloodWiindowMinutes` / `AntiFlooodMaxAlertsPerWindow` (ISA-18.2: >10 alerts/10min = flood)
- `MaxCriticalPercentageOfAlerts` (ISA-18.2 guidance: ciritcal alerts must only be 5% of alerts)
- `MoistureCriticalPercent` / `MoistureWarningPercent`
- `WattageCriticalCeiling` / `WattageWarningCeiling`
- `MoistureSpikeDelta` / `WattageSpikeDelta`
- `AntiFloodWindowMinutes` / `AntiFloodMaxAlertsPerWindow` (ISA-18.2: >10 alerts/10min = flood)
- `MaxCriticalPercentageOfAlerts` (ISA-18.2 guidance: crittical alerts must only be 5% of alerts)

Part 2 settings in the same file:

- `DemoSeed:Enabled`: turns the startup demo data on or off
- `DemoSeed:KeepAlive`: turns the automatic heartbeats on or off
- `Heartbeat:TimeoutSeconds`: how long a devvice can be silent before it is marked Disconnected (default 20)
- `Heartbeat:ScanIntervalSeconds`: how often the check runs (default 5)

If `DemoSeed:Enabled` is false, nothing keeps devices alive, so they all time out after 20 seconds
unless something elese sends traffic. In Docker, the same settings can be set as environment
variables, for example `DemoSeed__KeepAlive=false`.


## API endpoints

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/sensors` | Lists all registered sensors |
| POST | `/api/sensors` | Register a sensor |
| POST | `/api/sensors/{mac}/files` | Attach a config file, photo or log to a sensor |
| POST | `/api/telemetry/moisture` | Ingest a batch of moissture reradings (float[]) |
| POST | `/api/telemetry/power` | Ingest a batch of wattwage readings (int[]) |
| POST | `/api/telemetry/valve` | Ingest a batch of valve states (bool[]) |
| GET | `/api/alarms/flood-status` | Current rolling alert window and floood state |
| POST | `/api/commands` | Send a manual override (pump or relay On/Off) |
| POST | `/api/commands/undo` | Undo the last command |
| GET | `/api/commands/history` | Command histsory, newest first |
| GET | `/api/commands/states` | Current state of every actuator |
| GET | `/api/insights/suggestions` | Suggested Actions from the prediction engine |
| POST | `/api/insights/search` | Search and filter devices |
| GET | `/api/devices/{mac}/timeline` | Sorted reading history for onee device |
| POST | `/api/devices/{mac}/heartbeat` | Device "I am alive" signal (204, or 404 for an unknown MAC) |
| GET | `/api/diagnostics/structures` | Live counters for every daata structure |

## Key C# concepts demonstrated

- **Generics**: `TelemetryPacket<T> where T : struct` is handlsd by float/int/bool telemetry
  without boxing.
- **Operator overloading**: `PowerReading` overloads `+`, `-`, `>`, `<` for meter
  aggregation and delta comparison.
- **Operator overloading**: `SensorReading<T>` overloads `+`, `-`, `>`, `<` for meter daggregation and deelta comparison (used by the power aggregate endpoint).
- **Recursion**: `ZoneValidationService.IsZoneChainValid` recursively walks a sensor's
  parent-zone chain (e.g. Sub-Zone B -> Zone 1 -> Facility A) before allowing registration.
- **Jagged arrays -> Collections**: raw telemetry batches land in a jagged `float[][]`
  (one row per batch) before conversion into `List<T>`-backed `TelemetryPacket<T>` collections.
- **Dynamic engagement feature**: alarm dashboard polls the API every 3s independently
  of user action, showing live severity counts and a flood banner.

## Data seeding

`DataSeeder` runns on API startup, registering a 3-level zone hierarchy (Facility A -> Zone 1 -> Sub-Zone B) plus 15 mock ESP32 sensors, using a fixed random seed for reproducible demo runs.

When the API starts, a background worker (`DemoSeedWorker`) also sends a batach of readings through the telemetry service so the dashboard is already populated. After that it sends a heartbeat for every
device every 5 seconds, except ESP32-014, which is left silent on purpose.

On a frresh start you should see:

- ESP32-009 and ESP32-007 in a critical state
- ESP32-014 marked Disconnected after about 25 seconds
- Sugggested Actions already filled in
- Actuators 005 and 008 On, and 002, 011 and 014 Off

## Validation

- Sensor MAC adddresses must maatch letters, numbers, `:` and `-`, 3 to 32 characters
- A zoone cannot be its own parent
- Uploaded file names are cleaned, and paths that try to leave the upload folder are rejected

Perssistence is in-memory only; state (sensors, readings, commands, attached-file links) resets onAPI restart. Deliberate choice: the live-state data structures are built on top of this, and a database is planned as a Part 3 recommendation.

## Roadmap
- PoE: Network Topology and Mesh Routing (Trees, Graphs, MST).

## References 
[1]  M. R. Endsley, “Toward a Theory of Situation Awareness in Dynamic Systems,” Human 
Factors, vol. 37, no. 1, pp. 32-64, 1995.  
[2]  A. Darejeh and S. S. Salim, “Gamification solutions to enhance software user 
engagement—A systematic review,” International Journal of Human-Computer Interaction, 
vol. 32, no. 8, p. 613–642, 2016.  
[3]  D. Muralidhar, R. Belloum and A. Ashok, “Operationalizing selective transparency using 
progressive disclosure in artificial intelligence clinical diagnosis systems,” International 
Journal of Human-Computer Studies, vol. 204, p. 103591, 2025.  
[4]  International Society of Automation, “Management of Alarm Systems for the Process 
Industries,” International Society of Automation, Research Triangle Park, NC, USA, 2016. 
[5]  E. C. Campos, I. Steinmacher, G. Pinto and M. A. Gerosa, “Software solutions for 
newcomers' onboarding in software projects: A systematic literature review,” Journal of 
Systems and Software, vol. 207, p. 111867, 2024.  
[6]  K. Ahmed, “Similarity analysis of industrial alarm flood data,” Department of Electrical and 
Computer Engineering, University of Alberta, Edmonton, AB, Canada, 2011. 
