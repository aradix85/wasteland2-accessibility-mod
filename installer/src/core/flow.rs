//! Front-end-agnostic install flow: a `plan` step (query GitHub, classify the
//! install, decide the action) and an `apply` step that performs it while
//! reporting progress through a callback. The CLI and GUI share both, so the
//! logic lives in one place and the front-ends only handle presentation.

use super::detect::{self, InstallState};
use super::github::{self, Asset};
use super::install::{self, UpdateDecision};
use super::vcredist::{self, VcRedistStatus};
use super::{fan_patch, melonloader, paths, process};
use std::path::Path;

/// The result of inspecting an install: what's available, what's installed, and
/// what installing would do. Cheap to show; holds the chosen asset so `apply`
/// installs exactly what was reported.
pub struct Plan {
    pub latest: semver::Version,
    pub tag: String,
    pub prerelease: bool,
    pub asset: Asset,
    pub installed: Option<semver::Version>,
    pub decision: UpdateDecision,
    pub melonloader_present: bool,
    pub melonloader_incompatible: bool,
    /// Whether the machine has the VC++ runtime MelonLoader needs. Reported by
    /// both front-ends; never blocks the install.
    pub vcredist: VcRedistStatus,
    pub fan_patch_present: bool,
}

impl Plan {
    /// Everything the user still has to see to before the mod can speak.
    pub fn warnings(&self) -> Vec<String> {
        [
            self.vcredist.advice(),
            fan_patch::advice(self.fan_patch_present),
        ]
        .into_iter()
        .flatten()
        .collect()
    }

    /// One-line human summary of the action, e.g. "update 0.8.0 -> 0.8.1".
    pub fn summary(&self) -> String {
        let action = match self.decision {
            UpdateDecision::FreshInstall => "fresh install",
            UpdateDecision::Update => "update",
            UpdateDecision::Reinstall => "reinstall",
            UpdateDecision::UpToDate => "already up to date",
        };
        match &self.installed {
            Some(v) if *v != self.latest => format!("{action} {v} -> {}", self.latest),
            _ => format!("{action} ({})", self.latest),
        }
    }
}

/// Inspect the game folder and the latest release without changing anything.
pub fn plan(game_dir: &Path, include_prerelease: bool) -> Result<Plan, String> {
    let (release, asset, latest) =
        github::find_latest_mod_release(paths::MOD_REPO, include_prerelease)?;
    let state = detect::classify_install(game_dir);
    Ok(Plan {
        installed: detect::installed_version(&state),
        decision: install::decide(&state, &latest),
        melonloader_present: detect::melonloader_present(game_dir),
        melonloader_incompatible: detect::melonloader_looks_incompatible(game_dir),
        vcredist: vcredist::check(),
        fan_patch_present: fan_patch::is_present(game_dir),
        latest,
        tag: release.tag_name,
        prerelease: release.prerelease,
        asset,
    })
}

/// Perform the install/update described by `plan`, reporting progress via `log`.
/// Refuses to run while the game is open. Returns a final success message.
pub fn apply<F: FnMut(&str)>(
    game_dir: &Path,
    plan: &Plan,
    force_melonloader: bool,
    mut log: F,
) -> Result<String, String> {
    if process::game_running() {
        return Err("Wasteland 2 is running. Close the game and try again.".to_string());
    }

    let force_melon = force_melonloader || plan.melonloader_incompatible;

    log("Ensuring MelonLoader 0.5.7...");
    let ml_now = melonloader::ensure_melonloader(game_dir, force_melon)?;
    log(if ml_now {
        "MelonLoader: installed 0.5.7"
    } else {
        "MelonLoader: already present"
    });

    log(&format!("Downloading {}...", plan.asset.name));
    let tmp = std::env::temp_dir().join(&plan.asset.name);
    github::download_asset(&plan.asset, &tmp)?;

    log("Installing mod files...");
    let state = detect::classify_install(game_dir);
    let melon_flag = ml_now
        || matches!(&state, InstallState::Managed(m) if m.melonloader_installed);
    let manifest = install::install_mod(game_dir, &plan.asset, &plan.latest, &tmp, &state, melon_flag)?;
    let _ = std::fs::remove_file(&tmp);

    for archive in fan_patch::install_from_downloads(game_dir)? {
        log(&format!("Fan-Made Patch: installed {}", archive.display()));
    }
    let patched = fan_patch::is_present(game_dir);
    if !patched {
        fan_patch::open_download_page();
    }

    // Last, because a warning printed before a wall of download progress is a
    // warning the user has already scrolled past.
    for warning in [plan.vcredist.advice(), fan_patch::advice(patched)].into_iter().flatten() {
        log(&format!("Warning: {warning}"));
    }

    Ok(format!(
        "Done. Installed mod {} ({} files).",
        manifest.mod_version,
        manifest.installed_files.len()
    ))
}
