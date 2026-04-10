use std::fs;
use std::path::Path;

use crate::loader_manifest::VersionedManifest;

pub fn copy_manifest_files(
    payload_root: &Path,
    build_root: &Path,
    manifest: &VersionedManifest,
) -> Result<(), String> {
    for file in manifest.files() {
        let source_path = payload_root.join(file.path());
        let destination_path = build_root.join(file.path());
        ensure_file(&source_path, "Loader payload file")?;

        if let Some(directory) = destination_path.parent() {
            fs::create_dir_all(directory).map_err(display_error)?;
        }

        fs::copy(source_path, destination_path).map_err(display_error)?;
    }

    Ok(())
}

pub fn remove_manifest_files(build_root: &Path, manifest: &VersionedManifest) {
    for file in manifest.files() {
        let path = build_root.join(file.path());
        if path.is_file() {
            let _ = fs::remove_file(path);
        }
    }
}

pub fn ensure_directory(path: &Path, label: &str) -> Result<(), String> {
    if path.is_dir() {
        Ok(())
    } else {
        Err(format!("{label} does not exist: {}", path.display()))
    }
}

pub fn ensure_file(path: &Path, label: &str) -> Result<(), String> {
    if path.is_file() {
        Ok(())
    } else {
        Err(format!("{label} does not exist: {}", path.display()))
    }
}

pub fn display_error(error: impl std::fmt::Display) -> String {
    error.to_string()
}
