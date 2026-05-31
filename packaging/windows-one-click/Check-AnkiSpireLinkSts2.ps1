[CmdletBinding()]
param(
    [string]$Sts2Path = ""
)

$ErrorActionPreference = "Stop"

$ModId = "AnkiSpireLinkSts2"
$GameFolderName = "Slay the Spire 2"
$Failures = New-Object System.Collections.Generic.List[string]
$Warnings = New-Object System.Collections.Generic.List[string]

function Write-Step {
    param([string]$Message)

    Write-Host ""
    Write-Host "== $Message" -ForegroundColor Cyan
}

function Add-Failure {
    param([string]$Message)

    $Failures.Add($Message)
    Write-Host "[FAIL] $Message" -ForegroundColor Red
}

function Add-Warning {
    param([string]$Message)

    $Warnings.Add($Message)
    Write-Host "[WARN] $Message" -ForegroundColor Yellow
}

function Add-Pass {
    param([string]$Message)

    Write-Host "[ OK ] $Message" -ForegroundColor Green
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

        Add-Failure "Supplied Slay the Spire 2 path is not valid: $requested"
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

    Add-Failure "That folder does not look like a Slay the Spire 2 install."
    return ""
}

function Test-RequiredFile {
    param([string]$PathText)

    if (Test-Path -LiteralPath $PathText -PathType Leaf) {
        Add-Pass $PathText
    }
    else {
        Add-Failure "Missing file: $PathText"
    }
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

function Check-AnkiConnect {
    try {
        $body = '{"action":"version","version":6}'
        $response = Invoke-RestMethod -Uri "http://127.0.0.1:8765" -Method Post -Body $body -ContentType "application/json" -TimeoutSec 3
        if ($null -ne $response -and $null -eq $response.error) {
            Add-Pass "AnkiConnect responded on 127.0.0.1:8765."
        }
        else {
            Add-Warning "AnkiConnect responded, but returned an error. Keep Anki open and check the add-on."
        }
    }
    catch {
        Add-Warning "AnkiConnect did not respond. Open Anki and confirm the AnkiConnect add-on is installed."
    }
}

function Check-Config {
    param([string]$ConfigPath)

    if (-not (Test-Path -LiteralPath $ConfigPath -PathType Leaf)) {
        Add-Failure "Config missing: $ConfigPath"
        return
    }

    try {
        $config = Get-Content -LiteralPath $ConfigPath -Raw | ConvertFrom-Json
        $triggerMode = if ($null -ne $config.TriggerMode) { $config.TriggerMode } else { "AnkiReview" }
        $rewardOnlyMode = if ($null -ne $config.RewardOnlyMode) { $config.RewardOnlyMode } else { "LightPractice" }
        $rewardDeliveryTiming = if ($null -ne $config.RewardDeliveryTiming) { $config.RewardDeliveryTiming } else { "Immediate" }
        $configSchemaVersion = Normalize-IntegerRange $config.ConfigSchemaVersion 4 0 999
        $randomRelicChancePercent = Resolve-RandomRelicChancePercent $config
        if ($null -ne $config.RandomRelicChancePercent -or $null -ne $config.RelicChanceMultiplierPercent -or $null -ne $config.RewardOnlyRelicChancePercent -or $null -ne $config.CardEffectMode) {
            Add-Warning "Legacy config field detected. The mod will migrate it into ConfigSchemaVersion=4 per-mode relic fields and native echo-style card resolution on next launch."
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
        $relicRewardMode = if ($null -ne $config.RelicRewardMode) { $config.RelicRewardMode } else { "WeightedRandom" }
        $commonRelicWeight = if ($null -ne $config.CommonRelicWeight) { [int]$config.CommonRelicWeight } else { 70 }
        $uncommonRelicWeight = if ($null -ne $config.UncommonRelicWeight) { [int]$config.UncommonRelicWeight } else { 25 }
        $rareRelicWeight = if ($null -ne $config.RareRelicWeight) { [int]$config.RareRelicWeight } else { 5 }
        $forcedRelicIds = if ($null -ne $config.ForcedRelicIds) { $config.ForcedRelicIds } else { "" }
        $allowedRelicIds = if ($null -ne $config.AllowedRelicIds) { $config.AllowedRelicIds } else { "" }
        $blockedRelicIds = if ($null -ne $config.BlockedRelicIds) { $config.BlockedRelicIds } else { "" }
        $showRewardStatusPower = if ($null -ne $config.ShowRewardStatusPower) { $config.ShowRewardStatusPower } else { $true }
        $showRewardMessages = if ($null -ne $config.ShowRewardMessages) { $config.ShowRewardMessages } else { $true }
        $showStatusMessages = if ($null -ne $config.ShowStatusMessages) { $config.ShowStatusMessages } else { $true }
        $switchFocusToAnki = if ($null -ne $config.SwitchFocusToAnki) { $config.SwitchFocusToAnki } else { $true }
        $deckName = if ($null -ne $config.DeckName) { [string]$config.DeckName } else { "" }

        Add-Pass "Config readable: ConfigSchemaVersion=$configSchemaVersion, Enabled=$($config.Enabled), TriggerMode=$triggerMode, RewardOnlyMode=$rewardOnlyMode, CardResolution=NativeEchoStyle, RewardDeliveryTiming=$rewardDeliveryTiming, UseCustomAnkiReviewRewards=$useCustomAnkiReviewRewards, CustomAnkiRewards=$customAnkiRewardsSummary, DeckName='$($config.DeckName)', AnkiConnectStartupTimeoutSeconds=$($config.AnkiConnectStartupTimeoutSeconds), InitialCardWaitTimeoutSeconds=$($config.InitialCardWaitTimeoutSeconds), ShowRewardStatusPower=$showRewardStatusPower, AnkiReviewRelicChancePercent=$ankiReviewRelicChancePercent, AnkiEaseRelicChances=Again:$ankiAgainRelicChancePercent/Hard:$ankiHardRelicChancePercent/Good:$ankiGoodRelicChancePercent/Easy:$ankiEasyRelicChancePercent, RewardOnlyModeFallbackRelicChancePercent=$rewardOnlyRelicChancePercent, RewardOnlyModeRelicChances=LightPractice:$rewardOnlyLightPracticeRelicChancePercent/StableResources:$rewardOnlyStableResourcesRelicChancePercent/CardBurst:$rewardOnlyCardBurstRelicChancePercent/TreasureRush:$rewardOnlyTreasureRushRelicChancePercent/Custom:$rewardOnlyCustomRelicChancePercent, CustomReward=$customRewardSummary, RelicRewardMode=$relicRewardMode, RelicWeights=$commonRelicWeight/$uncommonRelicWeight/$rareRelicWeight, ForcedRelicIds='$forcedRelicIds', AllowedRelicIds='$allowedRelicIds', BlockedRelicIds='$blockedRelicIds', MaxAnkiReviewsPerCombat=$($config.MaxAnkiReviewsPerCombat), LimitAnkiToOncePerTurn=$($config.LimitAnkiToOncePerTurn)"
        if ($triggerMode -eq "RewardOnly") {
            Add-Pass "Current play flow: reward-only; no Anki window and no AnkiConnect wait."
        }
        else {
            $deckMode = if ([string]::IsNullOrWhiteSpace($deckName)) { "manual deck selection" } else { "fixed deck '$deckName'" }
            $focusMode = if ($switchFocusToAnki -eq $true) { "will switch focus to Anki" } else { "will not switch focus automatically" }
            Add-Pass "Current play flow: Anki review; $deckMode; $focusMode."
            $ankiFixedRewardMode = if ($useCustomAnkiReviewRewards -eq $true) { "custom per Again/Hard/Good/Easy" } else { "original default table" }
            Add-Pass "Anki fixed rewards: $ankiFixedRewardMode."
        }
        $currentRewardOnlyRelicChancePercent = switch ($rewardOnlyMode) {
            "StableResources" { $rewardOnlyStableResourcesRelicChancePercent; break }
            "CardBurst" { $rewardOnlyCardBurstRelicChancePercent; break }
            "TreasureRush" { $rewardOnlyTreasureRushRelicChancePercent; break }
            "Custom" { $rewardOnlyCustomRelicChancePercent; break }
            default { $rewardOnlyLightPracticeRelicChancePercent }
        }
        $currentModeRelicChancePercent = if ($triggerMode -eq "RewardOnly") { $currentRewardOnlyRelicChancePercent } else { $ankiReviewRelicChancePercent }
        Add-Pass "Current mode relic chance: $currentModeRelicChancePercent%."
        if ($triggerMode -eq "RewardOnly" -and $rewardOnlyMode -eq "Custom") {
            Add-Pass "Reward-only custom fixed reward: $customRewardSummary."
        }
        if ($rewardDeliveryTiming -eq "PostCombat") {
            Add-Pass "Gold and relic rewards will be queued into the post-combat reward screen."
        }
        else {
            Add-Pass "Gold and relic rewards will be granted immediately during combat."
        }

        if ($triggerMode -eq "RewardOnly") {
            Add-Pass "Reward-only mode is enabled ($rewardOnlyMode). Card plays will not open Anki or wait for AnkiConnect."
        }

        if ($cardEffectMode -eq "ExtraPlay") {
            Add-Pass "Card effect boost uses one extra card resolution, so card costs are paid once while OnPlay effects can resolve again."
        }

        if ($config.AnkiConnectStartupTimeoutSeconds -le 0) {
            Add-Warning "AnkiConnect startup timeout is non-positive. The mod will reset it to the recommended 60 seconds on next launch."
        }

        if ($config.InitialCardWaitTimeoutSeconds -eq 0) {
            Add-Pass "Initial card wait is unlimited, so long Anki cards will not be cut off by the mod."
        }

        if ($showRewardStatusPower -eq $true) {
            Add-Pass "Reward status power is enabled, so combat rewards should also appear in the creature status bar."
        }
        else {
            Add-Warning "Reward status power is disabled by config. Reward bubbles can still appear, but the creature status icon will not."
        }

        if ($showRewardMessages -eq $false -and $showStatusMessages -eq $false) {
            Add-Warning "Reward and status speech bubbles are both disabled. Use the creature status bar or re-enable at least one bubble setting if you want visible in-combat text."
        }
        elseif ($showRewardMessages -eq $false) {
            Add-Warning "Reward speech bubbles are disabled by config."
        }
        elseif ($showStatusMessages -eq $false) {
            Add-Warning "Status speech bubbles are disabled by config."
        }

        if ($relicRewardMode -eq "Disabled") {
            Add-Warning "Random relic rewards are disabled by RelicRewardMode."
        }
        elseif ($ankiReviewRelicChancePercent -eq 0 -and $rewardOnlyLightPracticeRelicChancePercent -eq 0 -and $rewardOnlyStableResourcesRelicChancePercent -eq 0 -and $rewardOnlyCardBurstRelicChancePercent -eq 0 -and $rewardOnlyTreasureRushRelicChancePercent -eq 0 -and $rewardOnlyCustomRelicChancePercent -eq 0) {
            Add-Warning "Random relic rewards are disabled because Anki and all reward-only playstyle relic chances are 0%."
        }
        elseif ($ankiReviewRelicChancePercent -eq 100 -or $rewardOnlyLightPracticeRelicChancePercent -eq 100 -or $rewardOnlyStableResourcesRelicChancePercent -eq 100 -or $rewardOnlyCardBurstRelicChancePercent -eq 100 -or $rewardOnlyTreasureRushRelicChancePercent -eq 100 -or $rewardOnlyCustomRelicChancePercent -eq 100) {
            Add-Pass "At least one mode has 100% relic chance, so that mode will try to grant a relic on every random reward roll."
        }
        elseif ($null -ne $randomRelicChancePercent) {
            Add-Pass "Random relic chances: Anki review $ankiReviewRelicChancePercent%, reward-only current $currentRewardOnlyRelicChancePercent%."
        }

        $hasCustomRelicIds = -not [string]::IsNullOrWhiteSpace([string]$forcedRelicIds) `
            -or -not [string]::IsNullOrWhiteSpace([string]$allowedRelicIds) `
            -or -not [string]::IsNullOrWhiteSpace([string]$blockedRelicIds)
        if ($hasCustomRelicIds) {
            if ($relicRewardMode -eq "Disabled") {
                Add-Warning "Custom relic ID rules are configured but RelicRewardMode is Disabled."
            }
            elseif ($currentModeRelicChancePercent -eq 0) {
                Add-Warning "Custom relic ID rules are configured but the current mode relic chance is 0%."
            }
            else {
                Add-Pass "Custom relic ID rules are configured and can apply when random relic rewards trigger."
            }
        }

        if ($config.MaxAnkiReviewsPerCombat -gt 0) {
            Add-Pass "Learning pace enabled: at most $($config.MaxAnkiReviewsPerCombat) Anki review(s) per combat."
        }

        if ($config.LimitAnkiToOncePerTurn -eq $true) {
            Add-Pass "Learning pace enabled: at most one Anki review per turn."
        }
    }
    catch {
        Add-Failure "Config exists but is not valid JSON-like content: $ConfigPath"
    }
}

function Check-HookLogStatus {
    param([string]$LogText)

    $hookNeedle = "Manual card play patch prefixes installed: TryManualPlay=1, NCardPlay.TryPlayCard=1"
    $matches = [regex]::Matches($LogText, "Manual card play patch prefixes installed: TryManualPlay=(\d+), NCardPlay\.TryPlayCard=(\d+)")
    if ($matches.Count -eq 0) {
        Add-Warning "Log does not contain yet: $hookNeedle"
        return
    }

    $latest = $matches[$matches.Count - 1]
    $manualPlayCount = [int]$latest.Groups[1].Value
    $uiPlayCount = [int]$latest.Groups[2].Value
    if ($manualPlayCount -gt 0 -and $uiPlayCount -gt 0) {
        Add-Pass "Hook loaded: TryManualPlay=$manualPlayCount, NCardPlay.TryPlayCard=$uiPlayCount."
    }
    else {
        Add-Warning "Hook incomplete: TryManualPlay=$manualPlayCount, NCardPlay.TryPlayCard=$uiPlayCount. Restart the game and check that the mod is enabled."
    }
}

function Check-Log {
    $logPath = Join-Path $env:APPDATA "SlayTheSpire2\logs\godot.log"
    if (-not (Test-Path -LiteralPath $logPath -PathType Leaf)) {
        Add-Warning "Game log not found yet: $logPath"
        return
    }

    $log = Get-Content -LiteralPath $logPath -Raw
    $needles = @(
        "Loaded mod manifest AnkiSpireLinkSts2",
        "Registered BaseLib config panel for Anki Spire Link 2",
        "Installed Chinese BaseLib config labels and power text for Anki Spire Link 2"
    )

    foreach ($needle in $needles) {
        if ($log.Contains($needle)) {
            Add-Pass "Log contains: $needle"
        }
        else {
            Add-Warning "Log does not contain yet: $needle"
        }
    }

    Check-HookLogStatus $log
}

try {
    Write-Step "Finding Slay the Spire 2"
    $resolvedSts2Path = Resolve-Sts2Path $Sts2Path
    if ([string]::IsNullOrWhiteSpace($resolvedSts2Path)) {
        throw "Slay the Spire 2 path could not be resolved."
    }

    Add-Pass "Game folder: $resolvedSts2Path"

    Write-Step "Checking installed mod files"
    $modsPath = Join-Path $resolvedSts2Path "mods"
    $baseLibDllPath = Join-Path $modsPath "BaseLib\BaseLib.dll"
    $baseLibManifestPath = Join-Path $modsPath "BaseLib\BaseLib.json"
    $modDllPath = Join-Path $modsPath "$ModId\$ModId.dll"
    $modManifestPath = Join-Path $modsPath "$ModId\$ModId.json"
    Test-RequiredFile $baseLibDllPath
    Test-RequiredFile $baseLibManifestPath
    Test-RequiredFile (Join-Path $modsPath "BaseLib\BaseLib.pck")
    Test-RequiredFile $modDllPath
    Test-RequiredFile $modManifestPath
    Add-Pass "BaseLib manifest version: $(Get-ModManifestVersion $baseLibManifestPath)"
    Add-Pass "Mod manifest version: $(Get-ModManifestVersion $modManifestPath)"
    if (Test-Path -LiteralPath $baseLibDllPath -PathType Leaf) {
        Add-Pass "BaseLib DLL identity: $(Get-FileIdentity $baseLibDllPath)"
    }
    if (Test-Path -LiteralPath $modDllPath -PathType Leaf) {
        Add-Pass "Mod DLL identity: $(Get-FileIdentity $modDllPath)"
    }
    Check-Config (Join-Path $modsPath "$ModId\$ModId.config")

    Write-Step "Checking AnkiConnect"
    Check-AnkiConnect

    Write-Step "Checking latest game log"
    Check-Log

    Write-Host ""
    if ($Failures.Count -gt 0) {
        Write-Host "Health check finished with $($Failures.Count) failure(s) and $($Warnings.Count) warning(s)." -ForegroundColor Red
        Write-Host "Run Install-AnkiSpireLinkSts2.bat again, then restart Slay the Spire 2."
        $exitCode = 2
    }
    elseif ($Warnings.Count -gt 0) {
        Write-Host "Health check finished with $($Warnings.Count) warning(s)." -ForegroundColor Yellow
        Write-Host "Warnings can be normal before first launching the game or before opening Anki."
        $exitCode = 1
    }
    else {
        Write-Host "Health check passed." -ForegroundColor Green
        $exitCode = 0
    }

    Write-Host ""
    Read-Host "Press Enter to exit"
    exit $exitCode
}
catch {
    Add-Failure "Health check crashed: $($_.Exception.Message)"
    Write-Host ""
    Read-Host "Press Enter to exit"
    exit 3
}
