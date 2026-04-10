use std::fs;
use std::path::Path;

use crate::assembly_patcher::ToolResult;
use crate::install_paths;

const MANAGER_TYPE: &str = "IRModBootstrap.LoaderAppDomainManager";
const MANAGER_ASSEMBLY: &str = "IRModBootstrap";

pub fn install(build_root: &Path, _loader_version: &str) -> ToolResult<()> {
    let config_path = install_paths::game_config(build_root);
    let backup_path = install_paths::backup_config(build_root);

    ensure_file(&config_path, "Game config")?;
    ensure_file(&install_paths::loader_assembly(build_root), "Loader assembly")?;
    ensure_file(&install_paths::bootstrap_assembly(build_root), "Bootstrap assembly")?;

    if is_patched(build_root)? {
        return Ok(());
    }

    if !backup_path.is_file() {
        fs::copy(&config_path, &backup_path).map_err(display_error)?;
    }

    let original = fs::read(&config_path).map_err(display_error)?;
    let patched = patch_config(&original)?;
    fs::write(&config_path, patched).map_err(display_error)?;
    Ok(())
}

pub fn is_patched(build_root: &Path) -> ToolResult<bool> {
    let config_path = install_paths::game_config(build_root);
    let config = fs::read_to_string(&config_path).map_err(display_error)?;
    Ok(config.contains(MANAGER_TYPE) && config.contains(MANAGER_ASSEMBLY))
}

pub fn uninstall(build_root: &Path) -> ToolResult<()> {
    let config_path = install_paths::game_config(build_root);
    let backup_path = install_paths::backup_config(build_root);

    if backup_path.is_file() {
        println!("Restoring config backup...");
        fs::copy(&backup_path, &config_path).map_err(display_error)?;
        fs::remove_file(&backup_path).map_err(display_error)?;
    }

    Ok(())
}

pub fn rollback_failed_install(build_root: &Path) {
    let config_path = install_paths::game_config(build_root);
    let backup_path = install_paths::backup_config(build_root);

    if backup_path.is_file() {
        let _ = fs::copy(&backup_path, &config_path);
        let _ = fs::remove_file(&backup_path);
    }
}

pub fn has_restore_backup(build_root: &Path) -> bool {
    install_paths::backup_config(build_root).is_file()
}

fn patch_config(original: &[u8]) -> ToolResult<Vec<u8>> {
    let (has_bom, text) = decode_utf8(original)?;
    if text.contains(MANAGER_TYPE) && text.contains(MANAGER_ASSEMBLY) {
        return Ok(original.to_vec());
    }

    let newline = if text.contains("\r\n") { "\r\n" } else { "\n" };
    let insertion = format!(
        "    <appDomainManagerAssembly value=\"{MANAGER_ASSEMBLY}\" />{newline}    <appDomainManagerType value=\"{MANAGER_TYPE}\" />{newline}"
    );
    let patched = if let Some(index) = text.find("<runtime>") {
        let insertion_index = index + "<runtime>".len();
        let mut patched = String::with_capacity(text.len() + insertion.len());
        patched.push_str(&text[..insertion_index]);
        patched.push_str(newline);
        patched.push_str(&insertion);
        patched.push_str(&text[insertion_index..]);
        patched
    } else {
        return Err("Could not find <runtime> in IR.exe.config.".to_string());
    };

    let mut bytes = Vec::new();
    if has_bom {
        bytes.extend_from_slice(&[0xEF, 0xBB, 0xBF]);
    }
    bytes.extend_from_slice(patched.as_bytes());
    Ok(bytes)
}

fn decode_utf8(bytes: &[u8]) -> ToolResult<(bool, String)> {
    let has_bom = bytes.starts_with(&[0xEF, 0xBB, 0xBF]);
    let content = if has_bom { &bytes[3..] } else { bytes };
    let text = String::from_utf8(content.to_vec()).map_err(display_error)?;
    Ok((has_bom, text))
}

fn ensure_file(path: &Path, label: &str) -> ToolResult<()> {
    if path.is_file() {
        Ok(())
    } else {
        Err(format!("{label} does not exist: {}", path.display()))
    }
}

fn display_error(error: impl std::fmt::Display) -> String {
    error.to_string()
}
