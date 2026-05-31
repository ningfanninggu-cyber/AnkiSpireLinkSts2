namespace AnkiSpireLinkSts2.Core.Rewards;

public sealed record RelicPoolRules(
    IReadOnlyList<string> ForcedRelicIds,
    IReadOnlyList<string> AllowedRelicIds,
    IReadOnlyList<string> BlockedRelicIds)
{
    private static readonly char[] Separators = [',', ';', '\r', '\n', '\t'];

    public static readonly RelicPoolRules Empty = new(
        Array.Empty<string>(),
        Array.Empty<string>(),
        Array.Empty<string>());

    public bool HasForcedIds => ForcedRelicIds.Count > 0;

    public bool HasAllowList => AllowedRelicIds.Count > 0;

    public bool HasBlockList => BlockedRelicIds.Count > 0;

    public bool HasAnyRule => HasForcedIds || HasAllowList || HasBlockList;

    public static RelicPoolRules FromStrings(
        string? forcedRelicIds,
        string? allowedRelicIds,
        string? blockedRelicIds) =>
        new(
            ParseRelicIds(forcedRelicIds),
            ParseRelicIds(allowedRelicIds),
            ParseRelicIds(blockedRelicIds));

    public bool AllowsNormalRandom(string? relicId)
    {
        if (string.IsNullOrWhiteSpace(relicId) || IsBlocked(relicId))
        {
            return false;
        }

        return !HasAllowList || Contains(AllowedRelicIds, relicId);
    }

    public bool AllowsForcedCandidate(string? relicId)
    {
        if (string.IsNullOrWhiteSpace(relicId) || IsBlocked(relicId))
        {
            return false;
        }

        return Contains(ForcedRelicIds, relicId);
    }

    public bool IsBlocked(string? relicId) =>
        !string.IsNullOrWhiteSpace(relicId)
        && Contains(BlockedRelicIds, relicId);

    private static IReadOnlyList<string> ParseRelicIds(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Array.Empty<string>();
        }

        List<string> ids = new();
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        foreach (string part in value.Split(
            Separators,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string id = CleanRelicId(part);
            if (id.Length > 0 && seen.Add(id))
            {
                ids.Add(id);
            }
        }

        return ids;
    }

    private static string CleanRelicId(string value)
    {
        string trimmed = value.Trim();
        const string LogPrefix = "relic ";
        return trimmed.StartsWith(LogPrefix, StringComparison.OrdinalIgnoreCase)
            ? trimmed[LogPrefix.Length..].Trim()
            : trimmed;
    }

    private static bool Contains(IReadOnlyList<string> ids, string relicId) =>
        ids.Any(id => string.Equals(id, relicId.Trim(), StringComparison.OrdinalIgnoreCase));
}
