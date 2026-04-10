use std::path::Path;

use semver::Version;

use crate::assembly_patcher;
use crate::install_paths;
use crate::loader_manifest;
use crate::loader_manifest::VersionedManifest;

pub struct InstallState {
    pub target_manifest: VersionedManifest,
    pub installed_manifest: Option<VersionedManifest>,
    pub target_installed: bool,
}

pub enum InteractiveAction {
    Installed,
    Updatable,
}

impl InstallState {
    pub fn has_installed_loader(&self) -> bool {
        self.target_installed || self.installed_manifest.is_some()
    }

    pub fn interactive_action(&self) -> InteractiveAction {
        if self.target_installed
            || self.installed_manifest.as_ref().is_some_and(|manifest| {
                manifest.loader_version() == self.target_manifest.loader_version()
            })
        {
            InteractiveAction::Installed
        } else {
            InteractiveAction::Updatable
        }
    }
}

pub fn inspect(game_root: &Path) -> Result<InstallState, String> {
    let build_root = install_paths::build_root(game_root);
    let payload_root = install_paths::payload_root(game_root);
    let game_path = install_paths::game_executable(&build_root);

    super::file_ops::ensure_directory(&payload_root, "Loader payload")?;
    super::file_ops::ensure_file(&game_path, "Game executable")?;

    let manifests = loader_manifest::read_all(&payload_root)?;
    let target_manifest = loader_manifest::latest(&manifests)
        .ok_or_else(|| "Could not find a loader manifest in Build/interstellar-modder.".to_string())?
        .clone();

    let installer_version = Version::parse(env!("CARGO_PKG_VERSION")).map_err(display_error)?;
    if target_manifest.min_installer_version() > &installer_version {
        return Err(format!(
            "This payload for game version {} requires installer {} or newer, but this installer is {}.",
            target_manifest.game_version(),
            target_manifest.min_installer_version(),
            installer_version
        ));
    }

    target_manifest.validate_payload(&payload_root)?;

    let is_patched = assembly_patcher::is_patched(&build_root)?;
    let has_restore_backup = assembly_patcher::has_restore_backup(&build_root);
    let installed_manifest = manifests
        .iter()
        .rev()
        .find(|manifest| manifest.validate_build(&build_root).is_ok() && is_patched)
        .cloned()
        .or_else(|| loader_manifest::find_partial_in_build(&manifests, &build_root).cloned())
        .or_else(|| {
            if has_restore_backup || is_patched {
                Some(target_manifest.clone())
            } else {
                None
            }
        });

    let target_installed =
        is_patched && has_restore_backup && target_manifest.validate_build(&build_root).is_ok();

    Ok(InstallState {
        target_manifest,
        installed_manifest,
        target_installed,
    })
}

pub fn verify_vanilla_executable(
    game_path: &Path,
    manifest: &VersionedManifest,
) -> Result<(), String> {
    let actual_hash = loader_manifest::hash_file(game_path)?;
    if actual_hash == manifest.vanilla_exe_sha256() {
        Ok(())
    } else {
        Err(format!(
            "IR.exe does not match the expected vanilla hash for loader {}. Expected {}, found {}. Validate the game files and try again.",
            manifest.loader_version(),
            manifest.vanilla_exe_sha256(),
            actual_hash
        ))
    }
}

fn display_error(error: impl std::fmt::Display) -> String {
    error.to_string()
}
