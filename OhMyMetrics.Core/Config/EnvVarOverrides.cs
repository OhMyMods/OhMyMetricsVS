using Newtonsoft.Json.Linq;

namespace OhMyMetrics.Core.Config;

internal sealed class EnvVarOverrides(Func<string, string?> environment)
{
    public const string Prefix = "OHMYMETRICS_";

    private static readonly string[] Paths =
    [
        .. JObject
            .FromObject(new Settings())
            .Descendants()
            .OfType<JValue>()
            .Select(value => value.Path)
            .Where(path => !path.Contains('[')),
    ];

    public static string VariableName(string path) =>
        Prefix + path.Replace('.', '_').ToUpperInvariant();

    public void Apply(JObject tree)
    {
        foreach (var path in Paths)
        {
            var value = environment(VariableName(path));

            if (!string.IsNullOrEmpty(value) && tree.SelectToken(path) is JValue leaf)
                leaf.Value = value;
        }
    }
}
