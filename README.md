# Anki Spire Link 2

Route A playable build for a Slay the Spire 2 version of Anki Spire Link.

This is the single-player-first version: start the game with the mod enabled,
play a normal card in combat, complete one real Anki desktop review through
AnkiConnect, then receive the same rating-based rewards as the original mod.
If the Anki review cannot complete, the card play is cancelled and can be
retried by playing the card again.

## Current Scope

- single-player manual card plays only
- normal cards only: attacks, skills, and powers
- real Anki desktop reviews through AnkiConnect on `127.0.0.1:8765`
- manual deck choice by default, with optional auto deck opening
- same fixed rewards and random reward odds as the original mod
- STS2 rewards and relics only; no Slay the Spire 1 relic IDs or Java APIs
- multiplayer and larger custom mechanics are intentionally out of this first
  Route A build

## Requirements

- Slay the Spire 2 installed through Steam
- Anki desktop installed
- AnkiConnect installed and enabled in Anki
- BaseLib installed in STS2, or use the Windows one-click package below to
  install the bundled BaseLib automatically when it is missing
- This mod installed in the STS2 `mods` folder for your OS:

```text
# macOS, default Steam library
~/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods/AnkiSpireLinkSts2

# Windows, default Steam library
C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\AnkiSpireLinkSts2
```

The installed folder should contain exactly the gameplay manifest, DLL, PDB, and
config file:

```text
AnkiSpireLinkSts2.json
AnkiSpireLinkSts2.dll
AnkiSpireLinkSts2.pdb
AnkiSpireLinkSts2.config
```

## Windows One-Click Package

Build the Windows package from this repository with:

```bash
tools/build-windows-one-click-package.sh
```

The generated zip is:

```text
dist/AnkiSpireLinkSts2-Windows-OneClick-With-BaseLib.zip
```

The user-facing flow is:

1. Unzip `AnkiSpireLinkSts2-Windows-OneClick-With-BaseLib.zip`.
2. Open `00-先看这个-安装步骤.txt` for the Chinese step-by-step guide.
3. Double-click `Install-AnkiSpireLinkSts2.bat`.
4. Optionally double-click `Check-AnkiSpireLinkSts2.bat` after installation to
   verify the game folder, BaseLib, this mod, config, AnkiConnect, and log
   markers.
5. Double-click `导出诊断报告.bat` when you need a shareable support bundle. It
   zips the mod config, latest STS2 log, install-file checks, AnkiConnect
   response, hook-load markers, and a short Anki-related log slice.
6. Let the installer auto-detect Steam's Slay the Spire 2 folder, or paste the
   game folder if prompted.
7. Restart Slay the Spire 2.

The installer creates the STS2 `mods` folder when needed, installs this mod,
installs the bundled `BaseLib` only when BaseLib is missing or incomplete, and
preserves an existing `AnkiSpireLinkSts2.config` so user settings are not reset.
The zip also includes `使用说明-中文.txt` as a shorter Chinese quick reference.

## How It Runs

The primary gameplay hook is `NCardPlay.TryPlayCard`, which is the STS2 UI card
play path used when dragging or releasing a card. The mod also patches
`CardModel.TryManualPlay` as a fallback because that method can be called by
non-UI play paths.

When a valid card is about to be played:

1. The mod checks that it is enabled, the card is an attack/skill/power, the
   card belongs to a player, combat context exists, and the target is legal.
2. Focus moves to Anki when focus switching is enabled.
3. If `DeckName: ""`, the mod waits for whichever Anki review card is currently
   active, so you can choose the deck yourself in Anki.
4. If `DeckName: "Some Deck"`, the mod asks AnkiConnect to open that deck with
   `guiDeckReview`.
5. The mod polls Anki's current GUI card and review log until it sees a real
   answer made after the STS2 card play started.
6. On success, the card play continues and the reward is queued.
7. The queued card boost applies through STS2 public combat hooks. The
   recommended mode resolves the same card one extra time while the original
   play pays its cost once; the compatibility mode keeps the old
   damage/block/positive-X numeric multiplier.
8. The reward is applied after the last card-play segment through STS2 commands.
9. On timeout, cancellation, or AnkiConnect failure, the play is blocked and can
   be retried by playing the same card again.

## Deck Selection

You do not need to edit config every time you want to switch decks.

The default config keeps this value blank:

```json
{
  "DeckName": ""
}
```

With a blank deck name, the mod simply sends you to Anki and waits for a real
review answer. You can pick any deck in Anki at that moment.

If you want a fixed deck, use the in-game `Refresh Anki deck list` button first.
It asks AnkiConnect for the real deck names and writes a text file so you can
copy the exact deck name into `DeckName` instead of typing it from memory.

If you prefer one fixed deck to open automatically, set `DeckName` in
`AnkiSpireLinkSts2.config`:

```json
{
  "DeckName": "Japanese::Daily"
}
```

## Reward Policy

The fixed rewards match the original mod behavior:

| Anki ease | Card boost | Fixed reward |
| --- | --- | --- |
| Again | None | Max HP +1 |
| Hard | None | Energy +1, Block +3 |
| Good | Boosted card | Draw 1, temporary Strength +1 |
| Easy | Boosted card | Energy +1, Draw 1, temporary Strength +1, temporary Dexterity +1 |

The random reward odds are also preserved:

| Anki ease | Relic | Max HP | Heal | Gold |
| --- | ---: | ---: | ---: | ---: |
| Again | 1% | 4% | 8% | 12% |
| Hard | 3% | 6% | 10% | 14% |
| Good | 8% | 8% | 12% | 15% |
| Easy | 15% | 10% | 10% | 10% |

Random Max HP is +3 to +5. Heal and gold ranges are:

| Anki ease | Heal amount | Gold amount |
| --- | ---: | ---: |
| Again | 2-3 | 6-10 |
| Hard | 3-5 | 8-14 |
| Good | 4-6 | 10-18 |
| Easy | 5-8 | 12-22 |

Card boosts now always use STS2's native `ModifyCardPlayCount` path: the reward
`Multiplier` is the total number of card resolutions. `1` means normal play, `2`
means one extra echo-style resolution, and `4` means the original resolution plus
three extra resolutions. The mod no longer multiplies damage, block, or X values
through the older numeric hook path.

Relic rarity is rolled as common 70%, uncommon 25%, rare 5%. The STS2 gateway
uses `RelicFactory.PullNextRelicFromFront` with STS2 rarity values, so random
relic rewards come from the Slay the Spire 2 relic pool.

## Config

The config file lives beside the installed DLL:

```text
# macOS, default Steam library
~/Library/Application Support/Steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.app/Contents/MacOS/mods/AnkiSpireLinkSts2/AnkiSpireLinkSts2.config

# Windows, default Steam library
C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2\mods\AnkiSpireLinkSts2\AnkiSpireLinkSts2.config
```

It intentionally uses JSON contents without a `.json` extension because STS2
scans `.json` files in mod folders as mod manifests.

The in-game BaseLib menu is split into focused player-facing collapsible
sections instead of one long flat page: general mode, Anki review, learning
pace, reward-only, reward strength, relic rewards, relic pool advanced, display
hints, and advanced diagnostics. Mode-specific reward sliders stay under their
matching workflow: Anki answer rewards live under Anki Review, reward-only
custom rewards live under Reward Only, and relic rarity weights only show when
weighted random relics are enabled.

Default useful values:

```json
{
  "ConfigSchemaVersion": 4,
  "Enabled": true,
  "TriggerMode": "AnkiReview",
  "RewardOnlyMode": "LightPractice",
  "RewardDeliveryTiming": "Immediate",
  "UseCustomAnkiReviewRewards": false,
  "CustomAnkiAgainReward": {
    "Multiplier": 1,
    "Block": 0,
    "MaxHp": 1,
    "Energy": 0,
    "Draw": 0,
    "TemporaryStrength": 0,
    "TemporaryDexterity": 0,
    "Heal": 0,
    "Gold": 0
  },
  "CustomAnkiHardReward": {
    "Multiplier": 1,
    "Block": 3,
    "MaxHp": 0,
    "Energy": 1,
    "Draw": 0,
    "TemporaryStrength": 0,
    "TemporaryDexterity": 0,
    "Heal": 0,
    "Gold": 0
  },
  "CustomAnkiGoodReward": {
    "Multiplier": 2,
    "Block": 0,
    "MaxHp": 0,
    "Energy": 0,
    "Draw": 1,
    "TemporaryStrength": 1,
    "TemporaryDexterity": 0,
    "Heal": 0,
    "Gold": 0
  },
  "CustomAnkiEasyReward": {
    "Multiplier": 4,
    "Block": 0,
    "MaxHp": 0,
    "Energy": 1,
    "Draw": 1,
    "TemporaryStrength": 1,
    "TemporaryDexterity": 1,
    "Heal": 0,
    "Gold": 0
  },
  "DeckName": "",
  "SwitchFocusToAnki": true,
  "AnkiApplicationName": "Anki",
  "AnkiProcessName": "anki",
  "GameApplicationName": "Slay the Spire 2",
  "GameProcessName": "SlayTheSpire2",
  "PollIntervalMilliseconds": 500,
  "AnkiConnectStartupTimeoutSeconds": 60,
  "InitialCardWaitTimeoutSeconds": 0,
  "ShowRewardMessages": true,
  "ShowStatusMessages": true,
  "ShowRewardStatusPower": true,
  "RewardMessageSeconds": 6,
  "StatusMessageSeconds": 3,
  "RewardDisplayPauseMilliseconds": 1800,
  "AnkiReviewRelicChancePercent": 8,
  "AnkiAgainRelicChancePercent": 8,
  "AnkiHardRelicChancePercent": 8,
  "AnkiGoodRelicChancePercent": 8,
  "AnkiEasyRelicChancePercent": 8,
  "RewardOnlyLightPracticeRelicChancePercent": 8,
  "RewardOnlyStableResourcesRelicChancePercent": 8,
  "RewardOnlyCardBurstRelicChancePercent": 8,
  "RewardOnlyTreasureRushRelicChancePercent": 8,
  "RewardOnlyCustomRelicChancePercent": 8,
  "CustomRewardMultiplier": 1,
  "CustomRewardBlock": 3,
  "CustomRewardMaxHp": 0,
  "CustomRewardEnergy": 0,
  "CustomRewardDraw": 1,
  "CustomRewardTemporaryStrength": 0,
  "CustomRewardTemporaryDexterity": 0,
  "CustomRewardHeal": 0,
  "CustomRewardGold": 0,
  "RelicRewardMode": "WeightedRandom",
  "CommonRelicWeight": 70,
  "UncommonRelicWeight": 25,
  "RareRelicWeight": 5,
  "ForcedRelicIds": "",
  "AllowedRelicIds": "",
  "BlockedRelicIds": "",
  "MaxAnkiReviewsPerCombat": 0,
  "LimitAnkiToOncePerTurn": false
}
```

`TriggerMode: "AnkiReview"` is the normal linked mode: playing an eligible card
waits for a real Anki answer and uses Again / Hard / Good / Easy for rewards.
Set it to `"RewardOnly"` to skip Anki completely. Reward-only mode does not
open Anki, does not wait for AnkiConnect, and uses `RewardOnlyMode` instead of
the Anki Again / Hard / Good / Easy ratings.

Set `UseCustomAnkiReviewRewards` to `true` to customize the fixed reward for
each Anki rating while still requiring real Anki answers. The four nested
objects `CustomAnkiAgainReward`, `CustomAnkiHardReward`,
`CustomAnkiGoodReward`, and `CustomAnkiEasyReward` use the same fields and safe
ranges as reward-only custom rewards. Random rewards and relic chance still use
the real Anki rating, so Easy can still have Easy odds even if you change its
fixed reward.

The in-game Rewards page also has a reward preset helper. Choose `Learning
Focused`, `Balanced`, `Power Fantasy`, `Hardcore`, or `Custom`, then click the
apply preset button. Applying a preset writes the Anki fixed rewards,
reward-only mode/custom reward, card-effect mode, gold/relic delivery timing,
relic chances, and rarity weights. `Custom` deliberately does not overwrite
sliders.

Reward-only modes are intentionally different from Anki ratings:

| Reward-only mode | Fixed reward | Best for |
| --- | --- | --- |
| `LightPractice` | Block +3, draw 1 | A light nudge without changing balance much |
| `StableResources` | Energy +1, draw 1, heal 3 | Smoother normal runs |
| `CardBurst` | the played card resolves one extra time, temporary Strength +1 | A stronger reward without studying |
| `TreasureRush` | Gold +10, draw 1 | Loot-focused play |
| `Custom` | uses the custom reward sliders | Your own balance preset |

Reward-only relic chances can now be tuned per playstyle:
`RewardOnlyLightPracticeRelicChancePercent`,
`RewardOnlyStableResourcesRelicChancePercent`,
`RewardOnlyCardBurstRelicChancePercent`, and
`RewardOnlyTreasureRushRelicChancePercent`,
and `RewardOnlyCustomRelicChancePercent`. Each is an exact 0% to 100% chance.
The legacy `RewardOnlyRelicChancePercent` value is still read and is used as
the fallback when an older config does not have the per-playstyle fields.

Set `RewardOnlyMode` to `"Custom"` to use your own fixed reward. The custom
sliders are clamped to safe ranges: `CustomRewardMultiplier` 1-5,
`CustomRewardBlock` 0-99, `CustomRewardMaxHp` 0-20,
`CustomRewardEnergy`/`CustomRewardDraw` 0-10,
`CustomRewardTemporaryStrength`/`CustomRewardTemporaryDexterity` 0-20,
`CustomRewardHeal` 0-50, and `CustomRewardGold` 0-999. A value of 0 disables
that reward part; multiplier 1 means no extra card boost.

Card-effect rewards use STS2's `ModifyCardPlayCount` hook, the same direction
used by native echo-style effects, so the card's resources are paid once, then
the same card resolves extra times inside the normal STS2 play flow. It does not
create a physical zero-cost copy in hand, and it does not require a second
matching card. `Multiplier` is the total resolution count: `1` means no extra
resolution, `2` means one extra resolution, and the safe maximum is `5`.

`RewardDeliveryTiming: "Immediate"` is the current fast-feedback behavior:
gold and relic rewards are granted during combat as soon as the Anki reward is
accepted. Set it to `"PostCombat"` to queue gold and relic rewards into STS2's
native post-combat reward screen instead. This only changes gold and relics;
block, draw, energy, healing, max HP, and temporary Strength/Dexterity still
apply immediately because they matter to the current combat.

`SwitchFocusToAnki` only controls automatic window focus in `AnkiReview` mode.
Turning it off means you must switch to Anki yourself; it does not skip the Anki
answer. Use `TriggerMode: "RewardOnly"` for pure rewards without studying.

`AnkiConnectStartupTimeoutSeconds: 60` controls only how long the mod waits for
the AnkiConnect add-on to respond after switching to Anki. If AnkiConnect is not
installed or Anki is stuck starting up, the card play fails cleanly and can be
retried instead of blocking the game forever. This startup timeout is kept
positive on purpose; `0` or negative values in a hand-edited config are reset to
the recommended 60 seconds.

`InitialCardWaitTimeoutSeconds: 0` means unlimited. In the in-game config menu,
`0` is shown as "unlimited" instead of `0 s`. This setting only controls how
long the mod waits for Anki to present a detectable current card; once a current
card is detected, the mod keeps waiting for the real answer instead of treating
the card itself as timed out. Set it to a positive number only if you want a
recovery timeout when Anki is open but no review card is selected.

When `DeckName` is set, the mod now fails cleanly if AnkiConnect cannot start
that deck review. This catches typos or missing decks before the unlimited
current-card wait can look like a hang. Leave `DeckName` blank for manual deck
selection in Anki.

`ShowRewardMessages: true` shows a gold speech bubble in combat after the card
resolves. The bubble is deliberately compact so it stays readable in combat:
Anki rating or reward-only playstyle, fixed reward, and random reward. The full
"current Anki reward summary" or "reward-only summary" with the latest five
reward results is also written to `godot.log`. If the random reward did not
trigger, the bubble says so explicitly instead of looking like a silent failure.
`RewardMessageSeconds: 6` controls how long that bubble stays visible.

`ShowStatusMessages: true` shows short combat status bubbles for Anki start,
skip reasons, accepted ratings, and failures. `StatusMessageSeconds: 3`
controls how long those status bubbles stay visible. These are intentionally
separate from reward bubbles so you can hide one type without hiding the other.

`ShowRewardStatusPower: true` adds a native STS2 status icon named Anki reward
record to the player after a reward is applied. Its number is the total Anki
rewards received in the current combat; hovering it also shows the current-turn
count and recent reward records. Real temporary Strength and Dexterity rewards
still use the game's own Strength/Dexterity status icons, so you can see both
the Anki reward count and the actual combat buffs under the character.

`RewardDisplayPauseMilliseconds: 1800` adds a short post-reward pause so the
result is readable before combat continues. Set the pause to `0` if you prefer
the fastest possible flow.

Anki review mode has independent 0% to 100% relic chances for Again, Hard,
Good, and Easy: `AnkiAgainRelicChancePercent`,
`AnkiHardRelicChancePercent`, `AnkiGoodRelicChancePercent`, and
`AnkiEasyRelicChancePercent`; each one is a 0% to 100% slider in the reward
editor. `AnkiReviewRelicChancePercent` remains as the
legacy/default fallback for older config files, but live rewards use the chance
for the actual Anki answer. Reward-only mode also has separate 0% to 100%
sliders for each playstyle, so Light Practice, Stable Resources, Card Burst,
Treasure Rush, and Custom can all have different relic odds.
`RelicRewardMode` can disable relics, roll by rarity weights, or force
common/uncommon/rare. `CommonRelicWeight`, `UncommonRelicWeight`, and
`RareRelicWeight` control weighted rarity selection; if all three are 0, the
mod falls back to 70/25/5. Old `RandomRelicChancePercent`,
`RewardOnlyRelicChancePercent`, and multiplier-based configs are migrated
automatically.

Specific relic controls use STS2 `RelicModel.Id.Entry` values, not Slay the
Spire 1 IDs. `ForcedRelicIds` tries the listed relics in order when a relic
reward triggers; `AllowedRelicIds` restricts normal random relics to that list;
`BlockedRelicIds` prevents listed relics from being granted and wins over both
the forced and allowed lists. Separate multiple IDs with commas, semicolons, or
new lines. If an ID is invalid or unavailable in the current run's relic pool,
the relic reward fails safely instead of granting a wrong relic.

Use the in-game **Export relic ID list** button before editing those fields. It
writes `AnkiSpireLinkSts2-relic-ids.txt` beside the mod config with the current
STS2 `RelicModel.Id.Entry` values and rarities. The self-check status also
validates your configured relic IDs against the current game database and calls
out unknown IDs directly.

Learning pace controls are intentionally simple and predictable. `MaxAnkiReviewsPerCombat: 0`
means unlimited per combat; set it to `1` for one Anki card per fight, or `2`,
`3`, `4`, etc. to review on the first eligible cards and then skip the rest of
that combat. `LimitAnkiToOncePerTurn: true` makes only the first eligible card
each turn trigger Anki; later cards in the same turn play normally and show a
once per turn skip reason.

The same values are now also available from the main menu through
`Mod Config -> Anki Spire Link 2`.

The in-game menu also has diagnostics buttons: Test AnkiConnect, Open log directory,
Open config file, Reset recommended settings, Export relic ID list, and Refresh self-check status.
The self-check shows whether the mod is enabled, whether the BaseLib menu is
registered, whether both manual card-play hooks are installed, the current
play flow, trigger mode, reward-only mode, card boost mode, gold/relic delivery timing, reward/status
display toggles, reward display pause, the current effective relic chance, both
relic chances, relic mode, relic ID rules, combat review limit, turn limit, and
the most recent non-trigger reason plus Anki failure reason. The play flow says
whether reward-only mode will skip Anki entirely, or which deck/focus behavior
Anki review mode will use. If every in-combat display channel is disabled, it
calls that out directly. The last action
result is shown in the menu and written to `godot.log`.

Environment override:

```text
ANKI_SPIRE_LINK_STS2_DECK
```

When this environment variable is set, it overrides `DeckName`.

## Logs

STS2 writes the current game log here:

```text
# macOS
~/Library/Application Support/SlayTheSpire2/logs/godot.log

# Windows
%APPDATA%\SlayTheSpire2\logs\godot.log
```

Useful log lines:

```text
Loaded mod manifest AnkiSpireLinkSts2
Config loaded. ConfigSchemaVersion=4, Enabled=True, TriggerMode=AnkiReview, RewardOnlyMode=LightPractice, RewardDeliveryTiming=Immediate, UseCustomAnkiReviewRewards=False, AnkiRelicChances=Again=8%; Hard=8%; Good=8%; Easy=8%, DeckName='', AnkiConnectStartupTimeoutSeconds=60, InitialCardWaitTimeoutSeconds=0, PollIntervalMilliseconds=500, ShowRewardMessages=True, ShowStatusMessages=True, ShowRewardStatusPower=True, RewardMessageSeconds=6, StatusMessageSeconds=3, RewardDisplayPauseMilliseconds=1800, AnkiReviewRelicChancePercent=8, RewardOnlyLightPracticeRelicChancePercent=8, RelicRewardMode=WeightedRandom, ForcedRelicIds='', AllowedRelicIds='', BlockedRelicIds='', MaxAnkiReviewsPerCombat=0, LimitAnkiToOncePerTurn=False.
Manual card play patch prefixes installed: TryManualPlay=1, NCardPlay.TryPlayCard=1.
Waiting for Anki review before playing ...
Anki 状态：正在连接 AnkiConnect；模式：手动选择牌组。
Anki review accepted as ...
Anki review failed (...). Card play blocked; retry by playing the card again.
```

## Troubleshooting

If the mod loads but playing a card does not open Anki, check `godot.log` for:

```text
Manual card play patch prefixes installed: TryManualPlay=1, NCardPlay.TryPlayCard=1.
```

If either count is `0`, the patch did not attach to the current STS2 build and
the STS2 adapter needs to be updated against the latest game assembly.

If Anki does not respond, keep Anki open and verify that AnkiConnect is running:

```bash
curl -s http://127.0.0.1:8765 -X POST -d '{"action":"version","version":6}'
```

Expected result:

```json
{"result":6,"error":null}
```

For a fuller live Anki smoke test, run:

```bash
node tools/live-anki-smoke.mjs
```

The script creates one temporary deck named `AnkiSpireLinkSts2 Smoke ...`,
opens it through AnkiConnect, answers one temporary Basic card with Good,
verifies the review log, and deletes only that temporary deck.

If focus does not return to the game, confirm that `GameApplicationName` is
the visible app/window title for your OS. On macOS the default is exactly
`Slay the Spire 2`; on Windows the same value is sent to
`WScript.Shell.AppActivate`. If the title lookup fails, Windows falls back to
`AnkiProcessName` or `GameProcessName`.

Windows build defaults are included in the project file:

```powershell
dotnet build .\AnkiSpireLinkSts2.sln
```

If your Steam library is not in `C:\Program Files (x86)\Steam`, pass the game
directory explicitly:

```powershell
dotnet build .\AnkiSpireLinkSts2.sln /p:Sts2Path="D:\SteamLibrary\steamapps\common\Slay the Spire 2"
```

## Build And Verify

Use the local SDK installed under `.tools/dotnet`:

```bash
./.tools/dotnet/dotnet test --no-restore
```

Building the STS2 mod project also copies the mod into the installed STS2 mods
folder:

```bash
./.tools/dotnet/dotnet build src/AnkiSpireLinkSts2.Mod/AnkiSpireLinkSts2.Mod.csproj --no-restore
```

## Safety Boundary

`src/AnkiSpireLinkSts2.Core` is game-agnostic and testable without STS2.
`src/AnkiSpireLinkSts2.Mod` contains the STS2-facing manifest, card-play patch,
combat hooks, focus handoff, and reward gateway.

The safety tests scan source files and manifest JSON for old STS1 Java/modding
tokens. This is deliberately blunt: if an old class name sneaks in, the build
fails before it can become an accidental wrong API call.
