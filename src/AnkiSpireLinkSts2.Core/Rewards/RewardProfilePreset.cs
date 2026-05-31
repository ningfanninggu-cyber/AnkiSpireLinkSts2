namespace AnkiSpireLinkSts2.Core.Rewards;

public sealed record RewardProfilePreset(
    RewardPresetProfile Profile,
    string DisplayName,
    string Description,
    bool UseCustomAnkiReviewRewards,
    RewardOnlyCustomSettings AnkiAgainReward,
    RewardOnlyCustomSettings AnkiHardReward,
    RewardOnlyCustomSettings AnkiGoodReward,
    RewardOnlyCustomSettings AnkiEasyReward,
    RewardOnlyMode RewardOnlyMode,
    RewardOnlyCustomSettings RewardOnlyCustomReward,
    bool QueueGoldAndRelicsUntilPostCombat,
    int AnkiReviewRelicChancePercent,
    int RewardOnlyLightPracticeRelicChancePercent,
    int RewardOnlyStableResourcesRelicChancePercent,
    int RewardOnlyCardBurstRelicChancePercent,
    int RewardOnlyTreasureRushRelicChancePercent,
    int RewardOnlyCustomRelicChancePercent,
    RelicRewardMode RelicRewardMode,
    int CommonRelicWeight,
    int UncommonRelicWeight,
    int RareRelicWeight);
