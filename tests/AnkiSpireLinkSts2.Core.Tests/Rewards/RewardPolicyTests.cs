using AnkiSpireLinkSts2.Core.Rewards;

namespace AnkiSpireLinkSts2.Core.Tests.Rewards;

public class RewardPolicyTests
{
    [Theory]
    [InlineData(AnkiEase.Again, 1, 0, 1, 0, 0, 0, 0)]
    [InlineData(AnkiEase.Hard, 1, 3, 0, 1, 0, 0, 0)]
    [InlineData(AnkiEase.Good, 2, 0, 0, 0, 1, 1, 0)]
    [InlineData(AnkiEase.Easy, 4, 0, 0, 1, 1, 1, 1)]
    public void RewardForMatchesOriginalModFixedRewards(
        AnkiEase ease,
        int multiplier,
        int block,
        int maxHp,
        int energy,
        int draw,
        int temporaryStrength,
        int temporaryDexterity)
    {
        ReviewReward reward = RewardPolicy.RewardFor(ease);

        Assert.Equal(multiplier, reward.Multiplier);
        Assert.Equal(block, reward.Block);
        Assert.Equal(maxHp, reward.MaxHp);
        Assert.Equal(energy, reward.Energy);
        Assert.Equal(draw, reward.Draw);
        Assert.Equal(temporaryStrength, reward.TemporaryStrength);
        Assert.Equal(temporaryDexterity, reward.TemporaryDexterity);
    }

    [Fact]
    public void RewardForUsesCustomSettingsWhenProvided()
    {
        RewardOnlyCustomSettings settings = new(
            Multiplier: 3,
            Block: 12,
            MaxHp: 2,
            Energy: 1,
            Draw: 4,
            TemporaryStrength: 5,
            TemporaryDexterity: 6,
            Heal: 7,
            Gold: 80);

        ReviewReward reward = RewardPolicy.RewardFor(AnkiEase.Hard, settings);

        Assert.Equal(3, reward.Multiplier);
        Assert.Equal(12, reward.Block);
        Assert.Equal(2, reward.MaxHp);
        Assert.Equal(1, reward.Energy);
        Assert.Equal(4, reward.Draw);
        Assert.Equal(5, reward.TemporaryStrength);
        Assert.Equal(6, reward.TemporaryDexterity);
        Assert.Equal(7, reward.Heal);
        Assert.Equal(80, reward.Gold);
        Assert.Contains("Hard", reward.FallbackMessage, StringComparison.Ordinal);
        Assert.Contains("自定义奖励", reward.FallbackMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void EasyRelicChanceIsFifteenPercentThenFallsThroughToMaxHp()
    {
        RandomReward relic = RewardPolicy.RandomBonusFor(AnkiEase.Easy, percentRoll: 14, amountRoll: 0, relicTierRoll: 0);
        RandomReward maxHp = RewardPolicy.RandomBonusFor(AnkiEase.Easy, percentRoll: 15, amountRoll: 2, relicTierRoll: 0);

        Assert.Equal(RandomRewardType.Relic, relic.Type);
        Assert.Equal(RandomRelicRarity.Common, relic.RelicRarity);
        Assert.Equal(RandomRewardType.MaxHp, maxHp.Type);
        Assert.Equal(5, maxHp.MaxHp);
    }

    [Fact]
    public void RandomRelicChancePercentUsesExactZeroToHundredChance()
    {
        RewardTuning twentyFivePercentRelics = new(RandomRelicChancePercent: 25);
        RewardTuning disabledRelics = new(RandomRelicChancePercent: 0);
        RewardTuning guaranteedRelics = new(RandomRelicChancePercent: 100);

        Assert.Equal(RandomRewardType.Relic,
            RewardPolicy.RandomBonusFor(AnkiEase.Easy, percentRoll: 24, amountRoll: 0, relicTierRoll: 0, twentyFivePercentRelics).Type);
        Assert.Equal(RandomRewardType.MaxHp,
            RewardPolicy.RandomBonusFor(AnkiEase.Easy, percentRoll: 25, amountRoll: 0, relicTierRoll: 0, twentyFivePercentRelics).Type);
        Assert.NotEqual(RandomRewardType.Relic,
            RewardPolicy.RandomBonusFor(AnkiEase.Easy, percentRoll: 0, amountRoll: 0, relicTierRoll: 0, disabledRelics).Type);
        Assert.Equal(RandomRewardType.Relic,
            RewardPolicy.RandomBonusFor(AnkiEase.Again, percentRoll: 99, amountRoll: 0, relicTierRoll: 0, guaranteedRelics).Type);
    }

    [Fact]
    public void DisabledRelicModeTreatsRelicChanceAsZero()
    {
        RewardTuning tuning = new(
            RandomRelicChancePercent: 100,
            RelicMode: RelicRewardMode.Disabled);

        RandomReward normalMaxHpRoll = RewardPolicy.RandomBonusFor(
            AnkiEase.Easy,
            percentRoll: 0,
            amountRoll: 0,
            relicTierRoll: 0,
            tuning);

        RandomReward oldRelicBandRoll = RewardPolicy.RandomBonusFor(
            AnkiEase.Easy,
            percentRoll: 99,
            amountRoll: 0,
            relicTierRoll: 0,
            tuning);

        Assert.Equal(RandomRewardType.MaxHp, normalMaxHpRoll.Type);
        Assert.Equal(RandomRewardType.None, oldRelicBandRoll.Type);
    }

    [Theory]
    [InlineData(RelicRewardMode.AlwaysCommon, RandomRelicRarity.Common)]
    [InlineData(RelicRewardMode.AlwaysUncommon, RandomRelicRarity.Uncommon)]
    [InlineData(RelicRewardMode.AlwaysRare, RandomRelicRarity.Rare)]
    public void ForcedRelicModesForceRarity(RelicRewardMode mode, RandomRelicRarity expected)
    {
        RewardTuning tuning = new(RandomRelicChancePercent: 100, RelicMode: mode);

        RandomReward reward = RewardPolicy.RandomBonusFor(
            AnkiEase.Easy,
            percentRoll: 0,
            amountRoll: 0,
            relicTierRoll: 99,
            tuning);

        Assert.Equal(RandomRewardType.Relic, reward.Type);
        Assert.Equal(expected, reward.RelicRarity);
    }

    [Fact]
    public void RelicRewardsCarryConfiguredRelicPoolRules()
    {
        RelicPoolRules rules = RelicPoolRules.FromStrings(
            forcedRelicIds: "Vajra",
            allowedRelicIds: "Kunai",
            blockedRelicIds: "OldCoin");
        RewardTuning tuning = new(
            RandomRelicChancePercent: 100,
            RelicPoolRules: rules);

        RandomReward reward = RewardPolicy.RandomBonusFor(
            AnkiEase.Easy,
            percentRoll: 0,
            amountRoll: 0,
            relicTierRoll: 99,
            tuning);

        Assert.Equal(RandomRewardType.Relic, reward.Type);
        Assert.Equal(rules, reward.RelicPoolRules);
    }

    [Fact]
    public void RelicRarityWeightsCanBeCustomizedAndDefaultWhenAllZero()
    {
        RewardTuning rareOnly = new(
            RandomRelicChancePercent: 100,
            CommonRelicWeight: 0,
            UncommonRelicWeight: 0,
            RareRelicWeight: 100);
        RewardTuning allZero = new(
            RandomRelicChancePercent: 100,
            CommonRelicWeight: 0,
            UncommonRelicWeight: 0,
            RareRelicWeight: 0);

        Assert.Equal(RandomRelicRarity.Rare,
            RewardPolicy.RandomBonusFor(AnkiEase.Good, percentRoll: 0, amountRoll: 0, relicTierRoll: 0, rareOnly).RelicRarity);
        Assert.Equal(RandomRelicRarity.Common,
            RewardPolicy.RandomBonusFor(AnkiEase.Good, percentRoll: 0, amountRoll: 0, relicTierRoll: 0, allZero).RelicRarity);
        Assert.Equal(RandomRelicRarity.Uncommon,
            RewardPolicy.RandomBonusFor(AnkiEase.Good, percentRoll: 0, amountRoll: 0, relicTierRoll: 70, allZero).RelicRarity);
        Assert.Equal(RandomRelicRarity.Rare,
            RewardPolicy.RandomBonusFor(AnkiEase.Good, percentRoll: 0, amountRoll: 0, relicTierRoll: 95, allZero).RelicRarity);
    }

    [Theory]
    [InlineData(0, RandomRelicRarity.Common)]
    [InlineData(69, RandomRelicRarity.Common)]
    [InlineData(70, RandomRelicRarity.Uncommon)]
    [InlineData(94, RandomRelicRarity.Uncommon)]
    [InlineData(95, RandomRelicRarity.Rare)]
    public void RelicRarityUsesOriginalCommonUncommonRareWeights(int relicTierRoll, RandomRelicRarity expected)
    {
        RandomReward reward = RewardPolicy.RandomBonusFor(AnkiEase.Easy, percentRoll: 0, amountRoll: 0, relicTierRoll);

        Assert.Equal(RandomRewardType.Relic, reward.Type);
        Assert.Equal(expected, reward.RelicRarity);
    }

    [Fact]
    public void GoodRandomRewardsUseOriginalOddsOrder()
    {
        Assert.Equal(RandomRewardType.Relic,
            RewardPolicy.RandomBonusFor(AnkiEase.Good, percentRoll: 7, amountRoll: 0, relicTierRoll: 0).Type);
        Assert.Equal(RandomRewardType.MaxHp,
            RewardPolicy.RandomBonusFor(AnkiEase.Good, percentRoll: 8, amountRoll: 0, relicTierRoll: 0).Type);
        Assert.Equal(RandomRewardType.Heal,
            RewardPolicy.RandomBonusFor(AnkiEase.Good, percentRoll: 16, amountRoll: 0, relicTierRoll: 0).Type);
        Assert.Equal(RandomRewardType.Gold,
            RewardPolicy.RandomBonusFor(AnkiEase.Good, percentRoll: 28, amountRoll: 0, relicTierRoll: 0).Type);
        Assert.Equal(RandomRewardType.None,
            RewardPolicy.RandomBonusFor(AnkiEase.Good, percentRoll: 43, amountRoll: 0, relicTierRoll: 0).Type);
    }

    [Theory]
    [InlineData(AnkiEase.Again, 0, 1, 5, 13, 25)]
    [InlineData(AnkiEase.Hard, 2, 3, 9, 19, 33)]
    [InlineData(AnkiEase.Good, 7, 8, 16, 28, 43)]
    [InlineData(AnkiEase.Easy, 14, 15, 25, 35, 45)]
    public void RandomRewardBoundariesMatchTheOriginalOddsTable(
        AnkiEase ease,
        int lastRelicRoll,
        int firstMaxHpRoll,
        int firstHealRoll,
        int firstGoldRoll,
        int firstNoRewardRoll)
    {
        Assert.Equal(RandomRewardType.Relic,
            RewardPolicy.RandomBonusFor(ease, lastRelicRoll, amountRoll: 0, relicTierRoll: 0).Type);
        Assert.Equal(RandomRewardType.MaxHp,
            RewardPolicy.RandomBonusFor(ease, firstMaxHpRoll, amountRoll: 0, relicTierRoll: 0).Type);
        Assert.Equal(RandomRewardType.Heal,
            RewardPolicy.RandomBonusFor(ease, firstHealRoll, amountRoll: 0, relicTierRoll: 0).Type);
        Assert.Equal(RandomRewardType.Gold,
            RewardPolicy.RandomBonusFor(ease, firstGoldRoll, amountRoll: 0, relicTierRoll: 0).Type);
        Assert.Equal(RandomRewardType.None,
            RewardPolicy.RandomBonusFor(ease, firstNoRewardRoll, amountRoll: 0, relicTierRoll: 0).Type);
    }

    [Theory]
    [InlineData(AnkiEase.Again, 2, 3, 6, 10)]
    [InlineData(AnkiEase.Hard, 3, 5, 8, 14)]
    [InlineData(AnkiEase.Good, 4, 6, 10, 18)]
    [InlineData(AnkiEase.Easy, 5, 8, 12, 22)]
    public void RandomRewardAmountRangesMatchTheOriginalTable(
        AnkiEase ease,
        int healMin,
        int healMax,
        int goldMin,
        int goldMax)
    {
        int healRoll = ease switch
        {
            AnkiEase.Again => 5,
            AnkiEase.Hard => 9,
            AnkiEase.Good => 16,
            _ => 25
        };
        int goldRoll = ease switch
        {
            AnkiEase.Again => 13,
            AnkiEase.Hard => 19,
            AnkiEase.Good => 28,
            _ => 35
        };

        Assert.Equal(healMin, RewardPolicy.RandomBonusFor(ease, healRoll, 0, 0).Heal);
        Assert.Equal(healMax, RewardPolicy.RandomBonusFor(ease, healRoll, healMax - healMin, 0).Heal);
        Assert.Equal(goldMin, RewardPolicy.RandomBonusFor(ease, goldRoll, 0, 0).Gold);
        Assert.Equal(goldMax, RewardPolicy.RandomBonusFor(ease, goldRoll, goldMax - goldMin, 0).Gold);
    }
}
