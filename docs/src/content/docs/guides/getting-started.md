---
title: Getting started
description: Install OhMyMetrics on a Vintage Story server and look at the first metrics.
sidebar:
  order: 1
---

OhMyMetrics runs on Vintage Story servers of version 1.22.0 or newer. It is a server-side mod, so players don't need to install anything.

## Install the mod

1. Download `ohmymetrics_<version>.zip` from the [latest release](https://github.com/OhMyMods/OhMyMetricsVS/releases/latest).
2. Put the zip into the server's `Mods` folder, without unpacking it.
3. Start the server.

## Check that it works

With the default settings the mod serves its metrics at `http://localhost:10300/metrics`. Request them on the machine the server runs on:

```sh
curl http://localhost:10300/metrics
```

The answer is a long list in the Prometheus text format. It contains entries like these:

```text
# TYPE vintagestory_player_count gauge
# HELP vintagestory_player_count Players connected to the server
vintagestory_player_count{otel_scope_name="OhMyMetrics.Players"} 0
# TYPE vintagestory_world_chunk_count gauge
# HELP vintagestory_world_chunk_count Chunks the server has loaded
vintagestory_world_chunk_count{otel_scope_name="OhMyMetrics.World"} 32
```

If the request fails, look for messages from `ohmymetrics` in the server log. The mod reports there why it could not start, for example because port 10300 is already taken.

## Change the settings

On its first start the mod writes all settings with their defaults to `ModConfig/ohmymetrics.json` in the server's data folder. After editing the file, run `/ohmymetrics reload` to apply the change without a restart. In a container you can leave the file alone and use environment variables instead.

The [Configuration guide](../configuration/) covers both, and the [settings reference](../../reference/settings/) lists every setting.

## Next steps

- [Prometheus](../prometheus/): collect the metrics with a Prometheus server.
- [OpenTelemetry](../opentelemetry/): push the metrics to a collector or a hosted backend.
- [Choosing what to export](../choosing-metrics/): filter the metrics and break entity metrics down by type.
- [Metrics](../../reference/metrics/): what each metric means.
