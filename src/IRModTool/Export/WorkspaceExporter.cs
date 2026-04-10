namespace IRModTool;

internal sealed class WorkspaceExporter
{
    public ExportResult Export(ExportCommand command)
    {
        Guard.DirectoryExists(command.BuildRoot, "Build root");
        Guard.FileExists(command.BaselinePath, "Baseline manifest");
        Guard.FileExists(command.DecompilePath, "Decompile manifest");

        var baseline = BaselineManifest.Load(command.BaselinePath);
        var decompileFiles = new HashSet<string>(DecompileManifest.Load(command.DecompilePath), StringComparer.OrdinalIgnoreCase);
        var trackedFiles = TrackedFileDiscovery.ResolveForExport(command.BuildRoot, baseline);
        ValidateDecompileFiles(trackedFiles, decompileFiles);

        RecreateDirectory(command.ReferencesDirectory);
        RecreateDirectory(command.DecompiledDirectory);

        foreach (var file in trackedFiles)
        {
            var destinationPath = Path.Combine(command.ReferencesDirectory, file.RelativePath);
            FileSystem.Copy(file.SourcePath, destinationPath);

            if (ShouldDecompile(file, decompileFiles))
            {
                var decompiledPath = Path.Combine(
                    command.DecompiledDirectory,
                    Path.GetFileNameWithoutExtension(file.RelativePath));
                AssemblyDecompiler.Decompile(file.SourcePath, decompiledPath);
            }
        }

        var referencesPropsPath = ReferencePropsWriter.Write(command.ExportRoot, trackedFiles);

        return new ExportResult(
            ExportRoot: command.ExportRoot,
            ReferencesDirectory: command.ReferencesDirectory,
            DecompiledDirectory: command.DecompiledDirectory,
            ReferencesPropsPath: referencesPropsPath,
            FileCount: trackedFiles.Count);
    }

    private static bool ShouldDecompile(TrackedFile file, HashSet<string> decompileFiles) =>
        file.Kind == "ManagedAssembly" && decompileFiles.Contains(file.RelativePath);

    private static void ValidateDecompileFiles(IReadOnlyList<TrackedFile> trackedFiles, HashSet<string> decompileFiles)
    {
        var trackedPaths = new HashSet<string>(trackedFiles.Select(file => file.RelativePath), StringComparer.OrdinalIgnoreCase);
        var managedPaths = new HashSet<string>(
            trackedFiles.Where(file => file.Kind == "ManagedAssembly").Select(file => file.RelativePath),
            StringComparer.OrdinalIgnoreCase);

        var problems = new List<string>();
        foreach (var path in decompileFiles.OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            if (!trackedPaths.Contains(path))
            {
                problems.Add($"Decompile manifest entry is not present in baseline.json: '{path}'.");
                continue;
            }

            if (!managedPaths.Contains(path))
            {
                problems.Add($"Decompile manifest entry is not a managed assembly: '{path}'.");
            }
        }

        if (problems.Count > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, problems));
        }
    }

    private static void RecreateDirectory(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }

        Directory.CreateDirectory(path);
    }

    public string WriteBaseline(BaselineCommand command)
    {
        Guard.DirectoryExists(command.BuildRoot, "Build root");

        var files = TrackedFileDiscovery.Find(command.BuildRoot);
        BaselineManifest.Save(command.OutputPath, files);
        return command.OutputPath;
    }
}
