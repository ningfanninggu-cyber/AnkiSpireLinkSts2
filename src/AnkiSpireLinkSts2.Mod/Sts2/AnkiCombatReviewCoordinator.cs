using AnkiSpireLinkSts2.Core.Anki;
using AnkiSpireLinkSts2.Core.Rewards;
using AnkiSpireLinkSts2.Mod.Adapters;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace AnkiSpireLinkSts2.Mod.Sts2;

internal static class AnkiCombatReviewCoordinator
{
    private static readonly TimeSpan PendingReviewStaleAfter = TimeSpan.FromSeconds(30);
    private static readonly object Gate = new();
    private static readonly Dictionary<CardModel, PendingReview> PendingReviews = new();
    private static readonly Dictionary<CardModel, int> AppliedExtraPlayCounts = new();
    private static readonly RewardHistoryLog RewardHistory = new();
    private static readonly ReviewPaceLimiter PaceLimiter = new();

    public static bool ShouldReviewBeforeManualPlay(CardModel card, Creature? target)
    {
        string? blockReason = ReviewBlockReason(card, target);
        if (blockReason is not null)
        {
            AnkiSpireLinkSts2Main.Logger.Info($"Anki review gate skipped for {card.Id.Entry}: {blockReason}.");
            if (!string.Equals(blockReason, "review already pending", StringComparison.Ordinal))
            {
                AnkiSpireLinkDiagnostics.RecordSkipped(blockReason);
            }

            if (ShouldShowSkippedStatus(blockReason))
            {
                Sts2StatusMessageGateway.TryShowForCard(card, StatusMessageFormatter.Skipped(blockReason));
            }

            return false;
        }

        return true;
    }

    private static string? ReviewBlockReason(CardModel card, Creature? target)
    {
        if (!AnkiSpireLinkConfig.Current.Enabled)
        {
            return "mod disabled";
        }

        if (!IsNormalPlayableCard(card))
        {
            return $"card type {card.Type} is not attack, skill, or power";
        }

        Player? owner = card.Owner;
        if (owner is null)
        {
            return "owner is null";
        }

        if (!HasCombatContext(card, owner))
        {
            return "missing combat context";
        }

        lock (Gate)
        {
            ForgetStalePendingReviewLocked(card);
            if (PendingReviews.ContainsKey(card))
            {
                return "review already pending";
            }
        }

        ReviewPaceBlockReason? paceBlock = PaceLimiter.BlockReason(
            AnkiSpireLinkConfig.Current.MaxAnkiReviewsPerCombat,
            AnkiSpireLinkConfig.Current.LimitAnkiToOncePerTurn);
        if (paceBlock is ReviewPaceBlockReason.CombatLimitReached)
        {
            return "combat review limit reached";
        }

        if (paceBlock is ReviewPaceBlockReason.TurnLimitReached)
        {
            return "turn review limit reached";
        }

        return card.CanPlayTargeting(target)
            ? null
            : "card cannot play selected target";
    }

    public static bool ReviewBeforeManualPlay(CardModel card)
    {
        if (AnkiSpireLinkConfig.Current.TriggerMode is AnkiTriggerMode.RewardOnly)
        {
            return AcceptRewardOnlyReview(card);
        }

        AnkiSpireLinkSts2Main.Logger.Info($"Waiting for Anki review before playing {card.Id.Entry}.");
        Sts2StatusMessageGateway.TryShowForCard(
            card,
            StatusMessageFormatter.StartingReview(AnkiSpireLinkConfig.Current.DeckName));

        using HttpAnkiConnectTransport transport = new();
        AnkiConnectClient client = new(transport);
        client.SetDeckName(AnkiSpireLinkConfig.Current.DeckName);

        ExternalAnkiReviewSession session = new(
            client,
            new DesktopApplicationController(AnkiSpireLinkConfig.Current),
            TimeSpan.FromMilliseconds(AnkiSpireLinkConfig.Current.PollIntervalMilliseconds),
            TimeSpan.FromSeconds(AnkiSpireLinkConfig.Current.AnkiConnectStartupTimeoutSeconds),
            TimeSpan.FromSeconds(AnkiSpireLinkConfig.Current.InitialCardWaitTimeoutSeconds));

        ReviewSessionResult result = session.RunAsync().ConfigureAwait(false).GetAwaiter().GetResult();
        if (!result.Successful)
        {
            AnkiSpireLinkDiagnostics.RecordFailure(result.FailureReason, result.FailureMessage);
            string detail = string.IsNullOrWhiteSpace(result.FailureMessage)
                ? ""
                : $": {result.FailureMessage}";
            AnkiSpireLinkSts2Main.Logger.Warn($"Anki review failed ({result.FailureReason}{detail}). Card play blocked; retry by playing the card again.");
            Sts2StatusMessageGateway.TryShowForCard(
                card,
                StatusMessageFormatter.Failure(result.FailureReason, result.FailureMessage));
            return false;
        }

        ReviewReward reward = AnkiSpireLinkConfig.Current.RewardForAnkiEase(result.Ease);
        RandomReward randomReward = CreateRandomReward(result.Ease);
        QueueAcceptedReview(card, result.Ease, reward, randomReward);

        Sts2StatusMessageGateway.TryShowForCard(card, StatusMessageFormatter.Accepted(result.Ease));
        AnkiSpireLinkSts2Main.Logger.Info($"Anki review accepted as {result.Ease}; queued reward: {reward.FallbackMessage}");
        return true;
    }

    public static int ExtraPlayCountFor(CardModel? card)
    {
        if (card is null)
        {
            return 0;
        }

        lock (Gate)
        {
            return PendingReviews.TryGetValue(card, out PendingReview? pending)
                ? Math.Clamp(pending.Reward.Multiplier - 1, 0, 4)
                : 0;
        }
    }

    public static void MarkExtraPlayApplied(CardModel card, int extraPlayCount)
    {
        lock (Gate)
        {
            AppliedExtraPlayCounts[card] = Math.Max(extraPlayCount, 1);
        }
    }

    public static void RecordExtraPlayApplied(CardModel card)
    {
        int extraPlayCount;
        lock (Gate)
        {
            if (!AppliedExtraPlayCounts.Remove(card, out extraPlayCount))
            {
                return;
            }
        }

        string message = ExtraPlayMessage(extraPlayCount);
        AnkiSpireLinkSts2Main.Logger.Info($"Anki echo-style extra card resolution applied to {card.Id.Entry}: +{extraPlayCount}.");
        Sts2StatusMessageGateway.TryShowForCard(card, message);
    }

    public static async Task ApplyRewardsForPlayedCardAsync(PlayerChoiceContext context, CardPlay cardPlay)
    {
        PendingReview? pending;
        lock (Gate)
        {
            if (!PendingReviews.Remove(cardPlay.Card, out pending))
            {
                return;
            }

            AppliedExtraPlayCounts.Remove(cardPlay.Card);
        }

        Player player = cardPlay.Card.Owner;
        Sts2GameRewardGateway gateway = new(player, context, cardPlay);
        RewardIntentApplier applier = new(gateway);
        try
        {
            await applier.ApplyAsync(pending.Reward, pending.RandomReward);
            string historyEntry = RewardMessageFormatter.HistoryEntry(
                pending.Ease,
                pending.Reward,
                pending.RandomReward,
                gateway.RandomRelicAwardedMessage,
                pending.ModeLabel);
            IReadOnlyList<string> recentHistory = RewardHistory.Add(historyEntry);
            string detailedMessage = RewardMessageFormatter.Format(
                pending.Ease,
                pending.Reward,
                pending.RandomReward,
                gateway.RandomRelicAwardedMessage,
                recentHistory,
                pending.ModeLabel);
            AnkiSpireLinkSts2Main.Logger.Info(detailedMessage);
            await AnkiRewardStatusTracker.RecordAsync(player, cardPlay.Card, historyEntry);
            gateway.ShowRewardMessage(RewardMessageFormatter.CompactBubble(
                pending.Ease,
                pending.Reward,
                pending.RandomReward,
                gateway.RandomRelicAwardedMessage,
                pending.ModeLabel));
            await PauseAfterRewardDisplayAsync();
        }
        catch (Exception exception)
        {
            AnkiSpireLinkSts2Main.Logger.Warn($"Failed to apply Anki reward: {exception.Message}");
        }
    }

    public static void ForgetPendingReview(CardModel card)
    {
        bool removed;
        lock (Gate)
        {
            removed = PendingReviews.Remove(card);
            AppliedExtraPlayCounts.Remove(card);
        }

        if (removed)
        {
            PaceLimiter.ForgetAcceptedReview();
        }
    }

    public static void ClearCombatState()
    {
        lock (Gate)
        {
            PendingReviews.Clear();
            AppliedExtraPlayCounts.Clear();
        }

        PaceLimiter.ResetCombat();
        AnkiRewardStatusTracker.ClearCombat();
    }

    public static void ResetTurnPace()
    {
        PaceLimiter.ResetTurn();
    }

    private static bool IsNormalPlayableCard(CardModel card) =>
        card.Type is CardType.Attack or CardType.Skill or CardType.Power;

    private static bool HasCombatContext(CardModel card, Player owner) =>
        card.CombatState is not null || owner.Creature.CombatState is not null;

    private static bool ShouldShowSkippedStatus(string blockReason) =>
        !string.Equals(blockReason, "mod disabled", StringComparison.Ordinal)
        && !string.Equals(blockReason, "review already pending", StringComparison.Ordinal);

    private static void ForgetStalePendingReviewLocked(CardModel card)
    {
        if (!PendingReviews.TryGetValue(card, out PendingReview? pending))
        {
            return;
        }

        if (DateTimeOffset.UtcNow - pending.QueuedAt < PendingReviewStaleAfter)
        {
            return;
        }

        PendingReviews.Remove(card);
        AppliedExtraPlayCounts.Remove(card);
        PaceLimiter.ForgetAcceptedReview();
        AnkiSpireLinkSts2Main.Logger.Warn($"Forgot stale Anki pending review for {card.Id.Entry}; card play may be retried.");
    }

    private static string ExtraPlayMessage(int extraPlayCount) =>
        extraPlayCount <= 1
            ? "Anki 回响：本张牌额外结算一次。"
            : $"Anki 回响：本张牌额外结算 {extraPlayCount} 次。";

    private static bool AcceptRewardOnlyReview(CardModel card)
    {
        RewardOnlyMode mode = AnkiSpireLinkConfig.Current.RewardOnlyMode;
        AnkiEase randomOddsEase = RewardOnlyPolicy.RandomOddsEaseFor(mode);
        ReviewReward reward = RewardOnlyPolicy.FixedRewardFor(
            mode,
            AnkiSpireLinkConfig.Current.CustomRewardOnlySettings());
        RandomReward randomReward = CreateRewardOnlyRandomReward(mode);

        QueueAcceptedReview(card, randomOddsEase, reward, randomReward, RewardOnlyPolicy.DisplayName(mode));
        Sts2StatusMessageGateway.TryShowForCard(card, StatusMessageFormatter.RewardOnlyAccepted(mode));
        AnkiSpireLinkSts2Main.Logger.Info($"Reward-only mode accepted {card.Id.Entry} as {mode}; queued reward: {reward.FallbackMessage}");
        return true;
    }

    private static void QueueAcceptedReview(
        CardModel card,
        AnkiEase ease,
        ReviewReward reward,
        RandomReward randomReward,
        string? modeLabel = null)
    {
        PaceLimiter.RecordAcceptedReview();
        lock (Gate)
        {
            PendingReviews[card] = new PendingReview(ease, reward, randomReward, modeLabel, DateTimeOffset.UtcNow);
        }
    }

    private static RandomReward CreateRandomReward(AnkiEase ease) =>
        RewardPolicy.RandomBonusFor(
            ease,
            Random.Shared.Next(100),
            Random.Shared.Next(int.MaxValue),
            Random.Shared.Next(100),
            BuildRelicTuning(AnkiSpireLinkConfig.Current.RelicChanceForAnkiEase(ease)));

    private static RandomReward CreateRewardOnlyRandomReward(RewardOnlyMode mode) =>
        RewardPolicy.RandomBonusFor(
            RewardOnlyPolicy.RandomOddsEaseFor(mode),
            Random.Shared.Next(100),
            Random.Shared.Next(int.MaxValue),
            Random.Shared.Next(100),
            BuildRelicTuning(AnkiSpireLinkConfig.Current.RelicChanceForRewardOnlyMode(mode)));

    private static RewardTuning BuildRelicTuning(int relicChancePercent) =>
        new(
            RandomRelicChancePercent: relicChancePercent,
            RelicMode: AnkiSpireLinkConfig.Current.RelicRewardMode,
            CommonRelicWeight: AnkiSpireLinkConfig.Current.CommonRelicWeight,
            UncommonRelicWeight: AnkiSpireLinkConfig.Current.UncommonRelicWeight,
            RareRelicWeight: AnkiSpireLinkConfig.Current.RareRelicWeight,
            RelicPoolRules: RelicPoolRules.FromStrings(
                AnkiSpireLinkConfig.Current.ForcedRelicIds,
                AnkiSpireLinkConfig.Current.AllowedRelicIds,
                AnkiSpireLinkConfig.Current.BlockedRelicIds));

    private static Task PauseAfterRewardDisplayAsync()
    {
        int pauseMilliseconds = AnkiSpireLinkConfig.Current.RewardDisplayPauseMilliseconds;
        return pauseMilliseconds <= 0 ? Task.CompletedTask : Task.Delay(pauseMilliseconds);
    }

    private sealed record PendingReview(
        AnkiEase Ease,
        ReviewReward Reward,
        RandomReward RandomReward,
        string? ModeLabel,
        DateTimeOffset QueuedAt);
}
