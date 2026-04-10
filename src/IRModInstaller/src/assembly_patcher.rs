#[cfg(target_os = "linux")]
mod linux;
#[cfg(not(target_os = "linux"))]
mod windows;

use std::path::Path;

type ToolResult<T> = std::result::Result<T, String>;

pub fn install(build_root: &Path, loader_version: &str) -> ToolResult<()> {
    install_impl(build_root, loader_version)
}

pub fn is_patched(build_root: &Path) -> ToolResult<bool> {
    is_patched_impl(build_root)
}

pub fn uninstall(build_root: &Path) -> ToolResult<()> {
    uninstall_impl(build_root)
}

pub fn rollback_failed_install(build_root: &Path) {
    rollback_failed_install_impl(build_root);
}

pub fn has_restore_backup(build_root: &Path) -> bool {
    has_restore_backup_impl(build_root)
}

#[cfg(target_os = "linux")]
fn install_impl(build_root: &Path, loader_version: &str) -> ToolResult<()> {
    linux::install(build_root, loader_version)
}

#[cfg(not(target_os = "linux"))]
fn install_impl(build_root: &Path, loader_version: &str) -> ToolResult<()> {
    windows::install(build_root, loader_version)
}

#[cfg(target_os = "linux")]
fn is_patched_impl(build_root: &Path) -> ToolResult<bool> {
    linux::is_patched(build_root)
}

#[cfg(not(target_os = "linux"))]
fn is_patched_impl(build_root: &Path) -> ToolResult<bool> {
    windows::is_patched(build_root)
}

#[cfg(target_os = "linux")]
fn uninstall_impl(build_root: &Path) -> ToolResult<()> {
    linux::uninstall(build_root)
}

#[cfg(not(target_os = "linux"))]
fn uninstall_impl(build_root: &Path) -> ToolResult<()> {
    windows::uninstall(build_root)
}

#[cfg(target_os = "linux")]
fn rollback_failed_install_impl(build_root: &Path) {
    linux::rollback_failed_install(build_root);
}

#[cfg(not(target_os = "linux"))]
fn rollback_failed_install_impl(build_root: &Path) {
    windows::rollback_failed_install(build_root);
}

#[cfg(target_os = "linux")]
fn has_restore_backup_impl(build_root: &Path) -> bool {
    linux::has_restore_backup(build_root)
}

#[cfg(not(target_os = "linux"))]
fn has_restore_backup_impl(build_root: &Path) -> bool {
    windows::has_restore_backup(build_root)
}
