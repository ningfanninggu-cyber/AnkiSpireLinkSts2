[CmdletBinding()]
param(
    [string]$Sts2Path = "",
    [switch]$ForceBaseLib
)

$ErrorActionPreference = "Stop"

$ModId = "AnkiSpireLinkSts2"
$GameFolderName = "Slay the Spire 2"
$PackageRoot = Split-Path -Parent $PSCommandPath
$PayloadModsPath = Join-Path $PackageRoot "mods"
$PayloadModPath = Join-Path $PayloadModsPath $ModId
$PayloadBaseLibPath = Join-Path $PayloadModsPath "BaseLib"

function Write-Step {
    param([string]$Message)

    Write-Host ""
    Write-Host "== $Message" -ForegroundColor Cyan
}

function Exit-WithMessage {
    param(
        [string]$Message,
        [int]$Code = 1
    )

    Write-Host ""
    Write-Host $Message -ForegroundColor Red
    Write-Host ""
    Read-Host "Press Enter to exit"
    exit $Code
}

function Test-Admin {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object Security.Principal.WindowsPrincipal($identity)
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Normalize-InputPath {
    param([string]$PathText)

    if ([string]::IsNullOrWhiteSpace($PathText)) {
        return ""
    }

    return [Environment]::ExpandEnvironmentVariables($PathText.Trim().Trim('"'))
}

function Add-CandidatePath {
    param(
        [System.Collections.Generic.List[string]]$Candidates,
        [string]$PathText
    )

    $normalized = Normalize-InputPath $PathText
    if ([string]::IsNullOrWhiteSpace($normalized)) {
        return
    }

    if (-not $Candidates.Contains($normalized)) {
        $Candidates.Add($normalized)
    }
}

function Test-Sts2InstallPath {
    param([string]$PathText)

    $path = Normalize-InputPath $PathText
    if ([string]::IsNullOrWhiteSpace($path) -or -not (Test-Path -LiteralPath $path -PathType Container)) {
        return $false
    }

    $exePath = Join-Path $path "SlayTheSpire2.exe"
    $dataPath = Join-Path $path "data_sts2_windows_x86_64"
    $assemblyPath = Join-Path $dataPath "sts2.dll"

    return (Test-Path -LiteralPath $exePath -PathType Leaf) -or
        ((Test-Path -LiteralPath $dataPath -PathType Container) -and (Test-Path -LiteralPath $assemblyPath -PathType Leaf))
}

function Get-SteamRoots {
    $roots = New-Object System.Collections.Generic.List[string]

    $registryKeys = @(
        "HKCU:\Software\Valve\Steam",
        "HKLM:\SOFTWARE\Valve\Steam",
        "HKLM:\SOFTWARE\WOW6432Node\Valve\Steam"
    )

    foreach ($key in $registryKeys) {
        try {
            $item = Get-ItemProperty -LiteralPath $key -ErrorAction Stop
            Add-CandidatePath $roots $item.InstallPath
            Add-CandidatePath $roots $item.SteamPath
        }
        catch {
            continue
        }
    }

    if (-not [string]::IsNullOrWhiteSpace(${env:ProgramFiles(x86)})) {
        Add-CandidatePath $roots "${env:ProgramFiles(x86)}\Steam"
    }

    if (-not [string]::IsNullOrWhiteSpace($env:ProgramFiles)) {
        Add-CandidatePath $roots "$env:ProgramFiles\Steam"
    }

    return $roots
}

function Get-SteamLibraryRoots {
    $libraries = New-Object System.Collections.Generic.List[string]

    foreach ($steamRoot in (Get-SteamRoots)) {
        if (-not (Test-Path -LiteralPath $steamRoot -PathType Container)) {
            continue
        }

        Add-CandidatePath $libraries $steamRoot

        $libraryFile = Join-Path $steamRoot "steamapps\libraryfolders.vdf"
        if (-not (Test-Path -LiteralPath $libraryFile -PathType Leaf)) {
            continue
        }

        $text = Get-Content -LiteralPath $libraryFile -Raw
        $matches = [regex]::Matches($text, '"path"\s+"([^"]+)"')
        foreach ($match in $matches) {
            $libraryPath = $match.Groups[1].Value.Replace("\\", "\")
            Add-CandidatePath $libraries $libraryPath
        }
    }

    return $libraries
}

function Resolve-Sts2Path {
    param([string]$RequestedPath)

    $requested = Normalize-InputPath $RequestedPath
    if (-not [string]::IsNullOrWhiteSpace($requested)) {
        if (Test-Sts2InstallPath $requested) {
            return (Resolve-Path -LiteralPath $requested).Path
        }

        Exit-WithMessage "The supplied Slay the Spire 2 path was not valid: $requested"
    }

    $candidates = New-Object System.Collections.Generic.List[string]
    Add-CandidatePath $candidates "C:\Program Files (x86)\Steam\steamapps\common\$GameFolderName"
    Add-CandidatePath $candidates "C:\Program Files\Steam\steamapps\common\$GameFolderName"

    foreach ($libraryRoot in (Get-SteamLibraryRoots)) {
        Add-CandidatePath $candidates (Join-Path $libraryRoot "steamapps\common\$GameFolderName")
    }

    foreach ($candidate in $candidates) {
        if (Test-Sts2InstallPath $candidate) {
            return (Resolve-Path -LiteralPath $candidate).Path
        }
    }

    Write-Host ""
    Write-Host "Could not auto-detect Slay the Spire 2." -ForegroundColor Yellow
    Write-Host "Paste the game folder, for example:"
    Write-Host "C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2"
    $manualPath = Read-Host "Slay the Spire 2 folder"
    $manualPath = Normalize-InputPath $manualPath

    if (Test-Sts2InstallPath $manualPath) {
        return (Resolve-Path -LiteralPath $manualPath).Path
    }

    Exit-WithMessage "That folder does not look like a Slay the Spire 2 install."
}

function Test-ProgramFilesPath {
    param([string]$PathText)

    $path = Normalize-InputPath $PathText
    $programFiles = @(
        [Environment]::GetFolderPath("ProgramFiles"),
        [Environment]::GetFolderPath("ProgramFilesX86")
    ) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }

    foreach ($root in $programFiles) {
        if ($path.StartsWith($root, [System.StringComparison]::OrdinalIgnoreCase)) {
            return $true
        }
    }

    return $false
}

function Relaunch-ElevatedIfNeeded {
    param([string]$ResolvedSts2Path)

    if ((Test-Admin) -or -not (Test-ProgramFilesPath $ResolvedSts2Path)) {
        return
    }

    Write-Host ""
    Write-Host "The game is under Program Files, so Windows may require administrator permission." -ForegroundColor Yellow
    Write-Host "Opening an elevated installer window..."

    $argumentList = "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -Sts2Path `"$ResolvedSts2Path`""
    if ($ForceBaseLib) {
        $argumentList += " -ForceBaseLib"
    }

    Start-Process -FilePath "powershell.exe" -ArgumentList $argumentList -Verb RunAs -Wait
    exit 0
}

function Assert-Payload {
    $requiredFiles = @(
        (Join-Path $PayloadModPath "$ModId.dll"),
        (Join-Path $PayloadModPath "$ModId.json"),
        (Join-Path $PayloadModPath "$ModId.config"),
        (Join-Path $PayloadBaseLibPath "BaseLib.dll"),
        (Join-Path $PayloadBaseLibPath "BaseLib.json"),
        (Join-Path $PayloadBaseLibPath "BaseLib.pck")
    )

    $missing = @()
    foreach ($file in $requiredFiles) {
        if (-not (Test-Path -LiteralPath $file -PathType Leaf)) {
            $missing += $file
        }
    }

    if ($missing.Count -gt 0) {
        Exit-WithMessage "This package is incomplete. Missing files:`n$($missing -join "`n")"
    }
}

function Get-ModManifestVersion {
    param([string]$ManifestPath)

    if (-not (Test-Path -LiteralPath $ManifestPath -PathType Leaf)) {
        return ""
    }

    try {
        $manifest = Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json
        if ($null -eq $manifest.version) {
            return ""
        }

        return ([string]$manifest.version).Trim()
    }
    catch {
        return ""
    }
}

function Convert-VersionText {
    param([string]$VersionText)

    if ([string]::IsNullOrWhiteSpace($VersionText)) {
        return $null
    }

    $normalized = $VersionText.Trim()
    if ($normalized.StartsWith("v", [System.StringComparison]::OrdinalIgnoreCase)) {
        $normalized = $normalized.Substring(1)
    }

    $match = [regex]::Match($normalized, "^\d+(?:\.\d+){0,3}")
    if (-not $match.Success) {
        return $null
    }

    $parts = @($match.Value.Split("."))
    while ($parts.Count -lt 3) {
        $parts += "0"
    }

    try {
        return [version]($parts -join ".")
    }
    catch {
        return $null
    }
}

function Compare-VersionText {
    param(
        [string]$Left,
        [string]$Right
    )

    $leftVersion = Convert-VersionText $Left
    $rightVersion = Convert-VersionText $Right
    if ($null -eq $leftVersion -or $null -eq $rightVersion) {
        return $null
    }

    return $leftVersion.CompareTo($rightVersion)
}

function Wait-ForClosedGame {
    $running = Get-Process -Name "SlayTheSpire2" -ErrorAction SilentlyContinue
    if ($null -eq $running) {
        return
    }

    Write-Host ""
    Write-Host "Slay the Spire 2 is currently running." -ForegroundColor Yellow
    Read-Host "Close the game, then press Enter to continue"

    $running = Get-Process -Name "SlayTheSpire2" -ErrorAction SilentlyContinue
    if ($null -ne $running) {
        Exit-WithMessage "Slay the Spire 2 is still running. Close it and run this installer again."
    }
}

function Backup-ExistingFolder {
    param([string]$FolderPath)

    if (-not (Test-Path -LiteralPath $FolderPath -PathType Container)) {
        return
    }

    $stamp = Get-Date -Format "yyyyMMdd-HHmmss"
    $backupPath = "$FolderPath.backup-$stamp"
    $suffix = 2
    while (Test-Path -LiteralPath $backupPath) {
        $backupPath = "$FolderPath.backup-$stamp-$suffix"
        $suffix += 1
    }

    Move-Item -LiteralPath $FolderPath -Destination $backupPath
    Write-Host "Backed up existing folder to: $backupPath"
}

function Install-BaseLib {
    param([string]$ModsPath)

    $targetPath = Join-Path $ModsPath "BaseLib"
    $bundledBaseLibVersion = Get-ModManifestVersion (Join-Path $PayloadBaseLibPath "BaseLib.json")
    $installedBaseLibVersion = Get-ModManifestVersion (Join-Path $targetPath "BaseLib.json")
    $requiredTargetFiles = @(
        (Join-Path $targetPath "BaseLib.dll"),
        (Join-Path $targetPath "BaseLib.json"),
        (Join-Path $targetPath "BaseLib.pck")
    )

    $isComplete = $true
    foreach ($file in $requiredTargetFiles) {
        if (-not (Test-Path -LiteralPath $file -PathType Leaf)) {
            $isComplete = $false
        }
    }

    if ($isComplete -and -not $ForceBaseLib) {
        $baseLibVersionComparison = Compare-VersionText $installedBaseLibVersion $bundledBaseLibVersion
        if ($null -ne $baseLibVersionComparison -and $baseLibVersionComparison -ge 0) {
            Write-Host "BaseLib already installed; keeping existing folder. Installed version $installedBaseLibVersion is newer or equal to bundled $bundledBaseLibVersion."
            return
        }

        if ($null -ne $baseLibVersionComparison -and $baseLibVersionComparison -lt 0) {
            Write-Host "Installed BaseLib version $installedBaseLibVersion is older than bundled $bundledBaseLibVersion; replacing it with bundled BaseLib."
        }
        else {
            Write-Host "Installed BaseLib version could not be compared with bundled $bundledBaseLibVersion; replacing it with bundled BaseLib."
        }
    }

    if (Test-Path -LiteralPath $targetPath -PathType Container) {
        Backup-ExistingFolder $targetPath
    }

    New-Item -ItemType Directory -Path $targetPath -Force | Out-Null
    foreach ($file in (Get-ChildItem -LiteralPath $PayloadBaseLibPath -File)) {
        Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $targetPath $file.Name) -Force
    }

    Write-Host "Installed bundled BaseLib."
}

function Install-AnkiSpireLink {
    param([string]$ModsPath)

    $targetPath = Join-Path $ModsPath $ModId
    New-Item -ItemType Directory -Path $targetPath -Force | Out-Null

    $targetConfig = Join-Path $targetPath "$ModId.config"
    $keepConfig = Test-Path -LiteralPath $targetConfig -PathType Leaf

    foreach ($file in (Get-ChildItem -LiteralPath $PayloadModPath -File)) {
        if ($file.Name -eq "$ModId.config" -and $keepConfig) {
            Write-Host "Keeping existing config: $targetConfig"
            continue
        }

        Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $targetPath $file.Name) -Force
    }

    $oldFiles = @(
        "$ModId.config.json",
        "$ModId.Core.dll",
        "$ModId.Core.pdb"
    )

    foreach ($oldFile in $oldFiles) {
        $oldPath = Join-Path $targetPath $oldFile
        if (Test-Path -LiteralPath $oldPath -PathType Leaf) {
            Remove-Item -LiteralPath $oldPath -Force
        }
    }

    Write-Host "Installed $ModId."
}

function Verify-Install {
    param([string]$ModsPath)

    $requiredFiles = @(
        (Join-Path $ModsPath "BaseLib\BaseLib.dll"),
        (Join-Path $ModsPath "BaseLib\BaseLib.json"),
        (Join-Path $ModsPath "BaseLib\BaseLib.pck"),
        (Join-Path $ModsPath "$ModId\$ModId.dll"),
        (Join-Path $ModsPath "$ModId\$ModId.json"),
        (Join-Path $ModsPath "$ModId\$ModId.config")
    )

    $missing = @()
    foreach ($file in $requiredFiles) {
        if (-not (Test-Path -LiteralPath $file -PathType Leaf)) {
            $missing += $file
        }
    }

    if ($missing.Count -gt 0) {
        Exit-WithMessage "Install verification failed. Missing files:`n$($missing -join "`n")"
    }
}

try {
    Write-Step "Checking package"
    Assert-Payload

    Write-Step "Finding Slay the Spire 2"
    $resolvedSts2Path = Resolve-Sts2Path $Sts2Path
    Write-Host "Game folder: $resolvedSts2Path"

    Relaunch-ElevatedIfNeeded $resolvedSts2Path
    Wait-ForClosedGame

    $modsPath = Join-Path $resolvedSts2Path "mods"
    New-Item -ItemType Directory -Path $modsPath -Force | Out-Null

    Write-Step "Installing BaseLib"
    Install-BaseLib $modsPath

    Write-Step "Installing Anki Spire Link 2"
    Install-AnkiSpireLink $modsPath

    Write-Step "Verifying install"
    Verify-Install $modsPath

    Write-Host ""
    Write-Host "Install complete." -ForegroundColor Green
    Write-Host "Restart Slay the Spire 2, open Mods, and check Mod Config."
    Write-Host "You can double-click Check-AnkiSpireLinkSts2.bat to run a health check."
    Write-Host "You can double-click 导出诊断报告.bat to create a shareable diagnostic zip."
    Write-Host "Anki desktop and the AnkiConnect add-on are still required."
    Write-Host "Game log path: %APPDATA%\SlayTheSpire2\logs\godot.log"
    Write-Host ""
    Read-Host "Press Enter to exit"
}
catch {
    Exit-WithMessage "Install failed: $($_.Exception.Message)"
}
