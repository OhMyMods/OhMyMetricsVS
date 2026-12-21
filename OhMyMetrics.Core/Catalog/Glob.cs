using System.IO.Enumeration;

namespace OhMyMetrics.Core.Catalog;

internal sealed class Glob
{
    public string Pattern { get; }

    public Glob(string pattern) => Pattern = pattern;

    private static IComparer<Glob> Compare { get; } =
        Comparer<Glob>.Create(
            (glob, other) =>
            {
                var globIsExact = !glob.Pattern.Contains('*');
                var otherIsExact = !other.Pattern.Contains('*');
                if (globIsExact != otherIsExact)
                    return globIsExact.CompareTo(otherIsExact);

                var globLiterals = glob.Pattern.Count(character => character != '*');
                var otherLiterals = other.Pattern.Count(character => character != '*');
                return globLiterals.CompareTo(otherLiterals);
            }
        );

    public static T? FindHighestPriority<T>(
        IEnumerable<T> candidates,
        string name,
        Func<T, Glob> glob
    )
        where T : class =>
        candidates.Where(candidate => glob(candidate).IsMatch(name)).MaxBy(glob, Compare);

    public bool IsMatch(string name) =>
        FileSystemName.MatchesSimpleExpression(Pattern, name, ignoreCase: false);

    public override string ToString() => Pattern;
}
