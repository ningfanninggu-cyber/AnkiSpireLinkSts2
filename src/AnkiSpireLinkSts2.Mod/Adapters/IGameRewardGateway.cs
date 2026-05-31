using AnkiSpireLinkSts2.Core.Rewards;

namespace AnkiSpireLinkSts2.Mod.Adapters;

public interface IGameRewardGateway
{
    Task GainBlockAsync(int amount, CancellationToken cancellationToken = default);

    Task GainMaxHpAsync(int amount, CancellationToken cancellationToken = default);

    Task GainEnergyAsync(int amount, CancellationToken cancellationToken = default);

    Task DrawCardsAsync(int count, CancellationToken cancellationToken = default);

    Task ApplyTemporaryStrengthAsync(int amount, CancellationToken cancellationToken = default);

    Task ApplyTemporaryDexterityAsync(int amount, CancellationToken cancellationToken = default);

    Task HealAsync(int amount, CancellationToken cancellationToken = default);

    Task GainGoldAsync(int amount, CancellationToken cancellationToken = default);

    Task<bool> TryGrantRandomRelicAsync(
        RandomRelicRarity rarity,
        RelicPoolRules relicPoolRules,
        CancellationToken cancellationToken = default);

    void ShowRewardMessage(string message);
}
