use std::env;
use std::path::{Path, PathBuf};

pub fn build_root(game_root: &Path) -> PathBuf {
    game_root.join("Build")
}

pub fn package_root() -> Result<PathBuf, String> {
    let executable = env::current_exe().map_err(|error| error.to_string())?;
    let root = executable
        .parent()
        .ok_or_else(|| "Could not find the installer directory.".to_string())?;

    if payload_root(root).is_dir() {
        Ok(root.to_path_buf())
    } else {
        Err("Could not find Build/interstellar-modder next to the installer.".to_string())
    }
}

pub fn game_executable(build_root: &Path) -> PathBuf {
    build_root.join("IR.exe")
}

#[cfg(target_os = "linux")]
pub fn backup_executable(build_root: &Path) -> PathBuf {
    build_root.join("IR.exe.irmodloader.bak")
}

#[cfg(not(target_os = "linux"))]
pub fn game_config(build_root: &Path) -> PathBuf {
    build_root.join("IR.exe.config")
}

#[cfg(not(target_os = "linux"))]
pub fn backup_config(build_root: &Path) -> PathBuf {
    build_root.join("IR.exe.config.irmodloader.bak")
}

pub fn loader_assembly(build_root: &Path) -> PathBuf {
    build_root.join("IRModLoader.dll")
}

#[cfg(not(target_os = "linux"))]
pub fn bootstrap_assembly(build_root: &Path) -> PathBuf {
    build_root.join("IRModBootstrap.dll")
}

pub fn payload_root(game_root: &Path) -> PathBuf {
    build_root(game_root).join("interstellar-modder")
}

pub fn mods_directory(game_root: &Path) -> PathBuf {
    game_root.join("mods")
}
