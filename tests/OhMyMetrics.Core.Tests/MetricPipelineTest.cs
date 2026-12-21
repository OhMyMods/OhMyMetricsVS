using System.Diagnostics.Metrics;
using System.Diagnostics.Tracing;
using System.Net;
using System.Net.Sockets;
using OhMyMetrics.Core.Config;
using OhMyMetrics.Core.Measurements;
using OhMyMetrics.Core.Metrics;
using OhMyMetrics.Core.Samplers;
using OhMyMetrics.Core.Tests.Exporters;
using OhMyMetrics.Core.Tests.Samplers;

namespace OhMyMetrics.Core.Tests;

public sealed class MetricPipelineTest : IDisposable
{
    private const string MeterName = "OhMyMetrics.PipelineTest";
    private const string OtherMeterName = "PipelineTest.SomeMod";
    private const string UnconfiguredMeterName = "PipelineTest.Unconfigured";

    private readonly record struct Arrival(string Kind, string Code) : IMeasurementGroup<long>
    {
        public Measurement<long>[] ToMeasurements() =>
            [new(1, new("arrival.kind", Kind), new("arrival.code", Code))];
    }

    private readonly record struct Tally(long Left = 0, long Right = 0) : IMeasurementGroup<long>
    {
        public Measurement<long>[] ToMeasurements() =>
            [
                new(Left, new KeyValuePair<string, object?>("tally.side", "left")),
                new(Right, new KeyValuePair<string, object?>("tally.side", "right")),
            ];
    }

    private sealed class FirstLevelSampler(Func<long> read) : StateSampler<long>(Level)
    {
        public override TimeSpan Interval => TimeSpan.FromSeconds(5);

        public override long Read() => read();
    }

    private sealed class SecondLevelSampler(Func<long> read) : StateSampler<long>(Level)
    {
        public override TimeSpan Interval => TimeSpan.FromSeconds(5);

        public override long Read() => read();
    }

    private sealed class RawEvents(string sourceName, string eventName) : EventListener
    {
        private readonly TaskCompletionSource _seen = new();

        protected override void OnEventSourceCreated(EventSource source)
        {
            if (source.Name == sourceName)
                EnableEvents(source, EventLevel.Verbose);
        }

        protected override void OnEventWritten(EventWrittenEventArgs e)
        {
            if (e.EventName == eventName)
                _seen.TrySetResult();
        }

        public bool Fired() => _seen.Task.Wait(TimeSpan.FromSeconds(10));
    }

    [EventSource(Name = "OpenTelemetry-PipelineTest")]
    private sealed class PipelineEventSource : EventSource
    {
        public static readonly PipelineEventSource Log = new();

        [Event(1, Message = "Info about {0}", Level = EventLevel.Informational)]
        public void Info(string what) => WriteEvent(1, what);

        [Event(2, Message = "Warning about {0} after {1} attempts", Level = EventLevel.Warning)]
        public void Warning(string what, int attempts) => WriteEvent(2, what, attempts);

        [Event(3, Message = "Error about {0}", Level = EventLevel.Error)]
        public void Error(string what) => WriteEvent(3, what);
    }

    [EventSource(Name = "OhMyMetrics-PipelineOther")]
    private sealed class OtherEventSource : EventSource
    {
        public static readonly OtherEventSource Log = new();

        [Event(1, Message = "Stray error about {0}", Level = EventLevel.Error)]
        public void Error(string what) => WriteEvent(1, what);
    }

    private static readonly UpDownCounterMetric Level = new(
        MeterName,
        "pipeline.level",
        "{thing}",
        "A level"
    );

    private static readonly DurationHistogramMetric Pauses = new(
        MeterName,
        "pipeline.pause.duration",
        "Time paused"
    )
    {
        Buckets = [1, 2, 5],
    };

    private static readonly CounterMetric<Arrival> Arrived = new(
        MeterName,
        "pipeline.arrived",
        "{thing}",
        "Things arrived"
    )
    {
        Attributes = ["arrival.kind"],
        DetailAttribute = "arrival.code",
        Detailed = detailed => detailed.EntitySpawned,
    };

    private static readonly CounterMetric<Tally> Tallied = new(
        MeterName,
        "pipeline.tallied",
        "{thing}",
        "Things tallied"
    )
    {
        Attributes = ["tally.side"],
        Initial = new Tally(),
    };

    private static readonly UpDownCounterMetric Stray = new(
        UnconfiguredMeterName,
        "pipeline.stray",
        "{thing}",
        "A stray thing."
    );

    private readonly int _prometheusPort = OtlpListener.FreePort();
    private readonly OtlpListener _collector = new();
    private readonly HttpClient _http = new();
    private readonly MockScheduler _scheduler = new();
    private readonly MeterListener _instruments = new();
    private readonly List<string> _published = [];
    private readonly List<(LogLevel Level, string Message)> _log = [];
    private MetricPipeline? _pipeline;

    public MetricPipelineTest()
    {
        _instruments.InstrumentPublished = (instrument, _) =>
        {
            if (!instrument.Meter.Name.Contains("PipelineTest", StringComparison.Ordinal))
                return;

            lock (_published)
                _published.Add(instrument.Name);
        };
        _instruments.Start();
    }

    private void Log(LogLevel level, string message)
    {
        lock (_log)
            _log.Add((level, message));
    }

    private (LogLevel Level, string Message)[] Logged
    {
        get
        {
            lock (_log)
                return [.. _log];
        }
    }

    private string[] Published
    {
        get
        {
            lock (_published)
                return [.. _published];
        }
    }

    private (LogLevel Level, string Message)[] SdkEvents =>
        [
            .. Logged.Where(entry =>
                entry.Message.StartsWith("PipelineTest:", StringComparison.Ordinal)
            ),
        ];

    private Settings SettingsWith(
        bool prometheus = true,
        bool openTelemetry = false,
        LogLevel logLevel = LogLevel.Info,
        NamespaceSettings[]? metrics = null,
        DetailedMonitoringSettings? detailed = null,
        string name = "survival-1",
        OpenTelemetrySettings? otlp = null
    ) =>
        new()
        {
            ServerInfo = new() { Name = name },
            LogLevel = logLevel,
            Prometheus = new() { Enabled = prometheus, Port = _prometheusPort },
            OpenTelemetry = (
                otlp
                ?? new()
                {
                    Protocol = OpenTelemetrySettings.ExportProtocol.HttpProtobuf,
                    Endpoint = _collector.Url + "/v1/metrics",
                    ExportInterval = 1,
                }
            ) with
            {
                Enabled = openTelemetry,
            },
            Metrics = metrics ?? [new NamespaceSettings { Namespace = MeterName }],
            DetailedMonitoring = detailed ?? new(),
        };

    private MetricPipeline Create(Settings settings, params SamplerBase[] samplers) =>
        _pipeline = new MetricPipeline(
            settings,
            TestPlatform.Info,
            samplers,
            _scheduler.Schedule,
            Log
        );

    private static TestStateSampler<long> LevelSampler(Func<long> read) =>
        new(Level, TimeSpan.FromSeconds(5), read);

    private HttpListener BlockPrometheusPort()
    {
        var blocker = new HttpListener();
        blocker.Prefixes.Add($"http://localhost:{_prometheusPort}/metrics/");
        blocker.Start();
        return blocker;
    }

    private Task<string> Scrape() =>
        _http.GetStringAsync($"http://localhost:{_prometheusPort}/metrics");

    private static string[] Samples(string body, string metric) =>
        [
            .. body.Split('\n')
                .Where(line => line.StartsWith(metric + "{", StringComparison.Ordinal))
                .Order(),
        ];

    private static void AssertValue(string sample, long value) =>
        Assert.Matches($@"\}} {value}(\s|$)", sample);

    private void AssertStarted(string exporter) =>
        Assert.Single(Logged, entry =>
            entry.Level == LogLevel.Info
            && entry.Message.StartsWith($"Started {exporter}[", StringComparison.Ordinal)
        );

    private void AssertNotStarted(string exporter) =>
        Assert.DoesNotContain(Logged, entry =>
            entry.Message.StartsWith($"Started {exporter}[", StringComparison.Ordinal)
        );

    private static string Hint(string metric, string meter, string description = "") =>
        $"Metric '{metric}' in namespace '{meter}' is not exported{description}. Add the namespace to the Metrics setting to export it.";

    private static int ClosedPort()
    {
        var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        var port = ((IPEndPoint)socket.LocalEndpoint).Port;
        socket.Stop();
        return port;
    }

    [Fact]
    public async Task Only_the_prometheus_exporter_starts_when_it_alone_is_enabled()
    {
        Create(SettingsWith(prometheus: true, openTelemetry: false), LevelSampler(() => 5));
        _scheduler.Registrations[0].Action();

        Assert.Single(Samples(await Scrape(), "pipeline_level"));
        AssertStarted("Prometheus");
        AssertNotStarted("OpenTelemetry");
    }

    [Fact]
    public async Task Only_the_opentelemetry_exporter_starts_when_it_alone_is_enabled()
    {
        Create(SettingsWith(prometheus: false, openTelemetry: true), LevelSampler(() => 5));
        _scheduler.Registrations[0].Action();

        Assert.True((await _collector.FirstRequest()).BodyContains("pipeline.level"));
        await Assert.ThrowsAsync<HttpRequestException>(Scrape);
        AssertStarted("OpenTelemetry");
        AssertNotStarted("Prometheus");
    }

    [Fact]
    public async Task Both_exporters_start_when_both_are_enabled()
    {
        Create(SettingsWith(prometheus: true, openTelemetry: true), LevelSampler(() => 5));
        _scheduler.Registrations[0].Action();

        Assert.Single(Samples(await Scrape(), "pipeline_level"));
        Assert.True((await _collector.FirstRequest()).BodyContains("pipeline.level"));
        AssertStarted("Prometheus");
        AssertStarted("OpenTelemetry");
    }

    [Fact]
    public async Task A_prometheus_port_in_use_is_reported_and_the_opentelemetry_exporter_still_starts()
    {
        using var blocker = BlockPrometheusPort();

        Create(SettingsWith(prometheus: true, openTelemetry: true), LevelSampler(() => 5));
        _scheduler.Registrations[0].Action();

        Assert.True((await _collector.FirstRequest()).BodyContains("pipeline.level"));
        Assert.Single(Logged, entry =>
            entry.Level == LogLevel.Error
            && entry.Message.StartsWith("Could not start Prometheus[", StringComparison.Ordinal)
        );
        AssertNotStarted("Prometheus");
        AssertStarted("OpenTelemetry");
    }

    [Fact]
    public void No_enabled_exporter_is_a_warning()
    {
        var pipeline = Create(SettingsWith(prometheus: false, openTelemetry: false));

        Assert.Contains(
            (LogLevel.Warning, "No exporter is enabled, metrics are not exported"),
            Logged
        );
        Assert.Empty(pipeline.ActiveExporters);
        AssertNotStarted("Prometheus");
        AssertNotStarted("OpenTelemetry");
    }

    [Fact]
    public void Active_exporters_are_the_started_ones()
    {
        var pipeline = Create(SettingsWith(prometheus: true, openTelemetry: true));

        Assert.Equal(
            [
                $"Prometheus[localhost:{_prometheusPort}]",
                $"OpenTelemetry[HttpProtobuf {_collector.Url}/v1/metrics]",
            ],
            pipeline.ActiveExporters
        );
    }

    [Fact]
    public void Exporters_that_failed_to_start_are_not_active()
    {
        using var blocker = BlockPrometheusPort();

        var pipeline = Create(SettingsWith(prometheus: true, openTelemetry: true));

        Assert.Equal(
            [$"OpenTelemetry[HttpProtobuf {_collector.Url}/v1/metrics]"],
            pipeline.ActiveExporters
        );
    }

    [Fact]
    public void Started_is_not_logged_at_the_default_level()
    {
        Create(SettingsWith(prometheus: true, logLevel: LogLevel.Warning));

        AssertNotStarted("Prometheus");
    }

    [Fact]
    public async Task Settings_without_a_server_name_export_under_the_server_id()
    {
        Create(SettingsWith(prometheus: true, name: ""), LevelSampler(() => 5));
        _scheduler.Registrations[0].Action();

        Assert.Contains("service_instance_id=\"generated-server-id\"", await Scrape());
    }

    [Fact]
    public async Task Disposing_stops_the_exporters()
    {
        var pipeline = Create(SettingsWith(prometheus: true), LevelSampler(() => 5));
        _scheduler.Registrations[0].Action();
        await Scrape();

        pipeline.Dispose();

        await Assert.ThrowsAsync<HttpRequestException>(Scrape);
    }

    [Fact]
    public void Disposing_twice_does_nothing()
    {
        var pipeline = Create(SettingsWith(prometheus: true), LevelSampler(() => 5));

        pipeline.Dispose();

        Assert.Null(Record.Exception(pipeline.Dispose));
    }

    [Fact]
    public void Sdk_warnings_and_errors_are_forwarded_with_their_message_formatted()
    {
        Create(SettingsWith(prometheus: false, logLevel: LogLevel.Warning));

        PipelineEventSource.Log.Warning("collector", 3);
        PipelineEventSource.Log.Error("collector");

        Assert.Equal(
            [
                (LogLevel.Warning, "PipelineTest: Warning about collector after 3 attempts"),
                (LogLevel.Error, "PipelineTest: Error about collector"),
            ],
            SdkEvents
        );
    }

    [Fact]
    public void Sdk_info_events_are_dropped_at_the_default_level()
    {
        Create(SettingsWith(prometheus: false, logLevel: LogLevel.Warning));

        PipelineEventSource.Log.Info("collector");

        Assert.Empty(SdkEvents);
    }

    [Fact]
    public void Info_level_forwards_sdk_info_events()
    {
        Create(SettingsWith(prometheus: false, logLevel: LogLevel.Info));

        PipelineEventSource.Log.Info("collector");

        Assert.Equal([(LogLevel.Info, "PipelineTest: Info about collector")], SdkEvents);
    }

    [Fact]
    public void Error_level_drops_sdk_warnings()
    {
        Create(SettingsWith(prometheus: false, logLevel: LogLevel.Error));

        PipelineEventSource.Log.Warning("collector", 3);
        PipelineEventSource.Log.Error("collector");

        Assert.Equal([(LogLevel.Error, "PipelineTest: Error about collector")], SdkEvents);
    }

    [Fact]
    public void Event_sources_outside_open_telemetry_are_ignored()
    {
        Create(SettingsWith(prometheus: false, logLevel: LogLevel.Info));

        OtherEventSource.Log.Error("collector");

        Assert.DoesNotContain(Logged, entry =>
            entry.Message.Contains("Stray error", StringComparison.Ordinal)
        );
    }

    [Fact]
    public void No_sdk_event_is_forwarded_after_dispose()
    {
        var pipeline = Create(SettingsWith(prometheus: false, logLevel: LogLevel.Warning));
        pipeline.Dispose();

        PipelineEventSource.Log.Error("collector");

        Assert.Empty(SdkEvents);
    }

    [Fact]
    public void Sdk_events_reach_the_log_until_the_exporters_are_disposed()
    {
        var settings = SettingsWith(
            prometheus: false,
            openTelemetry: true,
            logLevel: LogLevel.Error,
            otlp: new()
            {
                Protocol = OpenTelemetrySettings.ExportProtocol.HttpProtobuf,
                Endpoint = $"http://127.0.0.1:{ClosedPort()}/v1/metrics",
                Timeout = 1,
                ExportInterval = 3600,
            }
        );
        var pipeline = Create(settings, LevelSampler(() => 5));
        _scheduler.Registrations[0].Action();

        pipeline.Dispose();

        Assert.Contains(Logged, entry =>
            entry.Level == LogLevel.Error
            && entry.Message.StartsWith("Exporter-OpenTelemetryProtocol:", StringComparison.Ordinal)
        );
    }

    [Fact]
    public void Prometheus_shutdown_cancellation_is_dropped()
    {
        using var raw = new RawEvents("OpenTelemetry-Exporter-Prometheus", "CanceledExport");
        var pipeline = Create(SettingsWith(prometheus: true, logLevel: LogLevel.Info));

        pipeline.Dispose();

        Assert.True(raw.Fired(), "The Prometheus exporter did not raise CanceledExport");
        Assert.DoesNotContain(Logged, entry =>
            entry.Message.StartsWith("Exporter-Prometheus:", StringComparison.Ordinal)
            && entry.Message.Contains("ancel", StringComparison.Ordinal)
        );
    }

    [Fact]
    public void A_third_party_metric_outside_every_namespace_is_hinted_with_its_description()
    {
        using var raw = new RawEvents("OpenTelemetry-Sdk", "MetricInstrumentIgnored");
        Create(SettingsWith(prometheus: true, logLevel: LogLevel.Warning));
        using var otherMod = new Meter(OtherMeterName);

        otherMod.CreateCounter<int>(
            "players.joined",
            description: "Players who joined the server."
        );
        otherMod.CreateCounter<int>("players.left");

        Assert.True(raw.Fired(), "The SDK did not raise MetricInstrumentIgnored");
        Assert.Single(Logged, entry =>
            entry
            == (
                LogLevel.Warning,
                Hint("players.joined", OtherMeterName, " (Players who joined the server)")
            )
        );
        Assert.Single(Logged, entry =>
            entry == (LogLevel.Warning, Hint("players.left", OtherMeterName))
        );
        Assert.DoesNotContain(Logged, entry =>
            entry.Message.Contains("will be ignored", StringComparison.Ordinal)
            && entry.Message.Contains(OtherMeterName, StringComparison.Ordinal)
        );
    }

    [Fact]
    public void A_third_party_metric_that_existed_before_the_pipeline_is_hinted()
    {
        using var otherMod = new Meter(OtherMeterName);
        otherMod.CreateCounter<int>("players.joined");

        Create(SettingsWith(prometheus: true, logLevel: LogLevel.Warning));

        Assert.Single(Logged, entry =>
            entry == (LogLevel.Warning, Hint("players.joined", OtherMeterName))
        );
    }

    [Fact]
    public void A_metric_the_patterns_leave_out_is_not_hinted()
    {
        Create(
            SettingsWith(
                prometheus: true,
                logLevel: LogLevel.Warning,
                metrics:
                [
                    new() { Namespace = MeterName },
                    new() { Namespace = OtherMeterName, Include = [] },
                ]
            )
        );
        using var otherMod = new Meter(OtherMeterName);

        otherMod.CreateCounter<int>("players.joined");

        Assert.DoesNotContain(Logged, entry =>
            entry.Message.Contains(OtherMeterName, StringComparison.Ordinal)
        );
    }

    [Fact]
    public void Our_metric_outside_every_namespace_is_hinted_although_its_instrument_is_never_created()
    {
        Create(
            SettingsWith(prometheus: true, logLevel: LogLevel.Warning),
            new TestStateSampler<long>(Stray, TimeSpan.FromSeconds(5), () => 1)
        );

        Assert.Single(Logged, entry =>
            entry
            == (LogLevel.Warning, Hint("pipeline.stray", UnconfiguredMeterName, " (A stray thing)"))
        );
        Assert.DoesNotContain("pipeline.stray", Published);
        Assert.Empty(_scheduler.Registrations);
    }

    [Fact]
    public void Our_metric_is_hinted_once_when_two_samplers_name_it()
    {
        Create(
            SettingsWith(prometheus: true, logLevel: LogLevel.Warning),
            new TestStateSampler<long>(Stray, TimeSpan.FromSeconds(5), () => 1),
            new TestStateSampler<long>(Stray, TimeSpan.FromSeconds(5), () => 2)
        );

        Assert.Single(Logged, entry =>
            entry.Message.Contains("pipeline.stray", StringComparison.Ordinal)
        );
    }

    [Fact]
    public void Nothing_is_hinted_while_no_exporter_is_enabled()
    {
        Create(
            SettingsWith(prometheus: false, openTelemetry: false, logLevel: LogLevel.Warning),
            new TestStateSampler<long>(Stray, TimeSpan.FromSeconds(5), () => 1)
        );
        using var otherMod = new Meter(OtherMeterName);

        otherMod.CreateCounter<int>("players.joined");

        Assert.DoesNotContain(Logged, entry =>
            entry.Message.Contains("is not exported", StringComparison.Ordinal)
        );
    }

    [Fact]
    public void Hints_are_still_written_when_every_enabled_exporter_failed_to_start()
    {
        using var blocker = BlockPrometheusPort();
        Create(
            SettingsWith(prometheus: true, logLevel: LogLevel.Warning),
            new TestStateSampler<long>(Stray, TimeSpan.FromSeconds(5), () => 1)
        );
        using var otherMod = new Meter(OtherMeterName);

        otherMod.CreateCounter<int>("players.joined");

        Assert.Single(Logged, entry =>
            entry
            == (LogLevel.Warning, Hint("pipeline.stray", UnconfiguredMeterName, " (A stray thing)"))
        );
        Assert.Single(Logged, entry =>
            entry == (LogLevel.Warning, Hint("players.joined", OtherMeterName))
        );
    }

    [Theory]
    [InlineData(LogLevel.Info, true)]
    [InlineData(LogLevel.Warning, true)]
    [InlineData(LogLevel.Error, false)]
    public void Hints_are_warnings(LogLevel logLevel, bool hinted)
    {
        Create(SettingsWith(prometheus: true, logLevel: logLevel));
        using var otherMod = new Meter(OtherMeterName);

        otherMod.CreateCounter<int>("players.joined");

        Assert.Equal(
            hinted,
            Logged.Contains((LogLevel.Warning, Hint("players.joined", OtherMeterName)))
        );
    }

    [Fact]
    public async Task A_polled_sampler_is_scheduled_at_its_interval_and_its_value_exported()
    {
        Create(SettingsWith(), new TestStateSampler<long>(Level, TimeSpan.FromSeconds(9), () => 5));

        var registration = Assert.Single(_scheduler.Registrations);
        Assert.Equal(TimeSpan.FromSeconds(9), registration.Interval);
        registration.Action();
        AssertValue(Assert.Single(Samples(await Scrape(), "pipeline_level")), 5);
    }

    [Fact]
    public async Task A_later_sample_replaces_the_exported_value()
    {
        var value = 5;
        Create(SettingsWith(), LevelSampler(() => value));
        _scheduler.Registrations[0].Action();

        value = 3;
        _scheduler.Registrations[0].Action();

        AssertValue(Assert.Single(Samples(await Scrape(), "pipeline_level")), 3);
    }

    [Fact]
    public async Task Nothing_is_exported_for_a_polled_metric_before_its_first_sample()
    {
        Create(SettingsWith(), LevelSampler(() => 5));

        Assert.Empty(Samples(await Scrape(), "pipeline_level"));
    }

    [Fact]
    public async Task The_first_sample_is_exported_as_soon_as_the_scheduler_runs_it()
    {
        var scheduler = new MockScheduler { RunsRightAway = true };
        _pipeline = new MetricPipeline(
            SettingsWith(),
            TestPlatform.Info,
            [LevelSampler(() => 5)],
            scheduler.Schedule,
            Log
        );

        AssertValue(Assert.Single(Samples(await Scrape(), "pipeline_level")), 5);
    }

    [Fact]
    public async Task An_event_sample_is_exported_when_it_happens()
    {
        var sampler = new TestEventSampler<IReadOnlyList<TimeSpan>>(Pauses);
        Create(SettingsWith(), sampler);

        sampler.Raise([TimeSpan.FromMilliseconds(1500)]);

        var body = await Scrape();
        AssertValue(Assert.Single(Samples(body, "pipeline_pause_duration_seconds_count")), 1);
        Assert.Empty(_scheduler.Registrations);
    }

    [Fact]
    public async Task A_histogram_keeps_its_declared_buckets()
    {
        var sampler = new TestEventSampler<IReadOnlyList<TimeSpan>>(Pauses);
        Create(SettingsWith(), sampler);

        sampler.Raise([TimeSpan.FromMilliseconds(1500)]);

        var buckets = Samples(await Scrape(), "pipeline_pause_duration_seconds_bucket");
        Assert.Equal(4, buckets.Length);
        AssertValue(
            Assert.Single(buckets, bucket => bucket.Contains("le=\"1\"", StringComparison.Ordinal)),
            0
        );
        AssertValue(
            Assert.Single(buckets, bucket => bucket.Contains("le=\"2\"", StringComparison.Ordinal)),
            1
        );
        AssertValue(
            Assert.Single(buckets, bucket => bucket.Contains("le=\"5\"", StringComparison.Ordinal)),
            1
        );
    }

    [Fact]
    public async Task A_sampler_for_a_metric_the_patterns_leave_out_is_not_attached()
    {
        var reads = 0;
        Create(
            SettingsWith(metrics: [new() { Namespace = MeterName, Exclude = ["pipeline.level"] }]),
            LevelSampler(() => ++reads),
            new TestEventSampler<IReadOnlyList<TimeSpan>>(Pauses)
        );

        Assert.Empty(_scheduler.Registrations);
        Assert.Equal(0, reads);
        Assert.Equal(["pipeline.pause.duration"], Published);
        Assert.Empty(Samples(await Scrape(), "pipeline_level"));
    }

    [Fact]
    public void No_sampler_is_attached_while_no_exporter_is_enabled()
    {
        var events = new TestEventSampler<IReadOnlyList<TimeSpan>>(Pauses);
        Create(
            SettingsWith(prometheus: false, openTelemetry: false),
            LevelSampler(() => 5),
            events
        );

        events.Raise([TimeSpan.FromSeconds(1)]);

        Assert.Empty(_scheduler.Registrations);
        Assert.Empty(Published);
    }

    [Fact]
    public void No_sampler_is_attached_when_every_enabled_exporter_failed_to_start()
    {
        using var blocker = BlockPrometheusPort();

        Create(
            SettingsWith(prometheus: true),
            LevelSampler(() => 5),
            new TestEventSampler<IReadOnlyList<TimeSpan>>(Pauses)
        );

        Assert.Empty(_scheduler.Registrations);
        Assert.Empty(Published);
    }

    [Fact]
    public async Task A_second_sampler_for_a_metric_is_reported_and_skipped()
    {
        Create(SettingsWith(), new FirstLevelSampler(() => 5), new SecondLevelSampler(() => 7));

        var registration = Assert.Single(_scheduler.Registrations);
        registration.Action();
        Assert.Contains(
            (
                LogLevel.Error,
                "Metric 'pipeline.level' in namespace 'OhMyMetrics.PipelineTest' is already sampled by FirstLevelSampler, SecondLevelSampler is ignored"
            ),
            Logged
        );
        AssertValue(Assert.Single(Samples(await Scrape(), "pipeline_level")), 5);
    }

    [Fact]
    public void A_sampler_listed_twice_is_attached_once()
    {
        var sampler = new FirstLevelSampler(() => 5);

        Create(SettingsWith(), sampler, sampler);

        Assert.Single(_scheduler.Registrations);
        Assert.Single(Logged, entry =>
            entry.Level == LogLevel.Error
            && entry.Message.Contains(
                "is already sampled by FirstLevelSampler, FirstLevelSampler is ignored",
                StringComparison.Ordinal
            )
        );
    }

    [Fact]
    public async Task A_counter_with_an_initial_sample_is_exported_at_zero_before_its_first_event()
    {
        Create(SettingsWith(), new TestEventSampler<Tally>(Tallied));

        var samples = Samples(await Scrape(), "pipeline_tallied_total");

        Assert.Equal(2, samples.Length);
        Assert.Contains("tally_side=\"left\"", samples[0]);
        Assert.Contains("tally_side=\"right\"", samples[1]);
        Assert.All(samples, sample => AssertValue(sample, 0));
    }

    [Fact]
    public async Task A_counter_without_an_initial_sample_is_not_exported_before_its_first_event()
    {
        Create(SettingsWith(), new TestEventSampler<Arrival>(Arrived));

        Assert.Empty(Samples(await Scrape(), "pipeline_arrived_total"));
    }

    [Fact]
    public async Task A_counter_without_an_initial_sample_appears_at_its_first_event()
    {
        var sampler = new TestEventSampler<Arrival>(Arrived);
        Create(SettingsWith(), sampler);

        sampler.Raise(new Arrival("early", "thing:a"));

        AssertValue(Assert.Single(Samples(await Scrape(), "pipeline_arrived_total")), 1);
    }

    [Fact]
    public async Task The_detail_attribute_is_summed_away_while_its_setting_is_off()
    {
        var sampler = new TestEventSampler<Arrival>(Arrived);
        Create(SettingsWith(), sampler);

        sampler.Raise(new Arrival("early", "thing:a"));
        sampler.Raise(new Arrival("early", "thing:b"));
        sampler.Raise(new Arrival("late", "thing:a"));

        var samples = Samples(await Scrape(), "pipeline_arrived_total");
        Assert.Equal(2, samples.Length);
        Assert.Contains("arrival_kind=\"early\"", samples[0]);
        AssertValue(samples[0], 2);
        Assert.Contains("arrival_kind=\"late\"", samples[1]);
        AssertValue(samples[1], 1);
        Assert.All(samples, sample => Assert.DoesNotContain("arrival_code", sample));
    }

    [Fact]
    public async Task The_detail_attribute_is_exported_while_its_setting_is_on()
    {
        var sampler = new TestEventSampler<Arrival>(Arrived);
        Create(SettingsWith(detailed: new() { EntitySpawned = true }), sampler);

        sampler.Raise(new Arrival("early", "thing:a"));
        sampler.Raise(new Arrival("early", "thing:b"));
        sampler.Raise(new Arrival("late", "thing:a"));

        var samples = Samples(await Scrape(), "pipeline_arrived_total");
        Assert.Equal(3, samples.Length);
        Assert.Single(samples, sample =>
            sample.Contains("arrival_kind=\"early\"", StringComparison.Ordinal)
            && sample.Contains("arrival_code=\"thing:a\"", StringComparison.Ordinal)
        );
        Assert.Single(samples, sample =>
            sample.Contains("arrival_kind=\"early\"", StringComparison.Ordinal)
            && sample.Contains("arrival_code=\"thing:b\"", StringComparison.Ordinal)
        );
        Assert.Single(samples, sample =>
            sample.Contains("arrival_kind=\"late\"", StringComparison.Ordinal)
            && sample.Contains("arrival_code=\"thing:a\"", StringComparison.Ordinal)
        );
    }

    [Fact]
    public async Task A_third_party_metric_of_a_listed_namespace_is_exported_with_all_its_attributes()
    {
        using var otherMod = new Meter(OtherMeterName);
        var joined = otherMod.CreateCounter<int>("players.joined");
        Create(
            SettingsWith(
                metrics: [new() { Namespace = MeterName }, new() { Namespace = OtherMeterName }]
            )
        );
        var left = otherMod.CreateCounter<int>("players.left");

        joined.Add(3, new KeyValuePair<string, object?>("player.kind", "guest"));
        left.Add(2, new KeyValuePair<string, object?>("player.kind", "guest"));

        var body = await Scrape();
        var joinedSample = Assert.Single(Samples(body, "players_joined_total"));
        Assert.Contains("player_kind=\"guest\"", joinedSample);
        AssertValue(joinedSample, 3);
        AssertValue(Assert.Single(Samples(body, "players_left_total")), 2);
    }

    [Fact]
    public async Task A_rebuilt_pipeline_does_not_count_a_polled_value_twice()
    {
        var value = 5;
        var sampler = LevelSampler(() => value);
        var first = Create(SettingsWith(), sampler);
        _scheduler.Registrations[0].Action();
        AssertValue(Assert.Single(Samples(await Scrape(), "pipeline_level")), 5);
        first.Dispose();

        Create(SettingsWith(), sampler);
        _scheduler.Registrations[1].Action();

        AssertValue(Assert.Single(Samples(await Scrape(), "pipeline_level")), 5);
    }

    [Fact]
    public async Task A_rebuilt_pipeline_follows_the_value_from_where_it_is()
    {
        var value = 5;
        var sampler = LevelSampler(() => value);
        var first = Create(SettingsWith(), sampler);
        _scheduler.Registrations[0].Action();
        first.Dispose();
        Create(SettingsWith(), sampler);
        _scheduler.Registrations[1].Action();

        value = 8;
        _scheduler.Registrations[1].Action();

        AssertValue(Assert.Single(Samples(await Scrape(), "pipeline_level")), 8);
    }

    [Fact]
    public async Task A_tick_of_a_disposed_pipeline_does_not_reach_the_new_one()
    {
        var sampler = LevelSampler(() => 5);
        var first = Create(SettingsWith(), sampler);
        first.Dispose();
        Create(SettingsWith(), sampler);

        _scheduler.Registrations[0].Action();
        _scheduler.Registrations[1].Action();

        AssertValue(Assert.Single(Samples(await Scrape(), "pipeline_level")), 5);
    }

    [Fact]
    public void Disposing_detaches_every_sampler()
    {
        var events = new TestEventSampler<IReadOnlyList<TimeSpan>>(Pauses);
        var pipeline = Create(SettingsWith(), LevelSampler(() => 5), events);

        pipeline.Dispose();

        Assert.True(Assert.Single(_scheduler.Registrations).Disposed);
        Assert.Null(Record.Exception(() => events.Raise([TimeSpan.FromSeconds(1)])));
    }

    public void Dispose()
    {
        _pipeline?.Dispose();
        _instruments.Dispose();
        _collector.Dispose();
        _http.Dispose();
    }
}
