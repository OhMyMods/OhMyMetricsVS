---
title: Settings
description: Every OhMyMetrics setting with its default, its environment variables and what it does.
---

Every setting in `ModConfig/ohmymetrics.json`, with its default and its environment variables. The [Configuration guide](../../guides/configuration/) explains how the file and the variables work.

## ServerInfo

These settings describe the server in everything the mod exports. OpenTelemetry backends show them as resource attributes, and Prometheus gets them as labels of the `target_info` metric.

| Setting | Default | Description |
| --- | --- | --- |
| `Service` | `vintagestory` | Exported as `service.name`. Required, at most 128 characters. |
| `Name` | empty | Exported as `service.instance.id`, for example `survival-eu-1`. At most 128 characters. If empty, a random ID is created once and kept in `ModData/ohmymetrics/server-id.txt`. |
| `Labels` | `{}` | Custom attributes, each a name with a text value. `OTEL_RESOURCE_ATTRIBUTES` takes comma-separated `name=value` pairs, which are added to these labels and override a label with the same name. |

A label name starts with a letter or `_` and can contain letters, digits, `_`, `.`, `-` and `/`. Names and values can be up to 128 characters long.

Some names are taken and are rejected as labels:

- `instance`, `job`, `le` and `quantile`, which Prometheus uses itself
- the attributes the mod sets on its own: `service.name`, `service.instance.id`, `service.version`, `vintagestory.version`, `process.runtime.name`, `process.runtime.version`, `os.type` and `os.description`, also when written with underscores instead of dots
- anything that starts with `otel.`, `otel_`, `telemetry.sdk.`, `telemetry_sdk_` or `__`

## Prometheus

The Prometheus exporter serves the metrics over HTTP for a scraper to collect. It is on by default, at `http://localhost:10300/metrics`. See the [Prometheus guide](../../guides/prometheus/).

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

## OpenTelemetry

The OpenTelemetry exporter pushes the metrics to a collector or backend over OTLP. It is off by default, and it can run at the same time as the Prometheus exporter. See the [OpenTelemetry guide](../../guides/opentelemetry/).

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

With `HttpProtobuf`, an endpoint without a path gets `/v1/metrics` added. An endpoint that already has a path is used exactly as written.

## Metrics

A list of filters that decides which metrics are exported. See [Choosing what to export](../../guides/choosing-metrics/) for how they work, with examples.

| Setting | Default | Description |
| --- | --- | --- |
| `Namespace` | required | Name of the source, which .NET calls a meter, for example `OhMyMetrics.World`. |
| `Include` | `["*"]` | Metrics to export. |
| `Exclude` | `[]` | Metrics to hold back. Takes precedence over `Include`. |

All three take names in which `*` stands for any number of characters. Names are case-sensitive and can contain letters, digits, `_`, `.` and `-`.

- A `Metrics` list in the file replaces the default list as a whole.
- A source that no filter matches is not exported, and the mod logs a warning for each of its metrics.
- When several filters match a source, only the most specific one applies. An exact name takes precedence over a pattern, and of two patterns the one with more characters besides `*` is used.
- The same `Namespace` must not appear twice.

The [default list](#default-settings) exports everything from `OhMyMetrics*` and `System.Runtime`, and nothing from `System.Net.Http` and `System.Net.NameResolution`.

## DetailedMonitoring

Breaks the entity and block entity metrics down by the code of the entity or block. Every type then gets a time series of its own. See [Detailed monitoring](../../guides/choosing-metrics/#detailed-monitoring) for an example and what it costs.

| Setting | Default | Description |
| --- | --- | --- |
| `EntityCount` | `false` | Adds `vintagestory.entity.code` to `vintagestory.world.entity.count`. |
| `EntitySpawned` | `false` | Adds `vintagestory.entity.code` to `vintagestory.world.entity.spawned`. |
| `EntityDespawned` | `false` | Adds `vintagestory.entity.code` to `vintagestory.world.entity.despawned`. |
| `BlockEntityCount` | `false` | Adds `vintagestory.block.code` to `vintagestory.world.block_entity.count`. |

## LogLevel

Controls how much the mod writes to the server log.

| Setting | Default | Description |
| --- | --- | --- |
| `LogLevel` | `Warning` | Minimum level of the messages that are logged: `Info`, `Warning` or `Error`. |

## Environment variables

Most settings have a variable named `OHMYMETRICS_<SECTION>_<SETTING>`, and some have a standard OpenTelemetry `OTEL_*` variable as well. An `OHMYMETRICS_*` variable takes precedence over the settings file, and an `OTEL_*` variable over both. Variables are read when the server starts.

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

## Default settings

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
