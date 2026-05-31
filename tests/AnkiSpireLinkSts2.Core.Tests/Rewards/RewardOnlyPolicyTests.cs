using AnkiSpireLinkSts2.Core.Rewards;

namespace AnkiSpireLinkSts2.Core.Tests.Rewards;

public class RewardOnlyPolicyTests
{
    [Theory]
    [InlineData(RewardOnlyMode.LightPractice, 1, 3, 0, 0, 1, 0, 0, 0, 0)]
    [InlineData(RewardOnlyMode.StableResources, 1, 0, 0, 1, 1, 0, 0, 3, 0)]
    [InlineData(RewardOnlyMode.CardBurst, 2, 0, 0, 0, 0, 1, 0, 0, 0)]
    [InlineData(RewardOnlyMode.TreasureRush, 1, 0, 0, 0, 1, 0, 0, 0, 10)]
    [InlineData(RewardOnlyMode.Custom, 1, 3, 0, 0, 1, 0, 0, 0, 0)]
    public void FixedRewardForMatchesRewardOnlyMode(
        RewardOnlyMode mode,
        int multiplier,
        int block,
        int maxHp,
        int energy,
        int draw,
        int strength,
        int dexterity,
        int heal,
        int gold)
    {
        ReviewReward reward = RewardOnlyPolicy.FixedRewardFor(mode);

        Assert.Equal(multiplier, reward.Multiplier);
        Assert.Equal(block, reward.Block);
        Assert.Equal(maxHp, reward.MaxHp);
        Assert.Equal(energy, reward.Energy);
        Assert.Equal(draw, reward.Draw);
        Assert.Equal(strength, reward.TemporaryStrength);
        Assert.Equal(dexterity, reward.TemporaryDexterity);
        Assert.Equal(heal, reward.Heal);
        Assert.Equal(gold, reward.Gold);
    }

    [Fact]
    public void FixedRewardForCustomModeUsesCustomSettings()
    {
        RewardOnlyCustomSettings settings = new(
            Multiplier: 3,
            Block: 12,
            MaxHp: 2,
            Energy: 4,
            Draw: 5,
            TemporaryStrength: 6,
            TemporaryDexterity: 7,
            Heal: 8,
            Gold: 90);

        ReviewReward reward = RewardOnlyPolicy.FixedRewardFor(RewardOnlyMode.Custom, settings);

        Assert.Equal(3, reward.Multiplier);
        Assert.Equal(12, reward.Block);
        Assert.Equal(2, reward.MaxHp);
        Assert.Equal(4, reward.Energy);
        Assert.Equal(5, reward.Draw);
        Assert.Equal(6, reward.TemporaryStrength);
        Assert.Equal(7, reward.TemporaryDexterity);
        Assert.Equal(8, reward.Heal);
        Assert.Equal(90, reward.Gold);
        Assert.Contains("自定义奖励", reward.FallbackMessage, StringComparison.Ordinal);
        Assert.Contains("额外结算2次", reward.FallbackMessage, StringComparison.Ordinal);
        Assert.Contains("金币+90", reward.FallbackMessage, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(RewardOnlyMode.LightPractice, AnkiEase.Hard)]
    [InlineData(RewardOnlyMode.StableResources, AnkiEase.Good)]
    [InlineData(RewardOnlyMode.CardBurst, AnkiEase.Good)]
    [InlineData(RewardOnlyMode.TreasureRush, AnkiEase.Easy)]
    [InlineData(RewardOnlyMode.Custom, AnkiEase.Good)]
    public void RandomOddsEaseForGivesRewardOnlySpecificIntensity(
        RewardOnlyMode mode,
        AnkiEase expected)
    {
        Assert.Equal(expected, RewardOnlyPolicy.RandomOddsEaseFor(mode));
    }

    [Theory]
    [InlineData(RewardOnlyMode.LightPractice, "格挡 +3", "抽 1", "遗物概率")]
    [InlineData(RewardOnlyMode.StableResources, "能量 +1", "治疗 3", "遗物概率")]
    [InlineData(RewardOnlyMode.CardBurst, "额外结算一次", "临时力量 +1", "遗物概率")]
    [InlineData(RewardOnlyMode.TreasureRush, "金币 +10", "抽 1", "遗物概率")]
    [InlineData(RewardOnlyMode.Custom, "按自定义滑条", "遗物概率", "自定义奖励")]
    public void DescriptionForExplainsEachRewardOnlyModeClearly(
        RewardOnlyMode mode,
        string firstExpectedPart,
        string secondExpectedPart,
        string thirdExpectedPart)
    {
        string description = RewardOnlyPolicy.DescriptionFor(mode);

        Assert.Contains(RewardOnlyPolicy.DisplayName(mode), description, StringComparison.Ordinal);
        Assert.Contains(firstExpectedPart, description, StringComparison.Ordinal);
        Assert.Contains(secondExpectedPart, description, StringComparison.Ordinal);
        Assert.Contains(thirdExpectedPart, description, StringComparison.Ordinal);
    }

    [Fact]
    public void DescriptionForCustomModeListsConfiguredRewardParts()
    {
        RewardOnlyCustomSettings settings = new(
            Multiplier: 2,
            Block: 9,
            MaxHp: 1,
            Energy: 2,
            Draw: 3,
            TemporaryStrength: 4,
            TemporaryDexterity: 5,
            Heal: 6,
            Gold: 70);

        string description = RewardOnlyPolicy.DescriptionFor(RewardOnlyMode.Custom, 37, settings);

        Assert.Contains("自定义奖励", description, StringComparison.Ordinal);
        Assert.Contains("额外结算 1 次", description, StringComparison.Ordinal);
        Assert.Contains("格挡 +9", description, StringComparison.Ordinal);
        Assert.Contains("最大生命 +1", description, StringComparison.Ordinal);
        Assert.Contains("能量 +2", description, StringComparison.Ordinal);
        Assert.Contains("抽 3", description, StringComparison.Ordinal);
        Assert.Contains("临时力量 +4", description, StringComparison.Ordinal);
        Assert.Contains("临时敏捷 +5", description, StringComparison.Ordinal);
        Assert.Contains("治疗 6", description, StringComparison.Ordinal);
        Assert.Contains("金币 +70", description, StringComparison.Ordinal);
        Assert.Contains("遗物概率：37%", description, StringComparison.Ordinal);
    }
}
