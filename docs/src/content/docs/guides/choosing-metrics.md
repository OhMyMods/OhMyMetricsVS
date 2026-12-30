---
title: Choosing what to export
description: Pick the metrics OhMyMetrics exports with filters, and break the entity metrics down by type.
sidebar:
  order: 5
---

With the default settings the mod exports its [built-in metrics](../../reference/metrics/) and those of the [.NET runtime](../../reference/metrics/#net-runtime). Two settings change that: [`Metrics`](../../reference/settings/#metrics) decides which metrics are exported, and [`DetailedMonitoring`](../../reference/settings/#detailedmonitoring) breaks some of them down further.

## Sources and filters

Every metric comes from a named source, which .NET calls a meter. The built-in metrics come from `OhMyMetrics.Server`, `OhMyMetrics.World`, `OhMyMetrics.Players` and `OhMyMetrics.Network`, the .NET runtime publishes its own under `System.Runtime`, and other mods choose their own names.

`Metrics` is a list of filters. Each filter picks sources by name and can narrow them down to single metrics. `Include` and `Exclude` can be left out, and a filter without them exports every metric of its sources. Written that way, the default list is:

```json
"Metrics": [
  { "Namespace": "OhMyMetrics*" },
  { "Namespace": "System.Runtime" },
  { "Namespace": "System.Net.Http", "Exclude": ["*"] },
  { "Namespace": "System.Net.NameResolution", "Exclude": ["*"] }
]
```

It exports everything the mod and the .NET runtime measure. The last two entries export nothing. They are there to keep the mod quiet about .NET's networking metrics, as explained under [Mute a source](#mute-a-source).

In `Namespace`, `Include` and `Exclude`, `*` stands for any number of characters.

The filters can only be set in the settings file. A `Metrics` list in the file replaces the default list as a whole, so keep the `OhMyMetrics*` entry if you still want the built-in metrics. After a change, `/ohmymetrics reload` applies it.

## Export part of a source

`Include` names the metrics to export and `Exclude` the ones to hold back. If a metric matches both, it is held back.

```json
"Metrics": [
  {
    "Namespace": "OhMyMetrics*",
    "Exclude": ["vintagestory.world.chunk.*"]
  },
  {
    "Namespace": "System.Runtime",
    "Include": ["dotnet.gc.*"]
  }
]
```

Here the built-in metrics are exported without the chunk metrics, and of the .NET runtime only the garbage collector metrics.

## Export the metrics of another mod

A source that no filter matches is not exported. For each of its metrics the mod logs a warning, so you notice what a newly installed mod has to offer:

```text wrap
Metric 'mymod.trades' in namespace 'MyMod' is not exported (Trades completed with traders). Add the namespace to the Metrics setting to export it.
```

To export them, add a filter with the name from the warning:

```json
{ "Namespace": "MyMod" }
```

## Mute a source

If you want neither the metrics nor the warnings, add a filter for the source that excludes everything, the way the default does for the two `System.Net` sources:

```json
{ "Namespace": "MyMod", "Exclude": ["*"] }
```

## When several filters match

When several filters match a source, only the most specific one applies. An exact name takes precedence over a pattern, and of two patterns the one with more characters besides `*` is used. The same `Namespace` must not appear twice.

```json
"Metrics": [
  { "Namespace": "OhMyMetrics*" },
  {
    "Namespace": "OhMyMetrics.World",
    "Include": ["vintagestory.world.entity.*"]
  },
  { "Namespace": "System.Runtime", "Include": ["dotnet.gc.*"] },
  { "Namespace": "MyMod" },
  { "Namespace": "System.Net.Http", "Exclude": ["*"] },
  { "Namespace": "System.Net.NameResolution", "Exclude": ["*"] }
]
```

In this example `OhMyMetrics.World` matches the first two filters. The second one names it exactly, so it applies alone and only the entity metrics of that source are exported. `OhMyMetrics.Server`, `OhMyMetrics.Players` and `OhMyMetrics.Network` match only `OhMyMetrics*` and are exported in full.

## Detailed monitoring

The entity and block entity metrics are summed by default. `vintagestory.world.entity.count`, for example, reports one number per mod and kind of entity, such as all creatures of the base game, and not one per animal. Detailed monitoring breaks such a metric down by the code of the entity or block, so that every type gets a time series of its own.

Each of the four metrics has its own switch:

| Switch | Metric |
| --- | --- |
| `EntityCount` | `vintagestory.world.entity.count` |
| `EntitySpawned` | `vintagestory.world.entity.spawned` |
| `EntityDespawned` | `vintagestory.world.entity.despawned` |
| `BlockEntityCount` | `vintagestory.world.block_entity.count` |

```json
"DetailedMonitoring": {
  "EntityCount": true
}
```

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
