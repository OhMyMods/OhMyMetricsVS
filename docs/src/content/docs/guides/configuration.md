---
title: Configuration
description: Configure OhMyMetrics through its settings file, environment variables, or both.
sidebar:
  order: 2
---

OhMyMetrics can be configured through a settings file, environment variables, or both. This guide explains how the two work together. For the individual settings, see the [settings reference](../../reference/settings/).

## Configuration sources

A setting can get its value from four places (later sources have higher precedence):

1. The mod defaults.
2. The settings file.
3. An `OHMYMETRICS_*` environment variable.
4. A standard OpenTelemetry `OTEL_*` variable, for the settings that have one.

## Settings file

OhMyMetrics keeps its settings in `ModConfig/ohmymetrics.json` inside the server's data folder. The mod writes this file with [all defaults](../../reference/settings/#default-settings) on its first start, so you never have to create it yourself. A setting removed from the file falls back to its default.

To give the server a name and two labels, for example, change the `ServerInfo` section:

```json
"ServerInfo": {
  "Name": "survival-eu-1",
  "Labels": { "region": "eu", "customer": "acme" }
}
```

### Apply a change

To apply a change without restarting the server, run `/ohmymetrics reload` from the server console, or in the game chat as a player with the `controlserver` privilege.

### Mistakes in the file

The mod checks the whole file before using it and writes every problem it finds to the server log:

```text
[Prometheus.Host]: Not a valid hostname or IPv4 address - '::1'
[Prometheus.Port]: Must be between 1 and 65535, got 70000
```

A setting name the mod doesn't know counts as a problem too, so a typo can't quietly leave a default in place:

```text wrap
Could not load mod settings: Could not find member 'Hots' on object of type 'PrometheusSettings'. Path 'Prometheus.Hots'.
```

If this happens on a reload, the mod keeps exporting with the settings it had before. If it happens when the server starts, nothing is exported until you fix the file and run the reload command.

### References to environment variables

Any text value in the file can refer to an environment variable with `${VAR}`, or with `${VAR:-default}` to use a default when the variable is unset or empty. This keeps secrets out of the file:

```json
"OpenTelemetry": {
  "Enabled": true,
  "Endpoint": "http://collector:${OTLP_PORT:-4317}",
  "Headers": { "Authorization": "Bearer ${OTLP_TOKEN}" }
}
```

A reference to a variable that isn't set and has no default is an error, and the settings are not loaded:

```text wrap
Could not load mod settings: Environment variable 'OTLP_TOKEN' is not set
```

For a number or a switch, put the reference in quotes, as in `"Port": "${METRICS_PORT:-10300}"`. Text of the form `${NAME}` is always read as a reference, so a value cannot contain it literally.

:::caution[References work in values only]
A reference in the name of a setting, label or header is not replaced. Here the header keeps the literal name `${AUTH_HEADER}`, while its value is replaced as usual:

```json del="${AUTH_HEADER}"
"Headers": { "${AUTH_HEADER}": "Bearer ${OTLP_TOKEN}" }
```
:::

## Environment variables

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

The settings reference lists the [variables of every setting](../../reference/settings/#environment-variables). Labels and headers have no `OHMYMETRICS_*` variable. Set them in the file, or through `OTEL_RESOURCE_ATTRIBUTES` and `OTEL_EXPORTER_OTLP_HEADERS`. The metric filters can only be set in the file.

Environment variables belong to the server process, so changing them requires a server restart. The reload command only picks up changes to the file.
