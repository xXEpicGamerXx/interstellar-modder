using ICSharpCode.Decompiler;
using ICSharpCode.Decompiler.CSharp;
using ICSharpCode.Decompiler.CSharp.ProjectDecompiler;
using ICSharpCode.Decompiler.Metadata;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace IRModTool;

internal static class AssemblyDecompiler
{
    public static void Decompile(string assemblyPath, string outputDirectory)
    {
        var settings = new DecompilerSettings
        {
            UseNestedDirectoriesForNamespaces = true,
            UseSdkStyleProjectFormat = true
        };

        var resolver = new UniversalAssemblyResolver(assemblyPath, false, null, null);
        var decompiler = new WholeProjectDecompiler(resolver);
        decompiler.Settings.UseNestedDirectoriesForNamespaces = settings.UseNestedDirectoriesForNamespaces;
        decompiler.Settings.UseSdkStyleProjectFormat = settings.UseSdkStyleProjectFormat;
        Directory.CreateDirectory(outputDirectory);
        using var stream = File.OpenRead(assemblyPath);
        using var module = new PEFile(assemblyPath, stream, PEStreamOptions.PrefetchEntireImage, MetadataReaderOptions.None, null);
        decompiler.DecompileProject(module, outputDirectory, CancellationToken.None);
    }
}
