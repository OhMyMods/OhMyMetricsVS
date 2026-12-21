using FluentValidation;

namespace OhMyMetrics.Core.Config;

public enum LogLevel
{
    Info,
    Warning,
    Error,
}

public sealed record Settings
{
    public const string DefaultNamespace = "OhMyMetrics*";
    public const string RuntimeNamespace = "System.Runtime";
    public static readonly string[] DefaultMutedNamespaces =
    [
        "System.Net.Http",
        "System.Net.NameResolution",
    ];

    public ServerInfoSettings ServerInfo { get; init; } = new();
    public PrometheusSettings Prometheus { get; init; } = new();
    public OpenTelemetrySettings OpenTelemetry { get; init; } = new();
    public NamespaceSettings[] Metrics { get; init; } =
    [
        new() { Namespace = DefaultNamespace },
        new() { Namespace = RuntimeNamespace },
        .. DefaultMutedNamespaces.Select(ns => new NamespaceSettings
        {
            Namespace = ns,
            Include = [],
            Exclude = ["*"],
        }),
    ];
    public DetailedMonitoringSettings DetailedMonitoring { get; init; } = new();
    public LogLevel LogLevel { get; init; } = LogLevel.Warning;

    public sealed class Validator : AbstractValidator<Settings>
    {
        public Validator()
        {
            RuleFor(settings => settings.LogLevel)
                .IsInEnum()
                .WithMessage("Unknown log level - '{PropertyValue}'");
            RuleFor(settings => settings.ServerInfo)
                .NotNull()
                .WithMessage("Section is missing")
                .SetValidator(new ServerInfoSettings.Validator());
            RuleFor(settings => settings.Metrics)
                .Cascade(CascadeMode.Stop)
                .NotNull()
                .WithMessage("Section is missing")
                .NotEmpty()
                .WithMessage("No metrics exported")
                .Must(metrics => DuplicateNamespaces(metrics).Length == 0)
                .WithMessage(settings =>
                    $"Duplicate namespaces - {string.Join(", ", DuplicateNamespaces(settings.Metrics).Select(ns => $"'{ns}'"))}"
                );
            RuleForEach(settings => settings.Metrics)
                .NotNull()
                .WithMessage("Must not be null")
                .SetValidator(new NamespaceSettings.Validator());
            RuleFor(settings => settings.DetailedMonitoring)
                .NotNull()
                .WithMessage("Section is missing");
            RuleFor(settings => settings.Prometheus)
                .NotNull()
                .WithMessage("Section is missing")
                .SetValidator(new PrometheusSettings.Validator());
            RuleFor(settings => settings.OpenTelemetry)
                .NotNull()
                .WithMessage("Section is missing")
                .SetValidator(new OpenTelemetrySettings.Validator());
        }

        private static string[] DuplicateNamespaces(IEnumerable<NamespaceSettings?> metrics) =>
            [
                .. metrics
                    .Select(ns => ns?.Namespace)
                    .OfType<string>()
                    .GroupBy(ns => ns, StringComparer.Ordinal)
                    .Where(group => group.Count() > 1)
                    .Select(group => group.Key),
            ];
    }

    public IReadOnlyList<string> Validate() =>
        new Validator()
            .Validate(this)
            .Errors.Select(e => $"[{e.PropertyName}]: {e.ErrorMessage}")
            .ToList();
}

public sealed record ServerInfoSettings
{
    public const string DefaultService = "vintagestory";
    public const int MaxLength = 128;

    private const string KeyPattern = @"^[a-zA-Z_][a-zA-Z0-9_./-]*\z";

    private static readonly string[] ReservedKeys =
    [
        "instance",
        "job",
        "le",
        "quantile",
        "service.name",
        "service_name",
        "service.instance.id",
        "service_instance_id",
        "service.version",
        "service_version",
        "vintagestory.version",
        "vintagestory_version",
        "process.runtime.name",
        "process_runtime_name",
        "process.runtime.version",
        "process_runtime_version",
        "os.type",
        "os_type",
        "os.description",
        "os_description",
    ];

    private static readonly string[] ReservedPrefixes =
    [
        "otel.",
        "otel_",
        "telemetry.sdk.",
        "telemetry_sdk_",
        "__",
    ];

    public string Service { get; init; } = DefaultService;
    public string Name { get; init; } = "";
    public Dictionary<string, string> Labels { get; init; } = new();

    public sealed class Validator : AbstractValidator<ServerInfoSettings>
    {
        public Validator()
        {
            RuleFor(info => info.Service)
                .Cascade(CascadeMode.Stop)
                .NotNull()
                .WithMessage("Must not be null")
                .NotEmpty()
                .WithMessage("Must not be empty")
                .Must(IsValidUtf8)
                .WithMessage("Not a valid UTF-8 string")
                .MaximumLength(MaxLength)
                .WithMessage($"Must be at most {MaxLength} characters");
            RuleFor(info => info.Name)
                .Cascade(CascadeMode.Stop)
                .NotNull()
                .WithMessage("Must not be null")
                .Must(IsValidUtf8)
                .WithMessage("Not a valid UTF-8 string")
                .MaximumLength(MaxLength)
                .WithMessage($"Must be at most {MaxLength} characters");
            RuleFor(info => info.Labels).NotNull().WithMessage("Section is missing");
            RuleForEach(info => info.Labels)
                .OverrideIndexer((_, _, label, _) => $"['{label.Key}']")
                .ChildRules(label =>
                {
                    label
                        .RuleFor(l => l.Key)
                        .Cascade(CascadeMode.Stop)
                        .Matches(KeyPattern)
                        .WithMessage(
                            "Must start with a letter or '_' and contain only letters, digits, '_', '.', '-' or '/'"
                        )
                        .MaximumLength(MaxLength)
                        .WithMessage($"Must be at most {MaxLength} characters")
                        .Must(key => !IsReserved(key))
                        .WithMessage("Reserved");
                    label
                        .RuleFor(l => l.Value)
                        .Cascade(CascadeMode.Stop)
                        .NotNull()
                        .WithMessage("Must not be null")
                        .Must(IsValidUtf8)
                        .WithMessage("Not a valid UTF-8 string")
                        .MaximumLength(MaxLength)
                        .WithMessage($"Must be at most {MaxLength} characters");
                });
        }

        private static bool IsReserved(string key) =>
            ReservedKeys.Contains(key, StringComparer.Ordinal)
            || ReservedPrefixes.Any(prefix => key.StartsWith(prefix, StringComparison.Ordinal));

        private static bool IsValidUtf8(string value)
        {
            for (var i = 0; i < value.Length; i++)
            {
                if (
                    char.IsHighSurrogate(value[i])
                    && i + 1 < value.Length
                    && char.IsLowSurrogate(value[i + 1])
                )
                    i++;
                else if (char.IsSurrogate(value[i]))
                    return false;
            }

            return true;
        }
    }
}

public sealed record NamespaceSettings
{
    private const string NamePattern = "^[A-Za-z0-9_.*-]+$";

    public string Namespace { get; init; } = "";
    public string[] Include { get; init; } = ["*"];
    public string[] Exclude { get; init; } = [];

    public sealed class Validator : AbstractValidator<NamespaceSettings>
    {
        public Validator()
        {
            RuleFor(ns => ns.Namespace)
                .Cascade(CascadeMode.Stop)
                .NotNull()
                .WithMessage("Must not be null")
                .NotEmpty()
                .WithMessage("Must not be empty")
                .Matches(NamePattern)
                .WithMessage("Invalid value - '{PropertyValue}'");
            RuleFor(ns => ns.Include).NotNull().WithMessage("Must not be null");
            RuleForEach(ns => ns.Include)
                .NotNull()
                .WithMessage("Must not be null")
                .Matches(NamePattern)
                .WithMessage("Invalid value - '{PropertyValue}'");
            RuleFor(ns => ns.Exclude).NotNull().WithMessage("Must not be null");
            RuleForEach(ns => ns.Exclude)
                .NotNull()
                .WithMessage("Must not be null")
                .Matches(NamePattern)
                .WithMessage("Invalid value - '{PropertyValue}'");
        }
    }
}

public sealed record DetailedMonitoringSettings
{
    public bool EntityCount { get; init; }
    public bool EntitySpawned { get; init; }
    public bool EntityDespawned { get; init; }
    public bool BlockEntityCount { get; init; }
}

public sealed record PrometheusSettings
{
    public const string DefaultHost = "localhost";
    public const int DefaultPort = 10300;
    public const string DefaultPath = "/metrics";

    private const string PathPattern = @"^(/[A-Za-z0-9][A-Za-z0-9._-]*)+\z";

    public bool Enabled { get; init; } = true;
    public string Host { get; init; } = DefaultHost;
    public int Port { get; init; } = DefaultPort;
    public string Path { get; init; } = DefaultPath;
    public bool Utf8Names { get; init; }
    public bool UnitSuffixes { get; init; } = true;
    public bool ResourceLabels { get; init; }

    public sealed class Validator : AbstractValidator<PrometheusSettings>
    {
        public Validator() =>
            When(
                prometheus => prometheus.Enabled,
                () =>
                {
                    RuleFor(prometheus => prometheus.Host)
                        .Cascade(CascadeMode.Stop)
                        .NotNull()
                        .WithMessage("Must not be null")
                        .Must(host =>
                            Uri.CheckHostName(host) is UriHostNameType.Dns or UriHostNameType.IPv4
                        )
                        .WithMessage("Not a valid hostname or IPv4 address - '{PropertyValue}'");
                    RuleFor(prometheus => prometheus.Port)
                        .InclusiveBetween(1, 65535)
                        .WithMessage("Must be between {From} and {To}, got {PropertyValue}");
                    RuleFor(prometheus => prometheus.Path)
                        .Cascade(CascadeMode.Stop)
                        .NotNull()
                        .WithMessage("Must not be null")
                        .Matches(PathPattern)
                        .WithMessage(
                            "Not a valid path, expected something like '/metrics' - '{PropertyValue}'"
                        );
                }
            );
    }
}

public sealed record OpenTelemetrySettings
{
    public const int DefaultTimeout = 10;
    public const int DefaultExportInterval = 60;

    public enum ExportProtocol
    {
        Grpc,
        HttpProtobuf,
    }

    public enum CompressionMethod
    {
        None,
        Gzip,
    }

    public enum TemporalityPreference
    {
        Cumulative,
        Delta,
    }

    public bool Enabled { get; init; }
    public ExportProtocol Protocol { get; init; } = ExportProtocol.Grpc;
    public string? Endpoint { get; init; }
    public Dictionary<string, string> Headers { get; init; } = new();
    public int Timeout { get; init; } = DefaultTimeout;
    public CompressionMethod Compression { get; init; } = CompressionMethod.None;
    public TemporalityPreference Temporality { get; init; } = TemporalityPreference.Cumulative;
    public int ExportInterval { get; init; } = DefaultExportInterval;

    public sealed class Validator : AbstractValidator<OpenTelemetrySettings>
    {
        private static readonly string[] AcceptedSchemes = [Uri.UriSchemeHttp, Uri.UriSchemeHttps];

        public Validator() =>
            When(
                openTelemetry => openTelemetry.Enabled,
                () =>
                {
                    RuleFor(openTelemetry => openTelemetry.Protocol)
                        .IsInEnum()
                        .WithMessage("Unknown protocol - '{PropertyValue}'");
                    RuleFor(openTelemetry => openTelemetry.Endpoint)
                        .Must(endpoint =>
                            endpoint is null
                            || Uri.TryCreate(endpoint, UriKind.Absolute, out var uri)
                                && AcceptedSchemes.Contains(uri.Scheme)
                        )
                        .WithMessage("Not a valid http(s) URL - '{PropertyValue}'");
                    RuleFor(openTelemetry => openTelemetry.Headers)
                        .NotNull()
                        .WithMessage("Section is missing");
                    RuleForEach(openTelemetry => openTelemetry.Headers)
                        .OverrideIndexer((_, _, header, _) => $"['{header.Key}']")
                        .ChildRules(header =>
                            header.RuleFor(h => h.Value).NotNull().WithMessage("Must not be null")
                        );
                    RuleFor(openTelemetry => openTelemetry.Timeout)
                        .InclusiveBetween(1, 3600)
                        .WithMessage("Must be between {From} and {To}, got {PropertyValue}");
                    RuleFor(openTelemetry => openTelemetry.Compression)
                        .IsInEnum()
                        .WithMessage("Unknown compression method - '{PropertyValue}'");
                    RuleFor(openTelemetry => openTelemetry.Temporality)
                        .IsInEnum()
                        .WithMessage("Unknown temporality preference - '{PropertyValue}'");
                    RuleFor(openTelemetry => openTelemetry.ExportInterval)
                        .InclusiveBetween(1, 3600)
                        .WithMessage("Must be between {From} and {To}, got {PropertyValue}");
                }
            );
    }
}
