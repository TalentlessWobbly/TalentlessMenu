# Changelog

## v1.0.2
- Added

## v1.0.1 — Freecam Spawner (`E`) & Release Pipeline Fixes

### Added
- **01 Self & Auto — Freecam Spawner Menu (`E`) with Pictures**:
  - Dedicated visual grid spawner inside Freecam (toggle with **`E`**, rebindable in `12 Einstellungen`).
  - Spawns **NPCs** (`NPC Wobbly`, `NPC Wobbly Random Outfit`, `NPC Basis`), **All Pets** (`PetManager`), **291 Sandbox Props** (Furniture, TNT/Explosives, Trampolines, Food, Fish, Building Blocks, Toys, Tools, Wizard, Sports via `Default_SandboxMenuPropSpawnerCategoriesData`), **All Vehicles**, **All 69 Artifacts**, and **Money Bags** directly at the Freecam crosshair aim point.
  - Real thumbnail images loaded from official Wobbly textures / sprites or rendered & disk-cached via 3D prefab preview renderer.
  - Supports spawn quantities (`1x`, `3x`, `5x`, `10x`), category filter, live search, `Letztes weg` (Undo), `Props weg` cleanup, and `Nach Spawn zu` toggle.
- **12 Einstellungen — Freecam Spawner Hotkey**: Rebindable hotkey slot #10 (`Freecam Spawner (NPCs/Props)`, default `E`).
- **Release Automation**: Added `.gitattributes`, `publish.ps1` / `publish.bat`, and `.github/workflows/nexus_upload.yml` for 1-click GitHub + Nexus Mods releases.

### Fixed
- **01 Self & Auto — Freecam Keys**: Moved Freecam upward flight strictly to `Space` (and downward to `Ctrl`/`C`/`Q`) so pressing `E` toggles the Freecam Spawner without unintended vertical movement; paused mouse look/movement cleanly while Spawner UI is open and protected the search box from closing on `E`.
- **`publish.ps1` — PowerShell 5.1 Git Warnings**: Wrapped `git` calls with `Invoke-GitSafe` (`Continue` error action during stderr progress/LF-CRLF warnings) and added automatic `GIT_ASKPASS` + unrelated-history sync.

### Unchanged
- **02 Spieler & Troll**: Puppet Mode (`Steuern` + `ESC`), Camera Force (`SetOwnerCameraFocus`), Mass/Single Trolling, Jail Cages, UFO Abduction, Scrap/3-Wheeler Swap, Piggyback, Orbit & Spectate — *Unchanged*.
- **03 Orte & Geschenke**: Present teleports, full-map auto-farm tour, custom waypoints — *Unchanged*.
- **04 Welt & Unlocks**: Instant Lobby Map Switcher (`Wobbly Island` / `Space` / `Arcade Lobby`), Unlock All + Space license, Deep-Scan, Time/Weather/Disco, Job completion — *Unchanged*.
- **05 Geld & Kanone**: Cash drops & Money Bag Cannon (`F7`) — *Unchanged*.
- **06 Artefakte (69)**: Individual/category artifact spawner & Museum unlock — *Unchanged*.
- **07 Chat & Kopf**: Broadcast chat, Auto-Welcome, custom/rainbow overhead names — *Unchanged*.
- **08 Lobby (100+)**: Rich-text lobby names, Steam 250 / EOS 64 limits, visibility & invite code tools — *Unchanged*.
- **09 Fahrzeuge**: Catalog browser, Garage unlocker, Mod Paint & Neon, 2-Vehicle Hybrid Builder — *Unchanged*.
- **10 Minispiele & Secrets**: Live minigame detection/bots & Secrets scanner — *Unchanged*.
- **11 Loadouts & ESP**: 5 persistent Loadouts, 3D ESP markers & Crosshair Quick-Troll config — *Unchanged*.
- **12 Einstellungen (Themes/Colors/Update-Check)**: 8 Themes, custom RGB Accent/Background, Transparency, UI Zoom, GitHub Update-Check — *Unchanged*.

---

## v1.0.0 — Initial Public Release
**Author:** Talentless Wobbly

### Added
- Complete **12-Tab Mod Menu** (`custom.wobblylife.talentlessmenu`) built as a standalone BepInEx 5.4 plugin for Steam & EOS Crossplay.
- **New `12 Einstellungen` Tab**: 8 UI themes (*Cyber Slate Dark* default, *Deep Ocean*, *Frost-Grau Christmas*, *Neon Synth*, *Royal Gold*, *Midnight Matrix*, *Crimson Evil*, *Clean Light*), custom RGB accent & background colors, transparency slider, UI zoom, animations, rebindable hotkeys, and built-in GitHub Update-Checker.
- **Puppet Mode (`Steuern`) & Camera Force (`SetOwnerCameraFocus`)**: Take over remote players' movement/arms/ragdoll/camera as Host and release cleanly with `ESC`.
- **Instant Lobby Map Switcher**: Host buttons in `04 Welt & Unlocks` and `08 Lobby` to switch immediately between *Wobbly Island*, *Space*, and *Arcade Lobby*.
- **All-in-One Installer (`TalentlessMenu_Installer.exe`)**: Embedded plugin DLL, automatic Wobbly Life & BepInEx 5.4 x64 setup, DE/EN UI, GitHub HTTPS + Zip-Slip verification.
- **Clean Startup Fix**: Skipped abstract `HawkNetworkManager.HostServer` patch target to eliminate Harmony IL warning in BepInEx log.
