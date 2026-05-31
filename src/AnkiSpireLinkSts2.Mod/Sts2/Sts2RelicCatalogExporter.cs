using AnkiSpireLinkSts2.Core.Rewards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;

namespace AnkiSpireLinkSts2.Mod.Sts2;

internal static class Sts2RelicCatalogExporter
{
    private const string FileName = "AnkiSpireLinkSts2-relic-ids.txt";

    public static string WriteRelicIdList()
    {
        string directory = Path.GetDirectoryName(AnkiSpireLinkConfig.ConfigFilePath) ?? AppContext.BaseDirectory;
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, FileName);
        File.WriteAllLines(path, RelicIdListLines());
        return path;
    }

    public static string TryBuildValidationSummary(AnkiSpireLinkConfig config)
    {
        try
        {
            RelicPoolRules rules = RelicPoolRules.FromStrings(
                config.ForcedRelicIds,
                config.AllowedRelicIds,
                config.BlockedRelicIds);
            if (!rules.HasAnyRule)
            {
                return new RelicIdRuleValidation(
                    Array.Empty<string>(),
                    Array.Empty<string>(),
                    Array.Empty<string>(),
                    HasAnyConfiguredRule: false).FriendlySummary;
            }

            return RelicIdRuleValidator.Validate(rules, CurrentRelicIds()).FriendlySummary;
        }
        catch (Exception exception)
        {
            AnkiSpireLinkSts2Main.Logger.Warn($"Failed to validate configured relic IDs: {exception.Message}");
            return $"遗物 ID 校验：暂不可用（{exception.Message}）。";
        }
    }

    private static IEnumerable<string> RelicIdListLines()
    {
        yield return "Anki Spire Link 2 - STS2 Relic IDs";
        yield return "Use these RelicModel.Id.Entry values in ForcedRelicIds, AllowedRelicIds, and BlockedRelicIds.";
        yield return "ID\tRarity";

        foreach (RelicModel relic in SortedRelics())
        {
            yield return $"{relic.Id.Entry}\t{relic.Rarity}";
        }
    }

    private static IReadOnlyList<string> CurrentRelicIds() =>
        SortedRelics()
            .Select(relic => relic.Id.Entry)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    private static IEnumerable<RelicModel> SortedRelics() =>
        ModelDb.AllRelics
            .OrderBy(relic => relic.Rarity)
            .ThenBy(relic => relic.Id.Entry, StringComparer.OrdinalIgnoreCase);
}
