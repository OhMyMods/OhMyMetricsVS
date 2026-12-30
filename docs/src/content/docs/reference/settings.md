---
title: Settings
description: Every OhMyMetrics setting with its default, its environment variable and what it does.
tableOfContents:
  maxHeadingLevel: 4
---

OhMyMetrics can be configured through a settings file, environment variables, or both.

## Configuration sources

A setting can get its value from four places (later sources have higher precedence):

1. The mod defaults.
2. The settings file.
3. An `OHMYMETRICS_*` environment variable.
4. A standard OpenTelemetry `OTEL_*` variable, for the settings that have one.

### Settings file

OhMyMetrics keeps its settings in `ModConfig/ohmymetrics.json` inside the server's data folder. The mod writes this file with all defaults on its first start, so you never have to create it yourself. A setting removed from the file falls back to its default.

<details>
<summary>Default settings</summary>

```json title="ModConfig/ohmymetrics.json"
{
  "ServerInfo": {
    "Service": "vintagestory",
    "Name": "",
    "Labels": {}
  },
  "Prometheus": {
    "Enabled": true,
    "Host": "localhost",
    "Port": 10300,
    "Path": "/metrics",
    "Utf8Names": false,
    "UnitSuffixes": true,
    "ResourceLabels": false
  },
  "OpenTelemetry": {
    "Enabled": false,
    "Protocol": "Grpc",
    "Headers": {},
    "Timeout": 10,
    "Compression": "None",
    "Temporality": "Cumulative",
    "ExportInterval": 60
  },
  "Metrics": [
    {
      "Namespace": "OhMyMetrics*",
      "Include": [
        "*"
      ],
      "Exclude": []
    },
    {
      "Namespace": "System.Runtime",
      "Include": [
        "*"
      ],
      "Exclude": []
    },
    {
      "Namespace": "System.Net.Http",
      "Include": [],
      "Exclude": [
        "*"
      ]
    },
    {
      "Namespace": "System.Net.NameResolution",
      "Include": [],
      "Exclude": [
        "*"
      ]
    }
  ],
  "DetailedMonitoring": {
    "EntityCount": false,
    "EntitySpawned": false,
    "EntityDespawned": false,
    "BlockEntityCount": false
  },
  "LogLevel": "Warning"
}
```

</details>

To apply a change without restarting the server, run `/ohmymetrics reload` from the server console, or in the game chat as a player with the `controlserver` privilege.

The mod checks the whole file before using it and writes every problem it finds to the server log:

```text
[Prometheus.Host]: Not a valid hostname or IPv4 address - '::1'
[Prometheus.Port]: Must be between 1 and 65535, got 70000
```

A setting name the mod doesn't know counts as a problem too, so a typo can't quietly leave a default in place:

```text
Could not load mod settings: Could not find member 'Hots' on object of type 'PrometheusSettings'. Path 'Prometheus.Hots'.
```

If this happens on a reload, the mod keeps exporting with the settings it had before. If it happens when the server starts, nothing is exported until you fix the file and run the reload command.

#### References to environment variables

Any text value in the file can refer to an environment variable with `${VAR}`, or with `${VAR:-default}` to use a default when the variable is unset or empty. This keeps secrets out of the file:

```json
"OpenTelemetry": {
  "Enabled": true,
  "Endpoint": "http://collector:${OTLP_PORT:-4317}",
  "Headers": { "Authorization": "Bearer ${OTLP_TOKEN}" }
}
```

A reference to a variable that isn't set and has no default is an error, and the settings are not loaded:

```text
Could not load mod settings: Environment variable 'OTLP_TOKEN' is not set
```

For a number or a switch, put the reference in quotes, as in `"Port": "${METRICS_PORT:-10300}"`. Text of the form `${NAME}` is always read as a reference, so a value cannot contain it literally.

:::caution[References work in values only]
A reference in the name of a setting, label or header is not replaced. Here the header keeps the literal name `${AUTH_HEADER}`, while its value is replaced as usual:

```json del="${AUTH_HEADER}"
"Headers": { "${AUTH_HEADER}": "Bearer ${OTLP_TOKEN}" }
```
:::

### Environment variables

Most settings have a corresponding variable named `OHMYMETRICS_<SECTION>_<SETTING>` in upper case, which takes precedence over the settings file.

```sh
OHMYMETRICS_SERVERINFO_NAME=survival-eu-1
OHMYMETRICS_OPENTELEMETRY_ENABLED=true
OHMYMETRICS_OPENTELEMETRY_ENDPOINT=http://collector:4317
```

The mod also honours the standard `OTEL_*` variables of the OpenTelemetry specification, for the settings that have one. An `OTEL_*` variable takes precedence over the settings file and the matching `OHMYMETRICS_*` variable.

```sh
OTEL_SERVICE_NAME=vintagestory
OTEL_EXPORTER_OTLP_ENDPOINT=http://collector:4317
OTEL_RESOURCE_ATTRIBUTES=region=eu,customer=acme
```

Environment variables belong to the server process, so changing them requires a server restart. The reload command only picks up changes to the file.

| Setting | Environment variables |
| --- | --- |
| [<code>ServerInfo.<wbr>Service</code>](#serverinfo) | `OHMYMETRICS_SERVERINFO_SERVICE`<br>`OTEL_SERVICE_NAME` |
| [<code>ServerInfo.<wbr>Name</code>](#serverinfo) | `OHMYMETRICS_SERVERINFO_NAME` |
| [<code>ServerInfo.<wbr>Labels</code>](#serverinfo) | `OTEL_RESOURCE_ATTRIBUTES` |
| [<code>Prometheus.<wbr>Enabled</code>](#prometheus) | `OHMYMETRICS_PROMETHEUS_ENABLED` |
| [<code>Prometheus.<wbr>Host</code>](#prometheus) | `OHMYMETRICS_PROMETHEUS_HOST`<br>`OTEL_EXPORTER_PROMETHEUS_HOST` |
| [<code>Prometheus.<wbr>Port</code>](#prometheus) | `OHMYMETRICS_PROMETHEUS_PORT`<br>`OTEL_EXPORTER_PROMETHEUS_PORT` |
| [<code>Prometheus.<wbr>Path</code>](#prometheus) | `OHMYMETRICS_PROMETHEUS_PATH` |
| [<code>Prometheus.<wbr>Utf8Names</code>](#prometheus) | `OHMYMETRICS_PROMETHEUS_UTF8NAMES` |
| [<code>Prometheus.<wbr>UnitSuffixes</code>](#prometheus) | `OHMYMETRICS_PROMETHEUS_UNITSUFFIXES` |
| [<code>Prometheus.<wbr>ResourceLabels</code>](#prometheus) | `OHMYMETRICS_PROMETHEUS_RESOURCELABELS` |
| [<code>OpenTelemetry.<wbr>Enabled</code>](#opentelemetry) | `OHMYMETRICS_OPENTELEMETRY_ENABLED` |
| [<code>OpenTelemetry.<wbr>Protocol</code>](#opentelemetry) | `OHMYMETRICS_OPENTELEMETRY_PROTOCOL`<br>`OTEL_EXPORTER_OTLP_PROTOCOL` |
| [<code>OpenTelemetry.<wbr>Endpoint</code>](#opentelemetry) | `OHMYMETRICS_OPENTELEMETRY_ENDPOINT`<br>`OTEL_EXPORTER_OTLP_ENDPOINT` |
| [<code>OpenTelemetry.<wbr>Headers</code>](#opentelemetry) | `OTEL_EXPORTER_OTLP_HEADERS` |
| [<code>OpenTelemetry.<wbr>Timeout</code>](#opentelemetry) | `OHMYMETRICS_OPENTELEMETRY_TIMEOUT`<br>`OTEL_EXPORTER_OTLP_TIMEOUT` |
| [<code>OpenTelemetry.<wbr>Compression</code>](#opentelemetry) | `OHMYMETRICS_OPENTELEMETRY_COMPRESSION`<br>`OTEL_EXPORTER_OTLP_COMPRESSION` |
| [<code>OpenTelemetry.<wbr>Temporality</code>](#opentelemetry) | `OHMYMETRICS_OPENTELEMETRY_TEMPORALITY`<br>`OTEL_EXPORTER_OTLP_METRICS_TEMPORALITY_PREFERENCE` |
| [<code>OpenTelemetry.<wbr>ExportInterval</code>](#opentelemetry) | `OHMYMETRICS_OPENTELEMETRY_EXPORTINTERVAL`<br>`OTEL_METRIC_EXPORT_INTERVAL` |
| [`Metrics`](#metrics) | None |
| [<code>DetailedMonitoring.<wbr>EntityCount</code>](#detailedmonitoring) | `OHMYMETRICS_DETAILEDMONITORING_ENTITYCOUNT` |
| [<code>DetailedMonitoring.<wbr>EntitySpawned</code>](#detailedmonitoring) | `OHMYMETRICS_DETAILEDMONITORING_ENTITYSPAWNED` |
| [<code>DetailedMonitoring.<wbr>EntityDespawned</code>](#detailedmonitoring) | `OHMYMETRICS_DETAILEDMONITORING_ENTITYDESPAWNED` |
| [<code>DetailedMonitoring.<wbr>BlockEntityCount</code>](#detailedmonitoring) | `OHMYMETRICS_DETAILEDMONITORING_BLOCKENTITYCOUNT` |
| [`LogLevel`](#loglevel) | `OHMYMETRICS_LOGLEVEL` |

The metrics-specific variants of the exporter variables, such as `OTEL_EXPORTER_OTLP_METRICS_ENDPOINT`, are not supported, because the OpenTelemetry library the mod is built on does not read them. Use the general ones from the table.

## ServerInfo

These settings describe the server in everything the mod exports. OpenTelemetry backends show them as resource attributes, and Prometheus gets them as labels of the `target_info` metric.

| Setting | Default | Description |
| --- | --- | --- |
| `Service` | `vintagestory` | Exported as `service.name`. Required, at most 128 characters. |
| `Name` | empty | Exported as `service.instance.id`, for example `survival-eu-1`. At most 128 characters. If empty, a random ID is created once and kept in `ModData/ohmymetrics/server-id.txt`. |
| `Labels` | `{}` | Custom attributes, each a name with a text value. `OTEL_RESOURCE_ATTRIBUTES` takes comma-separated `name=value` pairs, which are added to these labels and override a label with the same name. |

```json
"ServerInfo": {
  "Name": "survival-eu-1",
  "Labels": { "region": "eu", "customer": "acme" }
}
```

A label name starts with a letter or `_` and can contain letters, digits, `_`, `.`, `-` and `/`. Names and values can be up to 128 characters long.

Some names are taken and are rejected as labels:

- `instance`, `job`, `le` and `quantile`, which Prometheus uses itself
- the attributes the mod sets on its own: `service.name`, `service.instance.id`, `service.version`, `vintagestory.version`, `process.runtime.name`, `process.runtime.version`, `os.type` and `os.description`, also when written with underscores instead of dots
- anything that starts with `otel.`, `otel_`, `telemetry.sdk.`, `telemetry_sdk_` or `__`

## Prometheus

The Prometheus exporter serves the metrics over HTTP for a scraper to collect. It is on by default, at `http://localhost:10300/metrics`.

We don't support TLS or authentication for this endpoint yet, which is why it only listens on `localhost` by default. If your Prometheus runs on another machine, keep the port on a private network or put a reverse proxy in front of it.

| Setting | Default | Description |
| --- | --- | --- |
| `Enabled` | `true` | Enables the endpoint. |
| `Host` | `localhost` | Hostname or IPv4 address that Prometheus uses to reach the server. `0.0.0.0` accepts requests on every IPv4 address. IPv6 is not supported. |
| `Port` | `10300` | TCP port, 1 to 65535. |
| `Path` | `/metrics` | Endpoint path, for example `/vintagestory/metrics`. Letters, digits, `.`, `_` and `-`, no trailing slash. |
| `Utf8Names` | `false` | Keeps the dots in metric names for scrapers that request UTF-8 names, such as Prometheus 3. Other scrapers still get underscores. |
| `UnitSuffixes` | `true` | Appends the unit and `_total` to metric names, following Prometheus conventions. |
| `ResourceLabels` | `false` | Adds every [ServerInfo](#serverinfo) attribute to every series as a label. When off, they are only on `target_info`. |

Name of `vintagestory.server.tick.duration` under each combination:

| `Utf8Names` | `UnitSuffixes` | Name |
| --- | --- | --- |
| `false` | `true` | `vintagestory_server_tick_duration_seconds` |
| `false` | `false` | `vintagestory_server_tick_duration` |
| `true` | `true` | `vintagestory.server.tick.duration_seconds` |
| `true` | `false` | `vintagestory.server.tick.duration` |

If the endpoint cannot start, for example because the port is already taken, the mod logs the reason. The OpenTelemetry exporter is not affected by that.

## OpenTelemetry

The OpenTelemetry exporter pushes the metrics to a collector or backend over OTLP. It is off by default, and it can run at the same time as the Prometheus exporter.

| Setting | Default | Description |
| --- | --- | --- |
| `Enabled` | `false` | Enables the export. |
| `Protocol` | `Grpc` | `Grpc` or `HttpProtobuf`. `OTEL_EXPORTER_OTLP_PROTOCOL` takes `grpc` or `http/protobuf`. |
| `Endpoint` | not set | Collector URL, `http://` or `https://`. If not set: `http://localhost:4317` for gRPC, `http://localhost:4318/v1/metrics` for HTTP. Not in the default file. |
| `Headers` | `{}` | Headers sent with every export, for example for authentication. `OTEL_EXPORTER_OTLP_HEADERS` takes comma-separated `name=value` pairs and replaces all headers from the file. |
| `Timeout` | `10` | Export timeout in seconds, 1 to 3600. `OTEL_EXPORTER_OTLP_TIMEOUT` is in milliseconds. |
| `Compression` | `None` | `None` or `Gzip`. `OTEL_EXPORTER_OTLP_COMPRESSION` takes `none` or `gzip`. |
| `Temporality` | `Cumulative` | `Cumulative` (running totals) or `Delta` (change since the last export). <code>OTEL_EXPORTER_OTLP_METRICS_<wbr>TEMPORALITY_PREFERENCE</code> takes `cumulative` or `delta`. |
| `ExportInterval` | `60` | Seconds between exports, 1 to 3600. `OTEL_METRIC_EXPORT_INTERVAL` is in milliseconds. |

With `HttpProtobuf`, an endpoint without a path gets `/v1/metrics` added, so `http://collector:4318` becomes `http://collector:4318/v1/metrics`. An endpoint that already has a path is used exactly as written. If your backend has a prefix of its own, give the complete URL, for example `https://otlp.example.com/otlp/v1/metrics`.

Most backends expect cumulative counters, so switch `Temporality` to `Delta` only if yours asks for it.

## Metrics

`Metrics` is a list of filters that decides what gets exported. Every metric comes from a named source, which .NET calls a meter. The built-in metrics come from `OhMyMetrics.Server`, `OhMyMetrics.World`, `OhMyMetrics.Players` and `OhMyMetrics.Network`, the .NET runtime publishes its own under `System.Runtime`, and other mods choose their own names. Each filter picks sources by name and can narrow them down to single metrics.

| Setting | Default | Description |
| --- | --- | --- |
| `Namespace` | required | Source name. |
| `Include` | `["*"]` | Metrics to export. |
| `Exclude` | `[]` | Metrics to hold back. Takes precedence over `Include`. |

All three take names in which `*` stands for any number of characters. Names are case-sensitive and can contain letters, digits, `_`, `.` and `-`.

Default:

```json
"Metrics": [
  { "Namespace": "OhMyMetrics*", "Include": ["*"], "Exclude": [] },
  { "Namespace": "System.Runtime", "Include": ["*"], "Exclude": [] },
  { "Namespace": "System.Net.Http", "Include": [], "Exclude": ["*"] },
  { "Namespace": "System.Net.NameResolution", "Include": [], "Exclude": ["*"] }
]
```

It exports everything the mod and the .NET runtime measure. The last two entries export nothing. They are there to keep the mod quiet about .NET's networking metrics, as explained below.

A source that no filter matches is not exported. For each of its metrics the mod logs a warning, so you notice what a newly installed mod has to offer:

```text
Metric 'mymod.trades' in namespace 'MyMod' is not exported (Trades completed with traders). Add the namespace to the Metrics setting to export it.
```

If you want neither the metrics nor the warnings, add a filter for the source that excludes everything, the way the default does for the two `System.Net` sources.

A `Metrics` list in the file replaces the default list as a whole, so keep the `OhMyMetrics*` entry if you still want the built-in metrics.

When several filters match a source, only the most specific one applies. An exact name takes precedence over a pattern, and of two patterns the one with more characters besides `*` is used. The same `Namespace` must not appear twice.

```json
"Metrics": [
  { "Namespace": "OhMyMetrics*" },
  { "Namespace": "OhMyMetrics.World", "Include": ["vintagestory.world.entity.*"] },
  { "Namespace": "System.Runtime", "Include": ["dotnet.gc.*"] },
  { "Namespace": "MyMod" },
  { "Namespace": "System.Net.Http", "Exclude": ["*"] },
  { "Namespace": "System.Net.NameResolution", "Exclude": ["*"] }
]
```

In this example `OhMyMetrics.World` matches the first two filters. The second one names it exactly, so it applies alone and only the entity metrics of that source are exported. `OhMyMetrics.Server`, `OhMyMetrics.Players` and `OhMyMetrics.Network` match only `OhMyMetrics*` and are exported in full.

## DetailedMonitoring

The entity and block entity metrics are summed by default. `vintagestory.world.entity.count`, for example, reports one number per mod and kind of entity, such as all creatures of the base game, and not one per animal. Detailed monitoring breaks such a metric down by the code of the entity or block, so that every type gets a time series of its own.

| Setting | Default | Description |
| --- | --- | --- |
| `EntityCount` | `false` | Adds `vintagestory.entity.code` to `vintagestory.world.entity.count`. |
| `EntitySpawned` | `false` | Adds `vintagestory.entity.code` to `vintagestory.world.entity.spawned`. |
| `EntityDespawned` | `false` | Adds `vintagestory.entity.code` to `vintagestory.world.entity.despawned`. |
| `BlockEntityCount` | `false` | Adds `vintagestory.block.code` to `vintagestory.world.block_entity.count`. |

For example, here's `vintagestory.world.entity.count` in a small test world, comparing the metric attributes with detail on/off:

| <code>DetailedMonitoring.<wbr>EntityCount</code> | Domain | Kind | Code | Value |
| --- | --- | --- | --- | --- |
| `false` | `game` | `creature` | | 10 |
| `true` | `game` | `creature` | `game:chicken-baby` | 1 |
| `true` | `game` | `creature` | `game:chicken-hen` | 8 |
| `true` | `game` | `creature` | `game:hare-european-adult-male` | 1 |

:::caution[Detailed monitoring adds time series]
Turning on detailed monitoring increases the number of time series the mod exports. If you host your monitoring tool yourself, the extra series take up more disk space. Hosted backends such as Datadog or New Relic usually bill by the number of series or the amount of data they receive, so detailed monitoring might increase your costs.
:::

## LogLevel

Controls how much the mod writes to the server log.

| Setting | Default | Description |
| --- | --- | --- |
| `LogLevel` | `Warning` | Minimum level of the messages that are logged: `Info`, `Warning` or `Error`. |
