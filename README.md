Wasteland 2 Accessibility Mod for the Fan-Made Patch

A screen-reader and keyboard accessibility mod for Wasteland 2 Director's Cut, for blind and low-vision players and anyone who prefers keyboard-only play.

This is a fork of the Wasteland 2 Accessibility Mod by Berenion (https://github.com/Berenion/wasteland2-accessibility-mod), who built it. This edition runs together with the Fan-Made Patch by Executor_ (https://www.nexusmods.com/wasteland2/mods/93), which repairs a lot in the game, and it changes how some things work. It needs that patch. If you play without it, use Berenion's original.

What is different here is in CHANGELOG.md, from 0.9.0 on. This edition is made with the help of AI (Claude Code) and tested in the running game, screen by screen. Nobody has played the whole game with it yet.

Status: beta. Please report what you find (see Reporting bugs).

Sections in this file, in order. Search for a name to jump to it:
- What it does
- Requirements
- Installing
- Manual install
- Configuration
- Reporting bugs
- Controls
- Original game keys in combat
- Key conflicts
- Building from source
- Credits and license


What it does

- Speaks UI, dialogue, combat events, item info, and world objects through NVDA, JAWS, or Windows SAPI (via the Tolk library).
- Full keyboard navigation in every screen: menus, character creation, inventory, loot, shops, conversations, the world map, combat, and dialogs.
- A virtual grid cursor for exploration and combat: move tile by tile, hear what is on each tile, and act on it. Optionally confine it to walkable ground so it stops at walls.
- A scanner that goes through people, things, and exits and places, nearest first, plus a nearby-scan key (O) that lists everything within an adjustable radius of the cursor, each with its direction.
- Optional sound cues when a new item enters the scanner, one per category, with a glossary in the settings menu to learn and preview them.
- A "party stopped" notification when an ordered move finishes, in exploration and on the world map; ungrouped members are named individually.
- Searching an area on foot (Z): the party walks past everything it can reach, names what comes into view, and stops where there is something to decide.
- The fight at a glance (O), what every party member is up to (F1 to F7), and the last fifty spoken lines to read back (Shift+Backslash).
- Location labels: name any tile (N) — "Rick's shop", or the teleporting door among five identical "Door"s — and hear it back on later visits. Named places are in the scanner, under Cover and labels, and the labels persist across saves and sessions.
- A world-map review cursor with POI and radiation alerts, water-cost estimates, and POI cycling.
- Tactical pause (Space) that freezes time outside combat. Auto-pauses for inventory, loot, and vendor screens.
- Camera rotation lock so "up" stays north (F10 toggles it).


Requirements

- Wasteland 2 Director's Cut (Steam or GOG), on Windows. Tested on Steam only.
- The Fan-Made Patch, version 0.9.4.135 or later. The installer puts it in once you downloaded it. A controller does not work with it.
- A screen reader is optional: NVDA, JAWS, or any SAPI voice. With none running, speech falls back to SAPI.

The installer below sets up the rest for you: MelonLoader 0.5.7 (the mod loader), the mod itself, and the Tolk speech bridge with the NVDA client. You do not need to install .NET — MelonLoader provides the runtime. To set it all up by hand instead, see Manual install.


Installing

The installer puts in both the mod and the Fan-Made Patch. The patch may not be included here, and Nexus Mods only gives it to you with an account (a free one will do), so those downloads are yours to make. The installer finds them in your Downloads folder and does the rest. It also replaces Berenion's original when you have that; your settings and labels stay.

0. Download "DC Patch - Steam or GOG" from https://www.nexusmods.com/wasteland2/mods/93 , tab Files, with Manual download and then Slow download. Not the one for Xbox GamePass. The file "Localization" on the same page corrects some two hundred mistakes in the game's English texts; the mod does without, but it is worth having. Leave the files in your Downloads folder as they are. If you skip this, the installer opens the page for you; download the patch then and choose Install / Update once more.
1. Download Wasteland2AccessibilityMod-Installer.exe from the latest release: https://github.com/aradix85/wasteland2-accessibility-mod/releases
2. Start your screen reader, then run the installer. Approve the Windows administrator prompt — it is needed to write into the game folder. An accessible window opens and speaks each step as it goes.
3. It finds your Wasteland 2 install automatically. If it cannot, use Browse or type the path to the game's Build folder (on Steam that is ...\steamapps\common\Wasteland 2 Director's Cut\Build).
4. Choose Install / Update. The installer sets up MelonLoader 0.5.7, downloads and installs the mod, and places Tolk.dll and nvdaControllerClient64.dll next to the game for you.
5. Start the game with your screen reader running.

When Steam verifies or updates the game it puts the game's own file back over the patch. The mod then says that the patch is missing; run the installer again.

Updating: run the installer again and choose Install / Update — it updates in place. Uninstalling: run it and choose Uninstall; it asks whether to also remove MelonLoader. The same exe also takes command-line flags for scripted or headless use — run it with --help to see them (for example --check, --uninstall, --game-dir).

To confirm the mod loaded, open <game>\MelonLoader\Latest.log and look for a "Wasteland 2 Accessibility Mod" line and a "Screen reader detected" line. If they are missing, see Reporting bugs.


Manual install

If you would rather set things up by hand — or the installer cannot reach GitHub — install the same pieces yourself. Download the release archive Wasteland2AccessibilityMod-v<version>.zip from the releases page; it mirrors the game's Build folder, so you can extract it straight into your Build directory after MelonLoader is installed, and the mod DLL, Tolk.dll, and nvdaControllerClient64.dll land in the right places. In full:

1. Install MelonLoader 0.5.7. Get the latest MelonLoader.Installer.exe from https://github.com/LavaGang/MelonLoader/releases/latest . In the installer, open Advanced Options, tick "Show ALL Releases" so older builds appear, and select 0.5.7 from the version list — do not leave it on the default latest, which crashes this game. Point it at the folder holding WL2.exe and install. The installer does not find Wasteland 2 on its own, so use its game selector to browse to WL2.exe yourself. On Steam that folder is ...\steamapps\common\Wasteland 2 Director's Cut\Build\ . If a newer MelonLoader is already installed and the game crashes on launch, delete version.dll, dobby.dll, and the MelonLoader folder from the game directory first, then reinstall 0.5.7.
2. Unpack the Fan-Made Patch: Assembly-CSharp.dll goes into ...\Build\WL2_Data\Managed and replaces the one there, the text files, if you have them, go into ...\Build\WL2_Data\StreamingAssets\Localization.
3. Copy Wasteland2AccessibilityMod.dll into <game>\Mods\ . MelonLoader creates the Mods folder on first launch.
4. Copy Tolk.dll next to WL2.exe, not into Mods. NVDA users: also copy nvdaControllerClient64.dll there (both ship in the archive).
5. Start your screen reader, then launch the game.

To confirm it loaded, open <game>\MelonLoader\Latest.log and look for a "Wasteland 2 Accessibility Mod" line and a "Screen reader detected" line. If they are missing, recheck that the DLL is in Mods and that Tolk.dll sits next to WL2.exe, then see Reporting bugs.


Configuration

The mod writes <game>\UserData\Wasteland2Accessibility.cfg on first run. Edit it directly or use the in-game settings menu (Shift+S); changes save automatically.

The settings menu (Shift+S, available anywhere) lists the settings below: Up and Down move, Enter or Left/Right change the focused setting, Escape closes. The last two items are actions rather than toggles. First, a sound glossary: press Enter to open it, then Up and Down to hear each scanner category sound and what it means, Enter to replay, Escape to go back. Last, clear all location labels: it reports how many are saved and asks you to confirm (Y to delete, any other key to keep) before removing them from every area.

- UseClockPositions (default off): speak directions as clock positions ("3 o'clock") instead of compass names.
- SayCoordinates (default off): say the coordinates of every tile the cursor comes to. Backslash always says them.
- UseTileDistances (default on): report distances in tiles when a combat grid is available (one tile is about 1.6 metres); otherwise in metres.
- ConveyElevation (default on): announce terrain height changes and height relative to the party.
- AnnounceLineOfSight (default off): say whether a tile is in sight of the active character (perception in exploration, clear line of fire in combat).
- AnnounceReachability (default off): say whether the selected ranger could get to the tile the exploration cursor is on, and name the shut door in the way, with its distance and direction, when they could not. Reaching means being able to walk up to it, so a container or corpse you can stand beside counts even though its own tile is not walkable.
- AnnouncePartyStopped (default on): announce when the party finishes an ordered move and comes to rest, in exploration and on the world map. When members move separately (ungrouped), the one that stopped is named.
- CameraFollowsCursor (default on): the camera goes along with the tile cursor.
- ScannerCategorySounds (default off): play a short sound cue when a new item enters the exploration scanner, with a distinct sound per category (characters, containers, objects, exits, examine, loot, and a generic cue for miscellaneous). Party members get no cue.
- ScannerRevealMode (default 0): what the scanner and the cursor show of things still hidden by the fog. 0 is only what the party could see, 1 is everything, 2 is everything but without names until it is discovered. People and enemies always follow the fog.
- OutputMode (default 0): where the mod sends what it says. 0 is speech, 1 is speech and Braille, 2 is Braille only.
- WallTones (default off): four continuous tones around the exploration cursor, louder and higher the nearer a wall is.
- CursorBlockedByTerrain (default off): confine the exploration grid cursor to walkable ground. When on, a single step onto a wall or terrain tile is refused and the obstruction is announced instead of the cursor passing through. Multi-tile moves always stop at walls regardless.
- DebugLogging (default off, only in the file): write everything the mod says and does to the log, for a bug report.


Reporting bugs

Open an issue at https://github.com/aradix85/wasteland2-accessibility-mod/issues , not with Berenion or Executor_, unless it also goes wrong without this edition. Attach the log file, <game>\MelonLoader\Latest.log, and say which screen reader you use and what you were doing. That is usually enough to track it down.


Controls

Contexts are detected automatically: open the world map and the world-map keys apply; open inventory and the inventory keys take over. You never switch contexts by hand.

Notation: Ctrl+X and Shift+X mean hold that modifier. For value changes, the top-row = / - keys and the numpad + / - keys are interchangeable. Backslash repeats the last announcement in most contexts.

Baseline keys are the same in nearly every list and menu. The sections below list only what differs from or adds to these:
- Up / Down: previous / next item.
- Enter: activate or confirm.
- Escape: close, cancel, or go back.
- Home / End: first / last item.
- Backslash: repeat the last announcement.
- Shift+/ (the ? key): the keys of whatever screen or cursor you are in, as a list: Up / Down read line by line, Escape closes. The numpad slash works too (Shift+numpad-/), for layouts where slash is only on the numpad.
- Shift+S: open the accessibility settings menu (a navigable on/off list of every mod setting). Works anywhere; Shift+S or Escape closes it.
- F1 to F7: select party member 1 to 7 and hear how they are: health, what ails them, and whether a level is waiting.
- Shift+Backslash: read back the last fifty lines, anywhere. Up is older, Down newer, Escape closes.
The grid and combat cursors reassign Home, End, Tab, and Backslash; this is noted where it applies.

Always on, in exploration and map contexts:
- F1 to F7: select party member 1 to 7 (exploration and the world map also allow Shift or Ctrl for multi-select).
- F10: toggle camera rotation lock. On by default, so up stays north.
- Space: toggle tactical pause. Auto-pauses for inventory, loot, and vendor screens.

Main menu:
- Up / Down move between entries, Enter activates. The first entry is named once the game has looked for saved games.

Modal dialogs (confirmations, tutorials, world-map encounters):
- Yes/No and OK/Cancel: Left or Up is previous, Right or Down is next, Enter activates.
- Difficulty selection: Left / Right change difficulty (Rookie, Seasoned, Ranger, Legend); Up / Down switch Play and Back.
- Quantity prompt (split stack, partial buy): Left / Right change by one; PgDn / PgUp by ten; Home sets the minimum; End sets the maximum; Up / Down switch OK and Cancel.
- POI panel: Left / Right / Up / Down cycle the buttons, Enter activates.
- Tutorial popups: Enter continues; the full text reads on appearance.

Keypad (safes, doors, terminals):
- 0 to 9 (top row or numpad): type a digit, up to eight.
- Backspace: delete the last digit. C: clear. Enter: submit. Escape: cancel.

Generic menus (pause, options, save and load):
- Baseline, plus Left / Right to move within the focused control, PgUp / PgDn to switch Options tabs, Delete to delete the selected save.
- On sliders (volume, brightness): Left / Right move one notch, Shift + Left / Right jump 10 percent, Ctrl + Left / Right jump 25 percent. The end of the range is announced as minimum or maximum.
- Save-name field: Enter saves, Escape cancels and restores the prior name; typing and Backspace work, and the last character typed is spoken.

Exploration has one cursor. Arrows move it tile by tile; the scanner (PgUp / PgDn) puts it on what it finds, so that Enter uses that, X examines it and ] walks to it.

Exploration, scanner:
- PgUp / PgDn: previous / next in the current group, nearest first and your own party last.
- Ctrl+PgUp / Ctrl+PgDn: choose the group: all, people, things, exits and places (with the names on the game's map), or cover and labels (the places you have named).
- Shift+' (apostrophe): announce party scrap.
- The game's own keys, spoken: semicolon crouches, apostrophe stands up, Shift+X swaps weapons, B changes the fire mode.
- Enter: interact with the item the scanner is on. If the object needs an item your party carries (a shovel for a dirt pile, say), it is used automatically.
- Backspace: stop party movement.
- R: reload. Period: answer the radio. I: open character/inventory. G: toggle group mode.
- Shift or Ctrl plus F1 to F7: add that ranger to the selection, to build a multi-ranger group.
- F1 to F7 on the current leader: re-press to centre the camera on them.
- Escape: pause menu.

Exploration, grid cursor:
- Arrows: move one step. Shift+Left / Shift+Right: decrease / increase step size, one to thirty tiles. By default a single step can move onto wall/terrain tiles to inspect them; turn on Cursor stops at walls (settings) to confine the cursor to walkable ground.
- Ctrl+Arrow: move that direction until blocked by terrain.
- Tab: open the actions menu (skills and usable items) at the cursor.
- Enter: open the tile's context menu. Or fire/use when a free-aim or item mode is active, or open a single ranger's info if one ranger is on the tile.
- Backslash: detailed scan of the current tile. X: examine the first examinable object on the tile.
- O: list every scanner-visible item (interactables, characters, party, loot) within the scan radius of the cursor, nearest first, each with its direction from the cursor. Ctrl+O / Shift+O: decrease / increase that radius, two to forty tiles (default ten).
- 1 to 9: use the skill or item under that number, as in the game. Shift with the number chooses what goes under it.
- Z: search the area. The party walks past everything it can reach and was not near yet, names what comes into view, and stops for an enemy, someone who calls out, something noticed, or someone hurt; Z goes on from there. Any key stops it, except Ctrl, Shift, Alt and the screen reader's own. At the end it sums up what was found and what is shut off. It stays clear of mines the party has noticed. Loading a game starts the search of that area afresh.
- M: where you are: the area, the nearest place the map has a name for, and the exits with where they lead.
- Every key the cursor does not use goes to the game: L opens the logbook, period answers the radio, F9 saves and F11 loads.
- N: name (label) the cursor's tile, so you can recognise it later; the label reads first in the tile scan and the place is in the scanner under Cover and labels. Press N again on a labelled tile to edit it, or clear the box to remove it. To label something the scanner found, press Home first to put the cursor on it.
- ]: order the selected ranger to walk to the cursor.
- Home: take the cursor back to what the scanner found last. End: distance and direction to it.
- Shift+Home: jump the cursor to the party leader. Shift+End: distance and direction to the leader.
- Escape: cancel an active free-aim or item mode; with none active, open the pause menu.
Context menus and selection lists use the baseline keys.

World map:
- Arrows: move the review cursor. Shift+Left / Shift+Right: step size, one to a hundred units.
- PgUp / PgDn: cycle visible POIs. Ctrl+PgUp / Ctrl+PgDn: cycle POI category.
- Home: jump the cursor to the selected POI. End: distance and direction to it.
- Shift+Home: jump the cursor to the party. Shift+End: distance to the party.
- ]: order the party to the cursor (announces water cost and any radiation crossings). Backspace: stop the party.
- Enter: interact with the POI at or near the cursor; the party walks there first if needed.
- Space: cursor summary (step size, distance to party, radiation, nearest POI).
- W: water supply. Shift+W: estimate water cost from the party to the cursor.
- R: answer the radio. I: character/inventory. Escape: pause menu.
- Shift or Ctrl plus F1 to F7: add that ranger to the selection.

Combat is turn-based. The cursor jumps to the active actor each turn and announces whose turn it is. Space stays the game's End Turn.

Combat, cursor:
- Arrows: move one step. Shift+Left / Shift+Right: step size. Ctrl+Arrow: move until blocked.
- ]: move the current actor to the cursor (costs AP).
- Backslash: detailed tile announcement, with coordinates.
- F: aim a precision shot at the enemy under the cursor.
- Shift+Home: jump to the current actor. Shift+End: distance to the current actor.
- Home: take the cursor back to the combatant PgUp / PgDn found last. End: distance to it.

Combat, menus and review:
- Tab: open/close the actions menu (move, attack, skills, items).
- T: open/close the initiative tracker (turn order with HP, AP, status).
- Enter on a hostile: target actions menu. Enter on an ally: that ranger's info.
- O: the fight at a glance: whose turn and AP, the enemies left with distance and health, and which rangers are hurt.
- Shift+L: open the combat log; L or Escape closes it. L: the game's logbook.
- PgUp / PgDn: cycle combatants and take the cursor along, so Enter is about that one. Ctrl+PgUp / Ctrl+PgDn: cycle combatant category.
- In the actions and target menus, baseline keys cycle entries and Enter executes. In the target menu, Left / Right switch the Actions and Info tabs.

Combat, targeting and free aim:
- After choosing a targeted item or skill, move the cursor to the target and press Enter; Escape cancels.
- Free aim (Tab, then Free Aim): move to the target tile and press Enter to fire; Escape cancels.

Combat, other:
- The game's own keys, spoken: semicolon crouches, apostrophe stands up, X swaps weapons, B changes the fire mode, R reloads, V waits in ambush.
- 1 to 9: use the skill or item under that number; Shift with the number chooses what goes under it.
- I: inventory (your turn only). Escape: pause menu when no menu is open.

The end of the story and the credits:
- Each page is read when it comes and stays until Enter. Tab reads it again. Escape twice skips the rest.
- Credits: Up / Down read line by line, Escape closes.

Conversations:
- Every line is read in order, a voiced one after its voice, and then the first of your answers.
- Baseline keys move through the answers; Tab repeats the current one. What there is to talk about comes first, then typing a word or password of your own, then the goodbye.
- While the NPC is still speaking, Enter skips the voiceover instead of selecting. When a line waits for you, Enter goes on, and Tab says so.
- Skill-check options announce the required level and whether you pass. Goodbye options announce as "ends conversation."

Every list of items (inventory, loot, shop, giving things away):
- Up / Down, Home and End move through the list. A list starts at the top; it keeps its place while another window lies over it.
- I: item info (Up/Down lines, Home/End jump, Escape or I closes). R: flavor description. F1 to F7: choose the ranger.

Inventory (character info screen):
- Left / Right switch Equipment and Backpack.
- Enter: item context menu (Equip, Drop, Use, Split, and so on). E: quick equip/unequip.
- Tab: where you are: ranger, list, position, filter. F: cycle the filter.
- Shift+D: send away the companion whose sheet this is, after a question.
- PgUp / PgDn: switch character-info tabs.

Loot containers:
- Left / Right switch container; F1 to F7 choose the destination ranger.
- Enter: transfer to the selected ranger. T: take all. G: distribute across the party.
- Tab: where you are. F: filter.
- A Ranger Locker also takes things: Left / Right reach your own backpack as well, and there Enter stores.

Vendor and shop:
- Left / Right cycle four zones: Player Inventory, Escrow, Vendor Inventory, Filters.
- Enter puts an item ready to buy or sell. Nothing is traded yet: that happens with the last line of Escrow, Finalize trade, and the line before it says what it comes to. Enter on an item in Escrow takes it back.
- Tab: where you are. S: scrap balance. J: put all junk up for sale. F: filter.
- Quantity dialogs use the modal quantity-prompt keys above; the total price is announced as you adjust.

Giving things away (when someone in a conversation wants something):
- Left / Right switch Your inventory and Items to give. Enter moves an item across, G hands everything over, Escape cancels.

Character creation has eight panels: Use Default Party, Party, Add Character, Attributes, Skills, Traits, Dossier, Flavor.

Character creation, all panels:
- Tab: panel name and position. D: on Attributes/Skills, open the Derived Stats browser; on other panels, announce the character summary.
- N: Next/Done. Enter on the Previous/Next buttons calls Back/Done. Escape: game-native Back.

Character creation, party panels (Use Default Party, Party, Add Character):
- Baseline keys; Enter selects a slot, accepts a premade character, or starts the game.
- Party panel: I re-announces the character; Delete removes the focused slot (with confirmation); S starts playing once enough rangers are present.
- Add Character panel: R reads the biography.

Character creation, Attributes:
- Up / Down move attributes. + / - adjust (also = / - and numpad + / -).
- Hold Shift while adjusting for 5 points at a time, or Ctrl for 10. It stops early at the cap or when points run out, and announces the result once.
- I: describe. P: points remaining.
- PgUp / PgDn or F: switch between Attributes and Skills without leaving the panel.

Character creation, Skills (or Attributes then F):
- Up / Down move skills. Left / Right switch category (Combat, Knowledge, General).
- + / - adjust, with Shift for 5 at a time or Ctrl for 10. I: describe. P: points remaining. PgUp / PgDn or F (from Attributes): switch back.

Character creation, Traits:
- Up / Down move traits. Enter or Space toggles. I: browsable perk description (Up/Down lines, Escape closes).

Character creation, Dossier and Flavor:
- Up / Down move fields. Left / Right cycle a dropdown value or toggle gender.
- Enter on a text field starts editing: type, Enter confirms, Escape cancels.

Character creation, browsers:
- Derived Stats (Attributes/Skills, then D): baseline keys cycle stats, Home/End jump, I describes.
- Trait/perk description (I on a trait): baseline keys move through the lines, Home/End jump.

Character info in-game has tabs: Attributes, Skills, Traits, Dossier, Logbook, Inventory (inventory is covered above).

Character info, all tabs:
- Tab: panel and position. D: full character summary. PgUp / PgDn: switch tab.
- E: current XP and XP to the next level. S: unified stats browser (Header, Combat, Derived).

Character info, Attributes and Skills (level-up):
- As in character creation, plus: on Skills, F cycles Learned and the three unlearned categories, and Left / Right switch the unlearned category once past Learned.
- + / - change the value with available points; Enter confirms them, which the game calls committing. P: points remaining. I: describe.

Character info, Traits:
- Up / Down move traits. Enter or Space toggles, if perk points are available. I: perk description. P: perk points remaining.

Character info, Dossier:
- Up / Down move fields. I on the Quirk line opens the quirk description; on any other line it reads the biography.

Character info, Logbook:
- Up / Down move entries. Enter or Right opens an entry's details. Left: previous sort category. F: next sort category.
- X: toggle flagged. I: announce the entry's location or source.
- In a detail view, baseline keys move through the lines (Home/End jump), Tab announces position, Escape or Left returns to the list.


Original game keys in combat

In combat the mod claims only the keys it needs; every other vanilla binding still reaches the game. The most useful:
- Space: end turn. X: swap weapons. V: ambush (overwatch). R: reload. G: show the movement grid.
- ' (apostrophe): stand. ; (semicolon): crouch. B: change fire mode. N: toggle show attack range.

In exploration too, every key the mod does not use goes to the game.

Camera keys: W A S D pan the camera and Q / E rotate it, but rotation only takes effect when the rotation lock is off (F10; on by default, so up stays north).


Key conflicts

Some mod keys overlap with vanilla bindings. In exploration and combat the mod takes only the keys it uses and every other key goes to the game; in menus it holds back the rest. Where it matters:
- T (game: centre on character): the combat initiative tracker.
- Tab (game: select next mob): the actions menu in combat and at the map cursor.
- Space (game: end turn in combat, toggle group mode in exploration): tactical pause in exploration; left alone for End Turn in combat.
- ] (game: unbound): move to cursor in exploration, combat, and the world map.


Building from source

You need the .NET SDK and a game with the Fan-Made Patch. The game's own files may not be in the repository: libs\README.txt says which to copy into libs. Then:

dotnet build -c Release

The DLL lands in bin\Release\net35\ and auto-copies to ..\Mods\ if that folder exists next to the repo. To make the release archive, run:

powershell -ExecutionPolicy Bypass -File package.ps1

That builds Release and produces dist\Wasteland2AccessibilityMod-v<version>.zip with the mod DLL, Tolk.dll, nvdaControllerClient64.dll, their licences, and this readme. The version number lives in Wasteland2AccessibilityMod.csproj.

The unit tests run without the game: dotnet test Tests.

Where things are: States has one class per screen, Core what they share, Patches the places where the mod hooks into the game, Helpers what they ask of it. Everything the mod says stands in Texts, one class per subject; a test keeps it there. That is also where a translation would start. The names of the settings are in ModConfig.cs.


Credits and license

- Berenion, who made the Wasteland 2 Accessibility Mod. Almost everything here stands on that work.
- Executor_, who made the Fan-Made Patch. It is not part of this mod and not included.
- aradix85, for this edition, made with the help of AI.
- Tolk, by Davy Kager (LGPL 3.0). Bridges the mod to NVDA, JAWS, and SAPI.
- NVDA Controller Client, by NV Access (LGPL 2.1). Lets Tolk speak through NVDA; redistributed unmodified next to WL2.exe.
- MelonLoader, by LavaGang. Loads the mod into the game.
- Harmony, by Andreas Pardeike. Runtime method patching.
- The Wasteland 2 community, for testing and feedback.

Community accessibility mod. Modify and share freely, as Berenion put it.
