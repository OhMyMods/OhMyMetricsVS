using System.Text;
using System.Xml.Linq;

if (args.Length < 3)
{
    Console.Error.WriteLine(
        "Usage: ThirdPartyNotices <output file> <license text folder> <package folder>..."
    );
    return 1;
}

var outputFile = args[0];
var licenseFolder = args[1];
var packages = args.Skip(2)
    .Select(Package.Read)
    .OrderBy(package => package.Name, StringComparer.OrdinalIgnoreCase)
    .ToList();

var errors = new List<string>();
var licensed = new List<(Package Package, string Text)>();
foreach (var package in packages)
{
    var fallbackFile = package.License is null
        ? null
        : Path.Combine(licenseFolder, package.License + ".txt");
    if (package.LicenseText is not null)
        licensed.Add((package, package.LicenseText));
    else if (fallbackFile is null)
        errors.Add($"{package.Name} declares no license and ships no license file.");
    else if (!File.Exists(fallbackFile))
        errors.Add(
            $"{package.Name} is licensed under '{package.License}' and ships no license file, and {fallbackFile} does not exist. Review the license and add its text there."
        );
    else
        licensed.Add((package, Package.Normalize(File.ReadAllText(fallbackFile))));
}

if (errors.Count > 0)
{
    foreach (var error in errors)
        Console.Error.WriteLine(error);
    return 1;
}

var separator = new string('=', 80);
var output = new StringBuilder();
output.Append("THIRD-PARTY NOTICES\n\n");
output.Append("OhMyMetrics.dll contains the libraries listed below. They were merged into the\n");
output.Append("assembly with ILRepack, which made their public types internal. They are\n");
output.Append("otherwise unmodified.\n");

foreach (var group in licensed.GroupBy(entry => entry.Text))
{
    var licenses = group
        .Select(entry => entry.Package.License)
        .OfType<string>()
        .Distinct()
        .ToList();
    output.Append($"\n{separator}\n");
    output.Append(
        licenses.Count > 0 ? $"License: {string.Join(", ", licenses)}\n\n" : "License\n\n"
    );
    foreach (var (package, _) in group)
    {
        output.Append($"- {package.Name}{(package.Url is null ? "" : ", " + package.Url)}\n");
        if (package.Copyright is not null)
            output.Append($"  {package.Copyright}\n");
    }

    output.Append($"\n{group.Key}\n");
}

var notices = packages.SelectMany(package =>
    package.Notices.Select(text => (Package: package, Text: text))
);
foreach (var group in notices.GroupBy(entry => entry.Text))
{
    output.Append($"\n{separator}\n");
    output.Append("Notices shipped with:\n\n");
    foreach (var (package, _) in group)
        output.Append($"- {package.Name}\n");

    output.Append($"\n{group.Key}\n");
}

File.WriteAllText(outputFile, output.ToString(), new UTF8Encoding(false));
return 0;

sealed record Package(
    string Id,
    string Version,
    string? License,
    string? Copyright,
    string? Url,
    string? LicenseText,
    IReadOnlyList<string> Notices
)
{
    public string Name => $"{Id} {Version}";

    public static Package Read(string folder)
    {
        var nuspec = Directory.GetFiles(folder, "*.nuspec").Single();
        var metadata = XDocument
            .Load(nuspec)
            .Root!.Elements()
            .Single(element => element.Name.LocalName == "metadata");

        var license = Element("license");
        var licenseType = license?.Attribute("type")?.Value;
        var files = Directory.GetFiles(folder).Order(StringComparer.Ordinal).ToList();
        var licenseFiles =
            licenseType == "file"
                ? [Path.Combine(folder, license!.Value.Trim())]
                : files.Where(file => StartsWith(file, "LICENSE", "LICENCE", "COPYING")).ToList();

        return new Package(
            Value("id")!,
            Value("version")!,
            licenseType == "expression" ? license!.Value.Trim() : null,
            Value("copyright"),
            Value("projectUrl"),
            licenseFiles.Count > 0
                ? string.Join("\n\n", licenseFiles.Select(ReadNormalized))
                : null,
            files
                .Where(file => StartsWith(file, "NOTICE", "THIRDPARTYNOTICE"))
                .Select(ReadNormalized)
                .ToList()
        );

        XElement? Element(string name) =>
            metadata.Elements().FirstOrDefault(element => element.Name.LocalName == name);

        string? Value(string name) =>
            Element(name)?.Value.Trim() is { Length: > 0 } value ? value : null;
    }

    public static string Normalize(string text) => text.ReplaceLineEndings("\n").Trim('\n');

    private static string ReadNormalized(string file) => Normalize(File.ReadAllText(file));

    private static bool StartsWith(string file, params string[] prefixes)
    {
        var letters = new string(
            Path.GetFileNameWithoutExtension(file).Where(char.IsLetter).ToArray()
        ).ToUpperInvariant();
        return prefixes.Any(letters.StartsWith);
    }
}
