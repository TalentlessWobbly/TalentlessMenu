# Changelog

## v1.0.0 — Initial Public Release
**Author:** Talentless Wobbly

### Highlights
- Complete **12-Tab Mod Menu** (`custom.wobblylife.talentlessmenu`) built as a single standalone BepInEx 5.4 plugin for Steam & EOS Crossplay.
- **New `12 Einstellungen` Tab**: 8 UI themes (Cyber Slate Dark default, Deep Ocean, Frost-Grau Christmas, Neon Synth, Royal Gold, Midnight Matrix, Crimson Evil, Clean Light), custom RGB accent & background colors, transparency slider, UI zoom, animations, rebindable hotkeys, and built-in GitHub Update-Checker.
- **Puppet Mode (`Steuern`) & Camera Force (`SetOwnerCameraFocus`)**: Take over remote players' movement/arms/ragdoll/camera as Host and cleanly release with `ESC` (suppressing pause menu) or lock their camera onto you/another player.
- **Instant Lobby Map Switcher**: Host buttons in `04 Welt & Unlocks` and `08 Lobby` to switch immediately between *Wobbly Island*, *Space*, and *Arcade Lobby*.
- **Freecam (`V`) & Camera Spawn Preview**: Fly freely, spawn cash/vehicles/objects directly at the camera target, and optionally teleport to camera on exit.
- **Full World, Lobby, Unlocks & Trolling Suite**: 250 Steam / 64 EOS lobby limits with colored names, Unlock All + Space unlock, modded hybrid vehicles, 69 artifact spawner, minigame automation helpers, 3D ESP, and 5 persistent 1-click loadouts.
- **Installer & Updater (`TalentlessMenu_Installer.exe`)**: Auto-detects *Wobbly Life*, auto-installs BepInEx 5.4 x64 if needed, verifies GitHub HTTPS release URLs and ZIP extraction paths safely, and supports DE/EN UI.
- **Clean Startup Fix**: Skipped abstract `HawkNetworkManager.HostServer` patch target to eliminate Harmony IL compile warning in BepInEx log.
