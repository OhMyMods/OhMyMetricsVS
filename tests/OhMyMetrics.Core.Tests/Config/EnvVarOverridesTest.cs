using Newtonsoft.Json.Linq;
using OhMyMetrics.Core.Config;

namespace OhMyMetrics.Core.Tests.Config;

public class EnvVarOverridesTest
{
    private static EnvVarOverrides Overrides(params (string Name, string Value)[] variables) =>
        new(name =>
            variables
                .Where(variable => variable.Name == name)
                .Select(variable => variable.Value)
                .FirstOrDefault()
        );

    [Theory]
    [InlineData("ServerInfo.Name", "OHMYMETRICS_SERVERINFO_NAME")]
    [InlineData("Prometheus.Port", "OHMYMETRICS_PROMETHEUS_PORT")]
    [InlineData("OpenTelemetry.Endpoint", "OHMYMETRICS_OPENTELEMETRY_ENDPOINT")]
    public void Variable_name_is_the_prefixed_upper_case_path(string path, string expected) =>
        Assert.Equal(expected, EnvVarOverrides.VariableName(path));

    [Fact]
    public void Set_variable_replaces_the_value()
    {
        var tree = JObject.Parse("""{ "Prometheus": { "Port": 10300 } }""");

        Overrides(("OHMYMETRICS_PROMETHEUS_PORT", "9000")).Apply(tree);

        Assert.Equal("9000", (string?)tree["Prometheus"]!["Port"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Unset_or_empty_variable_leaves_the_value(string? value)
    {
        var tree = JObject.Parse("""{ "Prometheus": { "Port": 10300 } }""");
        var overrides = value is null
            ? Overrides()
            : Overrides(("OHMYMETRICS_PROMETHEUS_PORT", value));

        overrides.Apply(tree);

        Assert.Equal(10300, (int)tree["Prometheus"]!["Port"]!);
    }

    [Fact]
    public void Set_variable_replaces_a_null_value()
    {
        var tree = JObject.Parse("""{ "OpenTelemetry": { "Endpoint": null } }""");

        Overrides(("OHMYMETRICS_OPENTELEMETRY_ENDPOINT", "http://collector:4317")).Apply(tree);

        Assert.Equal("http://collector:4317", (string?)tree["OpenTelemetry"]!["Endpoint"]);
    }

    [Fact]
    public void Paths_missing_from_the_tree_are_skipped()
    {
        var tree = JObject.Parse("""{ "Prometheus": null }""");

        Overrides(("OHMYMETRICS_PROMETHEUS_PORT", "9000")).Apply(tree);

        Assert.Equal(JTokenType.Null, tree["Prometheus"]!.Type);
    }

    [Fact]
    public void Only_settings_that_exist_by_default_are_overridden()
    {
        var tree = JObject.Parse(
            """{ "Prometheus": { "Port": 10300, "Extra": 1 }, "Metrics": [{ "Namespace": "OhMyMetrics*" }] }"""
        );

        Overrides(
                ("OHMYMETRICS_PROMETHEUS_EXTRA", "2"),
                ("OHMYMETRICS_METRICS_0_NAMESPACE", "CoolMod")
            )
            .Apply(tree);

        Assert.Equal(1, (int)tree["Prometheus"]!["Extra"]!);
        Assert.Equal("OhMyMetrics*", (string?)tree["Metrics"]![0]!["Namespace"]);
    }
}
