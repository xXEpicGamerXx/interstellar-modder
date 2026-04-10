using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace IRModTool;

internal static class TrackedFileDiscovery
{
    private const string GameExecutable = "IR.exe";
    private const string GameExecutableBackup = "IR.exe.irmodloader.bak";

    public static List<BaselineFile> Find(string buildRoot) =>
        Directory.EnumerateFiles(buildRoot, "*", SearchOption.AllDirectories)
            .Select(path => new BaselineFile(
                Path: Path.GetRelativePath(buildRoot, path),
                Sha256: FileHashes.Sha256(path)))
            .OrderBy(file => file.Path, StringComparer.OrdinalIgnoreCase)
            .ToList();

    public static List<TrackedFile> ResolveForExport(string buildRoot, IReadOnlyList<BaselineFile> baseline)
    {
        var trackedFiles = new List<TrackedFile>(baseline.Count);
        var problems = new List<string>();

        foreach (var expected in baseline)
        {
            var file = ResolveTrackedFile(buildRoot, expected, problems);
            if (file is not null)
            {
                trackedFiles.Add(file);
            }
        }

        if (problems.Count > 0)
        {
            throw new BaselineVerificationException(problems);
        }

        return trackedFiles;
    }

    private static TrackedFile? ResolveTrackedFile(string buildRoot, BaselineFile expected, List<string> problems)
    {
        var sourcePath = Path.Combine(buildRoot, expected.Path);
        if (!File.Exists(sourcePath))
        {
            problems.Add($"Missing tracked file '{expected.Path}'.");
            return null;
        }

        var actualHash = FileHashes.Sha256(sourcePath);
        if (string.Equals(actualHash, expected.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            return CreateTrackedFile(sourcePath, expected.Path);
        }

        if (expected.Path.Equals(GameExecutable, StringComparison.OrdinalIgnoreCase))
        {
            return ResolveGameExecutableBackup(buildRoot, expected, actualHash, problems);
        }

        problems.Add($"Hash mismatch for '{expected.Path}'. Expected {expected.Sha256}, got {actualHash}.");
        return null;
    }

    private static TrackedFile? ResolveGameExecutableBackup(
        string buildRoot,
        BaselineFile expected,
        string actualHash,
        List<string> problems)
    {
        var backupPath = Path.Combine(buildRoot, GameExecutableBackup);
        if (File.Exists(backupPath))
        {
            var backupHash = FileHashes.Sha256(backupPath);
            if (string.Equals(backupHash, expected.Sha256, StringComparison.OrdinalIgnoreCase))
            {
                return CreateTrackedFile(backupPath, expected.Path);
            }

            problems.Add(
                $"Hash mismatch for '{expected.Path}'. Installed IR.exe hash is {actualHash}, backup hash is {backupHash}, expected {expected.Sha256}.");
        }
        else
        {
            problems.Add($"Hash mismatch for '{expected.Path}'. Expected {expected.Sha256}, got {actualHash}.");
        }

        problems.Add("Verify the game files, then reinstall the mod loader if it was installed.");
        return null;
    }

    private static TrackedFile CreateTrackedFile(string sourcePath, string relativePath) =>
        new(
            SourcePath: sourcePath,
            RelativePath: relativePath,
            Kind: Classify(relativePath, sourcePath));

    private static string Classify(string relativePath, string sourcePath)
        => IsManagedAssembly(sourcePath) ? "ManagedAssembly" : "File";

    private static bool IsManagedAssembly(string path)
    {
        var extension = Path.GetExtension(path);
        if (!extension.Equals(".dll", StringComparison.OrdinalIgnoreCase) &&
            !extension.Equals(".exe", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        try
        {
            using var stream = File.OpenRead(path);
            using var peReader = new PEReader(stream);
            return peReader.HasMetadata && peReader.GetMetadataReader().IsAssembly;
        }
        catch
        {
            return false;
        }
    }
}
