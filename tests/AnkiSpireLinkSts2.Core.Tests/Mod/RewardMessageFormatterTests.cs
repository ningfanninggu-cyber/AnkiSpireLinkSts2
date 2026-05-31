extern alias ModAssembly;

using ModAssembly::AnkiSpireLinkSts2.Core.Rewards;
using ModAssembly::AnkiSpireLinkSts2.Mod.Adapters;

namespace AnkiSpireLinkSts2.Core.Tests.Mod;

public class RewardMessageFormatterTests
{
    [Fact]
    public void FormatsFixedAndRandomGoldRewardForCombatBubble()
    {
        string message = RewardMessageFormatter.Format(
            AnkiEase.Easy,
            RewardPolicy.RewardFor(AnkiEase.Easy),
            RandomReward.GoldBonus(18),
            recentHistory: ["Easy：额外结算3次 + 随机金币+18"]);

        Assert.Contains("本次 Anki 奖励总结", message, StringComparison.Ordinal);
        Assert.Contains("评分：Easy", message, StringComparison.Ordinal);
        Assert.Contains("固定奖励：额外结算3次", message, StringComparison.Ordinal);
        Assert.Contains("能量+1", message, StringComparison.Ordinal);
        Assert.Contains("抽1", message, StringComparison.Ordinal);
        Assert.Contains("临时力量/敏捷+1", message, StringComparison.Ordinal);
        Assert.Contains("随机奖励：金币+18", message, StringComparison.Ordinal);
        Assert.Contains("最近奖励：", message, StringComparison.Ordinal);
        Assert.Contains("1. Easy：额外结算3次 + 随机金币+18", message, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatsCompactCombatBubbleWithoutLineBreaks()
    {
        string message = RewardMessageFormatter.CompactBubble(
            AnkiEase.Good,
            RewardPolicy.RewardFor(AnkiEase.Good),
            RandomReward.None);

        Assert.Contains("Anki奖励 Good", message, StringComparison.Ordinal);
        Assert.Contains("固定：额外结算1次", message, StringComparison.Ordinal);
        Assert.Contains("随机：未触发", message, StringComparison.Ordinal);
        Assert.DoesNotContain(Environment.NewLine, message, StringComparison.Ordinal);
        Assert.True(message.Length <= 160);
    }

    [Fact]
    public void FormatsFixedGoldAndHealRewards()
    {
        ReviewReward reward = new(
            Multiplier: 1,
            Block: 0,
            MaxHp: 0,
            Energy: 0,
            Draw: 1,
            TemporaryStrength: 0,
            TemporaryDexterity: 0,
            FallbackMessage: "掉宝模式",
            Heal: 3,
            Gold: 10);

        string message = RewardMessageFormatter.Format(
            AnkiEase.Good,
            reward,
            RandomReward.None,
            awardedRelicMessage: null,
            recentHistory: []);

        Assert.Contains("治疗3", message, StringComparison.Ordinal);
        Assert.Contains("金币+10", message, StringComparison.Ordinal);
    }

    [Fact]
    public void FormatsRewardOnlyModeWithoutAnkiEaseLabels()
    {
        ReviewReward reward = RewardOnlyPolicy.FixedRewardFor(RewardOnlyMode.CardBurst);

        string message = RewardMessageFormatter.Format(
            AnkiEase.Good,
            reward,
            RandomReward.None,
            awardedRelicMessage: null,
            recentHistory: ["牌效爆发：额外结算1次 + 随机未触发"],
            modeLabel: RewardOnlyPolicy.DisplayName(RewardOnlyMode.CardBurst));
        string bubble = RewardMessageFormatter.CompactBubble(
            AnkiEase.Good,
            reward,
            RandomReward.None,
            modeLabel: RewardOnlyPolicy.DisplayName(RewardOnlyMode.CardBurst));
        string history = RewardMessageFormatter.HistoryEntry(
            AnkiEase.Good,
            reward,
            RandomReward.None,
            modeLabel: RewardOnlyPolicy.DisplayName(RewardOnlyMode.CardBurst));

        Assert.Contains("本次仅奖励总结", message, StringComparison.Ordinal);
        Assert.Contains("玩法：牌效爆发", message, StringComparison.Ordinal);
        Assert.Contains("仅奖励 牌效爆发", bubble, StringComparison.Ordinal);
        Assert.StartsWith("牌效爆发：", history, StringComparison.Ordinal);
        Assert.DoesNotContain("评分：Good", message, StringComparison.Ordinal);
        Assert.DoesNotContain("Anki奖励 Good", bubble, StringComparison.Ordinal);
    }

    [Fact]
    public void UsesActualRelicIdWhenRelicGrantReportsOne()
    {
        string message = RewardMessageFormatter.Format(
            AnkiEase.Good,
            RewardPolicy.RewardFor(AnkiEase.Good),
            RandomReward.Relic(RandomRelicRarity.Rare),
            "relic TestRelic");

        Assert.Contains("评分：Good", message, StringComparison.Ordinal);
        Assert.Contains("随机奖励：遗物 TestRelic", message, StringComparison.Ordinal);
        Assert.DoesNotContain("random Rare relic", message, StringComparison.Ordinal);
    }

    [Fact]
    public void ExplainsWhenRandomRewardDidNotTrigger()
    {
        string message = RewardMessageFormatter.Format(
            AnkiEase.Hard,
            RewardPolicy.RewardFor(AnkiEase.Hard),
            RandomReward.None);

        Assert.Contains("随机奖励：未触发", message, StringComparison.Ordinal);
    }

    [Fact]
    public void ExplainsWhenRandomRelicCouldNotBeGranted()
    {
        string message = RewardMessageFormatter.Format(
            AnkiEase.Hard,
            RewardPolicy.RewardFor(AnkiEase.Hard),
            RandomReward.Relic(RandomRelicRarity.Rare));

        Assert.Contains("随机奖励：随机遗物未触发", message, StringComparison.Ordinal);
    }

    [Fact]
    public void RewardHistoryKeepsOnlyTheLatestFiveEntries()
    {
        RewardHistoryLog history = new();

        for (int i = 1; i <= 6; i++)
        {
            history.Add($"entry {i}");
        }

        Assert.Equal(
            ["entry 6", "entry 5", "entry 4", "entry 3", "entry 2"],
            history.LatestFirst);
    }
}
