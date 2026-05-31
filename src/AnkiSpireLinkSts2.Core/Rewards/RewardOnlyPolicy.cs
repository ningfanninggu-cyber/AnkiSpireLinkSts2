namespace AnkiSpireLinkSts2.Core.Rewards;

public static class RewardOnlyPolicy
{
    public static string DisplayName(RewardOnlyMode mode) =>
        mode switch
        {
            RewardOnlyMode.StableResources => "稳定资源",
            RewardOnlyMode.CardBurst => "牌效爆发",
            RewardOnlyMode.TreasureRush => "掉宝模式",
            RewardOnlyMode.Custom => "自定义奖励",
            _ => "轻量练习"
        };

    public static string DescriptionFor(
        RewardOnlyMode mode,
        int? relicChancePercent = null,
        RewardOnlyCustomSettings? customSettings = null)
    {
        string relicChance = relicChancePercent.HasValue
            ? $"{Math.Clamp(relicChancePercent.Value, 0, 100)}%"
            : "按菜单中该档位的设置";

        return mode switch
        {
            RewardOnlyMode.StableResources =>
                $"稳定资源：固定奖励为能量 +1、抽 1、治疗 3；随机奖励偏普通补给，遗物概率：{relicChance}。",
            RewardOnlyMode.CardBurst =>
                $"牌效爆发：固定奖励为本张牌额外结算一次、临时力量 +1；随机奖励偏中档，遗物概率：{relicChance}。",
            RewardOnlyMode.TreasureRush =>
                $"掉宝模式：固定奖励为金币 +10、抽 1；随机奖励偏金币和遗物，遗物概率：{relicChance}。",
            RewardOnlyMode.Custom =>
                $"自定义奖励：固定奖励按自定义滑条发放（{(customSettings ?? RewardOnlyCustomSettings.Default).Summary()}）；随机奖励按中档处理，遗物概率：{relicChance}。",
            _ =>
                $"轻量练习：固定奖励为格挡 +3、抽 1；随机奖励最保守，遗物概率：{relicChance}。"
        };
    }

    public static ReviewReward FixedRewardFor(RewardOnlyMode mode, RewardOnlyCustomSettings? customSettings = null) =>
        mode switch
        {
            RewardOnlyMode.StableResources => new ReviewReward(
                Multiplier: 1,
                Block: 0,
                MaxHp: 0,
                Energy: 1,
                Draw: 1,
                TemporaryStrength: 0,
                TemporaryDexterity: 0,
                FallbackMessage: "稳定资源：能量+1，抽1，治疗3。",
                Heal: 3),
            RewardOnlyMode.CardBurst => new ReviewReward(
                Multiplier: 2,
                Block: 0,
                MaxHp: 0,
                Energy: 0,
                Draw: 0,
                TemporaryStrength: 1,
                TemporaryDexterity: 0,
                FallbackMessage: "牌效爆发：本张牌额外结算1次，本回合临时力量+1。"),
            RewardOnlyMode.TreasureRush => new ReviewReward(
                Multiplier: 1,
                Block: 0,
                MaxHp: 0,
                Energy: 0,
                Draw: 1,
                TemporaryStrength: 0,
                TemporaryDexterity: 0,
                FallbackMessage: "掉宝模式：金币+10，抽1。",
                Gold: 10),
            RewardOnlyMode.Custom => CustomRewardFor(customSettings),
            _ => new ReviewReward(
                Multiplier: 1,
                Block: 3,
                MaxHp: 0,
                Energy: 0,
                Draw: 1,
                TemporaryStrength: 0,
                TemporaryDexterity: 0,
                FallbackMessage: "轻量练习：格挡+3，抽1。")
        };

    public static AnkiEase RandomOddsEaseFor(RewardOnlyMode mode) =>
        mode switch
        {
            RewardOnlyMode.TreasureRush => AnkiEase.Easy,
            RewardOnlyMode.CardBurst => AnkiEase.Good,
            RewardOnlyMode.StableResources => AnkiEase.Good,
            RewardOnlyMode.Custom => AnkiEase.Good,
            _ => AnkiEase.Hard
        };

    private static ReviewReward CustomRewardFor(RewardOnlyCustomSettings? customSettings)
    {
        RewardOnlyCustomSettings settings = (customSettings ?? RewardOnlyCustomSettings.Default).Normalize();
        return new ReviewReward(
            Multiplier: settings.Multiplier,
            Block: settings.Block,
            MaxHp: settings.MaxHp,
            Energy: settings.Energy,
            Draw: settings.Draw,
            TemporaryStrength: settings.TemporaryStrength,
            TemporaryDexterity: settings.TemporaryDexterity,
            FallbackMessage: $"自定义奖励：{settings.CompactSummary()}。",
            Heal: settings.Heal,
            Gold: settings.Gold);
    }
}
