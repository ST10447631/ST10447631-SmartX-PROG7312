# Smart-X IoT Gateway - Final PoE

## Student Number - ST10447631

Smart-X is a simulated IoT mesh ecosystem for PROG7312. It collects soil-moisture, power-consumption and valve-state telemetry from ESP32 device identifiers, prioritises alarms, supports manual actuator commands, and models routing to a central gateway.

The completed application contains all three pillars:

1. **Sensor Data Ingestion and Telemetry:** registration, attached files, typed telemetry batches and an alarm dashboard.
2. **Real-Time Command Stream and History:** prioritised processing, device search, recent timelines, actuator commands with undo, and suggested actions.
3. **Network Topology and Mesh Routing:** an interactive site plan, gateway routes, minimum spanning trees, failure recovery, subnet connectivity and historical range queries.

## Demonstration

- [Part 2 demonstration](https://youtu.be/9XM56DAK5wQ)
- [Part 3 demonstration](https://youtu.be/25Mczomy9QU)

## Architecture

| Project                 | Description                                                                     |
| ---                     | ---                                                                             |
| `SmartX.Domain`         | Entities, enums, the custom AVL tree and binary min-heap, and mesh graph models |
| `SmartX.Application`    | Services, algorithms, DTOs and interfaces                                       |
| `SmartX.Infrastructure` | In-memory repositories, uploaded-file storage and reproducible seed data        |
| `SmartX.Api`            | ASP.NET Core controllers, dependency injection and background workers           |
| `SmartX.Client`         | Blazor WebAssembly pages, API calls and retained client state                   |
| `SmartX.Tests`          | xUnit correctness tests for history, collections and mesh routing               |

The main dependency direction is `Api -> Application -> Domain`. Infrastructure implements Application interfaces. Controllers delegate processing to services; the client communicates with the API over HTTP.

Shared in-memory services are singletons. Collections that receive concurrent updates are protected by service-level locks. History is added before the live-registry lock is taken, avoiding nested history/registry locks. Routing reads a snapshot of disconnected devices before performing graph calculations.

## Prerequisites

For a local run, install the **.NET 10 SDK**. Visual Studio with .NET 10 support is optional; the CLI commands below are sufficient. A browser is required for the Blazor client.

For the Docker route, install and start **Docker Desktop** with Linux containers. The Dockerfiles restore and publish the application inside SDK images, so a host .NET SDK is not required for that route. Git is needed when cloning the source. The optional Windows launch helpers use PowerShell.

## Restore, build and test

For a fresh checkout, run from a parent directory where a new `SmartX` folder can be created:

```powershell
git clone https://github.com/EMWCCN/prog7312-group3-2026-prog7312-poe-part1-st10447631.git SmartX
cd SmartX
dotnet restore SmartX.slnx
dotnet build SmartX.slnx
dotnet test SmartX.slnx
```

For an existing checkout, start at the repository root and run the restore/build/test commands. The latest recorded test run passed **26 tests, with zero failures and zero skips**.

The tests cover AVL balancing and range results, composite history keys, history-store behaviour, heap ordering, Prim and BFS, and mesh routing. The MST tests include an independent Kruskal oracle and checks against the actual seeded site layout. Timing measurements are separate from correctness tests.

## Running locally

Open two terminals at the repository root. In the first:

```powershell
dotnet run --project SmartX.Api --launch-profile http
```

In the second:

```powershell
dotnet run --project SmartX.Client --launch-profile http
```

| Service     | Address                       |
| ---         | ---                           |
| Client      | http://localhost:5086         |
| API Swagger | http://localhost:5250/swagger |

Alternatively, configure `SmartX.Api` and `SmartX.Client` as multiple startup projects in Visual Studio. The explicit HTTP profiles above avoid ambiguity between the repository's HTTP and HTTPS profiles.

## Running with Docker

Stop any local API process using port **5250**, and ensure host port **8080** is available. Start Docker Desktop, then run from the repository root:

```powershell
docker compose up --build -d
docker compose ps
```

| Service     | Address                       | Port mapping          |
| ---         | ---                           | ---                   |
| Client      | http://localhost:8080         | Host 8080 -> nginx 80 |
| API Swagger | http://localhost:5250/swagger | Host 5250 -> API 8080 |

Use `localhost` for the browser client: the configured CORS policy permits the documented client origins. The browser calls the API at `http://localhost:5250/`, so that API port must remain published.

Useful commands:

```powershell
docker compose logs --tail 80 smartx-api
docker compose logs --tail 80 smartx-client
docker compose down
```

After changing source, run `docker compose up --build -d` again. For a complete rebuild:

```powershell
docker compose down
docker compose build --no-cache
docker compose up -d
```

The API and client use multi-stage builds. The client is published as static WebAssembly files and served by nginx, with fallback routing for Blazor pages. `.dockerignore` excludes build output such as `bin` and `obj` so Windows restore artefacts are not copied into the Linux build.

Compose sets `ASPNETCORE_ENVIRONMENT=Development`, enabling Swagger and the development-only benchmarks. `depends_on` controls startup order; it does not establish API readiness. Allow the startup seeding to finish before checking the dashboard.

### Windows launch helpers

Run either helper from the repository root:

```powershell
.\docker-setup.bat
```

Or:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\docker-setup.ps1
```

The batch file launches the PowerShell script. The script checks Docker, runs `docker compose up --build -d`, polls the client for up to 30 attempts, and opens the default browser at the dashboard with a timestamp query parameter. The execution-policy flag applies to that PowerShell process. The polling checks the client web server; it does not validate backend readiness or replace the application checks below.

### Verified Docker behaviour

The final PoE Docker rebuild and manual checks passed on **13 November 2026 SAST**. Swagger, the client, history statistics, topology and the benchmark endpoint worked. Routing, history display, heartbeat recovery, earlier modules and retained navigation state also worked.

Expected log messages include the seeded active alerts on **ESP32-009 (12% moisture)** and **ESP32-007 (2300 W)**. They represent demo telemetry, not application startup failures. A port warning may state that `ASPNETCORE_URLS` overrides `HTTP_PORTS`; the supplied configuration binds to the intended container port 8080.

## Seed data and reset behaviour

`DataSeeder` registers a three-level zone chain, `Facility A -> Zone 1 -> Sub-Zone B`, and 15 devices. `DemoSeedWorker` sends baseline readings and selected anomalies through the telemetry service. Separately, `HistoryBackfill` inserts seven days of minute-by-minute readings into the history store.

The backfill bypasses the live pipeline deliberately: historical seed data must not inflate the live queue counters, create current alarms or alter the actuator demonstration.

| Category               | Seeded devices          |
| ---                    | ---                     |
| Environmental/moisture | 003, 006, 009, 012, 015 |
| Power consumption      | 001, 004, 007, 010, 013 |
| Actuator/valve         | 002, 005, 008, 011, 014 |

The full identifiers are `ESP32-001` through `ESP32-015`. Send telemetry using the matching category endpoint.

On a fresh default start:

- The pipeline processes **363 live readings**, including two critical readings that use the priority bypass.
- **009** has critical moisture and **007** has critical power consumption.
- **014** is intentionally silenced. It becomes disconnected after roughly **20-25 seconds**.
- Suggested Actions are populated. Actuators **005 and 008 are On**; **002, 011 and 014 are Off**.
- The history backfill contributes **151,200 entries**: 15 devices x 7 days x 1,440 readings per day.
- After live processing finishes, history statistics show **151,563 entries**, maximum tree height **14**, and **151,353 rotations** for the recorded default run.

Sensors, telemetry indexes, commands, predictions and connection state are in memory and reset on API restart. Uploaded-file links are not persisted in a database, and Compose defines no persistent upload volume. Restarting gives a reproducible demonstration state; persistence is future work.

## Where each requirement is implemented

Paths below are relative to the repository root. Classes sharing a file are named where relevant.

| Requirement                        | Structure or algorithm                      | Implementation                                                                        | Where to observe it                              |
| ---                                | ---                                         | ---                                                                                   | ---                                              |
| FIFO telemetry intake              | `Queue<T>`                                  | `SmartX.Application/Services/TelemetryPipeline.cs`                                    | Queue depth and total-enqueued diagnostics       |
| Critical bypass                    | `PriorityQueue`                             | `TelemetryPipeline.cs`                                                                | Critical-bypass counter and critical-alert demo  |
| Command undo                       | `Stack<T>`                                  | `SmartX.Application/Services/CommandService.cs`                                       | Actuator controls and Undo                       |
| Lookup by device identifier        | `Dictionary<string, ...>`                   | `LiveDeviceRegistry.cs`, `CommandService.cs`                                          | Live device table and actuator states            |
| Recent ordered timeline            | `SortedDictionary<DateTime, double>`        | `SmartX.Application/Services/LiveDeviceRegistry.cs`                                   | Command Stream timeline chart                    |
| Unique errors/disconnected devices | Separate `HashSet<string>` collections      | `LiveDeviceRegistry.cs`                                                               | Alert and disconnect diagnostics                 |
| Learned suggestions                | Nested dictionaries                         | `SmartX.Application/Services/PredictionEngine.cs`                                     | Suggested Actions                                |
| Extensive historical ranges        | Custom AVL tree                             | `SmartX.Domain/Collections/AvlTree.cs`, `SmartX.Application/Services/HistoryStore.cs` | Selected node's Historical Log                   |
| Unique timestamp keys              | Comparable record with comparison operators | `SmartX.Domain/Entities/HistoryKey.cs`                                                | Equal timestamps retained using sequence numbers |
| Wireless mesh                      | Adjacency lists                             | `SmartX.Domain/Mesh/MeshGraph.cs`                                                     | Interactive topology site plan                   |
| Fewest-hop reachability            | BFS                                         | `SmartX.Application/Services/MeshAlgorithms.cs`                                       | Connected, down and unreachable lists            |
| Minimum total link cost            | Prim and custom min-heap                    | `MeshAlgorithms.cs`, `SmartX.Domain/Collections/MinHeap.cs`                           | Green MST links and gateway routes               |
| Failure recovery                   | Healthy/current MST comparison              | `SmartX.Application/Services/MeshRoutingService.cs`                                   | Reroutes and alternative hop candidates          |
| Retained topology state            | Scoped Blazor state service                 | `SmartX.Client/Services/TopologyState.cs`                                             | Selection, range and history survive navigation  |
| Measured scaling                   | Isolated synthetic benchmarks               | `SmartX.Application/Services/BenchmarkRunner.cs`                                      | Recorded JSON and benchmark endpoints            |

## Trees: historical telemetry queries

### Why the history has its own tree

The Part 2 `SortedDictionary` retains a **500-point recent window per device** for the Command Stream chart. The AVL store provides the separate long-term history used by Network Topology. Keeping both preserves the earlier dashboard while allowing historical ranges over much more data.

The history store uses a dictionary for expected O(1) device selection, then that device's `AvlTree<HistoryKey, HistoryEntry>` to retrieve the requested interval. A plain unorganised list must inspect every stored entry to discover which timestamps match. The tree currently grows for the API's lifetime; long-term retention and durable storage remain future work.

### Composite keys preserve readings with equal timestamps

One telemetry batch can give multiple readings the same timestamp. `HistoryKey` orders by time first and pipeline sequence second:

```csharp
public int CompareTo(HistoryKey other)
{
    int byTime = Timestamp.CompareTo(other.Timestamp);
    return byTime != 0 ? byTime : Sequence.CompareTo(other.Sequence);
}

public static bool operator >=(HistoryKey left, HistoryKey right) =>
    left.CompareTo(right) >= 0;

public static bool operator <=(HistoryKey left, HistoryKey right) =>
    left.CompareTo(right) <= 0;
```

The AVL uses `CompareTo` for ordering; the operators allow direct range comparisons, including the benchmark's list baseline. The history store uses the minimum and maximum sequence values for the lower and upper timestamp boundaries, so readings exactly on either endpoint are included. Equal complete keys replace a value; distinct sequences preserve same-time readings.

### Balancing chronological input

Chronological telemetry would turn an ordinary, unbalanced BST into a long chain. The custom AVL stores each node's height and rebalances after insertion. A left-minus-right subtree-height difference outside -1..1 triggers a rotation. Left-right and right-left cases require two rotations.

The following excerpt is from `AvlTree.Rebalance`:

```csharp
UpdateHeight(node);
int balance = BalanceOf(node);

if (balance > 1)
{
    if (BalanceOf(node.Left!) < 0)
        node.Left = RotateLeft(node.Left!);
    return RotateRight(node);
}

if (balance < -1)
{
    if (BalanceOf(node.Right!) > 0)
        node.Right = RotateRight(node.Right!);
    return RotateLeft(node);
}
```

Insertion is O(log N), including the balancing work. The sorted-input benchmark reached **100,000 entries at height 17**, rather than a chain approaching 100,000 nodes. `RotationCount` provides direct evidence that balancing occurred.

### Range pruning and ordering

The recursive collection method determines which subtrees could contain matching keys:

```csharp
bool goLeft = node.Key.CompareTo(from) > 0;
bool goRight = node.Key.CompareTo(to) < 0;
bool inRange = node.Key.CompareTo(from) >= 0 &&
               node.Key.CompareTo(to) <= 0;
```

When a node is already below the lower bound, its left subtree is skipped; when it is above the upper bound, its right subtree is skipped. Traversal visits left/node/right for oldest-first results, or right/node/left for newest-first results. It stops when its result limit is reached.

An AVL range query takes **O(log N + k)**, where k is the number of returned entries. Node-visitation diagnostics show the actual search work. `CountInRange` also prunes subtrees, but without subtree counts it still visits matching entries; it is not a constant-time range counter.

The Historical Log's scanned-X-of-N diagnostic refers to the selected device's tree. The 151,563-entry default store total is spread across 15 devices and is not the size of one sensor's tree.

### Historical Log behaviour

Select a sensor on Network Topology. Available presets include yesterday 14:00-16:00, last hour, last 24 hours, whole week and a custom interval. The table pages through the loaded result in groups of 25.

The API accepts inclusive `from` and `to` timestamps, defaults to a 1,000-item response, and caps responses at 10,000 items. The client requests up to 10,000. The history service calculates total count and min/max/average over the **full matching range before trimming the returned items**. Therefore a truncated result's summary covers more entries than its visible table. The full-range service work remains proportional to the matching data, even when the response cap is small.

Timestamps are stored in UTC. API query inputs are converted to UTC, and the browser converts timestamps for local display. The current browser was checked in SAST: 12:00 UTC displays as 14:00. The seeded 009 incident runs at 13:00-13:19 UTC on the UTC day before API startup, within the default 14:00-16:00 SAST window.

The yesterday preset is based on the browser's current UTC date. If the API remains running across UTC midnight, its anchored backfill incident and that preset can fall on different days. Restart the API before the final demonstration to re-anchor the seed. A whole week can exceed the 10,000-item response cap; the client displays a truncation warning.

## Graphs, BFS and power-cost routing

### Adjacency representation and link costs

The site graph contains **16 vertices: 15 sensors plus `SMARTX-GW-01`**, with **38 undirected radio links** at the default 60 m radio range. Sensor subnet labels are A (001-005), B (006-010) and C (011-015). These labels are separate from the registration-zone hierarchy.

`MeshGraph` stores nodes in a dictionary and each node's neighbours in an adjacency list. A link is recorded once for display and in both endpoint lists for traversal:

```csharp
_links.Add(new MeshLink(a, b, distanceMetres, cost));
_adjacency[a].Add(new MeshEdge(b, cost));
_adjacency[b].Add(new MeshEdge(a, cost));
```

Traversal processes actual neighbours instead of checking every possible pair of vertices. Storage is O(V + E). The site seeder creates links within radio range, with a relative cost of `distance^PathLossExponent / 100`; the default exponent is 2. Squared distance makes short relayed links attractive. This is a simplified cost model, not a measurement in joules or a model of interference, batteries or traffic volume.

### BFS: connected, down and unreachable

`MeshAlgorithms.Bfs` starts at the gateway, uses a FIFO queue and skips disconnected nodes. A discovered node receives one more hop than its predecessor:

```csharp
foreach (var edge in graph.Neighbours(current))
{
    if (down.Contains(edge.To) || hops.ContainsKey(edge.To)) continue;
    hops[edge.To] = hops[current] + 1;
    queue.Enqueue(edge.To);
}
```

BFS is O(V + E) and returns the fewest available radio hops. Results distinguish a **Down** device from an **Unreachable** device that is up but cut off from the gateway. The optional subnet filter selects which results to show; routes can still cross subnet labels.

### Prim and the custom binary min-heap

Prim grows a minimum spanning tree from the gateway. The custom `MinHeap<TItem, TPriority>` maintains candidate links by cost using a binary heap backed by a list. Enqueue and dequeue restore heap order in logarithmic time.

The algorithm queues a destination and its possible parent. A node can enter the heap more than once, so later candidates are ignored once it has been visited:

```csharp
var heap = new MinHeap<(string Node, string? From), double>();
heap.Enqueue((root, null), 0);

while (heap.TryDequeue(out var entry, out double cost))
{
    if (!visited.Add(entry.Node)) continue;

    if (entry.From is not null)
    {
        parent[entry.Node] = entry.From;
        linkCost[entry.Node] = cost;
        total += cost;
    }

    foreach (var edge in graph.Neighbours(entry.Node))
    {
        if (visited.Contains(edge.To) || down.Contains(edge.To)) continue;
        heap.Enqueue((edge.To, entry.Node), edge.Cost);
    }
}
```

With this lazy-candidate approach, the heap can hold O(E) entries. Time is O(E log E), conventionally O(E log V) for a simple graph. The `Parent` dictionary maps child to parent. Following it from a sensor produces its route back to the gateway; summing those parent-link costs produces the displayed route cost.

Prim minimises the **total link weight of the spanning tree**. A route inside that tree is not necessarily the cheapest individual sensor-to-gateway path. Likewise, the MST route's hop count can differ from BFS's fewest-hop result. These answer different questions.

### Failure recovery and active alerts

The routing service computes a healthy baseline and a current tree excluding disconnected nodes. It compares paths to identify reroutes or unreachable devices, and lists reachable neighbours of failed nodes as hop candidates.

A red error ring indicates critical telemetry; a green centre means the device is still up. A moisture or power alert does not by itself mean radio communication has failed. **Critical devices can remain relays.** Grey disconnected devices are excluded from current routing.

| Scenario                                | Expected outcome                                                                     |
| ---                                     | ---                                                                                  |
| All sensors up                          | Healthy MST cost **174.57**                                                          |
| Default 014 down                        | Current cost **180.30**; 015 routes `015 -> 006 -> gateway`, 2 hops, cost **31.89**  |
| 006 down, all other sensors up          | Current cost **162.51**; 007 reroutes through subnet C, 7 hops, route cost **72.79** |
| 006, 008 and 009 down, other sensors up | 007 becomes **Unreachable**                                                          |

The 006-down tree has a lower total than the healthy tree because it serves fewer vertices. It does not mean the failed network provides better routes to every remaining sensor.

## Measured performance scaling

The committed JSON files contain the original measurements. The following tables use the **12 November 2026 Windows Release runs**, not the later Docker smoke test.

| Environment                                      | Recorded value               |
| ---                                              | ---                          |
| Runtime                                          | .NET 10.0.11                 |
| OS                                               | Microsoft Windows 10.0.19045 |
| Process architecture                             | X64                          |
| Available logical processors reported by runtime | 12                           |
| Build                                            | Release                      |
| Random seed                                      | 42                           |
| Samples per input size                           | 11                           |

### AVL range query versus an unsorted list

Each size uses chronological AVL insertion and a shuffled list containing the same entries. The inclusive range always returns **121 entries**. Both methods allocate ordered results; the list must scan all N entries and sort its matches. Five warm-up operations precede timing. Measurement order alternates, with 20 queries per sample and the median of the sample means reported in microseconds per query.

| Entries | AVL height | Rotations | AVL nodes visited | AVL median (us) | List median (us) |
| ---:    | ---:       | ---:      | ---:              | ---:            | ---:             |
| 1,000   | 10         | 990       | 131               | 3.885           | 53.465           |
| 10,000  | 14         | 9,986     | 136               | 4.445           | 128.565          |
| 100,000 | 17         | 99,983    | 136               | 2.795           | 761.020          |

With 100 times more stored entries, AVL visits rose from 131 to 136, while the list's scan rose from 1,000 to 100,000. This shows pruning with a fixed result size. The AVL result at 100,000 entries is faster than the smaller runs; short timings are affected by runtime optimisation, scheduling and caches, so this does not imply that larger trees are inherently faster.

The tree query is O(log N + k). This list baseline is O(N + k log k) because it also sorts matches; k is fixed at 121. Setup and correctness comparison are outside timing. Allocation and natural garbage collection are included. These are direct `AvlTree.RangeQuery` measurements, excluding HTTP, serialization and `HistoryStore.QueryRange` summary work. Broad queries returning most of the history necessarily do much more work.

### Prim on growing synthetic graphs

The fixture is a connected, slightly jittered grid. Horizontal, vertical and diagonal neighbours form undirected links within 17.5 m, using the same squared-distance cost rule. Every vertex is up. Five warm-up runs precede 11 timed samples, with one calculation per sample.

| Vertices, including gateway | Undirected edges | MST edges | Median (us) | Median (ms) |
| ---:                        | ---:             | ---:      | ---:        | ---:        |
| 100                         | 342              | 99        | 360.9       | 0.361       |
| 500                         | 1,868            | 499       | 1,650.7     | 1.651       |
| 1,000                       | 3,811            | 999       | 3,708.7     | 3.709       |
| 2,000                       | 7,733            | 1,999     | 7,138.5     | 7.139       |

Each connected fixture produced V - 1 MST edges. The largest calculation took approximately 7.14 ms on the recorded machine. These graphs are sparse, with E proportional to V; the measurements do not characterise dense graphs or prove asymptotic complexity by themselves. Graph construction, validation and HTTP processing are excluded. Existing tests separately check MST correctness against Kruskal.

### Reproducing the benchmarks

Stop the existing local API, then start it without a debugger in Release using the Development HTTP profile:

```powershell
dotnet run --project SmartX.Api -c Release --launch-profile http
```

Wait for startup seeding to finish. In a second terminal at the repository root, run sequentially:

```powershell
Invoke-RestMethod "http://localhost:5250/api/benchmarks/history" |
    ConvertTo-Json -Depth 10 |
    Set-Content -Encoding utf8 benchmark-history.json

Invoke-RestMethod "http://localhost:5250/api/benchmarks/prim" |
    ConvertTo-Json -Depth 10 |
    Set-Content -Encoding utf8 benchmark-prim.json
```

These commands replace the evidence files with the new run, including its environment and UTC timestamp. If replacing the committed results, update the tables and environment details to match.

The endpoints operate on isolated synthetic data and do not reset live application state. They return 404 outside Development, reject out-of-range sizes with 400, and permit only one benchmark at a time per API process (409 if another is running). A cancelled request can stop between measurement samples.

| Parameter                      | Default | Accepted range |
| ---                            | ---:    | ---:           |
| History `maxSize`              | 100,000 | 1,000-200,000  |
| Prim `maxVertices`             | 2,000   | 100-5,000      |
| `repetitions`, either endpoint | 11      | 3-31           |

Measurements are warmed in-process observations. Background API workers, tiered compilation, garbage collection and host load can affect elapsed time. Use node counts alongside timings when explaining range-query efficiency.

## Manual verification guide

Use a fresh API start for reproducible seeded values. Open Swagger and the matching client. JSON quotes must be straight quotes.

### Part 1: ingestion, registration and alarms

1. Open Sensor Ingestion and register a device with a valid identifier, category and zone selection.
2. Confirm validation feedback for invalid inputs and use an existing registered device for telemetry checks.
3. Attach a supported file and confirm its generated download link works.
4. Open Alarm Dashboard and confirm incoming readings update its live display.
5. Use category-appropriate telemetry: moisture for an environmental device, power for a power device, and valve states for an actuator.

Registration constrains identifiers to letters, digits, `:` and `-`, with length 3-32. Server-side guards reject invalid registration and self-parent zones. Upload/download handling sanitises filenames and rejects paths outside the upload root.

### Part 2: queues, dictionaries, sets, undo and prediction

**Critical priority bypass:** call `POST /api/telemetry/moisture` with:

```json
{
  "deviceMac": "ESP32-003",
  "readings": [
    12,
    8,
    15
  ]
}
```

Moisture below the configured critical threshold creates a critical state. In Command Stream, the device shows an error. `GET /api/diagnostics/structures` shows an increased critical-bypass counter. The page's **Send Critical Moisture** control provides the same demonstration.

**FIFO intake:** send normal moisture or power batches to a device of the correct category. Total enqueued rises and the worker drains the queue. Critical work is prioritised separately from normal FIFO work.

**Dictionary and recent timeline:** click a device row. Its details are selected by identifier and its `SortedDictionary` timeline displays readings in timestamp order, within the 500-point recent window.

**Unique errors:** send Critical Moisture twice for 003; duplicate errors suppressed increases while the device has one active-error entry. Send Recovery Moisture, then Critical again, to show clearing and a new alert.

**Disconnected devices:** wait roughly 20-25 seconds for 014 to become disconnected. The disconnected set suppresses repeated notifications. Send its heartbeat to reconnect temporarily. An unknown identifier such as 999 returns 404. Critical errors and disconnected devices use separate sets.

**Undo:** change an actuator to a different state, then press Undo. Its stored previous state is restored. Commands that would not change state are rejected.

**Suggested Actions:** inspect the seeded suggestions, then search for devices or issue a command. Proactive suggestions use current device conditions; Pattern suggestions use learned operator transitions. Suggested commands that would be no-ops are filtered out. Searches recorded by an operator are distinguished from polling requests.

### Part 3: topology, failure recovery and history

1. Open Network Topology. With default 014 down, expect 14 up sensors, one down, zero unreachable, 38 radio links and MST cost 180.30. The gateway is drawn separately and excluded from the up-sensor count.
2. Select 015. Its blue highlighted route is `015 -> 006 -> gateway`, two hops and cost 31.89.
3. Send a heartbeat to 014. The cost returns to 174.57 and default reroutes clear. Since 014 remains silenced, it becomes down again after the timeout.
4. Unsilence All, allowing the next keep-alive cycle to reconnect devices. Silence 006 and wait for the timeout. Select 007: its route is `007 -> 008 -> 009 -> 010 -> 012 -> 015 -> 014 -> gateway`, seven hops and cost 72.79.
5. Also silence 008 and 009. With all three of 007's neighbours down, 007 is up but unreachable. Examine BFS results, reroutes and hop candidates. Unsilence All to recover.
6. Select 009 and yesterday 14:00-16:00. The two-hour inclusive interval has 121 minute-spaced backfill readings and contains the critical moisture incident. Check table order, min/max/average, tree height and node visits. Use whole week to observe the truncation warning, then try custom dates and newest-first ordering.
7. Filter connected devices by subnet A, B or C. Compare BFS hop counts with MST route hop counts; they can differ.

### Navigation, responsiveness and outages

Select a topology device and history preset, navigate to Home or Command Stream, and return. The selection, range and loaded history remain. The topology polls every three seconds while open; history loads on selection or explicit range/order changes, rather than every poll.

Check the pages at a narrow browser width. Stop the API: the topology displays a connection-lost banner, retains last-known data and retries. Restart the API and confirm recovery. Command Stream and Alarm Dashboard also retain their established connection handling. No temporary time-zone test page is required for the final application.

## Configuration

Settings are in `SmartX.Api/appsettings.json`. Docker environment overrides use double underscores, for example `DemoSeed__KeepAlive=false`.

| Section           | Keys and role                                                                                                                                                                                                                               |
| ---               | ---                                                                                                                                                                                                                                         |
| `AlarmThresholds` | `MoistureCriticalPercent`, `MoistureWarningPercent`, `WattageCriticalCeiling`, `WattageWarningCeiling`, `MoistureSpikeDelta`, `WattageSpikeDelta`, `AntiFloodWindowMinutes`, `AntiFloodMaxAlertsPerWindow`, `MaxCriticalPercentageOfAlerts` |
| `DemoSeed`        | `Enabled` enables startup live data; `KeepAlive` enables automatic heartbeats                                                                                                                                                               |
| `Heartbeat`       | `TimeoutSeconds` defaults to 20; `ScanIntervalSeconds` defaults to 5                                                                                                                                                                        |
| `History`         | `BackfillEnabled`, `BackfillDays` (7), `BackfillIntervalMinutes` (1)                                                                                                                                                                        |
| `Mesh`            | `RadioRangeMetres` (60), `PathLossExponent` (2)                                                                                                                                                                                             |

With `DemoSeed:Enabled=false`, the demo worker supplies neither startup live readings nor ongoing heartbeats. Devices already known to the registry need other traffic to remain connected. Demo silence controls affect automatic heartbeats; an explicit heartbeat or incoming telemetry can still prove that a device is alive.

## API endpoints

| Method | Route                                 | Purpose                                                           |
| ---    | ---                                   | ---                                                               |
| GET    | `/api/sensors`                        | List registered sensors                                           |
| POST   | `/api/sensors`                        | Register a sensor                                                 |
| POST   | `/api/sensors/{mac}/files`            | Attach a file                                                     |
| GET    | `/api/sensors/{mac}/files/{fileName}` | Download an attached file                                         |
| POST   | `/api/telemetry/moisture`             | Ingest a float moisture batch                                     |
| POST   | `/api/telemetry/power`                | Ingest an integer power batch                                     |
| POST   | `/api/telemetry/valve`                | Ingest a boolean valve-state batch                                |
| GET    | `/api/alarms/flood-status`            | Rolling alert-window and flood state                              |
| POST   | `/api/commands`                       | Issue an actuator command                                         |
| POST   | `/api/commands/undo`                  | Undo the last command                                             |
| GET    | `/api/commands/history`               | Commands, newest first                                            |
| GET    | `/api/commands/states`                | Actuator states                                                   |
| GET    | `/api/insights/suggestions`           | Suggested actions                                                 |
| POST   | `/api/insights/search`                | Search and filter devices                                         |
| GET    | `/api/devices/{mac}/timeline`         | Recent ordered timeline                                           |
| POST   | `/api/devices/{mac}/heartbeat`        | Proof of life; 204 or unknown-device 404                          |
| GET    | `/api/diagnostics/structures`         | Part 2 live structure counters                                    |
| GET    | `/api/history/stats`                  | History-store size, height and rotations                          |
| GET    | `/api/history/{mac}`                  | Inclusive historical range; `from`, `to`, `limit`, `newestFirst`  |
| GET    | `/api/topology`                       | Current nodes, links, MST and summary                             |
| GET    | `/api/topology/route/{deviceMac}`     | Route from the selected device to the gateway                     |
| GET    | `/api/topology/reroutes`              | Changed paths and failed-node hop candidates                      |
| GET    | `/api/topology/connected`             | BFS reachability, optionally filtered with `subnet=A`, `B` or `C` |
| GET    | `/api/demo/silenced`                  | Devices excluded from automatic demo heartbeats                   |
| POST   | `/api/demo/silence/{mac}`             | Silence automatic heartbeats for a known sensor                   |
| POST   | `/api/demo/unsilence/{mac}`           | Resume its automatic heartbeats                                   |
| GET    | `/api/benchmarks/history`             | Development-only AVL/list benchmark                               |
| GET    | `/api/benchmarks/prim`                | Development-only Prim benchmark                                   |

Part 1/2 enum fields use numeric JSON values. New topology states and historical category/severity fields use strings. Historical timestamps are UTC. For a manual query, use trailing `Z` timestamps; a `+02:00` offset must be URL-encoded when placed in a query string. A reversed historical range returns 400; an unknown history device returns 404. An unknown subnet returns 400.

## Other C# concepts retained from earlier parts

- `TelemetryPacket<T> where T : struct` represents float, integer and boolean telemetry using a typed generic wrapper.
- `SensorReading<T>` uses generic numeric constraints and arithmetic/comparison operators for spike detection and power aggregation. It replaces the earlier unused `PowerReading` description.
- Recursive zone-chain validation follows parent zones before registration.
- Raw batch handling uses jagged arrays and typed collections.
- Background workers drain the pipeline and check silence independently of browser actions.
- Blazor API requests and polling update the display asynchronously. Stale route/history responses are discarded when a newer selection has superseded them.


## AI Declaration Part 3

AI Model Used - ChatGPT 6.1 Sol
Used in - Taking the ReadME draft I had and properly formatting it for a proper github readme, it was told to try and not change wording, in some instances it still did, it was also given info dumps from visual studio and other copy and pastes to maximise its info context. The readME draft it was given also containted a carryover document including all part 1 and 2 info such as old readME and info on chosen items.
Link to chat - https://chatgpt.com/share/6af75ec8-8a44-83ea-9ffb-a6dd2b0a8f21


## Part 3 References 


## References retained from earlier parts

[1] M. R. Endsley, “Toward a Theory of Situation Awareness in Dynamic Systems,” Human Factors, vol. 37, no. 1, pp. 32-64, 1995.

[2] A. Darejeh and S. S. Salim, “Gamification solutions to enhance software user engagement—A systematic review,” International Journal of Human-Computer Interaction, vol. 32, no. 8, p. 613–642, 2016.

[3] D. Muralidhar, R. Belloum and A. Ashok, “Operationalizing selective transparency using progressive disclosure in artificial intelligence clinical diagnosis systems,” International Journal of Human-Computer Studies, vol. 204, p. 103591, 2025.

[4] International Society of Automation, “Management of Alarm Systems for the Process Industries,” International Society of Automation, Research Triangle Park, NC, USA, 2016.

[5] E. C. Campos, I. Steinmacher, G. Pinto and M. A. Gerosa, “Software solutions for newcomers' onboarding in software projects: A systematic literature review,” Journal of Systems and Software, vol. 207, p. 111867, 2024.

[6] K. Ahmed, “Similarity analysis of industrial alarm flood data,” Department of Electrical and Computer Engineering, University of Alberta, Edmonton, AB, Canada, 2011.

## References added for the final PoE

[7] The Npgsql Development Team, “Npgsql Entity Framework Core Provider,” [Online]. Available: https://www.npgsql.org/efcore/index.html?tabs=onconfiguring. [Accessed 13 November 2026].

[8] R. Light, “mosquitto.conf man page,” [Online]. Available: https://mosquitto.org/man/mosquitto-conf-5.html. [Accessed 13 November 2026].

[9] MQTTnet contributors, “MQTTnet,” [Online]. Available: https://github.com/dotnet/MQTTnet. [Accessed 13 November 2026].

[10] Microsoft, “Overview of ASP.NET Core SignalR,” 22 July 2026. [Online]. Available: https://learn.microsoft.com/en-us/aspnet/core/signalr/introduction?view=aspnetcore-10.0. [Accessed 13 November 2026].

[11] Microsoft, “Quickstart: Create a test validation GitHub workflow,” 7 October 2022. [Online]. Available: https://learn.microsoft.com/en-us/dotnet/devops/dotnet-test-github-action. [Accessed 13 November 2026].

[12] Microsoft, “.NET observability with OpenTelemetry,” 22 September 2026. [Online]. Available: https://learn.microsoft.com/en-us/dotnet/core/diagnostics/observability-with-otel. [Accessed 13 November 2026].
