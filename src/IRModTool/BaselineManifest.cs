using System.Text.Json;

namespace IRModTool;

internal sealed record BaselineFile(
    string Path,
    string Sha256);

internal sealed class BaselineVerificationException(IReadOnlyList<string> problems)
    : Exception("The local game files do not match the committed baseline manifest.")
{
    public IReadOnlyList<string> Problems { get; } = problems;
}

internal static class BaselineManifest
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static IReadOnlyList<BaselineFile> Load(string path)
    {
        var files = JsonSerializer.Deserialize<List<BaselineFile>>(File.ReadAllText(path));
        if (files is null)
        {
            throw new InvalidOperationException($"Could not deserialize baseline manifest: {path}");
        }

        return files;
    }

    public static void Save(string path, IReadOnlyList<BaselineFile> files)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, JsonSerializer.Serialize(files, JsonOptions));
    }
}

internal static class DecompileManifest
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static IReadOnlyList<string> Load(string path)
    {
        var files = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(path));
        if (files is null)
        {
            throw new InvalidOperationException($"Could not deserialize decompile manifest: {path}");
        }

        return files;
    }

    public static void Save(string path, IReadOnlyList<string> files)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, JsonSerializer.Serialize(files, JsonOptions));
    }
}
