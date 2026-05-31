namespace AnkiSpireLinkSts2.Core.Rewards;

public static class RewardPolicy
{
    public static ReviewReward RewardFor(AnkiEase ease, RewardOnlyCustomSettings? customSettings = null) =>
        customSettings is null ? DefaultRewardFor(ease) : CustomRewardFor(ease, customSettings);

    public static ReviewReward DefaultRewardFor(AnkiEase ease) =>
        ease switch
        {
            AnkiEase.Easy => new ReviewReward(
                Multiplier: 4,
                Block: 0,
                MaxHp: 0,
                Energy: 1,
                Draw: 1,
                TemporaryStrength: 1,
                TemporaryDexterity: 1,
                FallbackMessage: "Easy: extra resolve 3 times, gain 1 Energy, draw 1, temporary Strength and Dexterity +1."),
            AnkiEase.Good => new ReviewReward(
                Multiplier: 2,
                Block: 0,
                MaxHp: 0,
                Energy: 0,
                Draw: 1,
                TemporaryStrength: 1,
                TemporaryDexterity: 0,
                FallbackMessage: "Good: extra resolve 1 time, draw 1, temporary Strength +1."),
            AnkiEase.Hard => new ReviewReward(
                Multiplier: 1,
                Block: 3,
                MaxHp: 0,
                Energy: 1,
                Draw: 0,
                TemporaryStrength: 0,
                TemporaryDexterity: 0,
                FallbackMessage: "Hard: gain 1 Energy and 3 Block."),
            _ => new ReviewReward(
                Multiplier: 1,
                Block: 0,
                MaxHp: 1,
                Energy: 0,
                Draw: 0,
                TemporaryStrength: 0,
                TemporaryDexterity: 0,
                FallbackMessage: "Again: max HP +1.")
        };

    public static RandomReward RandomBonusFor(
        AnkiEase ease,
        int percentRoll,
        int amountRoll,
        int relicTierRoll,
        RewardTuning? tuning = null)
    {
        BonusOdds odds = OddsFor(ease);
        int normalizedPercent = Normalize(percentRoll, 100);

        int cursor = RelicChance(odds.RelicChance, tuning);
        if (normalizedPercent < cursor)
        {
            return RandomReward.Relic(
                RelicRarityFor(relicTierRoll, tuning),
                tuning?.RelicPoolRules ?? RelicPoolRules.Empty);
        }

        cursor += odds.MaxHpChance;
        if (normalizedPercent < cursor)
        {
            return RandomReward.MaxHpBonus(3 + Normalize(amountRoll, 3));
        }

        cursor += odds.HealChance;
        if (normalizedPercent < cursor)
        {
            return RandomReward.HealBonus(odds.HealMin + Normalize(amountRoll, odds.HealRange));
        }

        cursor += odds.GoldChance;
        if (normalizedPercent < cursor)
        {
            return RandomReward.GoldBonus(odds.GoldMin + Normalize(amountRoll, odds.GoldRange));
        }

        return RandomReward.None;
    }

    public static RewardOnlyCustomSettings DefaultCustomSettingsFor(AnkiEase ease)
    {
        ReviewReward reward = DefaultRewardFor(ease);
        return new RewardOnlyCustomSettings(
            reward.Multiplier,
            reward.Block,
            reward.MaxHp,
            reward.Energy,
            reward.Draw,
            reward.TemporaryStrength,
            reward.TemporaryDexterity,
            reward.Heal,
            reward.Gold);
    }

    private static ReviewReward CustomRewardFor(AnkiEase ease, RewardOnlyCustomSettings customSettings)
    {
        RewardOnlyCustomSettings settings = customSettings.Normalize();
        return new ReviewReward(
            Multiplier: settings.Multiplier,
            Block: settings.Block,
            MaxHp: settings.MaxHp,
            Energy: settings.Energy,
            Draw: settings.Draw,
            TemporaryStrength: settings.TemporaryStrength,
            TemporaryDexterity: settings.TemporaryDexterity,
            FallbackMessage: $"{ease} 自定义奖励：{settings.CompactSummary()}。",
            Heal: settings.Heal,
            Gold: settings.Gold);
    }

    private static BonusOdds OddsFor(AnkiEase ease) =>
        ease switch
        {
            AnkiEase.Easy => new BonusOdds(15, 10, 10, 10, 5, 8, 12, 22),
            AnkiEase.Good => new BonusOdds(8, 8, 12, 15, 4, 6, 10, 18),
            AnkiEase.Hard => new BonusOdds(3, 6, 10, 14, 3, 5, 8, 14),
            _ => new BonusOdds(1, 4, 8, 12, 2, 3, 6, 10)
        };

    private static RandomRelicRarity RelicRarityFor(int relicTierRoll, RewardTuning? tuning)
    {
        if (tuning?.RelicMode is RelicRewardMode.AlwaysCommon)
        {
            return RandomRelicRarity.Common;
        }

        if (tuning?.RelicMode is RelicRewardMode.AlwaysUncommon)
        {
            return RandomRelicRarity.Uncommon;
        }

        if (tuning?.RelicMode is RelicRewardMode.AlwaysRare)
        {
            return RandomRelicRarity.Rare;
        }

        int common = Math.Clamp(tuning?.CommonRelicWeight ?? 70, 0, 100);
        int uncommon = Math.Clamp(tuning?.UncommonRelicWeight ?? 25, 0, 100);
        int rare = Math.Clamp(tuning?.RareRelicWeight ?? 5, 0, 100);
        int total = common + uncommon + rare;
        if (total <= 0)
        {
            common = 70;
            uncommon = 25;
            rare = 5;
            total = 100;
        }

        int roll = Normalize(relicTierRoll, total);
        if (roll < common)
        {
            return RandomRelicRarity.Common;
        }

        return roll < common + uncommon
            ? RandomRelicRarity.Uncommon
            : RandomRelicRarity.Rare;
    }

    private static int RelicChance(int baseChance, RewardTuning? tuning) =>
        tuning?.RelicMode is RelicRewardMode.Disabled
            ? 0
            : Math.Clamp(tuning?.RandomRelicChancePercent ?? baseChance, 0, 100);

    private static int Normalize(int value, int bound)
    {
        if (bound <= 1)
        {
            return 0;
        }

        int normalized = value % bound;
        return normalized < 0 ? normalized + bound : normalized;
    }

    private sealed record BonusOdds(
        int RelicChance,
        int MaxHpChance,
        int HealChance,
        int GoldChance,
        int HealMin,
        int HealMax,
        int GoldMin,
        int GoldMax)
    {
        public int HealRange => HealMax - HealMin + 1;
        public int GoldRange => GoldMax - GoldMin + 1;
    }
}
