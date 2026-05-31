namespace AnkiSpireLinkSts2.Core.Rewards;

public sealed record RelicIdRuleValidation(
    IReadOnlyList<string> UnknownForcedRelicIds,
    IReadOnlyList<string> UnknownAllowedRelicIds,
    IReadOnlyList<string> UnknownBlockedRelicIds,
    bool HasAnyConfiguredRule)
{
    public bool IsValid =>
        UnknownForcedRelicIds.Count == 0
        && UnknownAllowedRelicIds.Count == 0
        && UnknownBlockedRelicIds.Count == 0;

    public string FriendlySummary
    {
        get
        {
            if (!HasAnyConfiguredRule)
            {
                return "遗物 ID 校验：未设置自定义遗物 ID。";
            }

            if (IsValid)
            {
                return "遗物 ID 校验：全部有效。";
            }

            List<string> parts = new();
            AddUnknownPart(parts, "强制", UnknownForcedRelicIds);
            AddUnknownPart(parts, "允许", UnknownAllowedRelicIds);
            AddUnknownPart(parts, "屏蔽", UnknownBlockedRelicIds);
            return $"遗物 ID 校验：发现不存在的 ID：{string.Join("；", parts)}。";
        }
    }

    private static void AddUnknownPart(List<string> parts, string label, IReadOnlyList<string> ids)
    {
        if (ids.Count > 0)
        {
            parts.Add($"{label}={string.Join(", ", ids)}");
        }
    }
}

public static class RelicIdRuleValidator
{
    public static RelicIdRuleValidation Validate(
        RelicPoolRules rules,
        IEnumerable<string> knownRelicIds)
    {
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(knownRelicIds);

        HashSet<string> known = new(
            knownRelicIds.Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id.Trim()),
            StringComparer.OrdinalIgnoreCase);

        return new RelicIdRuleValidation(
            UnknownIds(rules.ForcedRelicIds, known),
            UnknownIds(rules.AllowedRelicIds, known),
            UnknownIds(rules.BlockedRelicIds, known),
            rules.HasAnyRule);
    }

    private static IReadOnlyList<string> UnknownIds(IReadOnlyList<string> configuredIds, HashSet<string> knownRelicIds) =>
        configuredIds
            .Where(id => !knownRelicIds.Contains(id))
            .ToArray();
}
