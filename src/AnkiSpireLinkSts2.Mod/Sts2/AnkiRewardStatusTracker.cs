using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace AnkiSpireLinkSts2.Mod.Sts2;

internal readonly record struct AnkiRewardStatusSnapshot(int CombatCount, int TurnCount, string Latest, string RecentForTooltip);

internal static class AnkiRewardStatusTracker
{
    private const int MaxRecentEntries = 5;
    private static readonly object Gate = new();
    private static readonly Dictionary<Creature, RewardStatusState> StatusByCreature = new();

    public static async Task RecordAsync(Player player, CardModel? sourceCard, string rewardSummary)
    {
        if (!AnkiSpireLinkConfig.Current.ShowRewardStatusPower)
        {
            return;
        }

        Creature creature = player.Creature;
        RewardStatusState state;
        lock (Gate)
        {
            StatusByCreature.TryGetValue(creature, out state);
            state = state.Record(rewardSummary);
            StatusByCreature[creature] = state;
        }

        try
        {
            await PowerCmd.Apply<AnkiRewardSummaryPower>(creature, 1, creature, sourceCard);
            AnkiSpireLinkSts2Main.Logger.Info($"Anki reward status recorded. CombatRewards={state.CombatCount}, TurnRewards={state.TurnCount}, Latest='{rewardSummary}'.");
        }
        catch (Exception exception)
        {
            AnkiSpireLinkSts2Main.Logger.Warn($"Failed to update Anki reward status power: {exception.Message}");
        }
    }

    public static AnkiRewardStatusSnapshot GetSnapshot(Creature? creature)
    {
        if (creature is null)
        {
            return EmptySnapshot;
        }

        lock (Gate)
        {
            return StatusByCreature.TryGetValue(creature, out RewardStatusState state)
                ? state.ToSnapshot()
                : EmptySnapshot;
        }
    }

    public static void ResetTurn(CombatSide side)
    {
        lock (Gate)
        {
            foreach (KeyValuePair<Creature, RewardStatusState> pair in StatusByCreature.ToArray())
            {
                if (pair.Key.Side == side)
                {
                    StatusByCreature[pair.Key] = pair.Value.ResetTurn();
                }
            }
        }
    }

    public static void ClearCombat()
    {
        lock (Gate)
        {
            StatusByCreature.Clear();
        }
    }

    private readonly record struct RewardStatusState(int CombatCount, int TurnCount, IReadOnlyList<string>? Recent)
    {
        private static readonly AnkiRewardStatusSnapshot EmptySnapshot = new(0, 0, "暂无记录", "暂无记录");

        public RewardStatusState Record(string rewardSummary)
        {
            string trimmed = string.IsNullOrWhiteSpace(rewardSummary)
                ? "Anki 奖励"
                : rewardSummary.Trim();

            List<string> recent = new(Recent ?? Array.Empty<string>())
            {
                trimmed
            };

            if (recent.Count > MaxRecentEntries)
            {
                recent.RemoveRange(0, recent.Count - MaxRecentEntries);
            }

            return new RewardStatusState(CombatCount + 1, TurnCount + 1, recent);
        }

        public RewardStatusState ResetTurn() => this with { TurnCount = 0 };

        public AnkiRewardStatusSnapshot ToSnapshot()
        {
            IReadOnlyList<string> recent = Recent ?? Array.Empty<string>();
            if (recent.Count == 0)
            {
                return EmptySnapshot;
            }

            string latest = recent[^1];
            string tooltip = string.Join("\n", recent.Select(entry => $"- {entry}"));
            return new AnkiRewardStatusSnapshot(CombatCount, TurnCount, latest, tooltip);
        }
    }

    private static AnkiRewardStatusSnapshot EmptySnapshot => new(0, 0, "暂无记录", "暂无记录");
}
