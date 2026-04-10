mod file_ops;
mod prompt;
mod state;

use std::fs;
use std::path::PathBuf;

use crate::assembly_patcher;
use crate::install_paths;
use crate::loader_manifest;
use crate::terminal;
use state::{InstallState, InteractiveAction};

enum InteractiveChoice {
    Cancel,
    Reinstall,
    Uninstall,
    Update,
}

pub fn run_interactive() -> Result<(), String> {
    if terminal::relaunch_in_terminal()? {
        return Ok(());
    }

    let is_terminal = terminal::has_terminal();
    let result = run_interactive_inner(is_terminal);

    if is_terminal {
        println!();
        match &result {
            Ok(()) => println!("Complete."),
            Err(error) => {
                eprintln!("Error: {error}");
                eprintln!("Failed.");
            }
        }

        prompt::pause();
    }

    result
}

pub fn install() -> Result<(), String> {
    install_into(install_paths::package_root()?, false)
}

pub fn uninstall() -> Result<(), String> {
    uninstall_from(install_paths::package_root()?)
}

fn run_interactive_inner(is_terminal: bool) -> Result<(), String> {
    let game_root = install_paths::package_root()?;
    let state = state::inspect(&game_root)?;
    if is_terminal {
        println!("interstellar-modder");
        println!("Game root: {}", game_root.display());
        println!();
    }

    if !state.has_installed_loader() || !is_terminal {
        return install_into(game_root, false);
    }

    match state.interactive_action() {
        InteractiveAction::Installed => {
            println!(
                "Loader {} is already installed.",
                state.target_manifest.loader_version()
            );

            match prompt_installed_action()? {
                InteractiveChoice::Reinstall => install_into(game_root, true),
                InteractiveChoice::Uninstall => uninstall_from(game_root),
                InteractiveChoice::Cancel => {
                    println!("Nothing changed.");
                    Ok(())
                }
                InteractiveChoice::Update => Ok(()),
            }
        }
        InteractiveAction::Updatable => {
            let installed_version = state
                .installed_manifest
                .as_ref()
                .map(|manifest| manifest.loader_version())
                .unwrap_or("unknown");

            println!(
                "Loader {} is installed, and loader {} is available.",
                installed_version,
                state.target_manifest.loader_version()
            );

            match prompt_updatable_action()? {
                InteractiveChoice::Update => install_into(game_root, false),
                InteractiveChoice::Uninstall => uninstall_from(game_root),
                InteractiveChoice::Cancel => {
                    println!("Nothing changed.");
                    Ok(())
                }
                InteractiveChoice::Reinstall => Ok(()),
            }
        }
    }
}

fn install_into(game_root: PathBuf, force_reinstall: bool) -> Result<(), String> {
    let state = state::inspect(&game_root)?;
    let build_root = install_paths::build_root(&game_root);
    let game_path = install_paths::game_executable(&build_root);
    let payload_root = install_paths::payload_root(&game_root);

    file_ops::ensure_directory(&game_root, "Game root")?;
    file_ops::ensure_directory(&build_root, "Build root")?;
    file_ops::ensure_directory(&payload_root, "Loader payload")?;
    file_ops::ensure_file(&game_path, "Game executable")?;

    if state.target_installed && !force_reinstall {
        println!(
            "Loader {} is already installed.",
            state.target_manifest.loader_version()
        );
        return Ok(());
    }

    if let Some(installed_manifest) = state.installed_manifest.as_ref() {
        uninstall_manifest(&build_root, installed_manifest)?;
    }

    state::verify_vanilla_executable(&game_path, &state.target_manifest)?;

    println!("Copying loader files...");
    file_ops::copy_manifest_files(&payload_root, &build_root, &state.target_manifest)?;

    fs::create_dir_all(install_paths::mods_directory(&game_root)).map_err(file_ops::display_error)?;
    println!("Configuring game bootstrap...");
    if let Err(error) = assembly_patcher::install(&build_root, state.target_manifest.loader_version()) {
        rollback_failed_install(&build_root, &state);
        return Err(format!("Failed to configure game bootstrap: {error}"));
    }

    println!("Cleaning payload files...");
    loader_manifest::cleanup_payload(&payload_root, &state.target_manifest)?;

    println!("Installed loader.");
    Ok(())
}

fn uninstall_from(game_root: PathBuf) -> Result<(), String> {
    let state = state::inspect(&game_root)?;
    let build_root = install_paths::build_root(&game_root);

    file_ops::ensure_directory(&game_root, "Game root")?;
    file_ops::ensure_directory(&build_root, "Build root")?;

    let Some(installed_manifest) = state.installed_manifest.as_ref() else {
        return Err("The loader is not installed.".to_string());
    };

    uninstall_manifest(&build_root, installed_manifest)?;
    println!("Uninstalled loader.");
    Ok(())
}

fn uninstall_manifest(
    build_root: &std::path::Path,
    manifest: &crate::loader_manifest::VersionedManifest,
) -> Result<(), String> {
    assembly_patcher::uninstall(build_root)?;
    println!("Removing loader files...");
    file_ops::remove_manifest_files(build_root, manifest);
    Ok(())
}

fn rollback_failed_install(build_root: &std::path::Path, state: &InstallState) {
    assembly_patcher::rollback_failed_install(build_root);
    file_ops::remove_manifest_files(build_root, &state.target_manifest);
}

fn prompt_installed_action() -> Result<InteractiveChoice, String> {
    match prompt::read_choice("Choose: [r]einstall, [u]ninstall, [c]ancel (default): ")? {
        Some('r') => Ok(InteractiveChoice::Reinstall),
        Some('u') => Ok(InteractiveChoice::Uninstall),
        Some('c') | None => Ok(InteractiveChoice::Cancel),
        _ => Ok(InteractiveChoice::Cancel),
    }
}

fn prompt_updatable_action() -> Result<InteractiveChoice, String> {
    match prompt::read_choice("Choose: [u]pdate, [x] uninstall, [c]ancel (default): ")? {
        Some('u') => Ok(InteractiveChoice::Update),
        Some('x') => Ok(InteractiveChoice::Uninstall),
        Some('c') | None => Ok(InteractiveChoice::Cancel),
        _ => Ok(InteractiveChoice::Cancel),
    }
}
