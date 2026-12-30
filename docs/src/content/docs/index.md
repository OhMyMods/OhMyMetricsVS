---
title: OhMyMetrics
description: Documentation for OhMyMetrics, a server-side metrics mod for Vintage Story.
---

OhMyMetrics is a server-side mod for [Vintage Story](https://www.vintagestory.at/). It collects metrics about the server, the world and your players, and exports them through Prometheus and OpenTelemetry.

Guides:

- [Getting started](guides/getting-started/): install the mod and look at the first metrics.
- [Configuration](guides/configuration/): the settings file, environment variables and how they work together.
- [Prometheus](guides/prometheus/): scrape the server, on the same machine or over the network.
- [OpenTelemetry](guides/opentelemetry/): push the metrics to a collector or a hosted backend.
- [Choosing what to export](guides/choosing-metrics/): filter the metrics and break entity metrics down by type.
- [Adding metrics to your mod](guides/mod-metrics/): for mod developers who want to publish metrics of their own.

Reference:

- [Settings](reference/settings/): every setting with its default and its environment variables.
- [Metrics](reference/metrics/): the 27 built-in metrics with their type, unit and attributes.

Questions are welcome in the [discussions](https://github.com/OhMyMods/OhMyMetricsVS/discussions). Bug reports and ideas go to the [issue tracker](https://github.com/OhMyMods/OhMyMetricsVS/issues/new/choose).
