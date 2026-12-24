# Talentless Menu v1.0.0 (Wobbly Life)

**Author / Creator:** Talentless Wobbly  
**Platform:** PC (Steam & Epic Online Services Crossplay)  
**Requirement:** BepInEx 5.4 (x64) — automatically installed by `TalentlessMenu_Installer.exe`!

---

## English Guide

### Features (12 Organized Tabs)
1. **01 Self & Auto** — Godmode, Fly Mode, Freecam (`V`), NoClip, No Ragdoll, Anti-Grab, Gravity Gun (`G`), Speed/Jump/Scale multipliers, BigHead, Rainbow Skin, Vehicle Godmode, Boost & Auto-Flip, Spawn Preview, Waypoints (`F6` / `F5`).
2. **02 Spieler & Troll** — Individual & Mass player controls, **Puppet Mode (`Steuern`)** to take over another player's camera & on-foot movement/jumping/grabbing/ragdoll (`ESC` releases without opening the Pause Menu), **Camera Force (`SetOwnerCameraFocus`)**, Freeze, Jail Cage, UFO Abduction, Scrap/3-Wheeler swap, Piggyback/Hood Ornament, Lightning, Explosion, Crosshair Quick-Troll (`Middle Mouse`), Orbit & Spectate, Dev Hats & Hybrid vehicles.
3. **03 Orte & Geschenke** — Present hunter (nearby & full-map auto-farm), map waypoint teleports, custom session waypoints.
4. **04 Welt & Unlocks** — Time & Weather control, Disco World, Unlock All (including Space license without training), Deep-Scan hidden/modded items, **Instant Lobby Map Switch** (`Wobbly Island` / `Space` / `Arcade Lobby`), Vehicle lock/bring/evacuate/explode, Auto-complete current job.
5. **05 Geld & Kanone** — Custom money drops & bank funds, Money Bag Cannon (`F7`).
6. **06 Artefakte (69)** — Spawn any of the 69 artifacts individually or by category, museum completion, search & filters.
7. **07 Chat & Kopf** — Custom lobby broadcasts, Auto-Welcome messages, custom & rainbow overhead player names.
8. **08 Lobby (100+)** — Rich-text colored Lobby Names, expanded player limit (up to 250 on Steam / 64 on EOS Crossplay), Public/Friends/Private switching, Invite Code copy, Instant Map Switch.
9. **09 Fahrzeuge** — Full vehicle catalog with previews, Garage Unlocker, custom paint & neon, 2-Vehicle Hybrid Builder.
10. **10 Minispiele & Secrets** — Live minigame detection & automation helpers, world Secrets scanner & teleporter.
11. **11 Loadouts & ESP** — 5 persistent 1-click Loadouts, 3D distance ESP (Players, Presents, Artifacts, Secrets), Crosshair Quick-Troll selector.
12. **12 Einstellungen** — 8 UI Themes (including *Cyber Slate Dark*, *Deep Ocean*, *Neon Synth*, *Frost-Grau Christmas*), Custom RGB Accent & Background colors, Window Transparency slider, UI Zoom, Animations, Rebindable Hotkeys, **GitHub Update-Checker**.

### Installation

#### Method 1: One-Click All-in-One Installer (`TalentlessMenu_Installer.exe`) — Recommended
1. Download `TalentlessMenu_Installer.exe` from [Releases](https://github.com/TalentlessWobbly/TalentlessMenu/releases) *(or `TalentlessMenu_v1.0.0_Installer.zip` on Nexus Mods)*.
2. Double-click `TalentlessMenu_Installer.exe` — it already contains `TalentlessMenu.dll` v1.0.0 inside, finds your *Wobbly Life* folder automatically, installs **BepInEx 5.4 x64** if missing, and pulls newer updates from GitHub automatically.
3. Launch *Wobbly Life* and press **`F2`** (or **`Insert`**) to open the menu.

> **Note:** Unsigned Windows `.exe` files may trigger a Windows SmartScreen prompt. Click *"More info" → "Run anyway"*, or use Method 2 below.

#### Method 2: Manual / Nexus Mods (`TalentlessMenu_v1.0.0_Nexus_Plugin.zip`)
1. Install **BepInEx 5.4 (x64)** into your `Wobbly Life` root directory.
2. Extract `TalentlessMenu_v1.0.0_Nexus_Plugin.zip` directly into your `Wobbly Life` folder so the file lands at:  
   `Wobbly Life/BepInEx/plugins/TalentlessMenu.dll`
3. Start the game and press **`F2`** (or **`Insert`**).

### Host vs Client Notes
- **Host / Singleplayer Required:** World/Lobby modifications, Player Trolling, Puppet Mode, Camera Force, Map Switching, Money/Vehicle/Artifact spawning, and Remote Unlocks require you to be the session **Host** (`IsServer`).
- **Standalone Plugin:** Requires **zero** other mod plugins (`tdToolz` and `WobblyLobby` are optional soft-dependencies only).

### Building from Source
Requires .NET Framework `csc.exe` (C# 5) and references from `Wobbly Life_EOS_Data/Managed/*.dll` plus `BepInEx/core/*.dll` (excluding `Mono.Cecil*` and `0Harmony20.dll`).

---

## Deutsche Anleitung

### Features (12 Übersichtliche Tabs)
- **Self, Freecam `[V]`, Fly, NoClip, Gravity Gun `[G]` & Auto-Mods**
- **Spieler-Übernahme (Puppenspieler)**: Übernimm als Host Laufen, Springen, Greifen, Ragdoll & Kamera eines Mitspielers — mit **`ESC`** sofort beenden (ohne dass das Pause-Menü aufgeht) + optionaler **Kamera-Zwang**.
- **Troll- & Spaß-Funktionen**: Käfige, UFO-Entführung, Schrott-Auto, Huckepack, Blitz, Explosion, Fadenkreuz-Quick-Troll (`Maus-Mitte`), Dev-Hüte & 2-Fahrzeug-Hybride.
- **Welt, Unlocks & Sofort-Map-Wechsel**: Unlock All (inkl. Space), alle 69 Artefakte, Geschenke-Auto-Farm, Lobby-Limit bis **250 (Steam)** / **64 (EOS Crossplay)** mit farbigen Lobby-Namen, und 1-Klick-Wechsel zwischen *Wobbly Island*, *Space* & *Arcade Lobby*.
- **Eigener `12 Einstellungen`-Tab**: 8 Themes, eigene Akzent- & Hintergrundfarben, Transparenz, UI-Zoom, alle Hotkeys frei belegbar & **GitHub Update-Check**.

### Standard-Hotkeys
| Taste | Aktion |
|---|---|
| `F2` / `Einfg` | Menü öffnen / schließen |
| `V` | Freecam AN / AUS |
| `E` | Freecam Spawner Menü (NPCs, Pets & Props mit Bildern) |
| `G` | Gravity Gun Greifen |
| `F6` / `F5` | Position speichern / laden |
| `F7` | Geldsack-Kanone |
| `F8` / `F9` | Crosshair-Explosion / -Blitz |
| `Maus-Mitte` | Fadenkreuz-Quick-Troll |
| `ESC` | Puppenspieler-Steuerung freigeben |
