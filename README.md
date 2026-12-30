# OhMyMetrics

[![Checks](https://github.com/OhMyMods/OhMyMetricsVS/actions/workflows/checks.yml/badge.svg?branch=main)](https://github.com/OhMyMods/OhMyMetricsVS/actions/workflows/checks.yml)
[![Latest release](https://img.shields.io/github/v/release/OhMyMods/OhMyMetricsVS?label=release)](https://github.com/OhMyMods/OhMyMetricsVS/releases/latest)
[![Vintage Story](https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fraw.githubusercontent.com%2FOhMyMods%2FOhMyMetricsVS%2Fmain%2FOhMyMetrics%2Fmodinfo.json&query=%24.dependencies.game&label=Vintage%20Story&suffix=%2B)](https://www.vintagestory.at/)
[![License](https://img.shields.io/github/license/OhMyMods/OhMyMetricsVS)](LICENSE)

OhMyMetrics is a server-side mod for [Vintage Story](https://www.vintagestory.at/). It collects metrics about the server, the world and your players, and works with most modern monitoring tools through Prometheus and OpenTelemetry. Mods can register their own metrics through built-in .NET APIs, without additional dependencies.

The full documentation is at [ohmymods.github.io/OhMyMetricsVS](https://ohmymods.github.io/OhMyMetricsVS/).

## Highlights

- **Works with industry standards:** Prometheus and OpenTelemetry over gRPC or HTTP. Any Prometheus-compatible scraper or OTLP backend should just work.
- **27 built-in metrics:** Ticks, chunks, entities, players, network and more. [See the list](#built-in-metrics).
- **Compatible with any mod:** Anything published through the standard .NET metrics API can be exported. Other mods don't need to depend on OhMyMetrics for that. [More for mod developers](#for-mod-developers).
- **Granular metric filtering:** Include and exclude patterns per source, down to a single metric.
- **Made for containers and automated setups:** Configure the mod through environment variables, keep secrets out of the settings file, and apply changes without restarting the server.
- **Follows the OpenTelemetry specification:** Names, units and attributes follow its conventions, and the standard `OTEL_*` variables are honoured.
- **Does one job:** No profiler, no dashboards, no feature creep. Profiling and dashboards may come later as separate companion mods.

## Why?

- Mods are usually configured by editing a JSON file. That makes automated provisioning a pain, and secrets such as the Authorization header for OpenTelemetry requests shouldn't sit in a file in plain text. OhMyMetrics can be configured through environment variables, and the settings file supports interpolation with defaults, similar to Bash.

- OpenTelemetry-compatible backends expect metrics to follow certain conventions. Not respecting the spec makes some visualisations harder to create, because you end up fighting the tool. OhMyMetrics sticks to the OpenTelemetry specification and its naming conventions.

- Mods had no common way to publish metrics of their own. .NET already has a standard API for this, so OhMyMetrics builds on it: a mod records its metrics with .NET's own classes, and the server's settings decide whether they are exported.

## Quick start

OhMyMetrics supports Vintage Story servers on version 1.22.0 or newer.

1. Download `ohmymetrics_<version>.zip` from the [latest release](https://github.com/OhMyMods/OhMyMetricsVS/releases/latest).
2. Put the zip into the server's `Mods` folder, without unpacking it.
3. Start the server. The metrics are at `http://localhost:10300/metrics`.

Then point Prometheus at it:

```yaml
scrape_configs:
  - job_name: vintagestory
    static_configs:
      - targets: ["localhost:10300"]
```

We don't support TLS or authentication for the Prometheus endpoint yet, so it only listens on `localhost` by default. To scrape from another machine, set `Prometheus.Host` to the hostname or IPv4 address your Prometheus uses to reach the server, and keep the port on a private network or behind a reverse proxy.

The [Prometheus guide](https://ohmymods.github.io/OhMyMetricsVS/guides/prometheus/) has more on scraping over the network and example queries. To push the metrics to a collector or a hosted backend instead, see the [OpenTelemetry guide](https://ohmymods.github.io/OhMyMetricsVS/guides/opentelemetry/).

## Configuration

On its first start the mod writes all settings with their defaults to `ModConfig/ohmymetrics.json`. After a change, `/ohmymetrics reload` applies it without a restart.

In a container you can leave the file alone and configure the mod from the environment:

```sh
OHMYMETRICS_SERVERINFO_NAME=survival-eu-1
OHMYMETRICS_OPENTELEMETRY_ENABLED=true
OHMYMETRICS_OPENTELEMETRY_ENDPOINT=http://collector:4317
OTEL_RESOURCE_ATTRIBUTES=region=eu,customer=acme
```

Each single-value setting has a variable named `OHMYMETRICS_<SECTION>_<SETTING>`, which takes precedence over the file. The standard OpenTelemetry variables, such as `OTEL_EXPORTER_OTLP_HEADERS` and `OTEL_RESOURCE_ATTRIBUTES`, work out of the box.

Labels and headers can be set in the file or through those `OTEL_*` variables. The metric filters are set in the file only. Any value in the settings file can refer to an environment variable with `${VAR}` or `${VAR:-default}`:

```json
"OpenTelemetry": {
  "Enabled": true,
  "Endpoint": "http://collector:4317",
  "Headers": { "Authorization": "Bearer ${OTLP_TOKEN}" }
}
```

The filters decide which metrics are exported. Each entry names a source pattern and can narrow it down with include and exclude patterns:

```json
"Metrics": [
  { "Namespace": "OhMyMetrics*", "Exclude": ["vintagestory.world.chunk.*"] },
  { "Namespace": "System.Runtime" },
  { "Namespace": "SomeOtherMod" }
]
```

The [Configuration guide](https://ohmymods.github.io/OhMyMetricsVS/guides/configuration/) has more on the settings file and the variables, and [Choosing what to export](https://ohmymods.github.io/OhMyMetricsVS/guides/choosing-metrics/) explains how the filters are matched. The [settings reference](https://ohmymods.github.io/OhMyMetricsVS/reference/settings/) describes every setting and lists all [environment variables](https://ohmymods.github.io/OhMyMetricsVS/reference/settings/#environment-variables).

## For mod developers

Your mod can publish metrics without depending on OhMyMetrics, and it doesn't need to check whether OhMyMetrics is installed. Use the classes in `System.Diagnostics.Metrics`, which are part of .NET:

```csharp
using System.Diagnostics.Metrics;

private static readonly Meter Meter = new("MyMod");

private static readonly Counter<long> Trades = Meter.CreateCounter<long>(
    "mymod.trades",
    unit: "{trade}",
    description: "Trades completed with traders"
);

Trades.Add(1);
```

Server owners who want these metrics add the name of your meter to their settings:

```json
{ "Namespace": "MyMod" }
```

The guide [Adding metrics to your mod](https://ohmymods.github.io/OhMyMetricsVS/guides/mod-metrics/) covers how to choose the instrument type, what to watch out for with observable instruments, and the naming conventions.

## Built-in metrics

Names are shown as OpenTelemetry sees them. For Prometheus, dots become underscores and units are added, as in `vintagestory_server_tick_duration_seconds`. The [metric reference](https://ohmymods.github.io/OhMyMetricsVS/reference/metrics/) describes each metric with its type, unit, attributes and Prometheus name.

<details>
<summary>All 27 metrics</summary>

**Server**

- `vintagestory.server.tick.duration`
- `vintagestory.server.tick.budget`
- `vintagestory.server.uptime`
- `vintagestory.server.suspend.duration`
- `vintagestory.server.log.entries`
- `vintagestory.server.memory.limit`
- `vintagestory.server.error.limit`

**World**

- `vintagestory.world.chunk.count`
- `vintagestory.world.chunk.queue.length`
- `vintagestory.world.chunk.generated`
- `vintagestory.world.chunk.generation.passes`
- `vintagestory.world.chunk.loaded`
- `vintagestory.world.chunk.unloaded`
- `vintagestory.world.entity.count`
- `vintagestory.world.entity.spawned`
- `vintagestory.world.entity.despawned`
- `vintagestory.world.block_entity.count`
- `vintagestory.world.block.changes`
- `vintagestory.world.saves`
- `vintagestory.world.save.last.timestamp`
- `vintagestory.world.save.size`

**Players**

- `vintagestory.player.count`
- `vintagestory.player.limit`
- `vintagestory.player.joined`
- `vintagestory.player.deaths`
- `vintagestory.player.ping`

**Network**

- `vintagestory.network.io`

</details>

The entity and block entity metrics can also be broken down by entity and block type. This is off by default because it adds many time series, and is switched on under [`DetailedMonitoring`](https://ohmymods.github.io/OhMyMetricsVS/guides/choosing-metrics/#detailed-monitoring).

No metric contains player names, player IDs or IP addresses.

## Project status

OhMyMetrics is at version 0.x. It works, and every change is tested on real dedicated servers, against the oldest supported and the newest stable game version. What may still change are the names of settings and metrics. Such a change raises the minor version (0.1 to 0.2) and is called out in the [release notes](https://github.com/OhMyMods/OhMyMetricsVS/releases).

The mod is developed on macOS and tested on Linux. It has not been tried on a Windows server yet.

If something is missing or awkward, now is the cheapest time to change it: [open an issue](https://github.com/OhMyMods/OhMyMetricsVS/issues/new/choose).

## Documentation

The documentation lives at [ohmymods.github.io/OhMyMetricsVS](https://ohmymods.github.io/OhMyMetricsVS/):

- [Getting started](https://ohmymods.github.io/OhMyMetricsVS/guides/getting-started/): install the mod and look at the first metrics.
- [Configuration](https://ohmymods.github.io/OhMyMetricsVS/guides/configuration/): the settings file, environment variables and how they work together.
- [Prometheus](https://ohmymods.github.io/OhMyMetricsVS/guides/prometheus/): scrape the server, on the same machine or over the network.
- [OpenTelemetry](https://ohmymods.github.io/OhMyMetricsVS/guides/opentelemetry/): push the metrics to a collector or a hosted backend.
- [Choosing what to export](https://ohmymods.github.io/OhMyMetricsVS/guides/choosing-metrics/): filter the metrics and break entity metrics down by type.
- [Adding metrics to your mod](https://ohmymods.github.io/OhMyMetricsVS/guides/mod-metrics/): for mod developers who want to publish metrics of their own.
- [Settings](https://ohmymods.github.io/OhMyMetricsVS/reference/settings/): every setting with its default and its environment variables.
- [Metrics](https://ohmymods.github.io/OhMyMetricsVS/reference/metrics/): the 27 built-in metrics with their type, unit and attributes.

Questions are welcome in the [discussions](https://github.com/OhMyMods/OhMyMetricsVS/discussions).

## Contributing

Bug reports, ideas and pull requests are welcome. See [CONTRIBUTING.md](CONTRIBUTING.md).

## License

Released under the [MIT License](LICENSE). The libraries built into the mod keep their own licenses, listed in `THIRD-PARTY-NOTICES.txt` inside the zip.

The OhMyMetrics name and logo are not covered by the MIT License. If you publish a fork, please give it its own name and logo.

OhMyMetrics is a community project and is not affiliated with Anego Studios.
