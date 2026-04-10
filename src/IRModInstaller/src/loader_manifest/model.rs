use std::path::{Path, PathBuf};

use semver::Version;
use serde::Deserialize;

use super::read::validate_files;

#[derive(Clone)]
pub struct VersionedManifest {
    pub(super) path: PathBuf,
    pub(super) manifest: LoaderManifest,
    pub(super) version: Version,
    pub(super) min_installer_version: Version,
}

#[derive(Clone, Deserialize)]
#[serde(rename_all = "camelCase")]
pub(super) struct LoaderManifest {
    pub(super) loader_version: String,
    pub(super) game_version: String,
    pub(super) min_installer_version: String,
    pub(super) vanilla_exe_sha256: String,
    pub(super) files: Vec<ManifestFile>,
}

#[derive(Clone, Deserialize)]
#[serde(rename_all = "camelCase")]
pub struct ManifestFile {
    path: String,
    pub(super) sha256: String,
}

impl VersionedManifest {
    pub fn loader_version(&self) -> &str {
        &self.manifest.loader_version
    }

    pub fn min_installer_version(&self) -> &Version {
        &self.min_installer_version
    }

    pub fn game_version(&self) -> &str {
        &self.manifest.game_version
    }

    pub fn vanilla_exe_sha256(&self) -> &str {
        &self.manifest.vanilla_exe_sha256
    }

    pub fn files(&self) -> &[ManifestFile] {
        &self.manifest.files
    }

    pub fn path(&self) -> &Path {
        &self.path
    }

    pub fn validate_payload(&self, payload_root: &Path) -> Result<(), String> {
        validate_files(payload_root, &self.manifest.files)
    }

    pub fn validate_build(&self, build_root: &Path) -> Result<(), String> {
        validate_files(build_root, &self.manifest.files)
    }

    pub fn has_any_file_in(&self, root: &Path) -> bool {
        self.manifest
            .files
            .iter()
            .any(|file| root.join(file.path()).is_file())
    }
}

impl ManifestFile {
    pub fn path(&self) -> &str {
        &self.path
    }
}
