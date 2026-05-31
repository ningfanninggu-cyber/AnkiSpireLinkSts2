namespace AnkiSpireLinkSts2.Core.Rewards;

public sealed record RewardOnlyCustomSettings(
    int Multiplier,
    int Block,
    int MaxHp,
    int Energy,
    int Draw,
    int TemporaryStrength,
    int TemporaryDexterity,
    int Heal,
    int Gold)
{
    public static RewardOnlyCustomSettings Default { get; } = new(
        Multiplier: 1,
        Block: 3,
        MaxHp: 0,
        Energy: 0,
        Draw: 1,
        TemporaryStrength: 0,
        TemporaryDexterity: 0,
        Heal: 0,
        Gold: 0);

    public RewardOnlyCustomSettings Normalize() =>
        new(
            Multiplier: Math.Clamp(Multiplier, 1, 5),
            Block: Math.Clamp(Block, 0, 99),
            MaxHp: Math.Clamp(MaxHp, 0, 20),
            Energy: Math.Clamp(Energy, 0, 10),
            Draw: Math.Clamp(Draw, 0, 10),
            TemporaryStrength: Math.Clamp(TemporaryStrength, 0, 20),
            TemporaryDexterity: Math.Clamp(TemporaryDexterity, 0, 20),
            Heal: Math.Clamp(Heal, 0, 50),
            Gold: Math.Clamp(Gold, 0, 999));

    public string Summary()
    {
        RewardOnlyCustomSettings normalized = Normalize();
        List<string> parts = [];
        if (normalized.Multiplier > 1)
        {
            parts.Add($"额外结算 {normalized.Multiplier - 1} 次");
        }

        AddPositivePart(parts, normalized.Block, "格挡");
        AddPositivePart(parts, normalized.MaxHp, "最大生命");
        AddPositivePart(parts, normalized.Energy, "能量");
        if (normalized.Draw > 0)
        {
            parts.Add($"抽 {normalized.Draw}");
        }

        AddPositivePart(parts, normalized.TemporaryStrength, "临时力量");
        AddPositivePart(parts, normalized.TemporaryDexterity, "临时敏捷");
        if (normalized.Heal > 0)
        {
            parts.Add($"治疗 {normalized.Heal}");
        }

        AddPositivePart(parts, normalized.Gold, "金币");
        return parts.Count == 0
            ? "无固定奖励"
            : string.Join("、", parts);
    }

    public string CompactSummary()
    {
        RewardOnlyCustomSettings normalized = Normalize();
        List<string> parts = [];
        if (normalized.Multiplier > 1)
        {
            parts.Add($"额外结算{normalized.Multiplier - 1}次");
        }

        AddCompactPositivePart(parts, normalized.Block, "格挡");
        AddCompactPositivePart(parts, normalized.MaxHp, "最大生命");
        AddCompactPositivePart(parts, normalized.Energy, "能量");
        if (normalized.Draw > 0)
        {
            parts.Add($"抽{normalized.Draw}");
        }

        AddCompactPositivePart(parts, normalized.TemporaryStrength, "临时力量");
        AddCompactPositivePart(parts, normalized.TemporaryDexterity, "临时敏捷");
        if (normalized.Heal > 0)
        {
            parts.Add($"治疗{normalized.Heal}");
        }

        AddCompactPositivePart(parts, normalized.Gold, "金币");
        return parts.Count == 0
            ? "无固定奖励"
            : string.Join("，", parts);
    }

    private static void AddPositivePart(List<string> parts, int amount, string label)
    {
        if (amount > 0)
        {
            parts.Add($"{label} +{amount}");
        }
    }

    private static void AddCompactPositivePart(List<string> parts, int amount, string label)
    {
        if (amount > 0)
        {
            parts.Add($"{label}+{amount}");
        }
    }
}
