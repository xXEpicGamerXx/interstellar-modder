namespace IRModLoader.Mods;

internal sealed class DiscoveredMod(
    string modId,
    string version,
    string directoryPath,
    string manifestPath,
    string? assemblyPath,
    string? entryType,
    ModInitializationPhase? initializationPhase)
{
    public string ModId { get; } = modId;
    public string Version { get; } = version;
    public string DirectoryPath { get; } = directoryPath;
    public string ManifestPath { get; } = manifestPath;
    public string? AssemblyPath { get; } = assemblyPath;
    public string? EntryType { get; } = entryType;
    public ModInitializationPhase? InitializationPhase { get; } = initializationPhase;

    public bool HasManagedEntryPoint =>
        !string.IsNullOrWhiteSpace(AssemblyPath)
        && !string.IsNullOrWhiteSpace(EntryType)
        && InitializationPhase.HasValue;
}
