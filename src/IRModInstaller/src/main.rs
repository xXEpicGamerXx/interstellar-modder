mod arguments;
mod assembly_patcher;
mod install_paths;
mod installer;
mod loader_manifest;
mod terminal;

use arguments::Command;

fn main() {
    if let Err(error) = run() {
        eprintln!("{error}");
        std::process::exit(1);
    }
}

fn run() -> Result<(), String> {
    match arguments::parse(std::env::args().skip(1))? {
        Command::Interactive => installer::run_interactive(),
        Command::Install => installer::install(),
        Command::Uninstall => installer::uninstall(),
    }
}
