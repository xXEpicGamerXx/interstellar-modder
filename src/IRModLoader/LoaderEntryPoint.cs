using System;
namespace IRModLoader;

public static class LoaderEntryPoint
{
    public static void Initialize()
    {
        LoaderBootstrap.Initialize();
    }

    public static void InitializeAndInvokeOriginal(int entryPointToken, string[] args)
    {
        Initialize();

        var entryAssembly = System.Reflection.Assembly.GetEntryAssembly();
        if (entryAssembly == null)
        {
            throw new InvalidOperationException("Could not resolve the entry assembly.");
        }

        var originalEntryPoint = entryAssembly.ManifestModule.ResolveMethod(entryPointToken);
        if (originalEntryPoint == null)
        {
            throw new InvalidOperationException(
                $"Could not resolve original entry point token 0x{entryPointToken:X8}.");
        }

        originalEntryPoint.Invoke(null, new object[] { args });
    }
}
