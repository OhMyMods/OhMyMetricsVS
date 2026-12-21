using System.Globalization;
using System.Text.RegularExpressions;

namespace OhMyMetrics.IntegrationTests;

public sealed record Sample(string Name, IReadOnlyDictionary<string, string> Labels, string Text)
{
    public double Value => double.Parse(Text, CultureInfo.InvariantCulture);

    public long Count => long.Parse(Text, CultureInfo.InvariantCulture);
}

public sealed class Scrape(IReadOnlyList<Sample> samples)
{
    private static readonly Regex SampleLine = new(
        @"^(?<name>[^{\s]+)?(\{(""(?<name>[^""]+)""(?=[,}]),?)?(?<labels>.*)\})?\s+(?<value>\S+)(\s+\d+)?$"
    );

    private static readonly Regex Label = new(
        @"""?(?<key>[^=,\s""]+)""?=""(?<value>(?:[^""\\]|\\.)*)"""
    );

    public IReadOnlyList<Sample> Samples { get; } = samples;

    public IReadOnlySet<string> Names { get; } = samples.Select(sample => sample.Name).ToHashSet();

    public Sample Get(string name) => Samples.Single(sample => sample.Name == name);

    public static Scrape Parse(string text) =>
        new([
            .. text.Split('\n')
                .Where(line => line.Length > 0 && !line.StartsWith('#'))
                .Select(ParseSample),
        ]);

    private static Sample ParseSample(string line)
    {
        var match = SampleLine.Match(line);
        if (!match.Success)
            throw new FormatException($"Not a Prometheus sample: {line}");

        var labels = Label
            .Matches(match.Groups["labels"].Value)
            .ToDictionary(label => label.Groups["key"].Value, label => label.Groups["value"].Value);
        return new Sample(match.Groups["name"].Value, labels, match.Groups["value"].Value);
    }
}
