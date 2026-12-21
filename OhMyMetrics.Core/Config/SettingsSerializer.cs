using System.Diagnostics.CodeAnalysis;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

namespace OhMyMetrics.Core.Config;

public sealed class SettingsSerializer(Func<string, string?> environment)
{
    private static readonly JsonSerializer ReadSerializer = CreateSerializer(
        NullValueHandling.Include
    );
    private static readonly JsonSerializer WriteSerializer = CreateSerializer(
        NullValueHandling.Ignore
    );

    private static readonly JsonMergeSettings MergeSettings = new()
    {
        MergeArrayHandling = MergeArrayHandling.Replace,
        MergeNullValueHandling = MergeNullValueHandling.Merge,
    };

    private static readonly JObject Defaults = JObject.FromObject(new Settings(), ReadSerializer);

    private readonly EnvVarInterpolation _interpolation = new(environment);
    private readonly EnvVarOverrides _overrides = new(environment);

    public SettingsSerializer()
        : this(Environment.GetEnvironmentVariable) { }

    public static string Serialize(Settings settings)
    {
        var writer = new StringWriter();
        WriteSerializer.Serialize(writer, settings);
        return writer.ToString();
    }

    public bool TryLoad(
        string? json,
        [NotNullWhen(true)] out Settings? settings,
        out IReadOnlyList<string> errors
    )
    {
        try
        {
            var settingsJson = (JObject)Defaults.DeepClone();
            if (json is not null)
                settingsJson.Merge(JObject.Parse(json), MergeSettings);
            _interpolation.Apply(settingsJson);
            _overrides.Apply(settingsJson);

            settings = settingsJson.ToObject<Settings>(ReadSerializer) ?? new Settings();
        }
        catch (Exception e)
        {
            settings = null;
            errors = [$"Could not load mod settings: {e.Message}"];
            return false;
        }

        errors = settings.Validate();
        return errors.Count == 0;
    }

    private static JsonSerializer CreateSerializer(NullValueHandling nullValueHandling) =>
        new()
        {
            MissingMemberHandling = MissingMemberHandling.Error,
            NullValueHandling = nullValueHandling,
            Formatting = Formatting.Indented,
            Converters = { new StringEnumConverter() },
        };
}
