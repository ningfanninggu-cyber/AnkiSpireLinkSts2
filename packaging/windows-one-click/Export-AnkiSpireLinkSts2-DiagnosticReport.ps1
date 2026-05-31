[CmdletBinding()]
param(
    [string]$Sts2Path = ""
)

$ErrorActionPreference = "Stop"

$ModId = "AnkiSpireLinkSts2"
$ModDllFileName = "AnkiSpireLinkSts2.dll"
$GameFolderName = "Slay the Spire 2"
$Timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$ReportBase = Join-Path $PSScriptRoot "diagnostic-reports"
$ReportRoot = Join-Path $ReportBase "AnkiSpireLinkSts2-DiagnosticReport-$Timestamp"
$ReportPath = Join-Path $ReportRoot "diagnostic-summary.txt"

function Redact-DiagnosticText {
    param([string]$Text)

    if ($null -eq $Text) {
        return ""
    }

    $redacted = $Text
    $homePaths = @($env:USERPROFILE, $env:HOME) |
        Where-Object { -not [string]::IsNullOrWhiteSpace($_) } |
        Select-Object -Unique

    foreach ($homePath in $homePaths) {
        $redacted = [regex]::Replace(
            $redacted,
            [regex]::Escape($homePath),
            "<UserHome>",
            [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
    }

    if (-not [string]::IsNullOrWhiteSpace($env:USERNAME)) {
        $redacted = [regex]::Replace(
            $redacted,
            [regex]::Escape($env:USERNAME),
            "<User>",
            [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
    }

    return $redacted
}

function Write-Step {
    param([string]$Message)

    Write-Host ""
    Write-Host "== $Message" -ForegroundColor Cyan
}

function Write-Report {
    param([string]$Message = "")

    $redactedMessage = Redact-DiagnosticText $Message
    Write-Host $redactedMessage
    Add-Content -LiteralPath $ReportPath -Value $redactedMessage -Encoding UTF8
}

function Normalize-IntegerRange {
    param(
        [object]$Value,
        [int]$Default,
        [int]$Min,
        [int]$Max
    )

    if ($null -eq $Value) {
        return $Default
    }

    $parsed = [int]$Value
    return [Math]::Min($Max, [Math]::Max($Min, $parsed))
}

function Resolve-RandomRelicChancePercent {
    param([object]$config)

    if ($null -ne $config.RandomRelicChancePercent -and [int]$config.RandomRelicChancePercent -ge 0) {
        return Normalize-IntegerRange $config.RandomRelicChancePercent 8 0 100
    }

    if ($null -ne $config.RelicChanceMultiplierPercent) {
        $legacyMultiplier = Normalize-IntegerRange $config.RelicChanceMultiplierPercent 100 0 1000
        return Normalize-IntegerRange ([int](8 * $legacyMultiplier / 100)) 8 0 100
    }

    return 8
}

function Resolve-RewardOnlyModeRelicChancePercent {
    param(
        [object]$Value,
        [int]$Fallback
    )

    if ($null -ne $Value -and [int]$Value -ge 0) {
        return Normalize-IntegerRange $Value $Fallback 0 100
    }

    return Normalize-IntegerRange $Fallback 8 0 100
}

function Resolve-AnkiEaseRelicChancePercent {
    param(
        [object]$Value,
        [int]$Fallback
    )

    if ($null -ne $Value -and [int]$Value -ge 0) {
        return Normalize-IntegerRange $Value $Fallback 0 100
    }

    return Normalize-IntegerRange $Fallback 8 0 100
}

function Resolve-CustomRewardSummary {
    param(
        [object]$Reward,
        [int]$DefaultMultiplier,
        [int]$DefaultBlock,
        [int]$DefaultMaxHp,
        [int]$DefaultEnergy,
        [int]$DefaultDraw,
        [int]$DefaultTemporaryStrength,
        [int]$DefaultTemporaryDexterity,
        [int]$DefaultHeal,
        [int]$DefaultGold
    )

    $multiplier = Normalize-IntegerRange $(if ($null -ne $Reward) { $Reward.Multiplier } else { $null }) $DefaultMultiplier 1 5
    $block = Normalize-IntegerRange $(if ($null -ne $Reward) { $Reward.Block } else { $null }) $DefaultBlock 0 99
    $maxHp = Normalize-IntegerRange $(if ($null -ne $Reward) { $Reward.MaxHp } else { $null }) $DefaultMaxHp 0 20
    $energy = Normalize-IntegerRange $(if ($null -ne $Reward) { $Reward.Energy } else { $null }) $DefaultEnergy 0 10
    $draw = Normalize-IntegerRange $(if ($null -ne $Reward) { $Reward.Draw } else { $null }) $DefaultDraw 0 10
    $temporaryStrength = Normalize-IntegerRange $(if ($null -ne $Reward) { $Reward.TemporaryStrength } else { $null }) $DefaultTemporaryStrength 0 20
    $temporaryDexterity = Normalize-IntegerRange $(if ($null -ne $Reward) { $Reward.TemporaryDexterity } else { $null }) $DefaultTemporaryDexterity 0 20
    $heal = Normalize-IntegerRange $(if ($null -ne $Reward) { $Reward.Heal } else { $null }) $DefaultHeal 0 50
    $gold = Normalize-IntegerRange $(if ($null -ne $Reward) { $Reward.Gold } else { $null }) $DefaultGold 0 999
    return "Multiplier:$multiplier/Block:$block/MaxHp:$maxHp/Energy:$energy/Draw:$draw/TempStr:$temporaryStrength/TempDex:$temporaryDexterity/Heal:$heal/Gold:$gold"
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

        Write-Report "[FAIL] Supplied Slay the Spire 2 path is not valid: $requested"
        return ""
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
    $manualPath = Normalize-InputPath (Read-Host "Slay the Spire 2 folder")

    if (Test-Sts2InstallPath $manualPath) {
        return (Resolve-Path -LiteralPath $manualPath).Path
    }

    Write-Report "[FAIL] That folder does not look like a Slay the Spire 2 install."
    return ""
}

function Copy-IfExists {
    param(
        [string]$Source,
        [string]$Destination
    )

    if (Test-Path -LiteralPath $Source -PathType Leaf) {
        New-Item -ItemType Directory -Force -Path (Split-Path -Parent $Destination) | Out-Null
        $raw = Get-Content -LiteralPath $Source -Raw
        $redacted = Redact-DiagnosticText $raw
        $redacted | Set-Content -LiteralPath $Destination -Encoding UTF8
        Write-Report "[ OK ] Copied redacted: $Source"
    }
    else {
        Write-Report "[MISS] $Source"
    }
}

function Describe-File {
    param([string]$PathText)

    if (Test-Path -LiteralPath $PathText -PathType Leaf) {
        return "[ OK ] $(Get-FileIdentity $PathText)"
    }

    return "[MISS] $PathText"
}

function Get-FileIdentity {
    param([string]$PathText)

    if (-not (Test-Path -LiteralPath $PathText -PathType Leaf)) {
        return "$PathText | missing"
    }

    $item = Get-Item -LiteralPath $PathText
    $fileVersion = if ([string]::IsNullOrWhiteSpace($item.VersionInfo.FileVersion)) { "unknown" } else { $item.VersionInfo.FileVersion }
    $productVersion = if ([string]::IsNullOrWhiteSpace($item.VersionInfo.ProductVersion)) { "unknown" } else { $item.VersionInfo.ProductVersion }
    return "$PathText | bytes=$($item.Length) | ProductVersion=$productVersion | FileVersion=$fileVersion | LastWriteTimeUtc=$($item.LastWriteTimeUtc.ToString('yyyy-MM-dd HH:mm:ss'))"
}

function Get-ModManifestVersion {
    param([string]$ManifestPath)

    if (-not (Test-Path -LiteralPath $ManifestPath -PathType Leaf)) {
        return "missing"
    }

    try {
        $manifest = Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json
        if ($null -eq $manifest.version -or [string]::IsNullOrWhiteSpace([string]$manifest.version)) {
            return "unknown"
        }

        return ([string]$manifest.version).Trim()
    }
    catch {
        return "unreadable"
    }
}

function Export-Config {
    param([string]$ConfigPath)

    Write-Step "Collecting mod config"
    Copy-IfExists $ConfigPath (Join-Path $ReportRoot "mod-config\AnkiSpireLinkSts2.config")

    if (-not (Test-Path -LiteralPath $ConfigPath -PathType Leaf)) {
        return
    }

    try {
        $config = Get-Content -LiteralPath $ConfigPath -Raw | ConvertFrom-Json
        $triggerMode = if ($null -ne $config.TriggerMode) { [string]$config.TriggerMode } else { "AnkiReview" }
        $relicRewardMode = if ($null -ne $config.RelicRewardMode) { [string]$config.RelicRewardMode } else { "WeightedRandom" }
        $rewardDeliveryTiming = if ($null -ne $config.RewardDeliveryTiming) { [string]$config.RewardDeliveryTiming } else { "Immediate" }
        $configSchemaVersion = Normalize-IntegerRange $config.ConfigSchemaVersion 4 0 999
        $randomRelicChancePercent = Resolve-RandomRelicChancePercent $config
        if ($null -ne $config.RandomRelicChancePercent -or $null -ne $config.RelicChanceMultiplierPercent -or $null -ne $config.RewardOnlyRelicChancePercent -or $null -ne $config.CardEffectMode) {
            Write-Report "[WARN] Legacy config field detected. The mod will migrate it into ConfigSchemaVersion=4 per-mode relic fields and native echo-style card resolution on next launch."
        }
        $ankiReviewRelicChancePercent = if ($null -ne $config.AnkiReviewRelicChancePercent -and [int]$config.AnkiReviewRelicChancePercent -ge 0) { Normalize-IntegerRange $config.AnkiReviewRelicChancePercent $randomRelicChancePercent 0 100 } else { $randomRelicChancePercent }
        $ankiAgainRelicChancePercent = Resolve-AnkiEaseRelicChancePercent $config.AnkiAgainRelicChancePercent $ankiReviewRelicChancePercent
        $ankiHardRelicChancePercent = Resolve-AnkiEaseRelicChancePercent $config.AnkiHardRelicChancePercent $ankiReviewRelicChancePercent
        $ankiGoodRelicChancePercent = Resolve-AnkiEaseRelicChancePercent $config.AnkiGoodRelicChancePercent $ankiReviewRelicChancePercent
        $ankiEasyRelicChancePercent = Resolve-AnkiEaseRelicChancePercent $config.AnkiEasyRelicChancePercent $ankiReviewRelicChancePercent
        $rewardOnlyRelicChancePercent = Normalize-IntegerRange $config.RewardOnlyRelicChancePercent 8 0 100
        $rewardOnlyLightPracticeRelicChancePercent = Resolve-RewardOnlyModeRelicChancePercent $config.RewardOnlyLightPracticeRelicChancePercent $rewardOnlyRelicChancePercent
        $rewardOnlyStableResourcesRelicChancePercent = Resolve-RewardOnlyModeRelicChancePercent $config.RewardOnlyStableResourcesRelicChancePercent $rewardOnlyRelicChancePercent
        $rewardOnlyCardBurstRelicChancePercent = Resolve-RewardOnlyModeRelicChancePercent $config.RewardOnlyCardBurstRelicChancePercent $rewardOnlyRelicChancePercent
        $rewardOnlyTreasureRushRelicChancePercent = Resolve-RewardOnlyModeRelicChancePercent $config.RewardOnlyTreasureRushRelicChancePercent $rewardOnlyRelicChancePercent
        $rewardOnlyCustomRelicChancePercent = Resolve-RewardOnlyModeRelicChancePercent $config.RewardOnlyCustomRelicChancePercent $rewardOnlyRelicChancePercent
        $customRewardMultiplier = Normalize-IntegerRange $config.CustomRewardMultiplier 1 1 5
        $customRewardBlock = Normalize-IntegerRange $config.CustomRewardBlock 3 0 99
        $customRewardMaxHp = Normalize-IntegerRange $config.CustomRewardMaxHp 0 0 20
        $customRewardEnergy = Normalize-IntegerRange $config.CustomRewardEnergy 0 0 10
        $customRewardDraw = Normalize-IntegerRange $config.CustomRewardDraw 1 0 10
        $customRewardTemporaryStrength = Normalize-IntegerRange $config.CustomRewardTemporaryStrength 0 0 20
        $customRewardTemporaryDexterity = Normalize-IntegerRange $config.CustomRewardTemporaryDexterity 0 0 20
        $customRewardHeal = Normalize-IntegerRange $config.CustomRewardHeal 0 0 50
        $customRewardGold = Normalize-IntegerRange $config.CustomRewardGold 0 0 999
        $customRewardSummary = "Multiplier:$customRewardMultiplier/Block:$customRewardBlock/MaxHp:$customRewardMaxHp/Energy:$customRewardEnergy/Draw:$customRewardDraw/TempStr:$customRewardTemporaryStrength/TempDex:$customRewardTemporaryDexterity/Heal:$customRewardHeal/Gold:$customRewardGold"
        $useCustomAnkiReviewRewards = if ($null -ne $config.UseCustomAnkiReviewRewards) { $config.UseCustomAnkiReviewRewards } else { $false }
        $customAnkiAgainRewardSummary = Resolve-CustomRewardSummary $config.CustomAnkiAgainReward 1 0 1 0 0 0 0 0 0
        $customAnkiHardRewardSummary = Resolve-CustomRewardSummary $config.CustomAnkiHardReward 1 3 0 1 0 0 0 0 0
        $customAnkiGoodRewardSummary = Resolve-CustomRewardSummary $config.CustomAnkiGoodReward 2 0 0 0 1 1 0 0 0
        $customAnkiEasyRewardSummary = Resolve-CustomRewardSummary $config.CustomAnkiEasyReward 4 0 0 1 1 1 1 0 0
        $customAnkiRewardsSummary = "Again:$customAnkiAgainRewardSummary; Hard:$customAnkiHardRewardSummary; Good:$customAnkiGoodRewardSummary; Easy:$customAnkiEasyRewardSummary"
        $forcedRelicIds = if ($null -ne $config.ForcedRelicIds) { [string]$config.ForcedRelicIds } else { "" }
        $allowedRelicIds = if ($null -ne $config.AllowedRelicIds) { [string]$config.AllowedRelicIds } else { "" }
        $blockedRelicIds = if ($null -ne $config.BlockedRelicIds) { [string]$config.BlockedRelicIds } else { "" }

        Write-Report "Config summary:"
        Write-Report "  ConfigSchemaVersion=$configSchemaVersion"
        Write-Report "  Enabled=$($config.Enabled)"
        Write-Report "  TriggerMode=$triggerMode"
        Write-Report "  RewardOnlyMode=$($config.RewardOnlyMode)"
        Write-Report "  CardResolution=NativeEchoStyle"
        Write-Report "  RewardDeliveryTiming=$rewardDeliveryTiming"
        Write-Report "  UseCustomAnkiReviewRewards=$useCustomAnkiReviewRewards"
        Write-Report "  CustomAnkiRewards=$customAnkiRewardsSummary"
        Write-Report "  DeckName='$($config.DeckName)'"
        Write-Report "  InitialCardWaitTimeoutSeconds=$($config.InitialCardWaitTimeoutSeconds)"
        if ($null -ne $config.RandomRelicChancePercent) {
            Write-Report "  LegacyRandomRelicChancePercent=$($config.RandomRelicChancePercent)"
        }
        if ($null -ne $config.RewardOnlyRelicChancePercent) {
            Write-Report "  LegacyRewardOnlyRelicChancePercent=$($config.RewardOnlyRelicChancePercent)"
        }
        Write-Report "  AnkiReviewRelicChancePercent=$ankiReviewRelicChancePercent"
        Write-Report "  AnkiAgainRelicChancePercent=$ankiAgainRelicChancePercent"
        Write-Report "  AnkiHardRelicChancePercent=$ankiHardRelicChancePercent"
        Write-Report "  AnkiGoodRelicChancePercent=$ankiGoodRelicChancePercent"
        Write-Report "  AnkiEasyRelicChancePercent=$ankiEasyRelicChancePercent"
        Write-Report "  RewardOnlyModeFallbackRelicChancePercent=$rewardOnlyRelicChancePercent"
        Write-Report "  RewardOnlyLightPracticeRelicChancePercent=$rewardOnlyLightPracticeRelicChancePercent"
        Write-Report "  RewardOnlyStableResourcesRelicChancePercent=$rewardOnlyStableResourcesRelicChancePercent"
        Write-Report "  RewardOnlyCardBurstRelicChancePercent=$rewardOnlyCardBurstRelicChancePercent"
        Write-Report "  RewardOnlyTreasureRushRelicChancePercent=$rewardOnlyTreasureRushRelicChancePercent"
        Write-Report "  RewardOnlyCustomRelicChancePercent=$rewardOnlyCustomRelicChancePercent"
        Write-Report "  CustomReward=$customRewardSummary"
        Write-Report "  RelicRewardMode=$relicRewardMode"
        Write-Report "  RelicWeights=$($config.CommonRelicWeight)/$($config.UncommonRelicWeight)/$($config.RareRelicWeight)"
        Write-Report "  ForcedRelicIds='$forcedRelicIds'"
        Write-Report "  AllowedRelicIds='$allowedRelicIds'"
        Write-Report "  BlockedRelicIds='$blockedRelicIds'"
        Write-Report "  MaxAnkiReviewsPerCombat=$($config.MaxAnkiReviewsPerCombat)"
        Write-Report "  LimitAnkiToOncePerTurn=$($config.LimitAnkiToOncePerTurn)"
        Write-Report "  ShowRewardStatusPower=$($config.ShowRewardStatusPower)"
        Write-Report "  ShowRewardMessages=$($config.ShowRewardMessages)"
        Write-Report "  ShowStatusMessages=$($config.ShowStatusMessages)"
        $switchFocusToAnki = if ($null -ne $config.SwitchFocusToAnki) { $config.SwitchFocusToAnki } else { $true }
        $deckName = if ($null -ne $config.DeckName) { [string]$config.DeckName } else { "" }
        Write-Report "  SwitchFocusToAnki=$switchFocusToAnki"
        if ($triggerMode -eq "RewardOnly") {
            Write-Report "[ OK ] Current play flow: reward-only; no Anki window and no AnkiConnect wait."
        }
        else {
            $deckMode = if ([string]::IsNullOrWhiteSpace($deckName)) { "manual deck selection" } else { "fixed deck '$deckName'" }
            $focusMode = if ($switchFocusToAnki -eq $true) { "will switch focus to Anki" } else { "will not switch focus automatically" }
            Write-Report "[ OK ] Current play flow: Anki review; $deckMode; $focusMode."
            $ankiFixedRewardMode = if ($useCustomAnkiReviewRewards -eq $true) { "custom per Again/Hard/Good/Easy" } else { "original default table" }
            Write-Report "[ OK ] Anki fixed rewards: $ankiFixedRewardMode."
        }
        $currentRewardOnlyRelicChancePercent = switch ([string]$config.RewardOnlyMode) {
            "StableResources" { $rewardOnlyStableResourcesRelicChancePercent; break }
            "CardBurst" { $rewardOnlyCardBurstRelicChancePercent; break }
            "TreasureRush" { $rewardOnlyTreasureRushRelicChancePercent; break }
            "Custom" { $rewardOnlyCustomRelicChancePercent; break }
            default { $rewardOnlyLightPracticeRelicChancePercent }
        }
        $currentModeRelicChancePercent = if ($triggerMode -eq "RewardOnly") { $currentRewardOnlyRelicChancePercent } else { $ankiReviewRelicChancePercent }
        Write-Report "[ OK ] Current mode relic chance: $currentModeRelicChancePercent%."
        if ($triggerMode -eq "RewardOnly" -and [string]$config.RewardOnlyMode -eq "Custom") {
            Write-Report "[ OK ] Reward-only custom fixed reward: $customRewardSummary."
        }
        if ($rewardDeliveryTiming -eq "PostCombat") {
            Write-Report "[ OK ] Gold and relic rewards will be queued into the post-combat reward screen."
        }
        else {
            Write-Report "[ OK ] Gold and relic rewards will be granted immediately during combat."
        }

        if ($triggerMode -eq "RewardOnly") {
            Write-Report "[ OK ] Current mode is reward-only ($($config.RewardOnlyMode)). Card plays should not open Anki or wait for AnkiConnect."
        }
        else {
            Write-Report "[INFO] Current mode is Anki review. Card plays should wait for a real Anki answer."
        }

        $hasCustomRelicIds = -not [string]::IsNullOrWhiteSpace($forcedRelicIds) `
            -or -not [string]::IsNullOrWhiteSpace($allowedRelicIds) `
            -or -not [string]::IsNullOrWhiteSpace($blockedRelicIds)
        if ($hasCustomRelicIds) {
            if ($relicRewardMode -eq "Disabled") {
                Write-Report "[WARN] Custom relic ID rules are configured but RelicRewardMode is Disabled."
            }
            elseif ($currentModeRelicChancePercent -eq 0) {
                Write-Report "[WARN] Custom relic ID rules are configured but the current mode relic chance is 0%."
            }
            else {
                Write-Report "[ OK ] Custom relic ID rules are configured and can apply when random relic rewards trigger."
            }
        }

        if ($config.ShowRewardStatusPower -eq $false) {
            Write-Report "[WARN] Reward status power is disabled, so the creature status-bar record will not appear."
        }

        if ($config.ShowRewardMessages -eq $false -and $config.ShowStatusMessages -eq $false) {
            Write-Report "[WARN] Reward and status speech bubbles are both disabled. Use the creature status bar or re-enable at least one bubble setting if you want visible in-combat text."
        }
        elseif ($config.ShowRewardMessages -eq $false) {
            Write-Report "[WARN] Reward speech bubbles are disabled by config."
        }
        elseif ($config.ShowStatusMessages -eq $false) {
            Write-Report "[WARN] Status speech bubbles are disabled by config."
        }
    }
    catch {
        Write-Report "[FAIL] Config exists but could not be parsed: $($_.Exception.Message)"
    }
}

function Export-InstalledFiles {
    param([string]$ModsPath)

    Write-Step "Checking installed mod files"
    $required = @(
        (Join-Path $ModsPath "BaseLib\BaseLib.dll"),
        (Join-Path $ModsPath "BaseLib\BaseLib.json"),
        (Join-Path $ModsPath "BaseLib\BaseLib.pck"),
        (Join-Path $ModsPath "$ModId\$ModDllFileName"),
        (Join-Path $ModsPath "$ModId\$ModId.json"),
        (Join-Path $ModsPath "$ModId\$ModId.config")
    )

    foreach ($path in $required) {
        Write-Report (Describe-File $path)
    }

    $baseLibDllPath = Join-Path $ModsPath "BaseLib\BaseLib.dll"
    $baseLibManifestPath = Join-Path $ModsPath "BaseLib\BaseLib.json"
    $modDllPath = Join-Path $ModsPath "$ModId\$ModDllFileName"
    $modManifestPath = Join-Path $ModsPath "$ModId\$ModId.json"
    Write-Report "BaseLib manifest version: $(Get-ModManifestVersion $baseLibManifestPath)"
    Write-Report "Mod manifest version: $(Get-ModManifestVersion $modManifestPath)"
    if (Test-Path -LiteralPath $baseLibDllPath -PathType Leaf) {
        Write-Report "BaseLib DLL identity: $(Get-FileIdentity $baseLibDllPath)"
    }
    if (Test-Path -LiteralPath $modDllPath -PathType Leaf) {
        Write-Report "Mod DLL identity: $(Get-FileIdentity $modDllPath)"
    }

    $listingPath = Join-Path $ReportRoot "installed-files.txt"
    foreach ($path in $required) {
        Redact-DiagnosticText (Describe-File $path) | Add-Content -LiteralPath $listingPath -Encoding UTF8
    }
}

function Export-AnkiConnect {
    Write-Step "Checking AnkiConnect"
    $outputDir = Join-Path $ReportRoot "anki-connect"
    New-Item -ItemType Directory -Force -Path $outputDir | Out-Null

    try {
        $body = '{"action":"version","version":6}'
        $response = Invoke-RestMethod -Uri "http://127.0.0.1:8765" -Method Post -Body $body -ContentType "application/json" -TimeoutSec 3
        $json = $response | ConvertTo-Json -Depth 10
        $json | Set-Content -LiteralPath (Join-Path $outputDir "response.json") -Encoding UTF8

        if ($null -ne $response -and $null -eq $response.error) {
            Write-Report "[ OK ] AnkiConnect responded on 127.0.0.1:8765."
        }
        else {
            Write-Report "[WARN] AnkiConnect responded but returned an error."
        }
    }
    catch {
        Redact-DiagnosticText $_.Exception.Message | Set-Content -LiteralPath (Join-Path $outputDir "error.txt") -Encoding UTF8
        Write-Report "[WARN] AnkiConnect did not respond: $($_.Exception.Message)"
    }
}

function Write-HookStatusFromLog {
    param([string]$LogText)

    $hookNeedle = "Manual card play patch prefixes installed: TryManualPlay=1, NCardPlay.TryPlayCard=1"
    $matches = [regex]::Matches($LogText, "Manual card play patch prefixes installed: TryManualPlay=(\d+), NCardPlay\.TryPlayCard=(\d+)")
    if ($matches.Count -eq 0) {
        Write-Report "[WARN] Log does not contain yet: $hookNeedle"
        return
    }

    $latest = $matches[$matches.Count - 1]
    $manualPlayCount = [int]$latest.Groups[1].Value
    $uiPlayCount = [int]$latest.Groups[2].Value
    if ($manualPlayCount -gt 0 -and $uiPlayCount -gt 0) {
        Write-Report "[ OK ] Hook loaded: TryManualPlay=$manualPlayCount, NCardPlay.TryPlayCard=$uiPlayCount."
    }
    else {
        Write-Report "[WARN] Hook incomplete: TryManualPlay=$manualPlayCount, NCardPlay.TryPlayCard=$uiPlayCount."
    }
}

function Export-AnkiRelatedLogLines {
    param(
        [string]$LogText,
        [string]$LogDir
    )

    $lines = $LogText -split "`r?`n" |
        Where-Object {
            $_ -match "Anki|AnkiSpireLink|AnkiConnect|Manual card play patch|BaseLib config|Reward-only|reward-only|hook"
        } |
        Select-Object -Last 300

    if ($null -eq $lines -or $lines.Count -eq 0) {
        Write-Report "[WARN] No Anki-related lines found in godot.log yet."
        return
    }

    $lines | ForEach-Object { Redact-DiagnosticText $_ } | Set-Content -LiteralPath (Join-Path $LogDir "anki-related-lines.txt") -Encoding UTF8
    Write-Report "[ OK ] Exported recent Anki-related log lines: logs\anki-related-lines.txt"
}

function Export-GameLog {
    Write-Step "Collecting latest game log"
    $logPath = Join-Path $env:APPDATA "SlayTheSpire2\logs\godot.log"
    $logDir = Join-Path $ReportRoot "logs"

    if (-not (Test-Path -LiteralPath $logPath -PathType Leaf)) {
        Write-Report "[WARN] Game log not found yet: $logPath"
        return
    }

    New-Item -ItemType Directory -Force -Path $logDir | Out-Null

    $log = Get-Content -LiteralPath $logPath -Raw
    $redactedLog = Redact-DiagnosticText $log
    $redactedLog | Set-Content -LiteralPath (Join-Path $logDir "godot.log") -Encoding UTF8
    Get-Content -LiteralPath $logPath -Tail 400 |
        ForEach-Object { Redact-DiagnosticText $_ } |
        Set-Content -LiteralPath (Join-Path $logDir "godot-tail.txt") -Encoding UTF8

    $needles = @(
        "Loaded mod manifest AnkiSpireLinkSts2",
        "Registered BaseLib config panel for Anki Spire Link 2",
        "Installed Chinese BaseLib config labels and power text for Anki Spire Link 2"
    )

    foreach ($needle in $needles) {
        if ($log.Contains($needle)) {
            Write-Report "[ OK ] Log contains: $needle"
        }
        else {
            Write-Report "[WARN] Log does not contain yet: $needle"
        }
    }

    Write-HookStatusFromLog $log
    Export-AnkiRelatedLogLines $redactedLog $logDir
}

try {
    New-Item -ItemType Directory -Force -Path $ReportRoot | Out-Null
    "Anki Spire Link 2 diagnostic report" | Set-Content -LiteralPath $ReportPath -Encoding UTF8
    "This diagnostic package redacts local user names and home-folder paths where possible. Please still review it before sharing publicly." | Set-Content -LiteralPath (Join-Path $ReportRoot "privacy-note.txt") -Encoding UTF8
    Write-Report "Created: $(Get-Date -Format s)"
    Write-Report "Computer: $env:COMPUTERNAME"
    Write-Report "User: $env:USERNAME"
    Write-Report "PowerShell: $($PSVersionTable.PSVersion)"
    Write-Report ""

    Write-Step "Finding Slay the Spire 2"
    $resolvedSts2Path = Resolve-Sts2Path $Sts2Path
    Write-Report "Game folder: $resolvedSts2Path"

    if (-not [string]::IsNullOrWhiteSpace($resolvedSts2Path)) {
        $modsPath = Join-Path $resolvedSts2Path "mods"
        Export-InstalledFiles $modsPath
        Export-Config (Join-Path $modsPath "$ModId\$ModId.config")
    }

    Export-AnkiConnect
    Export-GameLog

    $zipPath = "$ReportRoot.zip"
    if (Test-Path -LiteralPath $zipPath -PathType Leaf) {
        Remove-Item -LiteralPath $zipPath -Force
    }

    Compress-Archive -Path (Join-Path $ReportRoot "*") -DestinationPath $zipPath -Force

    Write-Host ""
    Write-Host "Diagnostic report created:" -ForegroundColor Green
    Write-Host $zipPath
    Write-Host ""
    Write-Host "Send this zip when asking someone to diagnose the mod." -ForegroundColor Green
    Write-Host ""
    Read-Host "Press Enter to exit"
    exit 0
}
catch {
    Write-Host ""
    Write-Host "Diagnostic report failed: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
    Read-Host "Press Enter to exit"
    exit 3
}
