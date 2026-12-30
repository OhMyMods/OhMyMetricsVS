---
title: Metrics
description: Every metric OhMyMetrics exports, with its type, unit, attributes and Prometheus name.
---

OhMyMetrics exports 27 metrics about the server, the world, the players and the network. No metric contains player names, player IDs or IP addresses.

The [`Metrics`](../settings/#metrics) setting decides which of them are exported. [Choosing what to export](../../guides/choosing-metrics/) shows how to use it. With the default settings the metrics of the [.NET runtime](#net-runtime) are exported as well.

## Reading this page

Names, types and units are given as OpenTelemetry defines them.

| Type | Monotonic | Summable | Prometheus type |
| --- | --- | --- | --- |
| Counter | Yes | Yes | counter |
| UpDownCounter | No | Yes | gauge |
| Gauge | No | No | gauge |
| Histogram | Yes | Yes | histogram |

A monotonic value only increases. An additive value can be added up across series, for example the entity count across all kinds of entities. Prometheus shows both UpDownCounter and Gauge as a gauge, so check the type here before summing one.

A histogram is exported as bucket counts, a count and a sum, and each of these behaves like a counter.

The unit `s` stands for seconds and `By` for bytes. A unit in braces, such as `{chunk}`, names what is counted.

For Prometheus, dots in names become underscores, the unit is appended as `_seconds` or `_bytes`, and counters end in `_total`. Every metric below lists the resulting name. The [`Utf8Names` and `UnitSuffixes`](../settings/#prometheus) settings change this. Each series also has an `otel_scope_name` label with the name of its source, for example `OhMyMetrics.World`.

## Server

Source: `OhMyMetrics.Server`

#### `vintagestory.server.tick.duration`

Time spent doing the work of one server tick.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Histogram | `s` | `vintagestory_server_tick_duration_seconds` |

Buckets: 0.005, 0.01, 0.015, 0.02, 0.025, 0.033, 0.05, 0.075, 0.1, 0.25, 0.5, 1, 2.5, 5

#### `vintagestory.server.tick.budget`

Time the server is configured to allow for one tick.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Gauge | `s` | `vintagestory_server_tick_budget_seconds` |

#### `vintagestory.server.uptime`

Time the server has been running since it started, not counting the time it was paused.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Gauge | `s` | `vintagestory_server_uptime_seconds` |

#### `vintagestory.server.suspend.duration`

Time the server stayed suspended, as it is during every autosave.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Histogram | `s` | `vintagestory_server_suspend_duration_seconds` |

Buckets: 0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10, 30, 60

#### `vintagestory.server.log.entries`

Warnings, errors and fatal errors the server has logged.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Counter | `{entry}` | `vintagestory_server_log_entries_total` |

| Attribute | Values |
| --- | --- |
| `vintagestory.log.level` | `warning`, `error`, `fatal` |

#### `vintagestory.server.memory.limit`

Memory use above which the server is configured to shut itself down.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| UpDownCounter | `By` | `vintagestory_server_memory_limit_bytes` |

#### `vintagestory.server.error.limit`

Logged errors above which the server is configured to shut itself down.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| UpDownCounter | `{error}` | `vintagestory_server_error_limit` |

## World

Source: `OhMyMetrics.World`

#### `vintagestory.world.chunk.count`

Chunks the server has loaded.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| UpDownCounter | `{chunk}` | `vintagestory_world_chunk_count` |

#### `vintagestory.world.chunk.queue.length`

Chunks waiting to be loaded or generated.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| UpDownCounter | `{chunk}` | `vintagestory_world_chunk_queue_length` |

#### `vintagestory.world.chunk.generated`

Chunks the server has generated.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Counter | `{chunk}` | `vintagestory_world_chunk_generated_total` |

#### <code>vintagestory.world.chunk.<wbr>generation.passes</code>

Generation passes the server has completed on chunks, including chunks it has not finished generating.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Counter | `{pass}` | `vintagestory_world_chunk_generation_passes_total` |

| Attribute | Values |
| --- | --- |
| `vintagestory.worldgen.pass` | `terrain`, `terrain_features`, `vegetation`, `neighbour_sun_light_flood`, `pre_done` |

#### `vintagestory.world.chunk.loaded`

Chunks the server has brought into memory, read from the savegame or newly generated.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Counter | `{chunk}` | `vintagestory_world_chunk_loaded_total` |

#### `vintagestory.world.chunk.unloaded`

Chunks the server has removed from memory.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Counter | `{chunk}` | `vintagestory_world_chunk_unloaded_total` |

#### `vintagestory.world.entity.count`

Entities the server has loaded, players excluded.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| UpDownCounter | `{entity}` | `vintagestory_world_entity_count` |

| Attribute | Values |
| --- | --- |
| `vintagestory.domain` | Mod the entity comes from, `game` for the base game. |
| `vintagestory.entity.kind` | `creature`, `item`, `projectile`, `falling_block`, `other` |
| `vintagestory.entity.code` | Entity code, for example `game:chicken-hen`. Only with [`DetailedMonitoring.EntityCount`](../../guides/choosing-metrics/#detailed-monitoring). |

#### `vintagestory.world.entity.spawned`

Entities that were created or loaded with their chunk, players excluded.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Counter | `{entity}` | `vintagestory_world_entity_spawned_total` |

| Attribute | Values |
| --- | --- |
| `vintagestory.domain` | Mod the entity comes from, `game` for the base game. |
| `vintagestory.entity.kind` | `creature`, `item`, `projectile`, `falling_block`, `other` |
| `vintagestory.spawn.reason` | `created`, `loaded` |
| `vintagestory.entity.code` | Entity code, for example `game:chicken-hen`. Only with [`DetailedMonitoring.EntitySpawned`](../../guides/choosing-metrics/#detailed-monitoring). |

#### `vintagestory.world.entity.despawned`

Entities that died, were removed or were unloaded with their chunk, players excluded.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Counter | `{entity}` | `vintagestory_world_entity_despawned_total` |

| Attribute | Values |
| --- | --- |
| `vintagestory.domain` | Mod the entity comes from, `game` for the base game. |
| `vintagestory.entity.kind` | `creature`, `item`, `projectile`, `falling_block`, `other` |
| `vintagestory.despawn.reason` | `death`, `combusted`, `out_of_range`, `picked_up`, `unload`, `disconnect`, `expire`, `removed`, `unknown` |
| `vintagestory.entity.code` | Entity code, for example `game:chicken-hen`. Only with [`DetailedMonitoring.EntityDespawned`](../../guides/choosing-metrics/#detailed-monitoring). |

#### `vintagestory.world.block_entity.count`

Block entities in the chunks the server has loaded.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| UpDownCounter | `{block_entity}` | `vintagestory_world_block_entity_count` |

| Attribute | Values |
| --- | --- |
| `vintagestory.domain` | Mod the block comes from, `game` for the base game. |
| `vintagestory.block.code` | Block code, for example `game:microblock`. Only with [`DetailedMonitoring.BlockEntityCount`](../../guides/choosing-metrics/#detailed-monitoring). |

#### `vintagestory.world.block.changes`

Blocks that players have placed or broken.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Counter | `{change}` | `vintagestory_world_block_changes_total` |

| Attribute | Values |
| --- | --- |
| `vintagestory.block.action` | `place`, `break` |

#### `vintagestory.world.saves`

Times the server has saved the world.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Counter | `{save}` | `vintagestory_world_saves_total` |

#### `vintagestory.world.save.last.timestamp`

Time the server last saved the world, as Unix time. Not exported before the first save.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Gauge | `s` | `vintagestory_world_save_last_timestamp_seconds` |

#### `vintagestory.world.save.size`

Size of the savegame file on disk.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| UpDownCounter | `By` | `vintagestory_world_save_size_bytes` |

## Players

Source: `OhMyMetrics.Players`

#### `vintagestory.player.count`

Players connected to the server.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| UpDownCounter | `{player}` | `vintagestory_player_count` |

#### `vintagestory.player.limit`

Players the server is configured to allow at the same time.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| UpDownCounter | `{player}` | `vintagestory_player_limit` |

#### `vintagestory.player.joined`

Players that have joined the server and finished loading.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Counter | `{player}` | `vintagestory_player_joined_total` |

#### `vintagestory.player.deaths`

Times players have died, by the source of the damage that killed them.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Counter | `{death}` | `vintagestory_player_deaths_total` |

| Attribute | Values |
| --- | --- |
| `vintagestory.damage.source` | `block`, `player`, `fall`, `drown`, `revive`, `void`, `suicide`, `internal`, `entity`, `explosion`, `machine`, `weather`, `bleed`, `unknown` |

#### `vintagestory.player.ping`

Round-trip time of the server's last answered ping to each connected player.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Histogram | `s` | `vintagestory_player_ping_seconds` |

Buckets: 0.02, 0.04, 0.06, 0.08, 0.1, 0.15, 0.2, 0.3, 0.5, 0.75, 1, 2

## Network

Source: `OhMyMetrics.Network`

#### `vintagestory.network.io`

Bytes the server has sent to and received from clients.

| Type | Unit | Prometheus name |
| --- | --- | --- |
| Counter | `By` | `vintagestory_network_io_bytes_total` |

| Attribute | Values |
| --- | --- |
| `network.io.direction` | `transmit`, `receive` |
| `network.transport` | `tcp`, `udp` |

## .NET runtime

Source: `System.Runtime`

The .NET runtime that the server runs on publishes metrics about itself, and the default settings export them next to the 27 above. They cover garbage collection, memory, CPU time, the thread pool, the JIT compiler and lock contention. Their names start with `dotnet.`, or `dotnet_` in Prometheus.

| Metric | Description |
| --- | --- |
| `dotnet.process.memory.working_set` | Memory the server process uses. |
| `dotnet.process.cpu.time` | CPU time the server process has used. |
| `dotnet.gc.collections` | Garbage collections, by generation. |
| `dotnet.gc.pause.time` | Time the server was paused for garbage collection. |

These are four of them. Microsoft documents the full list under [.NET runtime metrics](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/built-in-metrics-runtime). To export only some of them, or none, see [Choosing what to export](../../guides/choosing-metrics/#export-part-of-a-source).

## Resource attributes

Every export also describes the server it comes from. OpenTelemetry backends show this as resource attributes. Prometheus gets it as labels of the `target_info` metric, and on every series if [`Prometheus.ResourceLabels`](../settings/#prometheus) is on.

| Attribute | Value |
| --- | --- |
| `service.name` | [`ServerInfo.Service`](../settings/#serverinfo), `vintagestory` by default. |
| `service.instance.id` | [`ServerInfo.Name`](../settings/#serverinfo), or a generated server ID if the name is empty. |
| `service.version` | Version of OhMyMetrics. |
| `vintagestory.version` | Version of the game. |
| `process.runtime.name` | `.NET` |
| `process.runtime.version` | Version of the .NET runtime. |
| `os.type` | `linux`, `windows` or `darwin` |
| `os.description` | Name and version of the operating system. |
| `telemetry.sdk.name` | `opentelemetry` |
| `telemetry.sdk.language` | `dotnet` |
| `telemetry.sdk.version` | Version of the OpenTelemetry SDK. |

Labels from [`ServerInfo.Labels`](../settings/#serverinfo) are added to these.
