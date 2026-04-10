use std::fs;
use std::path::Path;

use sha2::{Digest, Sha256};

pub fn hash_file(path: &Path) -> Result<String, String> {
    let bytes = fs::read(path).map_err(display_error)?;
    let mut hasher = Sha256::new();
    hasher.update(&bytes);
    Ok(hex::encode_upper(hasher.finalize()))
}

fn display_error(error: impl std::fmt::Display) -> String {
    error.to_string()
}
