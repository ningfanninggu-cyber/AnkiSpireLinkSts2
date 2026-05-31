using AnkiSpireLinkSts2.Core.Rewards;

namespace AnkiSpireLinkSts2.Mod.Adapters;

public sealed class RewardIntentApplier
{
    private readonly IGameRewardGateway gateway;

    public RewardIntentApplier(IGameRewardGateway gateway)
    {
        this.gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
    }

    public async Task ApplyAsync(
        ReviewReward reward,
        RandomReward randomReward,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reward);
        ArgumentNullException.ThrowIfNull(randomReward);

        if (reward.Block > 0)
        {
            await gateway.GainBlockAsync(reward.Block, cancellationToken);
        }

        if (reward.MaxHp > 0)
        {
            await gateway.GainMaxHpAsync(reward.MaxHp, cancellationToken);
        }

        if (reward.Energy > 0)
        {
            await gateway.GainEnergyAsync(reward.Energy, cancellationToken);
        }

        if (reward.Draw > 0)
        {
            await gateway.DrawCardsAsync(reward.Draw, cancellationToken);
        }

        if (reward.TemporaryStrength > 0)
        {
            await gateway.ApplyTemporaryStrengthAsync(reward.TemporaryStrength, cancellationToken);
        }

        if (reward.TemporaryDexterity > 0)
        {
            await gateway.ApplyTemporaryDexterityAsync(reward.TemporaryDexterity, cancellationToken);
        }

        if (reward.Heal > 0)
        {
            await gateway.HealAsync(reward.Heal, cancellationToken);
        }

        if (reward.Gold > 0)
        {
            await gateway.GainGoldAsync(reward.Gold, cancellationToken);
        }

        await ApplyRandomRewardAsync(randomReward, cancellationToken);
    }

    private async Task ApplyRandomRewardAsync(
        RandomReward randomReward,
        CancellationToken cancellationToken)
    {
        switch (randomReward.Type)
        {
            case RandomRewardType.None:
                return;
            case RandomRewardType.MaxHp:
                if (randomReward.MaxHp > 0)
                {
                    await gateway.GainMaxHpAsync(randomReward.MaxHp, cancellationToken);
                }

                return;
            case RandomRewardType.Heal:
                if (randomReward.Heal > 0)
                {
                    await gateway.HealAsync(randomReward.Heal, cancellationToken);
                }

                return;
            case RandomRewardType.Gold:
                if (randomReward.Gold > 0)
                {
                    await gateway.GainGoldAsync(randomReward.Gold, cancellationToken);
                }

                return;
            case RandomRewardType.Relic:
                if (!randomReward.RelicRarity.HasValue)
                {
                    return;
                }

                await gateway
                    .TryGrantRandomRelicAsync(
                        randomReward.RelicRarity.Value,
                        randomReward.RelicPoolRules ?? RelicPoolRules.Empty,
                        cancellationToken);

                return;
            default:
                return;
        }
    }
}
