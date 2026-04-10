use std::io;
use std::io::Write;

pub fn read_choice(prompt: &str) -> Result<Option<char>, String> {
    print!("{prompt}");
    flush_stdout()?;
    let mut answer = String::new();
    io::stdin().read_line(&mut answer).map_err(display_error)?;
    let trimmed = answer.trim();
    if trimmed.is_empty() {
        return Ok(None);
    }

    Ok(trimmed.chars().next().map(|value| value.to_ascii_lowercase()))
}

pub fn pause() {
    print!("Press Enter to close...");
    let _ = flush_stdout();
    let mut answer = String::new();
    let _ = io::stdin().read_line(&mut answer);
}

fn flush_stdout() -> Result<(), String> {
    io::stdout().flush().map_err(display_error)
}

fn display_error(error: impl std::fmt::Display) -> String {
    error.to_string()
}
