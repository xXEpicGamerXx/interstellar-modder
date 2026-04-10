using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace IRModTool;

internal static class LoaderManifestWriter
{
    public static string Write(LoaderManifestCommand command)
    {
        Guard.DirectoryExists(command.RepoRoot, "Repo root");
        Guard.DirectoryExists(command.PayloadRoot, "Payload root");

        var loaderVersion = ReadLoaderVersion(command.RepoRoot);
        var releaseMetadata = LoadReleaseMetadata();
        var vanillaExeSha256 = ReadBaselineHash();
        var outputPath = Path.Combine(command.PayloadRoot, $"loader-manifest-{loaderVersion}.json");

        var files = Directory
            .GetFiles(command.PayloadRoot, "*", SearchOption.AllDirectories)
            .Where(path => !PathsEqual(path, outputPath))
            .Select(path => CreateFileEntry(command.PayloadRoot, path))
            .OrderBy(file => file.Path, StringComparer.Ordinal)
            .ToArray();

        var manifest = new LoaderManifest(
            LoaderVersion: loaderVersion,
            GameVersion: releaseMetadata.GameVersion,
            MinInstallerVersion: releaseMetadata.MinInstallerVersion,
            VanillaExeSha256: vanillaExeSha256,
            Files: files);

        var directory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(
            manifest,
            new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = true
            });

        File.WriteAllText(outputPath, json + Environment.NewLine);
        return outputPath;
    }

    private static LoaderManifestFile CreateFileEntry(string payloadRoot, string path)
    {
        var relativePath = Path.GetRelativePath(payloadRoot, path)
            .Replace(Path.DirectorySeparatorChar, '/');

        return new LoaderManifestFile(
            Path: relativePath,
            Sha256: FileHashes.Sha256(path));
    }

    private static bool PathsEqual(string left, string right) =>
        string.Equals(
            Path.GetFullPath(left),
            Path.GetFullPath(right),
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    private static string ReadLoaderVersion(string repoRoot)
    {
        var projectPath = Path.Combine(repoRoot, "src", "IRModLoader", "IRModLoader.csproj");
        Guard.FileExists(projectPath, "IRModLoader project file");

        var contents = File.ReadAllText(projectPath);
        var match = Regex.Match(contents, @"<Version>([^<]+)</Version>", RegexOptions.CultureInvariant);
        if (!match.Success)
        {
            throw new InvalidOperationException($"Could not find <Version> in {projectPath}.");
        }

        return match.Groups[1].Value.Trim();
    }

    private static LoaderReleaseMetadata LoadReleaseMetadata()
    {
        var path = ResolveResourcePath("loader-release.json");
        var metadata = JsonSerializer.Deserialize<LoaderReleaseMetadata>(File.ReadAllText(path));
        if (metadata is null)
        {
            throw new InvalidOperationException($"Could not deserialize loader release metadata: {path}");
        }

        return metadata;
    }

    private static string ReadBaselineHash()
    {
        var baselinePath = ResolveResourcePath("baseline.json");
        var baseline = BaselineManifest.Load(baselinePath);
        var entry = baseline.FirstOrDefault(file => string.Equals(file.Path, "IR.exe", StringComparison.Ordinal));
        if (entry is null)
        {
            throw new InvalidOperationException($"Committed baseline did not contain IR.exe: {baselinePath}");
        }

        return entry.Sha256;
    }

    private static string ResolveResourcePath(string fileName)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var sourcePath = Path.Combine(directory.FullName, "src", "IRModTool", "Resources", fileName);
            if (File.Exists(sourcePath))
            {
                return sourcePath;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Could not find IRModTool resource file '{fileName}' in src/IRModTool/Resources.");
    }
}

internal sealed record LoaderManifest(
    string LoaderVersion,
    string GameVersion,
    string MinInstallerVersion,
    string VanillaExeSha256,
    IReadOnlyList<LoaderManifestFile> Files);

internal sealed record LoaderManifestFile(
    string Path,
    string Sha256);

internal sealed class LoaderReleaseMetadata
{
    [JsonPropertyName("gameVersion")]
    public string GameVersion { get; set; } = string.Empty;

    [JsonPropertyName("minInstallerVersion")]
    public string MinInstallerVersion { get; set; } = string.Empty;
}
