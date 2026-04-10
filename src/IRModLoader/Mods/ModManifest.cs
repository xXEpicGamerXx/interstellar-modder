using System.Runtime.Serialization;

namespace IRModLoader.Mods;

[DataContract]
internal sealed class ModManifest
{
    [DataMember(Name = "id")]
    public string Id { get; set; } = string.Empty;

    [DataMember(Name = "version")]
    public string Version { get; set; } = string.Empty;

    [DataMember(Name = "entryAssembly")]
    public string? EntryAssembly { get; set; }

    [DataMember(Name = "entryType")]
    public string? EntryType { get; set; }

    [DataMember(Name = "initialization")]
    public string? Initialization { get; set; }
}
