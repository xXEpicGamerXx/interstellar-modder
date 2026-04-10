use std::fs;
use std::path::Path;

use semver::Version;

use super::hashing::hash_file;
use super::model::{LoaderManifest, ManifestFile, VersionedManifest};

const MANIFEST_PREFIX: &str = "loader-manifest-";
const MANIFEST_SUFFIX: &str = ".json";

pub fn read_all(payload_root: &Path) -> Result<Vec<VersionedManifest>, String> {
    let mut manifests = Vec::new();

    for entry in fs::read_dir(payload_root).map_err(display_error)? {
        let entry = entry.map_err(display_error)?;
        let path = entry.path();
        if !path.is_file() {
            continue;
        }

        let Some(file_name) = path.file_name().and_then(|value| value.to_str()) else {
            continue;
        };

        if !file_name.starts_with(MANIFEST_PREFIX) || !file_name.ends_with(MANIFEST_SUFFIX) {
            continue;
        }

        let manifest = read_manifest(&path)?;
        let version = Version::parse(&manifest.loader_version).map_err(display_error)?;
        let min_installer_version =
            Version::parse(&manifest.min_installer_version).map_err(display_error)?;
        let version_from_name =
            &file_name[MANIFEST_PREFIX.len()..file_name.len() - MANIFEST_SUFFIX.len()];

        if version_from_name != manifest.loader_version {
            return Err(format!(
                "Manifest file name does not match loaderVersion: {}",
                path.display()
            ));
        }

        manifests.push(VersionedManifest {
            path,
            manifest,
            version,
            min_installer_version,
        });
    }

    manifests.sort_by(|left, right| left.version.cmp(&right.version));
    Ok(manifests)
}

pub fn latest(manifests: &[VersionedManifest]) -> Option<&VersionedManifest> {
    manifests.last()
}

pub fn find_partial_in_build<'a>(
    manifests: &'a [VersionedManifest],
    build_root: &Path,
) -> Option<&'a VersionedManifest> {
    manifests
        .iter()
        .rev()
        .find(|manifest| manifest.has_any_file_in(build_root))
}

pub(super) fn validate_files(root: &Path, files: &[ManifestFile]) -> Result<(), String> {
    for file in files {
        let path = root.join(file.path());
        if !path.is_file() {
            return Err(format!("Required file is missing: {}", path.display()));
        }

        let actual_hash = hash_file(&path)?;
        if actual_hash != file.sha256 {
            return Err(format!(
                "Hash mismatch for {}. Expected {}, found {}.",
                path.display(),
                file.sha256,
                actual_hash
            ));
        }
    }

    Ok(())
}

fn read_manifest(path: &Path) -> Result<LoaderManifest, String> {
    let text = fs::read_to_string(path).map_err(display_error)?;
    serde_json::from_str(&text).map_err(display_error)
}

fn display_error(error: impl std::fmt::Display) -> String {
    error.to_string()
}
