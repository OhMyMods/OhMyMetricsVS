namespace OhMyMetrics;

internal static class ServerId
{
    public const string FileName = "server-id.txt";

    public static string Resolve(string directory, GameLogger log)
    {
        var path = Path.Combine(directory, FileName);
        try
        {
            if (File.Exists(path))
            {
                var existing = File.ReadAllText(path).Trim();
                if (existing.Length > 0)
                    return existing;
            }

            var created = Guid.NewGuid().ToString();
            File.WriteAllText(path, created);
            return created;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            log.Warning(
                $"Could not read or write {path}, using a temporary server ID for this run: {e.Message}"
            );
            return Guid.NewGuid().ToString();
        }
    }
}
