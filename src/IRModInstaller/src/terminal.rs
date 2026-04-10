use std::env;
use std::io::{self, IsTerminal};
use std::process::Command;

const CHILD_ENV: &str = "INTERSTELLAR_MODDER_IN_TERMINAL";

pub fn has_terminal() -> bool {
    io::stdin().is_terminal() && io::stdout().is_terminal()
}

pub fn relaunch_in_terminal() -> Result<bool, String> {
    if has_terminal() || env::var_os(CHILD_ENV).is_some() {
        return Ok(false);
    }

    relaunch_platform()
}

#[cfg(target_os = "windows")]
fn relaunch_platform() -> Result<bool, String> {
    let executable = env::current_exe().map_err(display_error)?;
    Command::new("cmd.exe")
        .arg("/c")
        .arg(executable)
        .env(CHILD_ENV, "1")
        .spawn()
        .map_err(display_error)?;
    Ok(true)
}

#[cfg(target_os = "linux")]
fn relaunch_platform() -> Result<bool, String> {
    let executable = env::current_exe().map_err(display_error)?;

    for name in ["TERMINAL", "TERMINAL_EMULATOR", "TERM_PROGRAM"] {
        if let Some(terminal) = env::var_os(name) {
            if spawn(&terminal.to_string_lossy(), &["-e"], &executable) {
                return Ok(true);
            }
        }
    }

    Ok(false)
}

#[cfg(not(any(target_os = "windows", target_os = "linux")))]
fn relaunch_platform() -> Result<bool, String> {
    Ok(false)
}

#[cfg(target_os = "linux")]
fn spawn(program: &str, prefix_args: &[&str], executable: &std::path::Path) -> bool {
    let mut command = Command::new(program);
    command.args(prefix_args);
    command.arg(executable);
    command.env(CHILD_ENV, "1");
    command.spawn().is_ok()
}

fn display_error(error: impl std::fmt::Display) -> String {
    error.to_string()
}
