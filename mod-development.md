# Mod Development Guide

This guide is for creating Interstellar Rift mods that run on Interstellar Modder.

An example mod exists at [ir-example-mod](https://github.com/xXEpicGamerXx/ir-example-mod).

## Overview

There are three main parts in this repo:

- `IRModLoader`
  The loader installed into the game.
- `IRModInstaller`
  The installer used to install or uninstall the loader on the game.
- `IRModTool`
  The development tool used to export references and decompiled game code from a local game install.

## Prerequisites

For normal mod development you will need:

- a local Interstellar Rift install
- Interstellar Modder installed into that game copy
- the `interstellar-modder` repo, so you can run `IRModTool`
- the .NET 8 SDK, which is used to run `IRModTool`
- NuGet

The recommended way to get the tooling needed for `IRModTool` and loader development is to use the Nix dev shell from this repo:

```
nix develop
```


## Exporting References

`IRModTool` exports the files a mod project needs to compile against the game.

Show help:

```bash
dotnet run --project src/IRModTool -- --help
```

Export references and decompiled source:

```bash
dotnet run --project src/IRModTool -- export \
  --game-root "/path/to/Interstellar Rift" \
  --export-root "/path/to/interstellar-rift-export"
```

The export output contains:

- `references/`
  Assemblies your mod compiles against.
- `decompiled/`
  Decompiled game code for browsing.
- `InterstellarRift.References.props`
  An MSBuild props file that makes it easy to reference the exported assemblies from a mod project.

The export uses the committed file `src/IRModTool/Resources/baseline.json` to validate the export and ignore extra files.
If `IR.exe` is modified and `IR.exe.irmodloader.bak` matches the baseline that is used in its place.

## Setting Up A Mod Project

The usual project setup is:

1. create a C# project targeting `.NET Framework 4.7.2`
2. import `InterstellarRift.References.props`
3. reference `IRModLoader.dll` if you want to use loader helpers
4. build your mod into a folder layout the loader can consume

### Referencing The Export

Minimal project example:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net472</TargetFramework>
    <Nullable>enable</Nullable>
    <LangVersion>latest</LangVersion>
  </PropertyGroup>

  <Import Project="/absolute/path/to/interstellar-rift-export/InterstellarRift.References.props" />

  <ItemGroup>
    <PackageReference Include="HarmonyX" Version="2.16.1" />
    <PackageReference Include="Microsoft.NETFramework.ReferenceAssemblies.net472" Version="1.0.3" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

For a per-machine setup, use a local override file instead of hardcoding an absolute path in the project:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <Import Project="Local.props" Condition="Exists('Local.props')" />

  <PropertyGroup>
    <TargetFramework>net472</TargetFramework>
    <Nullable>enable</Nullable>
    <LangVersion>latest</LangVersion>
    <InterstellarRiftExportRoot Condition="'$(InterstellarRiftExportRoot)' == ''">../interstellar-rift-export</InterstellarRiftExportRoot>
  </PropertyGroup>

  <Import Project="$(InterstellarRiftExportRoot)/InterstellarRift.References.props" />

  <ItemGroup>
    <PackageReference Include="HarmonyX" Version="2.16.1" />
    <PackageReference Include="Microsoft.NETFramework.ReferenceAssemblies.net472" Version="1.0.3" PrivateAssets="all" />
  </ItemGroup>
</Project>
```

Example `Local.props`:

```xml
<Project>
  <PropertyGroup>
    <InterstellarRiftExportRoot>../interstellar-rift-export</InterstellarRiftExportRoot>
  </PropertyGroup>
</Project>
```

That is the pattern used by [ir-example-mod](https://github.com/xXEpicGamerXx/ir-example-mod).

## Mod Structure

A mod can contain code and content files, both are optional.

Every mod must have a `mod.json` file at its root. Beyond that, a mod may include:

- an assembly and entry point
- files under `Content/`
- files under `framework/content/`
- any additional files the mod wants to ship alongside itself

Typical examples:

```
my-mod/
├── mod.json
├── MyMod.dll
├── config.json
├── Content/
│   └── Shaders/
└── framework/
    └── content/
```

```
my-mod/
├── mod.json
└── Content/
    └── Materials/
```

```
my-mod/
├── mod.json
└── MyMod.dll
```

## mod.json

Every mod needs a `mod.json` file at its root.

The smallest valid manifest is:

```json
{
  "id": "author/my-mod",
  "version": "1.0.0"
}
```

If your mod has a C# entry point, add:

```json
{
  "id": "author/my-mod",
  "version": "1.0.0",
  "entryAssembly": "MyMod.dll",
  "entryType": "MyMod.EntryPoint",
  "initialization": "late"
}
```

Rules:

- `id` is required
- `version` is required
- `entryAssembly`, `entryType`, and `initialization` must either all be present or all be omitted
- `initialization` must be `early` or `late`
- `id` must use exactly two segments: `author/mod`
- `id` may only contain lowercase `a-z`, `0-9`, `_`, and `-`
- `version` must use `major.minor.patch`

If an entry point is configured, the loader loads the configured assembly and calls a static `Initialize()` method on the configured type.

Example:

```csharp
namespace MyMod;

internal static class EntryPoint
{
    public static void Initialize()
    {
        // Your startup logic here.
    }
}
```

### Initialization Phases

- `early`
  Runs during loader bootstrap, before the game continues normal startup.
- `late`
  Runs after `Game.Program.Init` completes. This provides a more stable game state.

Use `late` unless you have a specific reason to run earlier.

## Content Files

If your mod includes content files, place them under:

- `Content/`
- `framework/content/`

These directories are mounted as overlays into the game's content file system during startup. That lets a mod provide files at the same content paths the game already requests.

This works well for many file-based overrides such as shader fixes, material overrides, texture swaps, and other content files that the game resolves through its mounted file system.

It currently does not cover every content access path in the game. Some systems still access files directly from disk rather than through the mounted file system. In particular, scene and texture handling are not fully covered yet, and language files are often accessed directly as well. When that happens, the fallback is to patch the relevant access path in code rather than relying on the overlay system alone. Support for scenes and textures is planned, support for language files is not planned.

## Additional Files And Config Files

A mod can also ship additional files next to `mod.json`, such as configuration files.

The simplest way to find files in the mod's own folder is to resolve paths relative to the assembly location:

```csharp
using System.IO;
using System.Reflection;

var modDirectory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!;
var configPath = Path.Combine(modDirectory, "config.json");
```

## Logging

The loader writes its own logs to:

- `mods/logs/ir-mod-loader/<timestamp>.log`

The recommended place for mods to write logs is:

- `mods/logs/<author>-<mod>/`

The loader exposes a helper for getting that directory:

```csharp
using IRModLoader;

var logDirectory = ModPaths.GetLogDirectory("author/my-mod");
```

`ModPaths.GetLogDirectory(...)` creates and returns that directory.

When testing, always check the loader log first. It will tell you whether:

- your manifest was read
- your managed entry point loaded successfully
- your content overlay directories were mounted
- a mod zip was extracted or rejected

## Packaging

The loader accepts mods either as folders or zip files.

Valid zip layouts are:

- `mod.json` at the zip root
- one top-level folder containing `mod.json`

On startup, the loader extracts valid zips in `mods/` into a folder named:

- `<author>-<mod>-<version>`

After a successful extraction, the original zip is removed.
