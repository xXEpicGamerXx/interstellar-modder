using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace IRModLoader;

internal static class LoaderAssemblyResolver
{
    private static readonly HashSet<string> SearchDirectories = new(StringComparer.OrdinalIgnoreCase);
    private static bool _isInstalled;

    public static void Install(string path)
    {
        RegisterDirectory(path);
        if (_isInstalled)
        {
            return;
        }

        _isInstalled = true;
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
    }

    public static void RegisterDirectory(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            return;
        }

        SearchDirectories.Add(Path.GetFullPath(path));
    }

    private static Assembly? Resolve(object sender, ResolveEventArgs args)
    {
        var assemblyName = new AssemblyName(args.Name);
        foreach (var directory in SearchDirectories)
        {
            var assemblyPath = Path.Combine(directory, assemblyName.Name + ".dll");
            if (File.Exists(assemblyPath))
            {
                return Assembly.LoadFrom(assemblyPath);
            }
        }

        return null;
    }
}
