extern alias ModAssembly;

using ModAssembly::AnkiSpireLinkSts2.Core.Anki;
using ModAssembly::AnkiSpireLinkSts2.Core.Rewards;
using ModAssembly::AnkiSpireLinkSts2.Mod.Adapters;

namespace AnkiSpireLinkSts2.Core.Tests.Mod;

public class StatusMessageFormatterTests
{
    [Fact]
    public void FormatsManualDeckStartStatus()
    {
        string message = StatusMessageFormatter.StartingReview("");

        Assert.Contains("Anki 状态", message, StringComparison.Ordinal);
        Assert.Contains("AnkiConnect", message, StringComparison.Ordinal);
        Assert.Contains("手动选择牌组", message, StringComparison.Ordinal);
        Assert.Contains("游戏会暂停等待答题", message, StringComparison.Ordinal);
        Assert.Contains("答完后自动继续", message, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatsFixedDeckStartStatus()
    {
        string message = StatusMessageFormatter.StartingReview("Japanese::Daily");

        Assert.Contains("Anki 状态", message, StringComparison.Ordinal);
        Assert.Contains("固定牌组", message, StringComparison.Ordinal);
        Assert.Contains("Japanese::Daily", message, StringComparison.Ordinal);
        Assert.Contains("请切到 Anki 完成复习", message, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatsRewardOnlyModeWithoutAskingForAnki()
    {
        string message = StatusMessageFormatter.RewardOnlyAccepted(RewardOnlyMode.CardBurst);

        Assert.Contains("仅奖励模式", message, StringComparison.Ordinal);
        Assert.Contains("牌效爆发", message, StringComparison.Ordinal);
        Assert.Contains("不打开 Anki", message, StringComparison.Ordinal);
        Assert.DoesNotContain("AnkiConnect", message, StringComparison.Ordinal);
        Assert.DoesNotContain("Good", message, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatsFailureReasonsForUserAction()
    {
        string unavailable = StatusMessageFormatter.Failure(ReviewFailureReason.AnkiUnavailable, "");
        string deckUnavailable = StatusMessageFormatter.Failure(ReviewFailureReason.DeckUnavailable, "Could not start Anki deck review for 'Typo Deck'.");
        string noCard = StatusMessageFormatter.Failure(ReviewFailureReason.NoActiveCard, "");
        string exception = StatusMessageFormatter.Failure(ReviewFailureReason.Exception, "deck not found");

        Assert.Contains("AnkiConnect 未响应", unavailable, StringComparison.Ordinal);
        Assert.Contains("打开 Anki", unavailable, StringComparison.Ordinal);
        Assert.Contains("固定牌组没有打开", deckUnavailable, StringComparison.Ordinal);
        Assert.Contains("Typo Deck", deckUnavailable, StringComparison.Ordinal);
        Assert.Contains("没有检测到当前复习卡", noCard, StringComparison.Ordinal);
        Assert.Contains("deck not found", exception, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatsSkippedAndAcceptedStatus()
    {
        string skipped = StatusMessageFormatter.Skipped("card type Curse is not attack, skill, or power");
        string accepted = StatusMessageFormatter.Accepted(AnkiEase.Good);

        Assert.Contains("Anki 未触发", skipped, StringComparison.Ordinal);
        Assert.Contains("卡牌类型不支持", skipped, StringComparison.Ordinal);
        Assert.Contains("Anki Good", accepted, StringComparison.Ordinal);
        Assert.Contains("已通过", accepted, StringComparison.Ordinal);
    }

    [Fact]
    public void ExplainsLearningPaceSkips()
    {
        Assert.Contains(
            "本场战斗 Anki 次数已用完",
            StatusMessageFormatter.Skipped("combat review limit reached"),
            StringComparison.Ordinal);

        Assert.Contains(
            "本回合已完成 1 次 Anki",
            StatusMessageFormatter.Skipped("turn review limit reached"),
            StringComparison.Ordinal);
    }
}
