---
title: Prometheus
description: Scrape OhMyMetrics with Prometheus, on the same machine or over the network.
sidebar:
  order: 3
---

The Prometheus exporter is on by default. As soon as the mod is installed, the metrics are available at `http://localhost:10300/metrics`.

## Scrape the server

Add the server to the scrape configuration of your Prometheus:

```yaml title="prometheus.yml"
scrape_configs:
  - job_name: vintagestory
    static_configs:
      - targets: ["localhost:10300"]
```

## Scrape from another machine

By default the endpoint only answers on `localhost`. To reach it from another machine, set [`Prometheus.Host`](../../reference/settings/#prometheus) to the hostname or IPv4 address your Prometheus uses for the server, or to `0.0.0.0` to accept requests on every IPv4 address:

```json
"Prometheus": {
  "Host": "0.0.0.0"
}
```

In a container, set `OHMYMETRICS_PROMETHEUS_HOST=0.0.0.0` and publish port 10300 to the network your Prometheus is on.

:::caution[The endpoint has no TLS and no authentication]
Anyone who can reach the port can read the metrics. Keep it on a private network, or put a reverse proxy in front of it that adds TLS and authentication.
:::

If a reverse proxy serves several things under one hostname, [`Prometheus.Path`](../../reference/settings/#prometheus) moves the endpoint, for example to `/vintagestory/metrics`.

## Tell your servers apart

Prometheus gives every series the `job` and `instance` labels from its scrape configuration, which is often enough.

For a name of your own, set [`ServerInfo.Name`](../../reference/settings/#serverinfo). The mod exports it as `service_instance_id`, together with the other [resource attributes](../../reference/metrics/#resource-attributes), on a metric called `target_info`. A join brings the name onto any other metric:

```promql
vintagestory_player_count
  * on (job, instance) group_left (service_instance_id)
  target_info
```

If you would rather not write joins, turn on [`Prometheus.ResourceLabels`](../../reference/settings/#prometheus). Every series then carries all of these labels itself.

## Metric names

Prometheus names differ from the OpenTelemetry names the mod uses: dots become underscores, the unit is appended and counters end in `_total`. The [metric reference](../../reference/metrics/) lists the Prometheus name of every metric.

## Example queries

Players online:

```promql
vintagestory_player_count
```

Tick duration that 95% of the ticks stay under, over the last five minutes:

```promql
histogram_quantile(
  0.95,
  sum by (le) (
    rate(vintagestory_server_tick_duration_seconds_bucket[5m])
  )
)
```

Entities by kind:

```promql
sum by (vintagestory_entity_kind) (vintagestory_world_entity_count)
```

Errors logged per minute:

```promql
sum(rate(
  vintagestory_server_log_entries_total{
    vintagestory_log_level="error"
  }[5m]
)) * 60
```

Seconds since the last save:

```promql
time() - vintagestory_world_save_last_timestamp_seconds
```

Network traffic in bytes per second, by direction:

```promql
sum by (network_io_direction) (
  rate(vintagestory_network_io_bytes_total[5m])
)
```
