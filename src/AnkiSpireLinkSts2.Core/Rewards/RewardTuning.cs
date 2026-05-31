namespace AnkiSpireLinkSts2.Core.Rewards;

public sealed record RewardTuning(
    int? RandomRelicChancePercent = null,
    RelicRewardMode RelicMode = RelicRewardMode.WeightedRandom,
    int CommonRelicWeight = 70,
    int UncommonRelicWeight = 25,
    int RareRelicWeight = 5,
    RelicPoolRules? RelicPoolRules = null);
