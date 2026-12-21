using OhMyMetrics.Core.Config;

namespace OhMyMetrics;

internal sealed class SettingsFile(string path, GameLogger log)
{
    private readonly SettingsSerializer _serializer = new();

    public Settings? Load()
    {
        string? json = null;
        try
        {
            if (File.Exists(path))
                json = File.ReadAllText(path);
            else
                File.WriteAllText(path, SettingsSerializer.Serialize(new Settings()));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            if (json is null && File.Exists(path))
            {
                log.Error($"Could not read {path}: {e.Message}");
                return null;
            }

            log.Warning($"Could not write the default settings to {path}: {e.Message}");
        }

        if (_serializer.TryLoad(json, out var settings, out var errors))
            return settings;

        foreach (var error in errors)
            log.Error(error);
        return null;
    }
}
