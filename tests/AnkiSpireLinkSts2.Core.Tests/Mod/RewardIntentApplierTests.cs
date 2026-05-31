extern alias ModAssembly;

using ModAssembly::AnkiSpireLinkSts2.Core.Rewards;
using ModAssembly::AnkiSpireLinkSts2.Mod.Adapters;

namespace AnkiSpireLinkSts2.Core.Tests.Mod;

public class RewardIntentApplierTests
{
    [Fact]
    public async Task AppliesFixedAndRandomRewardsThroughGateway()
    {
        RecordingRewardGateway gateway = new();
        RewardIntentApplier applier = new(gateway);
        ReviewReward reward = new(
            Multiplier: 2,
            Block: 3,
            MaxHp: 1,
            Energy: 1,
            Draw: 2,
            TemporaryStrength: 1,
            TemporaryDexterity: 1,
            FallbackMessage: "reward",
            Heal: 4,
            Gold: 7);

        await applier.ApplyAsync(reward, RandomReward.GoldBonus(12));

        Assert.Equal(3, gateway.Block);
        Assert.Equal(1, gateway.MaxHp);
        Assert.Equal(1, gateway.Energy);
        Assert.Equal(2, gateway.Draw);
        Assert.Equal(1, gateway.TemporaryStrength);
        Assert.Equal(1, gateway.TemporaryDexterity);
        Assert.Equal(4, gateway.HealAmount);
        Assert.Equal(19, gateway.Gold);
    }

    [Fact]
    public async Task RelicRewardUsesRequestedSts2RarityThroughGateway()
    {
        RecordingRewardGateway gateway = new();
        RewardIntentApplier applier = new(gateway);

        await applier.ApplyAsync(RewardPolicy.RewardFor(AnkiEase.Easy), RandomReward.Relic(RandomRelicRarity.Uncommon));

        Assert.Equal(RandomRelicRarity.Uncommon, gateway.RequestedRelicRarity);
        Assert.Equal(1, gateway.RelicRequests);
    }

    [Fact]
    public async Task RelicRewardPassesConfiguredRelicPoolRulesThroughGateway()
    {
        RecordingRewardGateway gateway = new();
        RewardIntentApplier applier = new(gateway);
        RelicPoolRules rules = RelicPoolRules.FromStrings(
            forcedRelicIds: "Vajra",
            allowedRelicIds: "Kunai",
            blockedRelicIds: "OldCoin");

        await applier.ApplyAsync(
            RewardPolicy.RewardFor(AnkiEase.Good),
            RandomReward.Relic(RandomRelicRarity.Rare, rules));

        Assert.Equal(RandomRelicRarity.Rare, gateway.RequestedRelicRarity);
        Assert.Equal(rules, gateway.RequestedRelicPoolRules);
    }

    [Fact]
    public async Task FailedRelicGrantDoesNotEmitDuplicateFallbackBubble()
    {
        RecordingRewardGateway gateway = new() { RelicGrantResult = false };
        RewardIntentApplier applier = new(gateway);

        await applier.ApplyAsync(RewardPolicy.RewardFor(AnkiEase.Easy), RandomReward.Relic(RandomRelicRarity.Rare));

        Assert.Empty(gateway.Messages);
        Assert.Equal(1, gateway.RelicRequests);
    }

    private sealed class RecordingRewardGateway : IGameRewardGateway
    {
        public int Block { get; private set; }
        public int MaxHp { get; private set; }
        public int Energy { get; private set; }
        public int Draw { get; private set; }
        public int TemporaryStrength { get; private set; }
        public int TemporaryDexterity { get; private set; }
        public int HealAmount { get; private set; }
        public int Gold { get; private set; }
        public int RelicRequests { get; private set; }
        public RandomRelicRarity? RequestedRelicRarity { get; private set; }
        public RelicPoolRules? RequestedRelicPoolRules { get; private set; }
        public bool RelicGrantResult { get; init; } = true;
        public List<string> Messages { get; } = new();

        public Task GainBlockAsync(int amount, CancellationToken cancellationToken = default)
        {
            Block += amount;
            return Task.CompletedTask;
        }

        public Task GainMaxHpAsync(int amount, CancellationToken cancellationToken = default)
        {
            MaxHp += amount;
            return Task.CompletedTask;
        }

        public Task GainEnergyAsync(int amount, CancellationToken cancellationToken = default)
        {
            Energy += amount;
            return Task.CompletedTask;
        }

        public Task DrawCardsAsync(int count, CancellationToken cancellationToken = default)
        {
            Draw += count;
            return Task.CompletedTask;
        }

        public Task ApplyTemporaryStrengthAsync(int amount, CancellationToken cancellationToken = default)
        {
            TemporaryStrength += amount;
            return Task.CompletedTask;
        }

        public Task ApplyTemporaryDexterityAsync(int amount, CancellationToken cancellationToken = default)
        {
            TemporaryDexterity += amount;
            return Task.CompletedTask;
        }

        public Task HealAsync(int amount, CancellationToken cancellationToken = default)
        {
            HealAmount += amount;
            return Task.CompletedTask;
        }

        public Task GainGoldAsync(int amount, CancellationToken cancellationToken = default)
        {
            Gold += amount;
            return Task.CompletedTask;
        }

        public Task<bool> TryGrantRandomRelicAsync(
            RandomRelicRarity rarity,
            RelicPoolRules relicPoolRules,
            CancellationToken cancellationToken = default)
        {
            RelicRequests++;
            RequestedRelicRarity = rarity;
            RequestedRelicPoolRules = relicPoolRules;
            return Task.FromResult(RelicGrantResult);
        }

        public void ShowRewardMessage(string message) => Messages.Add(message);
    }
}
