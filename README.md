# Interstellar Modder

Interstellar Modder is a mod loader for Interstellar Rift. It adds support for HarmonyX based C# mods and content mods that overlay files from a mod into the game's virtual file system.

## Install

1. Download the latest `interstellar-modder-<version>.zip` release.
2. Extract it somewhere on your machine.
3. Copy every file in the extracted `interstellar-modder` folder into your Interstellar Rift game folder, overwriting existing files if prompted.

After copying, your game folder should contain:

- `Build/`
- `Content/`
- `framework/`
- `interstellar-modder`
- `interstellar-modder.exe`

Then run the installer:

- On Windows: run `interstellar-modder.exe`
- On Linux: open a terminal in the game directory and run `./interstellar-modder`

The Linux installer is a statically linked Rust binary built for `x86_64-unknown-linux-musl`, it should run on most modern x86_64 distributions, even funky ones like NixOS.

If the loader is already installed, the installer will detect the current state and present you with options:

- If the same loader version is already installed, it offers to reinstall or uninstall.
- If an older loader version is installed and a newer one is present in `Build/interstellar-modder`, it offers update or uninstall.
- If no loader is installed, it installs immediately.

To update the loader, repeat the same steps with a newer release and run the new installer. You do not need to uninstall the previous version first.

## Logs

Loader logs are written to `mods/logs/ir-mod-loader/<timestamp>.log` and `Build/ir-mod-loader-bootstrap.log`. Mod logs are typically written to `mods/logs/<mod author>-<mod name>/`.

## Development

For mod and mod loader development, see the [mod development guide](./mod-development.md).

## Roadmap

Currently the mod loader enables every mod in the `mods/` folder with no guaranteed order or priority. This causes numerous issues, including uncontrolled conflicts when multiple mods override the same content or patch the same game behavior, save incompatibilities when a save depends on mods that are later removed or changed, and no easy way to ensure that a server and its connecting clients are running the same mods.

The plan to address these issues is to introduce mod manifests or mod lists tied to saves and servers. A save or server would declare the exact mods and versions it expects, and the client would compare that manifest against the mods it currently has enabled before loading. If the required set already matches, startup can continue normally. If it does not, the client could check whether the required versions are already installed locally, fetch missing ones from online sources such as GitHub Releases or Thunderstore, if we can get a Thunderstore community, and then restart with the correct mod set enabled. Mods that do not affect compatibility could be marked as client-only so they can remain enabled regardless of the save or server manifest.

It is also planned for servers to broadcast in their metadata that they are modded, so players can see in the server browser whether a server is modded or vanilla before attempting to connect. Servers should also reject vanilla clients with a clear message that the server requires the mod loader and a compatible mod set.
