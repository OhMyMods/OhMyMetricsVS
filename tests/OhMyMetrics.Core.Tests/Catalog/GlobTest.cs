using OhMyMetrics.Core.Catalog;

namespace OhMyMetrics.Core.Tests.Catalog;

public class GlobTest
{
    private sealed record Entry(string Name, string Pattern)
    {
        public Glob Glob { get; } = new(Pattern);
    }

    private static string? FindHighestPriority(string name, params Entry[] entries) =>
        Glob.FindHighestPriority(entries, name, entry => entry.Glob)?.Name;

    [Theory]
    [InlineData("OhMyMetrics", "OhMyMetrics")]
    [InlineData("OhMyMetrics.*", "OhMyMetrics.Players")]
    [InlineData("OhMyMetrics.*", "OhMyMetrics.Players.Online")]
    [InlineData("*.ping", "players.ping")]
    [InlineData("OhMyMetrics.*.ping", "OhMyMetrics.players.ping")]
    [InlineData("*Metrics*", "OhMyMetrics.Players")]
    [InlineData("Oh*Metrics", "OhMetrics")]
    [InlineData("*", "anything.at.all")]
    public void Matching_names_are_accepted(string pattern, string name) =>
        Assert.True(new Glob(pattern).IsMatch(name));

    [Theory]
    [InlineData("OhMyMetrics", "OhMyMetrics.Players")]
    [InlineData("OhMyMetrics", "NotOhMyMetrics")]
    [InlineData("OhMyMetrics.*", "OhMyMetrics")]
    [InlineData("OhMyMetrics.*", "SomeMod.OhMyMetrics.Players")]
    [InlineData("*.ping", "players.pingback")]
    [InlineData("OhMyMetrics.*.ping", "OhMyMetrics.ping")]
    public void Glob_must_match_the_whole_name(string pattern, string name) =>
        Assert.False(new Glob(pattern).IsMatch(name));

    [Theory]
    [InlineData("OhMyMetrics", "ohmymetrics")]
    [InlineData("OhMyMetrics.*", "OHMYMETRICS.Players")]
    [InlineData("*.Ping", "players.ping")]
    public void Matching_is_case_sensitive(string pattern, string name) =>
        Assert.False(new Glob(pattern).IsMatch(name));

    [Theory]
    [InlineData("a.b", "axb")]
    [InlineData("a+b", "aab")]
    [InlineData("(a)", "a")]
    [InlineData("[ab]", "a")]
    [InlineData("a|b", "a")]
    [InlineData("^a$", "a")]
    public void Regex_characters_are_literal(string pattern, string name)
    {
        var glob = new Glob(pattern);

        Assert.False(glob.IsMatch(name));
        Assert.True(glob.IsMatch(pattern));
    }

    [Fact]
    public void Pattern_is_kept_as_given()
    {
        var glob = new Glob("OhMyMetrics.*");

        Assert.Equal("OhMyMetrics.*", glob.Pattern);
        Assert.Equal("OhMyMetrics.*", glob.ToString());
    }

    [Fact]
    public void Exact_pattern_has_the_highest_priority() =>
        Assert.Equal(
            "exact",
            FindHighestPriority(
                "OhMyMetrics",
                new Entry("glob", "OhMyMetrics*"),
                new Entry("exact", "OhMyMetrics")
            )
        );

    [Theory]
    [InlineData("*", "OhMyMetrics.*", "OhMyMetrics.Players.*")]
    [InlineData("OhMyMetrics.Players.*", "OhMyMetrics.*", "*")]
    [InlineData("OhMyMetrics.*", "OhMyMetrics.Players.*", "*")]
    public void Glob_with_more_literal_characters_has_higher_priority(
        string first,
        string second,
        string third
    ) =>
        Assert.Equal(
            "OhMyMetrics.Players.*",
            FindHighestPriority(
                "OhMyMetrics.Players.Online",
                new Entry(first, first),
                new Entry(second, second),
                new Entry(third, third)
            )
        );

    [Theory]
    [InlineData("Oh*", "*cs")]
    [InlineData("*cs", "Oh*")]
    public void Equal_priority_picks_the_first_listed(string firstPattern, string secondPattern) =>
        Assert.Equal(
            "first",
            FindHighestPriority(
                "OhMyMetrics",
                new Entry("first", firstPattern),
                new Entry("second", secondPattern)
            )
        );

    [Fact]
    public void Patterns_that_do_not_match_are_ignored() =>
        Assert.Equal(
            "ohmymetrics",
            FindHighestPriority(
                "OhMyMetrics.Players",
                new Entry("other", "SomeMod.Players.Online"),
                new Entry("ohmymetrics", "OhMyMetrics.*")
            )
        );

    [Fact]
    public void No_match_gives_null() =>
        Assert.Null(
            FindHighestPriority(
                "OhMyMetrics.Players",
                new Entry("other", "SomeMod.*"),
                new Entry("exact", "OhMyMetrics")
            )
        );

    [Fact]
    public void No_candidates_gives_null() => Assert.Null(FindHighestPriority("OhMyMetrics"));
}
