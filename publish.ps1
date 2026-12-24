param(
    [string]$Version = "",
    [string]$Note = "",
    [switch]$DryRun,
    [switch]$SkipGitPush
)

$ErrorActionPreference = "Stop"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$RepoSlug = "TalentlessWobbly/TalentlessMenu"
$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$PluginCs = Join-Path $RootDir "TalentlessMenu.cs"
$PluginDll = Join-Path $RootDir "TalentlessMenu.dll"
$InstallerCs = Join-Path $RootDir "installer\TalentlessMenuInstaller.cs"
$TestsCs = Join-Path $RootDir "installer\InstallerTests.cs"
$ChangelogPath = Join-Path $RootDir "CHANGELOG.md"
$CscPath = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$FwDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"

if (-not (Test-Path $CscPath)) { throw "Compiler not found: $CscPath" }
if (-not (Test-Path $PluginCs)) { throw "Source not found: $PluginCs" }

function Find-WobblyLifeDir {
    $candidates = New-Object System.Collections.Generic.List[string]
    $regSteam = Get-ItemProperty "HKCU:\Software\Valve\Steam" -ErrorAction SilentlyContinue
    if ($regSteam -and $regSteam.SteamPath) {
        $sp = ($regSteam.SteamPath -replace '/', '\').Trim()
        $vdf = Join-Path $sp "steamapps\libraryfolders.vdf"
        if (Test-Path $vdf) {
            $raw = Get-Content $vdf -Raw -ErrorAction SilentlyContinue
            [regex]::Matches($raw, '"path"\s+"([^"]+)"') | ForEach-Object {
                $lib = $_.Groups[1].Value -replace '\\\\', '\'
                $candidates.Add((Join-Path $lib "steamapps\common\Wobbly Life"))
            }
        }
        $candidates.Add((Join-Path $sp "steamapps\common\Wobbly Life"))
    }
    $candidates.Add("C:\Program Files (x86)\Steam\steamapps\common\Wobbly Life")
    foreach ($c in $candidates) {
        if ($c -and ((Test-Path (Join-Path $c "Wobbly Life.exe")) -or (Test-Path (Join-Path $c "Wobbly Life_EOS.exe")))) {
            return $c
        }
    }
    return ""
}

$WobblyDir = Find-WobblyLifeDir
if (-not $WobblyDir) { throw "Wobbly Life installation folder not found." }
$EosManaged = Join-Path $WobblyDir "Wobbly Life_EOS_Data\Managed"
$SteamManaged = Join-Path $WobblyDir "Wobbly Life_Data\Managed"
$BepCore = Join-Path $WobblyDir "BepInEx\core"
$BepPlugins = Join-Path $WobblyDir "BepInEx\plugins"

$csContent = [System.IO.File]::ReadAllText($PluginCs, [System.Text.Encoding]::UTF8)
$curMatch = [regex]::Match($csContent, 'public const string PluginVersion = "([0-9]+\.[0-9]+\.[0-9]+)";')
if (-not $curMatch.Success) { throw "Could not find PluginVersion in TalentlessMenu.cs" }
$CurrentVer = $curMatch.Groups[1].Value

$parts = $CurrentVer.Split('.')
$SuggestedVer = "{0}.{1}.{2}" -f $parts[0], $parts[1], ([int]$parts[2] + 1)

if ([string]::IsNullOrWhiteSpace($Version)) {
    Write-Host "Aktuelle Version: v$CurrentVer" -ForegroundColor Cyan
    $inp = Read-Host "Neue Version eingeben (Enter fuer v$SuggestedVer)"
    $Version = if ([string]::IsNullOrWhiteSpace($inp)) { $SuggestedVer } else { $inp.Trim().TrimStart('v', 'V') }
}
else {
    $Version = $Version.Trim().TrimStart('v', 'V')
}

if ($Version -notmatch '^[0-9]+\.[0-9]+\.[0-9]+$') {
    throw "Ungueltiges Versionsformat '$Version'. Erwartet z.B. 1.0.1"
}

if ([string]::IsNullOrWhiteSpace($Note)) {
    if ($DryRun) {
        $Note = "Maintenance update v$Version"
    }
    else {
        $noteInp = Read-Host "Kurze Release-Notiz (Enter fuer Standard)"
        $Note = if ([string]::IsNullOrWhiteSpace($noteInp)) { "Bugfixes & Verbesserungen (v$Version)" } else { $noteInp.Trim() }
    }
}

Write-Host ""
Write-Host "=== Starte Build & Release Pipeline v$Version ===" -ForegroundColor Green

if ($Version -ne $CurrentVer) {
    Write-Host "-> Aktualisiere Version auf v$Version..."
    $csUpdated = $csContent
    $csUpdated = [regex]::Replace($csUpdated, '\[assembly: AssemblyVersion\("[^"]+"\)\]', "[assembly: AssemblyVersion(`"$Version.0`")]")
    $csUpdated = [regex]::Replace($csUpdated, '\[assembly: AssemblyFileVersion\("[^"]+"\)\]', "[assembly: AssemblyFileVersion(`"$Version.0`")]")
    $csUpdated = [regex]::Replace($csUpdated, '\[BepInPlugin\("custom\.wobblylife\.talentlessmenu", "Talentless Menu", "[^"]+"\)\]', "[BepInPlugin(`"custom.wobblylife.talentlessmenu`", `"Talentless Menu`", `"$Version`")]")
    $csUpdated = [regex]::Replace($csUpdated, 'public const string PluginVersion = "[^"]+";', "public const string PluginVersion = `"$Version`";")
    [System.IO.File]::WriteAllText($PluginCs, $csUpdated, [System.Text.Encoding]::UTF8)

    $instContent = [System.IO.File]::ReadAllText($InstallerCs, [System.Text.Encoding]::UTF8)
    $instUpdated = $instContent
    $instUpdated = [regex]::Replace($instUpdated, '\[assembly: AssemblyVersion\("[^"]+"\)\]', "[assembly: AssemblyVersion(`"$Version.0`")]")
    $instUpdated = [regex]::Replace($instUpdated, '\[assembly: AssemblyFileVersion\("[^"]+"\)\]', "[assembly: AssemblyFileVersion(`"$Version.0`")]")
    $instUpdated = [regex]::Replace($instUpdated, 'public const string TargetVersion = "[^"]+";', "public const string TargetVersion = `"$Version`";")
    [System.IO.File]::WriteAllText($InstallerCs, $instUpdated, [System.Text.Encoding]::UTF8)

    if (Test-Path $ChangelogPath) {
        $clRaw = [System.IO.File]::ReadAllText($ChangelogPath, [System.Text.Encoding]::UTF8)
        if ($clRaw -notmatch "(?m)^## v$([regex]::Escape($Version))\b") {
            $newEntry = "## v$Version`r`n- $Note`r`n`r`n"
            $clUpdated = $clRaw -replace "(?m)^(# Changelog\r?\n\r?\n)", "`$1$newEntry"
            [System.IO.File]::WriteAllText($ChangelogPath, $clUpdated, [System.Text.Encoding]::UTF8)
        }
    }
}

# 1. Compile TalentlessMenu.dll
Write-Host "-> Kompiliere TalentlessMenu.dll..."
$tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("tl_pub_" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Force -Path $tempDir | Out-Null
try {
    $rsp = Join-Path $tempDir "compile.rsp"
    $refs = @()
    Get-ChildItem -Path $EosManaged -Filter "*.dll" | ForEach-Object { $refs += "/r:`"$($_.FullName)`"" }
    Get-ChildItem -Path $BepCore -Filter "*.dll" | Where-Object { $_.Name -notmatch "^Mono\.Cecil" -and $_.Name -ne "0Harmony20.dll" } | ForEach-Object { $refs += "/r:`"$($_.FullName)`"" }
    $rspLines = @("/nostdlib+", "/target:library", "/optimize+", "/warn:4", "/out:`"$PluginDll`"") + $refs + @("`"$PluginCs`"")
    [System.IO.File]::WriteAllLines($rsp, $rspLines, [System.Text.Encoding]::UTF8)

    & $CscPath /noconfig "@$rsp"
    if ($LASTEXITCODE -ne 0) { throw "TalentlessMenu.cs Kompilierung fehlgeschlagen!" }

    # 2. Mono.Cecil Verification (Steam + EOS)
    Add-Type -Path (Join-Path $BepCore "Mono.Cecil.dll")
    foreach ($pair in @(@("Steam", $SteamManaged), @("EOS", $EosManaged))) {
        $label = $pair[0]
        $mdir = $pair[1]
        $res = New-Object Mono.Cecil.DefaultAssemblyResolver
        $res.AddSearchDirectory($mdir)
        $res.AddSearchDirectory($BepCore)
        $rp = New-Object Mono.Cecil.ReaderParameters
        $rp.AssemblyResolver = $res
        $asm = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($PluginDll, $rp)
        $unT = ($asm.MainModule.GetTypeReferences() | Where-Object { $_.Resolve() -eq $null }).Count
        $unM = ($asm.MainModule.GetMemberReferences() | Where-Object { $_.Resolve() -eq $null }).Count
        Write-Host "   Cecil[$label] UnresolvedT=$unT UnresolvedM=$unM"
        if ($unT -gt 0 -or $unM -gt 0) { throw "Unaufgeloeste Referenzen fuer $label!" }
    }

    # 3. Run Installer Unit Tests
    Write-Host "-> Starte Installer-Tests..."
    $testExe = Join-Path $tempDir "InstallerTests.exe"
    & $CscPath /nologo /optimize+ /warn:4 /define:INSTALLER_TEST /target:exe /out:$testExe /r:"$FwDir\System.IO.Compression.dll" /r:"$FwDir\System.IO.Compression.FileSystem.dll" /r:"$FwDir\System.Windows.Forms.dll" /r:"$FwDir\System.Drawing.dll" $TestsCs $InstallerCs
    if ($LASTEXITCODE -ne 0) { throw "InstallerTests Kompilierung fehlgeschlagen!" }
    & $testExe
    if ($LASTEXITCODE -ne 0) { throw "InstallerTests fehlgeschlagen!" }

    # 4. Package release folder
    $relDir = Join-Path $RootDir ("release_v" + $Version)
    New-Item -ItemType Directory -Force -Path $relDir | Out-Null
    $relDll = Join-Path $relDir "TalentlessMenu.dll"
    $relExe = Join-Path $relDir "TalentlessMenu_Installer.exe"
    $relInstZip = Join-Path $relDir ("TalentlessMenu_v" + $Version + "_Installer.zip")
    $relPlugZip = Join-Path $relDir ("TalentlessMenu_v" + $Version + "_Nexus_Plugin.zip")
    Copy-Item -Path $PluginDll -Destination $relDll -Force

    Write-Host "-> Baue All-in-One TalentlessMenu_Installer.exe..."
    & $CscPath /nologo /optimize+ /warn:4 /target:winexe /out:$relExe /resource:"$relDll,TalentlessMenu.dll" /r:"$FwDir\System.IO.Compression.dll" /r:"$FwDir\System.IO.Compression.FileSystem.dll" /r:"$FwDir\System.Windows.Forms.dll" /r:"$FwDir\System.Drawing.dll" $InstallerCs
    if ($LASTEXITCODE -ne 0) { throw "TalentlessMenu_Installer.exe Build fehlgeschlagen!" }

    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem

    if (Test-Path $relInstZip) { Remove-Item $relInstZip -Force }
    $z1 = [System.IO.Compression.ZipFile]::Open($relInstZip, [System.IO.Compression.ZipArchiveMode]::Create)
    try { [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z1, $relExe, "TalentlessMenu_Installer.exe", [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null }
    finally { $z1.Dispose() }

    if (Test-Path $relPlugZip) { Remove-Item $relPlugZip -Force }
    $z2 = [System.IO.Compression.ZipFile]::Open($relPlugZip, [System.IO.Compression.ZipArchiveMode]::Create)
    try { [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z2, $relDll, "BepInEx/plugins/TalentlessMenu.dll", [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null }
    finally { $z2.Dispose() }

    $relNotesPath = Join-Path $relDir "GITHUB_RELEASE_NOTES.md"
    if (($Version -ne $CurrentVer) -or (-not (Test-Path $relNotesPath))) {
        $relNotesBody = @"
# Talentless Menu v$Version

- **Added / Fixed:** $Note
- **Unchanged:** All other 12-tab features, themes, lobby tools, and installer checks
"@
        [System.IO.File]::WriteAllText($relNotesPath, $relNotesBody, [System.Text.Encoding]::UTF8)
    }
    else {
        $relNotesBody = [System.IO.File]::ReadAllText($relNotesPath, [System.Text.Encoding]::UTF8)
    }

    # 5. Local deploy if game is closed
    $running = (Get-Process -ErrorAction SilentlyContinue | Where-Object { $_.ProcessName -match 'Wobbly' }).Count
    if ($running -eq 0 -and (Test-Path $BepPlugins)) {
        Copy-Item -Path $relDll -Destination (Join-Path $BepPlugins "TalentlessMenu.dll") -Force
        Write-Host "-> Lokal in BepInEx\plugins\TalentlessMenu.dll aktualisiert."
    }

    if ($DryRun) {
        Write-Host ""
        Write-Host "=== DRY-RUN ERFOLGREICH (Kein GitHub-Upload ausgefuehrt) ===" -ForegroundColor Yellow
        Get-ChildItem $relDir | Select-Object Name, Length | Format-Table -AutoSize
        return
    }

    # 6. Resolve GitHub Token (DPAPI stored locally outside repo)
    $secretDir = Join-Path $env:LOCALAPPDATA "TalentlessMenu"
    $tokenFile = Join-Path $secretDir "gh_pat.xml"
    $plainToken = ""

    $ghCmd = Get-Command gh -ErrorAction SilentlyContinue
    if ($ghCmd) {
        $prevEap = $ErrorActionPreference
        $ErrorActionPreference = "Continue"
        try { $plainToken = (& gh auth token 2>$null | Out-String).Trim() } catch { $plainToken = "" }
        finally { $ErrorActionPreference = $prevEap }
    }
    if (-not $plainToken -and (Test-Path $tokenFile)) {
        try {
            $sec = Import-Clixml $tokenFile
            $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($sec)
            $plainToken = [Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr)
            [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
        } catch { $plainToken = "" }
    }
    if (-not $plainToken) {
        Write-Host ""
        Write-Host "Einmalige Einrichtung: Bitte GitHub Personal Access Token (mit Repo/Contents Schreibrecht) einfuegen." -ForegroundColor Yellow
        Write-Host "Wird verschluesselt unter $tokenFile gespeichert (nie im Projektordner!)." -ForegroundColor Gray
        $secNew = Read-Host "GitHub Token" -AsSecureString
        New-Item -ItemType Directory -Force -Path $secretDir | Out-Null
        $secNew | Export-Clixml $tokenFile
        $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secNew)
        $plainToken = [Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr)
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    }
    if ([string]::IsNullOrWhiteSpace($plainToken)) { throw "Kein GitHub Token eingegeben." }

    function Invoke-GitSafe([string[]]$GitArgs, [bool]$PrintOutput = $false) {
        $prevEap = $ErrorActionPreference
        $ErrorActionPreference = "Continue"
        try {
            $outLines = & git @GitArgs 2>&1
            if ($PrintOutput -and $outLines) {
                foreach ($ln in $outLines) {
                    Write-Host ("   " + $ln.ToString())
                }
            }
            return $LASTEXITCODE
        }
        finally {
            $ErrorActionPreference = $prevEap
        }
    }

    # 7. Optional Git commit & push (never resets/force-pushes)
    if (-not $SkipGitPush) {
        $askPassCmd = Join-Path $tempDir "git_askpass.cmd"
        $askPassBody = "@echo off`r`necho %~1 | findstr /I `"Username`" >nul`r`nif %errorlevel%==0 (`r`n  echo TalentlessWobbly`r`n) else (`r`n  echo %TL_GH_TOKEN%`r`n)`r`n"
        [System.IO.File]::WriteAllText($askPassCmd, $askPassBody, [System.Text.Encoding]::ASCII)

        $oldAskPass = $env:GIT_ASKPASS
        $oldTermPrompt = $env:GIT_TERMINAL_PROMPT
        $oldTokenEnv = $env:TL_GH_TOKEN
        $env:GIT_ASKPASS = $askPassCmd
        $env:GIT_TERMINAL_PROMPT = "0"
        $env:TL_GH_TOKEN = $plainToken

        Push-Location $RootDir
        try {
            if (-not (Test-Path ".git")) {
                Invoke-GitSafe @("init", "-b", "main") $false | Out-Null
                Invoke-GitSafe @("remote", "add", "origin", "https://github.com/$RepoSlug.git") $false | Out-Null
            }
            $prevEap2 = $ErrorActionPreference
            $ErrorActionPreference = "Continue"
            $hasName = (& git config user.name 2>$null | Out-String).Trim()
            $ErrorActionPreference = $prevEap2
            if (-not $hasName) {
                Invoke-GitSafe @("config", "user.name", "Talentless Wobbly") $false | Out-Null
                Invoke-GitSafe @("config", "user.email", "talentlesswobbly@users.noreply.github.com") $false | Out-Null
            }
            Invoke-GitSafe @("add", ".gitattributes", "TalentlessMenu.cs", "README.md", "CHANGELOG.md", ".gitignore", "publish.ps1", "publish.bat", "installer/", ".github/") $false | Out-Null
            $prevEap3 = $ErrorActionPreference
            $ErrorActionPreference = "Continue"
            $statusOut = & git status --porcelain 2>$null
            $ErrorActionPreference = $prevEap3
            if ($statusOut) {
                Invoke-GitSafe @("commit", "-m", "Release v$Version") $true | Out-Null
            }

            Write-Host "-> Synchronisiere & pushe Source zu GitHub..."
            Invoke-GitSafe @("config", "pull.rebase", "false") $false | Out-Null
            $fetchExit = Invoke-GitSafe @("fetch", "origin", "main") $false
            if ($fetchExit -eq 0) {
                $mbExit = Invoke-GitSafe @("merge-base", "HEAD", "origin/main") $false
                if ($mbExit -ne 0) {
                    $mergeExit = Invoke-GitSafe @("merge", "origin/main", "--allow-unrelated-histories", "--no-edit", "-X", "ours") $true
                    if ($mergeExit -ne 0) {
                        Invoke-GitSafe @("merge", "--abort") $false | Out-Null
                    }
                }
                else {
                    $mergeExit = Invoke-GitSafe @("merge", "origin/main", "--no-edit", "-X", "ours") $true
                    if ($mergeExit -ne 0) {
                        Invoke-GitSafe @("merge", "--abort") $false | Out-Null
                    }
                }
            }
            $pushExit = Invoke-GitSafe @("push", "-u", "origin", "main") $true
            if ($pushExit -ne 0) {
                Write-Warning "Git Push fehlgeschlagen (Exit $pushExit). Release-Upload zu GitHub laeuft trotzdem weiter!"
            }
        }
        finally {
            Pop-Location
            $env:GIT_ASKPASS = $oldAskPass
            $env:GIT_TERMINAL_PROMPT = $oldTermPrompt
            $env:TL_GH_TOKEN = $oldTokenEnv
        }
    }

    # 8. Create GitHub Release & Upload Assets (triggers Nexus GitHub Action automatically!)
    $tag = "v$Version"
    $headers = @{
        Authorization = "Bearer $plainToken"
        Accept = "application/vnd.github+json"
        "User-Agent" = "TalentlessMenuPublisher/$Version"
    }

    Write-Host "-> Erstelle GitHub Release $tag..."
    $releaseObj = $null
    try {
        $releaseObj = Invoke-RestMethod -Uri "https://api.github.com/repos/$RepoSlug/releases/tags/$tag" -Method Get -Headers $headers
        Write-Host "   Release $tag existiert bereits — lade neue Assets hoch..."
    }
    catch {
        $payload = @{
            tag_name = $tag
            name = "Talentless Menu $tag"
            body = $relNotesBody
            draft = $false
            prerelease = $false
        } | ConvertTo-Json -Depth 4
        $payloadBytes = [System.Text.Encoding]::UTF8.GetBytes($payload)
        $releaseObj = Invoke-RestMethod -Uri "https://api.github.com/repos/$RepoSlug/releases" -Method Post -Headers $headers -ContentType "application/json; charset=utf-8" -Body $payloadBytes
    }

    $uploadBase = ($releaseObj.upload_url -replace '\{\?name,label\}$', '')
    $assetsToUpload = @($relExe, $relDll, $relInstZip, $relPlugZip)
    foreach ($assetPath in $assetsToUpload) {
        $aName = [System.IO.Path]::GetFileName($assetPath)
        $existingAsset = $releaseObj.assets | Where-Object { $_.name -eq $aName } | Select-Object -First 1
        if ($existingAsset) {
            Invoke-RestMethod -Uri $existingAsset.url -Method Delete -Headers $headers | Out-Null
        }
        Write-Host "-> Lade Asset hoch: $aName..."
        $uUri = "${uploadBase}?name=$([Uri]::EscapeDataString($aName))"
        Invoke-RestMethod -Uri $uUri -Method Post -Headers $headers -ContentType "application/octet-stream" -InFile $assetPath | Out-Null
    }

    Write-Host ""
    Write-Host "=== FERTIG! Release $tag auf GitHub veroeffentlicht ===" -ForegroundColor Green
    Write-Host "Release URL: $($releaseObj.html_url)"

    $missingNexus = New-Object System.Collections.Generic.List[string]
    try {
        $secResp = Invoke-RestMethod -Uri "https://api.github.com/repos/$RepoSlug/actions/secrets" -Method Get -Headers $headers
        $secNames = @($secResp.secrets | ForEach-Object { $_.name })
        if ($secNames -notcontains "NEXUSMODS_API_KEY") { $missingNexus.Add("Secret: NEXUSMODS_API_KEY") }
    } catch { $missingNexus.Add("Secret: NEXUSMODS_API_KEY (nicht lesbar)") }
    try {
        $varResp = Invoke-RestMethod -Uri "https://api.github.com/repos/$RepoSlug/actions/variables" -Method Get -Headers $headers
        $varNames = @($varResp.variables | Where-Object { -not [string]::IsNullOrWhiteSpace($_.value) } | ForEach-Object { $_.name })
        if ($varNames -notcontains "NEXUSMODS_MOD_ID") { $missingNexus.Add("Variable: NEXUSMODS_MOD_ID") }
        if ($varNames -notcontains "NEXUSMODS_MAIN_FILE_ID") { $missingNexus.Add("Variable: NEXUSMODS_MAIN_FILE_ID") }
    } catch { $missingNexus.Add("Variables: NEXUSMODS_MOD_ID / NEXUSMODS_MAIN_FILE_ID") }

    if ($missingNexus.Count -gt 0) {
        Write-Host ""
        Write-Host "HINWEIS — Nexus-Sync noch nicht eingerichtet (deshalb laedt GitHub Action noch nicht auf Nexus hoch):" -ForegroundColor Yellow
        foreach ($mn in $missingNexus) { Write-Host ("  - Fehlt: " + $mn) -ForegroundColor Yellow }
        Write-Host "  Eintragen unter: https://github.com/$RepoSlug/settings/secrets/actions" -ForegroundColor Cyan
    }
    else {
        Write-Host "Nexus-Sync ueber GitHub Actions aktiv! Status: https://github.com/$RepoSlug/actions" -ForegroundColor Cyan
    }
}
finally {
    if (Test-Path $tempDir) { Remove-Item $tempDir -Recurse -Force -ErrorAction SilentlyContinue }
}
