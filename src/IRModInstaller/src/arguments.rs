pub const USAGE_TEXT: &str = "\
Usage:
  interstellar-modder
  interstellar-modder --install
  interstellar-modder --uninstall
";

pub enum Command {
    Interactive,
    Install,
    Uninstall,
}

pub fn parse(args: impl Iterator<Item = String>) -> Result<Command, String> {
    let args: Vec<String> = args.collect();
    match args.as_slice() {
        [] => Ok(Command::Interactive),
        [arg] if arg == "--install" => Ok(Command::Install),
        [arg] if arg == "--uninstall" => Ok(Command::Uninstall),
        _ => Err(USAGE_TEXT.to_string()),
    }
}
