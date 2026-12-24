# Changelog

## v1.0.2
- **Fixed:** `publish.ps1` Git merge/push (`git merge --allow-unrelated-histories`) so `.github/workflows/nexus_upload.yml` pushes cleanly to GitHub
- **Added:** Explicit Nexus Mods Secret/Variable status check at the end of `publish.ps1`
- **Fixed:** Compact changelog format (`Added` / `Fixed` / `Unchanged`)
- **Unchanged:** All in-game mod features (`01`–`12` incl. Freecam Spawner `E`), `TalentlessMenu.dll`, and Installer

## v1.0.1
- **Added:** Freecam Spawner (`E`) with pictures for NPCs, Pets, Sandbox Props, Vehicles, Artifacts & Money
- **Added:** Rebindable Freecam Spawner hotkey in `12 Einstellungen`
- **Added:** 1-click release scripts (`publish.bat` / `publish.ps1`) + Nexus Mods auto-sync workflow
- **Fixed:** Freecam upward flight moved strictly to `Space` (`E` only opens Spawner, safe while typing)
- **Fixed:** `publish.ps1` Git stderr handling (`Invoke-GitSafe`) + `.gitattributes`
- **Unchanged:** Tabs `02`–`12` core features, Puppet Mode, Map Switcher, Themes/Colors & Installer checks

## v1.0.0
- **Added:** Initial public release (12-Tab Menu, Puppet Mode, Camera Force, Map Switcher, Settings Tab, Update-Check, All-in-One Installer)
