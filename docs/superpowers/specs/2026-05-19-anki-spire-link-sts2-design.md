# Anki Spire Link 2 Design

## Goal

Build a Slay the Spire 2 mod that faithfully recreates the first Anki Spire Link experience for single-player runs: before a normal card resolves, the game waits for a real Anki desktop review through AnkiConnect, then applies the same rating-based rewards as the original mod.

## Scope

Version 0.1 targets single-player only. Multiplayer is explicitly out of scope because gameplay-affecting mods can desynchronize lobbies unless every command is integrated with the game's network state model.

The reward table matches the original mod:

| Ease | Card multiplier | Fixed reward |
| --- | ---: | --- |
| Again | x1 | Max HP +1 |
| Hard | x1 | Energy +1, Block +3 |
| Good | x2 | Draw 1, temporary Strength +1 |
| Easy | x4 | Energy +1, Draw 1, temporary Strength +1, temporary Dexterity +1 |

Random extra rewards also match the original probabilities:

| Ease | Relic | Max HP +3 to +5 | Heal | Gold |
| --- | ---: | ---: | ---: | ---: |
| Again | 1% | 4% | 8% | 12% |
| Hard | 3% | 6% | 10% | 14% |
| Good | 8% | 8% | 12% | 15% |
| Easy | 15% | 10% | 10% | 10% |

## Architecture

The project is split into a pure core library and a Slay the Spire 2 adapter. Core code owns AnkiConnect, review-session state, reward policy, random reward selection, and card-stat multiplication as plain C# with no game references. The STS2 adapter owns mod initialization, settings, card-play gating, UI, and reward application using STS2/BaseLib APIs only.

This boundary is a safety rail. No STS1 Java classes or names are allowed in the STS2 adapter. Random relic rewards must use the STS2 relic pool available from the installed game/BaseLib. If a stable STS2 relic-grant API is not available, the relic bonus is skipped with a log entry rather than guessing or calling a stale API.

## Components

- `AnkiSpireLinkSts2.Core`: Pure C# library and unit tests.
- `AnkiSpireLinkSts2.Mod`: STS2 mod project. Initially contains adapter interfaces and a compile-time placeholder until STS2, BaseLib, and Godot are installed locally.
- `AnkiConnectClient`: Sends AnkiConnect JSON requests to `127.0.0.1:8765`.
- `ExternalAnkiReviewSession`: Starts a deck review when configured, polls the current Anki GUI card, and reads the latest review log ease.
- `RewardPolicy`: Maps Anki ease values to fixed and random reward intents.
- `CardStatMultiplier`: Multiplies only positive card numbers and returns a reversible snapshot.
- `GameRewardGateway`: Adapter interface for energy, block, draw, powers, max HP, heal, gold, and STS2 random relic grants.
- `CardPlayGate`: Adapter-side state machine that stores the pending card, opens the review UI, then resumes the play only after Anki succeeds.

## STS2 Safety Rules

- Do not reference `com.megacrit.cardcrawl`, `AbstractDungeon`, `AbstractRelic`, `RelicTier`, `ModTheSpire`, or `BaseMod`.
- Do not hardcode STS1 relic IDs, tier names, or Java package names.
- Mark the mod manifest as gameplay-affecting.
- Disable or reject multiplayer until a deterministic multiplayer path is designed.
- Keep random relic grant behind a STS2-specific service that can report "unavailable" cleanly.

## Verification

Core behavior is verified with unit tests that do not require STS2:

- Ease-to-fixed-reward mapping.
- Random reward probabilities and amount ranges.
- Positive-only card stat multiplication.
- AnkiConnect request/response parsing.
- Review-session success, manual deck mode, timeout, and cancellation.

STS2 integration verification requires the local game, .NET SDK, Godot/Megadot, BaseLib, and the STS2 mod template. Once available, verification continues with:

- Build/publish mod into the STS2 mods folder.
- Launch STS2 with mods enabled.
- Confirm the mod appears in Settings -> Mod Settings.
- Start a single-player run and enable Anki Link.
- Play a non-status card, answer a real Anki card, and confirm the original card resolves once with the expected reward.
- Confirm status/curse cards do not trigger review.
- Confirm random relic rewards only come from STS2's current relic pool.
