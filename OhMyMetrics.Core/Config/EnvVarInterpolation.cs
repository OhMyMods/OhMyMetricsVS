using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace OhMyMetrics.Core.Config;

internal sealed class EnvVarInterpolation(Func<string, string?> environment)
{
    private static readonly Regex EnvVarRegex = new(
        @"\$\{(?<name>[A-Za-z_][A-Za-z0-9_]*)(?::-(?<default>[^}]*))?\}"
    );

    public void Apply(JObject tree)
    {
        var strings = tree.Descendants()
            .OfType<JValue>()
            .Where(value => value.Type == JTokenType.String)
            .ToList();

        foreach (var value in strings)
            value.Value = Expand((string)value.Value!);
    }

    public string Expand(string text) => EnvVarRegex.Replace(text, match =>
        {
            var name = match.Groups["name"].Value;
            var fallback = match.Groups["default"];
            var value = environment(name);

            if (string.IsNullOrEmpty(value) && fallback.Success)
                return fallback.Value;

            return value
                ?? throw new InvalidOperationException($"Environment variable '{name}' is not set");
        });
}
