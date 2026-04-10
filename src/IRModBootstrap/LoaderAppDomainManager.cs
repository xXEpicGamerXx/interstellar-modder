using System;
using System.IO;
using System.Reflection;

namespace IRModBootstrap;

public sealed class LoaderAppDomainManager : AppDomainManager
{
    private const string BootstrapLogName = "ir-mod-loader-bootstrap.log";
    private const string GameAssemblyName = "IR";
    private const string LoaderAssemblyFileName = "IRModLoader.dll";
    private const string LoaderTypeName = "IRModLoader.LoaderEntryPoint";
    private const string LoaderInitializeMethodName = "Initialize";

    private static bool _isInitialized;

    public override void InitializeNewDomain(AppDomainSetup appDomainInfo)
    {
        base.InitializeNewDomain(appDomainInfo);

        AppDomain.CurrentDomain.UnhandledException += CurrentDomainOnUnhandledException;
        AppDomain.CurrentDomain.AssemblyLoad += CurrentDomainOnAssemblyLoad;
        TryWriteBootstrapFallback("LoaderAppDomainManager.InitializeNewDomain entered.");
        TryInitializeFromLoadedAssemblies();
        TryWriteBootstrapFallback("LoaderAppDomainManager.InitializeNewDomain completed.");
    }

    private static void CurrentDomainOnAssemblyLoad(object sender, AssemblyLoadEventArgs e)
    {
        var assemblyName = e.LoadedAssembly.GetName().Name;
        if (!string.Equals(assemblyName, GameAssemblyName, StringComparison.Ordinal))
        {
            return;
        }

        TryWriteBootstrapFallback($"Observed game assembly load: {assemblyName}");
        TryInitializeLoader();
    }

    private static void TryInitializeFromLoadedAssemblies()
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var assemblyName = assembly.GetName().Name;
            if (string.Equals(assemblyName, GameAssemblyName, StringComparison.Ordinal))
            {
                TryWriteBootstrapFallback($"Game assembly already loaded: {assemblyName}");
                TryInitializeLoader();
                return;
            }
        }
    }

    private static void TryInitializeLoader()
    {
        if (_isInitialized)
        {
            return;
        }

        _isInitialized = true;
        AppDomain.CurrentDomain.AssemblyLoad -= CurrentDomainOnAssemblyLoad;

        try
        {
            var loaderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, LoaderAssemblyFileName);
            var loaderAssembly = Assembly.LoadFrom(loaderPath);
            var loaderType = loaderAssembly.GetType(LoaderTypeName, throwOnError: true);
            var initializeMethod = loaderType.GetMethod(
                LoaderInitializeMethodName,
                BindingFlags.Public | BindingFlags.Static);

            if (initializeMethod is null)
            {
                throw new MissingMethodException(LoaderTypeName, LoaderInitializeMethodName);
            }

            initializeMethod.Invoke(null, null);
            TryWriteBootstrapFallback("Loader initialized from AppDomainManager.");
        }
        catch (Exception ex)
        {
            TryWriteBootstrapFallback(ex.ToString());
            throw;
        }
    }

    private static void CurrentDomainOnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        TryWriteBootstrapFallback($"Unhandled exception: {e.ExceptionObject}");
    }

    private static void TryWriteBootstrapFallback(string message)
    {
        try
        {
            var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, BootstrapLogName);
            File.AppendAllText(path, $"[{DateTime.Now:O}] {message}{Environment.NewLine}");
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
