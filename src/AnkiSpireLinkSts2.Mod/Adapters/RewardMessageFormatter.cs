using AnkiSpireLinkSts2.Core.Rewards;

namespace AnkiSpireLinkSts2.Mod.Adapters;

public static class RewardMessageFormatter
{
    private const int MaxCompactBubbleLength = 160;

    public static string Format(
        AnkiEase ease,
        ReviewReward reward,
        RandomReward randomReward,
        string? awardedRelicMessage = null,
        IReadOnlyList<string>? recentHistory = null,
        string? modeLabel = null)
    {
        ArgumentNullException.ThrowIfNull(reward);
        ArgumentNullException.ThrowIfNull(randomReward);

        List<string> lines = new()
        {
            string.IsNullOrWhiteSpace(modeLabel) ? "本次 Anki 奖励总结" : "本次仅奖励总结",
            string.IsNullOrWhiteSpace(modeLabel) ? $"评分：{ease}" : $"玩法：{modeLabel}",
            $"固定奖励：{FixedRewardMessage(reward)}",
            $"随机奖励：{RandomRewardMessage(randomReward, awardedRelicMessage)}"
        };

        if (recentHistory is { Count: > 0 })
        {
            lines.Add("最近奖励：");
            for (int index = 0; index < Math.Min(5, recentHistory.Count); index++)
            {
                lines.Add($"{index + 1}. {recentHistory[index]}");
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    public static string CompactBubble(
        AnkiEase ease,
        ReviewReward reward,
        RandomReward randomReward,
        string? awardedRelicMessage = null,
        string? modeLabel = null)
    {
        ArgumentNullException.ThrowIfNull(reward);
        ArgumentNullException.ThrowIfNull(randomReward);

        string prefix = string.IsNullOrWhiteSpace(modeLabel) ? $"Anki奖励 {ease}" : $"仅奖励 {modeLabel}";
        string message = $"{prefix}：固定：{FixedRewardMessage(reward)}；随机：{RandomRewardMessage(randomReward, awardedRelicMessage)}";
        message = message.ReplaceLineEndings(" ");
        return message.Length <= MaxCompactBubbleLength
            ? message
            : string.Concat(message.AsSpan(0, MaxCompactBubbleLength - 3), "...");
    }

    public static string HistoryEntry(
        AnkiEase ease,
        ReviewReward reward,
        RandomReward randomReward,
        string? awardedRelicMessage = null,
        string? modeLabel = null)
    {
        ArgumentNullException.ThrowIfNull(reward);
        ArgumentNullException.ThrowIfNull(randomReward);

        string prefix = string.IsNullOrWhiteSpace(modeLabel) ? ease.ToString() : modeLabel;
        return $"{prefix}：{PrimaryFixedRewardMessage(reward)} + {ShortRandomRewardMessage(randomReward, awardedRelicMessage)}";
    }

    private static string FixedRewardMessage(ReviewReward reward)
    {
        List<string> parts = FixedRewardParts(reward);
        return parts.Count == 0 ? "无额外固定奖励" : string.Join("，", parts);
    }

    private static string PrimaryFixedRewardMessage(ReviewReward reward)
    {
        if (reward.Multiplier > 1)
        {
            return CardResolutionMessage(reward.Multiplier);
        }

        List<string> parts = FixedRewardParts(reward);
        return parts.Count == 0 ? "无固定奖励" : string.Join("/", parts);
    }

    private static List<string> FixedRewardParts(ReviewReward reward)
    {
        List<string> parts = new();
        if (reward.Multiplier > 1)
        {
            parts.Add(CardResolutionMessage(reward.Multiplier));
        }

        if (reward.Energy > 0)
        {
            parts.Add($"能量+{reward.Energy}");
        }

        if (reward.Draw > 0)
        {
            parts.Add($"抽{reward.Draw}");
        }

        if (reward.Block > 0)
        {
            parts.Add($"格挡+{reward.Block}");
        }

        if (reward.MaxHp > 0)
        {
            parts.Add($"最大生命+{reward.MaxHp}");
        }

        if (reward.Heal > 0)
        {
            parts.Add($"治疗{reward.Heal}");
        }

        if (reward.Gold > 0)
        {
            parts.Add($"金币+{reward.Gold}");
        }

        if (reward.TemporaryStrength > 0 && reward.TemporaryDexterity > 0)
        {
            parts.Add(reward.TemporaryStrength == reward.TemporaryDexterity
                ? $"临时力量/敏捷+{reward.TemporaryStrength}"
                : $"临时力量+{reward.TemporaryStrength}/敏捷+{reward.TemporaryDexterity}");
        }
        else if (reward.TemporaryStrength > 0)
        {
            parts.Add($"临时力量+{reward.TemporaryStrength}");
        }
        else if (reward.TemporaryDexterity > 0)
        {
            parts.Add($"临时敏捷+{reward.TemporaryDexterity}");
        }

        return parts;
    }

    private static string RandomRewardMessage(RandomReward randomReward, string? awardedRelicMessage) =>
        randomReward.Type switch
        {
            RandomRewardType.None => "未触发",
            RandomRewardType.MaxHp when randomReward.MaxHp > 0 => $"最大生命+{randomReward.MaxHp}",
            RandomRewardType.Heal when randomReward.Heal > 0 => $"治疗{randomReward.Heal}",
            RandomRewardType.Gold when randomReward.Gold > 0 => $"金币+{randomReward.Gold}",
            RandomRewardType.Relic => RelicRewardMessage(awardedRelicMessage),
            _ => "未触发"
        };

    private static string ShortRandomRewardMessage(RandomReward randomReward, string? awardedRelicMessage) =>
        randomReward.Type switch
        {
            RandomRewardType.None => "随机未触发",
            RandomRewardType.MaxHp when randomReward.MaxHp > 0 => $"随机最大生命+{randomReward.MaxHp}",
            RandomRewardType.Heal when randomReward.Heal > 0 => $"随机治疗{randomReward.Heal}",
            RandomRewardType.Gold when randomReward.Gold > 0 => $"随机金币+{randomReward.Gold}",
            RandomRewardType.Relic => string.IsNullOrWhiteSpace(awardedRelicMessage)
                ? "随机遗物未触发"
                : $"随机{RelicRewardMessage(awardedRelicMessage)}",
            _ => "随机未触发"
        };

    private static string RelicRewardMessage(string? awardedRelicMessage)
    {
        if (string.IsNullOrWhiteSpace(awardedRelicMessage))
        {
            return "随机遗物未触发";
        }

        string trimmed = awardedRelicMessage.Trim();
        const string Prefix = "relic ";
        return trimmed.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)
            ? $"遗物 {trimmed[Prefix.Length..]}"
            : trimmed;
    }

    private static string CardResolutionMessage(int multiplier) =>
        $"额外结算{Math.Clamp(multiplier, 1, 5) - 1}次";
}
