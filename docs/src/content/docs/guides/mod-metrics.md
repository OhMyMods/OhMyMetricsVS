---
title: Adding metrics to your mod
description: How a Vintage Story mod publishes its own metrics through .NET, and how to choose the right instrument.
sidebar:
  order: 6
---

Your mod can publish metrics of its own, and OhMyMetrics exports them next to the built-in ones. The mod needs no reference to OhMyMetrics and doesn't have to check whether it is installed, because metrics go through `System.Diagnostics.Metrics`, which is part of .NET. While nothing is listening, recording a value costs next to nothing.

## Publish a metric

Create one `Meter` for your mod, create instruments from it, and record values where things happen:

```csharp
using System.Diagnostics.Metrics;

private static readonly Meter Meter = new("MyMod");

private static readonly Counter<long> Trades =
    Meter.CreateCounter<long>(
        "mymod.trades",
        unit: "{trade}",
        description: "Trades completed with traders"
    );

Trades.Add(1);
```

The name of the meter is what server owners refer to in their settings, so choose one that identifies your mod.

## Let server owners export it

Metrics of other mods are not exported until the server owner lists the meter in the [`Metrics`](../../reference/settings/#metrics) setting:

```json
{ "Namespace": "MyMod" }
```

Until then OhMyMetrics logs a warning for each of your metrics, which is how the owner learns that they exist:

```text
Metric 'mymod.trades' in namespace 'MyMod' is not exported (Trades completed with traders). Add the namespace to the Metrics setting to export it.
```

The description you gave the instrument appears in that warning and in the Prometheus output, so it is worth writing one.

## Choose the instrument

| You measure | Instrument | Example |
| --- | --- | --- |
| A total that only grows | `Counter<T>` | Trades completed |
| An amount that grows and shrinks | `UpDownCounter<T>` | Machines currently running |
| A current value that cannot be summed | `Gauge<T>` | Temperature of a furnace |
| Values whose spread matters | `Histogram<T>` | Time a recipe took to craft |

To decide between `UpDownCounter<T>` and `Gauge<T>`, ask whether adding up two series gives a meaningful number. Running machines of two kinds add up to all running machines. Two temperatures add up to nothing useful. The [type table](../../reference/metrics/#reading-this-page) in the metric reference shows how each type behaves and what it becomes in Prometheus.

Only add positive amounts to a `Counter<T>`. If the number can go down, it is an `UpDownCounter<T>`.

Use `long` for counts and `double` for measurements such as durations.

## Synchronous and observable instruments

Counter, UpDownCounter and Gauge each come in two forms. A histogram is always synchronous.

| | Synchronous | Observable |
| --- | --- | --- |
| Classes | `Counter<T>`, `UpDownCounter<T>`, `Gauge<T>`, `Histogram<T>` | `ObservableCounter<T>`, `ObservableUpDownCounter<T>`, `ObservableGauge<T>` |
| You provide | A call for every change | A callback that returns the current state |
| It runs | When your code calls it | When an export happens |

The difference that matters most is what you report. A synchronous counter takes the change: one more trade, one machine fewer. An observable counter takes the total so far, and the exporter works out the changes itself.

```csharp title="Synchronous: report the change"
RunningMachines.Add(1);
RunningMachines.Add(-1);
```

```csharp title="Observable: report the current amount"
Meter.CreateObservableUpDownCounter(
    "mymod.machines.running",
    () => runningMachines,
    unit: "{machine}"
);
```

Mixing the two up gives wrong numbers that are hard to spot: a total added to a synchronous counter grows far too fast, and a change returned from an observable callback looks like a counter that keeps resetting.

A synchronous instrument fits when your code sees every change, as in an event handler. An observable one fits when the value already exists and you only need to read it.

## Threading

:::caution[Observable callbacks do not run on the main thread]
The callback of an observable instrument runs on the thread that performs the export: the thread answering a Prometheus scrape, or the timer thread of the OpenTelemetry export. If the callback reads game state such as entities, block entities or inventories, it reads them while the main thread may be changing them.
:::

There are two ways to stay safe.

The first is to use a synchronous instrument and call it from the main thread, in an event handler or a tick listener. OhMyMetrics does this for all of its own metrics.

The second is to keep the observable instrument but only let it return a value that the main thread has stored. A tick listener takes the sample, and the callback reads a field:

```csharp
private long _runningMachines;

public override void StartServerSide(ICoreServerAPI api)
{
    Meter.CreateObservableUpDownCounter(
        "mymod.machines.running",
        () => Interlocked.Read(ref _runningMachines),
        unit: "{machine}"
    );

    api.Event.RegisterGameTickListener(Sample, 5000);
}

private void Sample(float deltaTime) =>
    Interlocked.Exchange(ref _runningMachines, CountRunningMachines());
```

## Names, units and attributes

OhMyMetrics follows the OpenTelemetry conventions for its own metrics. If yours follow them too, they look the same in every backend.

| Part | Convention | Example |
| --- | --- | --- |
| Name | Lower case, dot-separated, starting with your mod | `mymod.machines.running` |
| Unit | `s` for seconds, `By` for bytes, a singular noun in braces for counts | `{machine}` |
| Attribute name | Same style as metric names | `mymod.trade.kind` |

Leave the unit and `_total` out of the name. The Prometheus export adds both, so `mymod.trades` becomes `mymod_trades_total`.

:::note[Record in base units]
Use the base unit, whatever size your values usually have: seconds and not milliseconds, bytes and not megabytes. OhMyMetrics, for example, exports the 33 ms tick budget as `0.0333333` with the unit `s`.

You don't lose readability by doing so. Most monitoring backends know the standard units and scale them when they display a value, so a dashboard shows 33 ms or 1.4 GB on its own. A metric recorded in milliseconds or megabytes has to be converted by hand wherever it meets one that follows the convention.
:::

Attributes split a metric into several series:

```csharp
Trades.Add(
    1,
    new KeyValuePair<string, object?>("mymod.trade.kind", "buy")
);
```

Every distinct combination of attribute values is a time series of its own, which the server owner has to store and often pay for. Use attributes for a small, fixed set of values such as a kind or a reason, and never for player names, player IDs, coordinates or anything else without a limit.
