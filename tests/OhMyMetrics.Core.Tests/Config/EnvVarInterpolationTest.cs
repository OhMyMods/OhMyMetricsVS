using Newtonsoft.Json.Linq;
using OhMyMetrics.Core.Config;

namespace OhMyMetrics.Core.Tests.Config;

public class EnvVarInterpolationTest
{
    private static readonly EnvVarInterpolation Interpolation = new(name =>
        name switch
        {
            "SET" => "value",
            "EMPTY" => "",
            _ => null,
        }
    );

    private static string Expand(string text) => Interpolation.Expand(text);

    [Theory]
    [InlineData("plain text")]
    [InlineData("$SET")]
    [InlineData("${}")]
    [InlineData("${1SET}")]
    [InlineData("${SET")]
    public void Text_without_a_reference_is_unchanged(string text) =>
        Assert.Equal(text, Expand(text));

    [Theory]
    [InlineData("${SET}", "value")]
    [InlineData("pre-${SET}-post", "pre-value-post")]
    [InlineData("${SET}/${SET}", "value/value")]
    public void Set_variable_is_replaced_by_its_value(string text, string expected) =>
        Assert.Equal(expected, Expand(text));

    [Fact]
    public void Empty_variable_is_replaced_by_empty_text() => Assert.Equal("", Expand("${EMPTY}"));

    [Fact]
    public void Default_is_ignored_when_variable_is_set() =>
        Assert.Equal("value", Expand("${SET:-fallback}"));

    [Theory]
    [InlineData("${UNSET:-fallback}", "fallback")]
    [InlineData("${EMPTY:-fallback}", "fallback")]
    [InlineData("${UNSET:-}", "")]
    [InlineData("${UNSET:-a:b-c/d}", "a:b-c/d")]
    public void Default_is_used_when_variable_is_unset_or_empty(string text, string expected) =>
        Assert.Equal(expected, Expand(text));

    [Fact]
    public void Unset_variable_without_default_throws()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => Expand("${UNSET}"));

        Assert.Contains("'UNSET'", exception.Message);
    }

    [Fact]
    public void Only_string_values_in_the_tree_are_expanded()
    {
        var tree = JObject.Parse("""{ "a": "${SET}", "b": { "c": ["${SET}", 1, true, null] } }""");

        Interpolation.Apply(tree);

        var list = (JArray)tree["b"]!["c"]!;
        Assert.Equal("value", (string?)tree["a"]);
        Assert.Equal("value", (string?)list[0]);
        Assert.Equal(1, (int)list[1]);
        Assert.True((bool)list[2]);
        Assert.Equal(JTokenType.Null, list[3].Type);
    }
}
