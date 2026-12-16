//! The Fan-Made Patch by Executor_, which this edition of the mod is built for.
//!
//! The patch replaces the game's Assembly-CSharp.dll, and the mod calls code that
//! only exists there. It is not ours to ship, and Nexus Mods wants a login before
//! it hands out a file. So the user downloads it with their own browser, and we do
//! the rest: find it among the downloads and put it into the game.
//!
//! It comes as two flat zips: the dll, which the mod needs, and texts, which only
//! correct what the game says and go in when the user has them. A third one on the
//! same page is for Xbox Game Pass and must not go into a Steam or GOG game;
//! it is the one that also holds Assembly-CSharp-firstpass.dll.

use super::paths;
use std::fs;
use std::io::Read;
use std::path::{Path, PathBuf};

pub const DOWNLOAD_URL: &str = "https://www.nexusmods.com/wasteland2/mods/93?tab=files";

const DLL: &str = "Assembly-CSharp.dll";
const GAME_PASS_DLL: &str = "Assembly-CSharp-firstpass.dll";
const ENGLISH_TEXTS: &str = "main_en2.txt";

/// A class that the patch adds; .NET keeps the names of classes as plain text.
const MARKER: &[u8] = b"ModdingOptionsPanel";

/// The patch is a few megabytes; larger downloads need no looking into.
const LARGEST_ARCHIVE: u64 = 50 * 1024 * 1024;

#[derive(Clone, Copy, PartialEq)]
enum Part {
    Dll,
    Texts,
}

impl Part {
    fn folder(self, data: &Path) -> PathBuf {
        match self {
            Part::Dll => data.join("Managed"),
            Part::Texts => data.join("StreamingAssets").join("Localization"),
        }
    }

    fn is_installed(self, data: &Path) -> bool {
        match self {
            Part::Dll => fs::read(self.folder(data).join(DLL)).is_ok_and(|bytes| is_patched(&bytes)),
            Part::Texts => self.folder(data).join(ENGLISH_TEXTS).is_file(),
        }
    }

    /// Whether an archive with these files is this part.
    fn is_in(self, names: &[String]) -> bool {
        let has = |name: &str| names.iter().any(|each| each.eq_ignore_ascii_case(name));
        match self {
            Part::Dll => has(DLL) && !has(GAME_PASS_DLL),
            Part::Texts => has(ENGLISH_TEXTS),
        }
    }
}

pub fn is_present(game_dir: &Path) -> bool {
    data_dir(game_dir).is_some_and(|data| Part::Dll.is_installed(&data))
}

/// What the user has to do about it, or None when there's nothing to say.
pub fn advice(present: bool) -> Option<String> {
    (!present).then(|| {
        format!(
            "The Fan-Made Patch is not in the game, and the mod needs it. Download the file \
             DC Patch - Steam or GOG from {DOWNLOAD_URL} with your browser, with a free Nexus \
             Mods account, and choose Install again. The installer finds it in your Downloads \
             folder and puts it into the game."
        )
    })
}

/// Put what is missing into the game from the newest downloads that hold it.
/// Returns the archives it used.
pub fn install_from_downloads(game_dir: &Path) -> Result<Vec<PathBuf>, String> {
    match dirs::download_dir() {
        Some(downloads) => install_from(&downloads, game_dir),
        None => Ok(Vec::new()),
    }
}

/// Explorer hands the address to the user's own browser without our elevation.
pub fn open_download_page() {
    let _ = std::process::Command::new("explorer.exe").arg(DOWNLOAD_URL).spawn();
}

fn install_from(downloads: &Path, game_dir: &Path) -> Result<Vec<PathBuf>, String> {
    let data = data_dir(game_dir).ok_or("the game's data folder was not found")?;
    let archives = newest_archives(downloads);
    let mut used = Vec::new();
    for part in [Part::Dll, Part::Texts] {
        if part.is_installed(&data) {
            continue;
        }
        for archive in &archives {
            if part.is_in(&names_in(archive)) && unpack(archive, part, &data)? {
                used.push(archive.clone());
                break;
            }
        }
    }
    Ok(used)
}

fn data_dir(game_dir: &Path) -> Option<PathBuf> {
    paths::GAME_EXES
        .iter()
        .map(|exe| game_dir.join(format!("{}_Data", exe.trim_end_matches(".exe"))))
        .find(|data| data.is_dir())
}

fn is_patched(dll: &[u8]) -> bool {
    dll.windows(MARKER.len()).any(|part| part == MARKER)
}

fn newest_archives(folder: &Path) -> Vec<PathBuf> {
    let mut archives: Vec<_> = fs::read_dir(folder)
        .into_iter()
        .flatten()
        .flatten()
        .filter_map(|entry| {
            let path = entry.path();
            let info = entry.metadata().ok()?;
            let is_zip = path.extension()?.eq_ignore_ascii_case("zip");
            (is_zip && info.len() < LARGEST_ARCHIVE).then_some((info.modified().ok()?, path))
        })
        .collect();
    archives.sort();
    archives.into_iter().rev().map(|(_, path)| path).collect()
}

/// The files in an archive without their folders; none when it cannot be read.
fn names_in(archive: &Path) -> Vec<String> {
    let Some(zip) = open(archive) else {
        return Vec::new();
    };
    zip.file_names().map(|name| file_name(name).to_string()).collect()
}

fn open(archive: &Path) -> Option<zip::ZipArchive<fs::File>> {
    zip::ZipArchive::new(fs::File::open(archive).ok()?).ok()
}

fn file_name(entry: &str) -> &str {
    entry.rsplit(['/', '\\']).next().unwrap_or(entry)
}

/// False, with nothing written, when the dll in it is not the patched one.
fn unpack(archive: &Path, part: Part, data: &Path) -> Result<bool, String> {
    let mut zip = open(archive).ok_or_else(|| format!("cannot read {}", archive.display()))?;
    let folder = part.folder(data);
    fs::create_dir_all(&folder).map_err(|e| format!("mkdir {}: {e}", folder.display()))?;
    for i in 0..zip.len() {
        let mut entry = zip.by_index(i).map_err(|e| format!("zip entry {i}: {e}"))?;
        let name = file_name(entry.name()).to_string();
        let wanted = match part {
            Part::Dll => name.eq_ignore_ascii_case(DLL),
            Part::Texts => name.to_lowercase().ends_with(".txt"),
        };
        if !wanted {
            continue;
        }
        let mut bytes = Vec::new();
        entry.read_to_end(&mut bytes).map_err(|e| format!("unpack {name}: {e}"))?;
        if part == Part::Dll && !is_patched(&bytes) {
            return Ok(false);
        }
        let target = folder.join(&name);
        fs::write(&target, bytes).map_err(|e| format!("write {}: {e}", target.display()))?;
    }
    Ok(true)
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::io::Write;

    fn zip_with(path: &Path, files: &[(&str, &str)]) {
        let mut zip = zip::ZipWriter::new(fs::File::create(path).unwrap());
        for (name, text) in files {
            zip.start_file(*name, zip::write::SimpleFileOptions::default()).unwrap();
            zip.write_all(text.as_bytes()).unwrap();
        }
        zip.finish().unwrap();
    }

    #[test]
    fn puts_both_parts_of_the_patch_into_the_game_and_nothing_else() {
        let dir = std::env::temp_dir().join(format!("wl2-fan-patch-test-{}", std::process::id()));
        let (game, downloads) = (dir.join("Build"), dir.join("Downloads"));
        let managed = game.join("WL2_Data").join("Managed");
        fs::create_dir_all(&managed).unwrap();
        fs::create_dir_all(&downloads).unwrap();
        fs::write(managed.join(DLL), "original").unwrap();
        assert!(!is_present(&game));

        // Nothing that fits: another mod, a broken file, and the edition for Game Pass.
        zip_with(&downloads.join("other.zip"), &[("readme.txt", "hello")]);
        zip_with(&downloads.join("unpatched.zip"), &[(DLL, "another mod")]);
        zip_with(&downloads.join("gamepass.zip"), &[(DLL, "ModdingOptionsPanel"), (GAME_PASS_DLL, "x")]);
        fs::write(downloads.join("broken.zip"), "no zip").unwrap();
        assert!(install_from(&downloads, &game).unwrap().is_empty());
        assert_eq!(fs::read_to_string(managed.join(DLL)).unwrap(), "original");

        zip_with(&downloads.join("DC Patch.zip"), &[(DLL, "..ModdingOptionsPanel..")]);
        assert_eq!(install_from(&downloads, &game).unwrap().len(), 1);
        assert!(is_present(&game));

        zip_with(&downloads.join("Localization.zip"), &[(ENGLISH_TEXTS, "en"), ("Main_de2.txt", "de")]);
        assert_eq!(install_from(&downloads, &game).unwrap().len(), 1);
        assert!(game.join("WL2_Data/StreamingAssets/Localization/Main_de2.txt").is_file());

        fs::remove_dir_all(&dir).unwrap();
    }
}
