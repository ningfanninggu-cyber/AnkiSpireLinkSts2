namespace AnkiSpireLinkSts2.Core.Rewards;

public enum RandomRewardType
{
    None,
    Relic,
    MaxHp,
    Heal,
    Gold
}

public enum RandomRelicRarity
{
    Common,
    Uncommon,
    Rare
}

public sealed record RandomReward(
    RandomRewardType Type,
    RandomRelicRarity? RelicRarity = null,
    int MaxHp = 0,
    int Heal = 0,
    int Gold = 0,
    RelicPoolRules? RelicPoolRules = null)
{
    public static readonly RandomReward None = new(RandomRewardType.None);

    public static RandomReward Relic(RandomRelicRarity rarity, RelicPoolRules? relicPoolRules = null) =>
        new(RandomRewardType.Relic, RelicRarity: rarity, RelicPoolRules: relicPoolRules ?? RelicPoolRules.Empty);

    public static RandomReward MaxHpBonus(int amount) =>
        new(RandomRewardType.MaxHp, MaxHp: amount);

    public static RandomReward HealBonus(int amount) =>
        new(RandomRewardType.Heal, Heal: amount);

    public static RandomReward GoldBonus(int amount) =>
        new(RandomRewardType.Gold, Gold: amount);
}
