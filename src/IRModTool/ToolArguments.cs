namespace IRModTool;

using System.Text.RegularExpressions;

internal sealed record ExportCommand(
    string ExportRoot,
    string BuildRoot,
    string ReferencesDirectory,
    string DecompiledDirectory,
    string BaselinePath,
    string DecompilePath);

internal sealed record BaselineCommand(
    string BuildRoot,
    string OutputPath);

internal sealed record LoaderManifestCommand(
    string RepoRoot,
    string PayloadRoot);

internal sealed record ParsedCommand(
    ExportCommand? Export,
    BaselineCommand? Baseline,
    LoaderManifestCommand? LoaderManifest,
    bool ShowHelp);

internal static class ToolArguments
{
    public const string UsageText =
        """
        IRModTool

        Usage:
          IRModTool export --game-root <path> --export-root <path>
          IRModTool write-baseline --game-root <path> [--output <path>]
          IRModTool write-loader-manifest
          IRModTool --help

        Options:
          --game-root <path>    Interstellar Rift install folder.
          --export-root <path>  Folder to write copied game DLLs, decompiled code, and manifest files into.
          --output <path>       File to write the baseline manifest to when using write-baseline.
          --help                Show this help text.
        """;

    public static bool TryParse(string[] args, out ParsedCommand command, out string error)
    {
        command = null!;
        error = string.Empty;

        if (args.Length == 0 || args.Any(IsHelpFlag))
        {
            command = new ParsedCommand(null, null, null, true);
            return true;
        }

        return args[0] switch
        {
            "export" => TryParseExport(args[1..], out command, out error),
            "write-baseline" => TryParseBaseline(args[1..], out command, out error),
            "write-loader-manifest" => TryParseLoaderManifest(args[1..], out command, out error),
            _ => Fail($"Unknown command '{args[0]}'.", out command, out error)
        };
    }

    private static string DefaultBaselinePath() =>
        ResolveResourcePath("baseline.json");

    private static string DefaultDecompilePath() =>
        ResolveResourcePath("decompile.json");

    private static string DefaultLoaderReleasePath() =>
        ResolveResourcePath("loader-release.json");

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

    private static string ResolveRepoRoot()
    {
        var resourcePath = DefaultLoaderReleasePath();
        return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(resourcePath)!, "..", "..", ".."));
    }

    private static string ReadLoaderVersion(string repoRoot)
    {
        var projectPath = Path.Combine(repoRoot, "src", "IRModLoader", "IRModLoader.csproj");
        var contents = File.ReadAllText(projectPath);
        var match = Regex.Match(contents, @"<Version>([^<]+)</Version>", RegexOptions.CultureInvariant);
        if (!match.Success)
        {
            throw new InvalidOperationException($"Could not find <Version> in {projectPath}.");
        }

        return match.Groups[1].Value.Trim();
    }

    private static bool TryParseExport(string[] args, out ParsedCommand command, out string error)
    {
        command = null!;
        var options = ParseOptions(args, out error);
        if (options is null)
        {
            return false;
        }

        if (!options.TryGetValue("--game-root", out var gameRoot))
        {
            return Fail("Missing required option --game-root.", out command, out error);
        }

        if (!options.TryGetValue("--export-root", out var exportRoot))
        {
            return Fail("Missing required option --export-root.", out command, out error);
        }

        var normalizedGameRoot = Path.GetFullPath(gameRoot);
        var normalizedExportRoot = Path.GetFullPath(exportRoot);
        var buildRoot = Path.Combine(normalizedGameRoot, "Build");

        command = new ParsedCommand(
            Export: new ExportCommand(
                ExportRoot: normalizedExportRoot,
                BuildRoot: buildRoot,
                ReferencesDirectory: Path.Combine(normalizedExportRoot, "references"),
                DecompiledDirectory: Path.Combine(normalizedExportRoot, "decompiled"),
                BaselinePath: DefaultBaselinePath(),
                DecompilePath: DefaultDecompilePath()),
            Baseline: null,
            LoaderManifest: null,
            ShowHelp: false);
        return true;
    }

    private static bool TryParseBaseline(string[] args, out ParsedCommand command, out string error)
    {
        command = null!;
        var options = ParseOptions(args, out error);
        if (options is null)
        {
            return false;
        }

        if (!options.TryGetValue("--game-root", out var gameRoot))
        {
            return Fail("Missing required option --game-root.", out command, out error);
        }

        command = new ParsedCommand(
            Export: null,
            Baseline: new BaselineCommand(
                BuildRoot: Path.Combine(Path.GetFullPath(gameRoot), "Build"),
                OutputPath: Path.GetFullPath(options.TryGetValue("--output", out var output) ? output : DefaultBaselinePath())),
            LoaderManifest: null,
            ShowHelp: false);
        return true;
    }

    private static bool TryParseLoaderManifest(string[] args, out ParsedCommand command, out string error)
    {
        command = null!;
        error = string.Empty;
        if (args.Length != 0)
        {
            return Fail("write-loader-manifest does not take any arguments.", out command, out error);
        }

        var repoRoot = ResolveRepoRoot();
        var loaderVersion = ReadLoaderVersion(repoRoot);
        var payloadRoot = Path.Combine(
            repoRoot,
            "dist",
            $"interstellar-modder-{loaderVersion}",
            "Build",
            "interstellar-modder");

        command = new ParsedCommand(
            Export: null,
            Baseline: null,
            LoaderManifest: new LoaderManifestCommand(
                RepoRoot: repoRoot,
                PayloadRoot: Path.GetFullPath(payloadRoot)),
            ShowHelp: false);
        return true;
    }

    private static Dictionary<string, string>? ParseOptions(string[] args, out string error)
    {
        var options = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        error = string.Empty;

        for (var i = 0; i < args.Length; i += 2)
        {
            if (i + 1 >= args.Length)
            {
                error = $"Missing value for option '{args[i]}'.";
                return null;
            }

            var key = args[i];
            if (!key.StartsWith("--", StringComparison.Ordinal))
            {
                error = $"Unexpected argument '{key}'.";
                return null;
            }

            options[key] = args[i + 1];
        }

        return options;
    }

    private static bool IsHelpFlag(string arg) =>
        string.Equals(arg, "--help", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(arg, "-h", StringComparison.OrdinalIgnoreCase);

    private static bool Fail(string message, out ParsedCommand command, out string error)
    {
        command = null!;
        error = message;
        return false;
    }
}
