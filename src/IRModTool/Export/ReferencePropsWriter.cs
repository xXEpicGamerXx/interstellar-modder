using System.Text;

namespace IRModTool;

internal static class ReferencePropsWriter
{
    public static string Write(string exportRoot, IReadOnlyList<TrackedFile> trackedFiles)
    {
        var path = Path.Combine(exportRoot, "InterstellarRift.References.props");
        var references = trackedFiles
            .Where(file => file.Kind == "ManagedAssembly")
            .OrderBy(file => file.RelativePath, StringComparer.OrdinalIgnoreCase)
            .Select(file => Path.GetFileNameWithoutExtension(file.RelativePath))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var lines = new List<string>
        {
            "<Project>",
            "  <ItemGroup>"
        };

        foreach (var reference in references)
        {
            lines.Add($"    <Reference Include=\"{reference}\">");
            lines.Add($"      <HintPath>$(MSBuildThisFileDirectory)references/{reference}{ExtensionFor(reference, trackedFiles)}</HintPath>");
            lines.Add("      <Private>false</Private>");
            lines.Add("    </Reference>");
        }

        lines.Add("  </ItemGroup>");
        lines.Add("</Project>");

        File.WriteAllText(path, string.Join(Environment.NewLine, lines) + Environment.NewLine, Encoding.UTF8);
        return path;
    }

    private static string ExtensionFor(string referenceName, IReadOnlyList<TrackedFile> trackedFiles) =>
        trackedFiles
            .First(file => file.Kind == "ManagedAssembly" &&
                           string.Equals(Path.GetFileNameWithoutExtension(file.RelativePath), referenceName, StringComparison.OrdinalIgnoreCase))
            .RelativePath
            .EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? ".exe"
            : ".dll";
}
