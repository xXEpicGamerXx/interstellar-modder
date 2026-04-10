use std::collections::HashSet;
use std::fs;
use std::path::{Path, PathBuf};

use super::VersionedManifest;

pub fn cleanup_payload(payload_root: &Path, keep: &VersionedManifest) -> Result<(), String> {
    let mut keep_paths = HashSet::new();
    keep_paths.insert(keep.path().to_path_buf());
    for file in keep.files() {
        keep_paths.insert(payload_root.join(file.path()));
    }

    remove_unlisted_files(payload_root, &keep_paths)?;
    remove_empty_directories(payload_root)?;
    Ok(())
}

fn remove_unlisted_files(root: &Path, keep_paths: &HashSet<PathBuf>) -> Result<(), String> {
    for entry in fs::read_dir(root).map_err(display_error)? {
        let entry = entry.map_err(display_error)?;
        let path = entry.path();
        if path.is_dir() {
            remove_unlisted_files(&path, keep_paths)?;
            continue;
        }

        if !keep_paths.contains(&path) {
            fs::remove_file(path).map_err(display_error)?;
        }
    }

    Ok(())
}

fn remove_empty_directories(root: &Path) -> Result<(), String> {
    for entry in fs::read_dir(root).map_err(display_error)? {
        let entry = entry.map_err(display_error)?;
        let path = entry.path();
        if !path.is_dir() {
            continue;
        }

        remove_empty_directories(&path)?;
        if fs::read_dir(&path).map_err(display_error)?.next().is_none() {
            fs::remove_dir(&path).map_err(display_error)?;
        }
    }

    Ok(())
}

fn display_error(error: impl std::fmt::Display) -> String {
    error.to_string()
}
