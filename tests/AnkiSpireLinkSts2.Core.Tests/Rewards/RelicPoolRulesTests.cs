using AnkiSpireLinkSts2.Core.Rewards;

namespace AnkiSpireLinkSts2.Core.Tests.Rewards;

public class RelicPoolRulesTests
{
    [Fact]
    public void ParsesMenuTextInputsAndDeduplicatesRelicIds()
    {
        RelicPoolRules rules = RelicPoolRules.FromStrings(
            " relic Vajra, Akabeko; Vajra\nDataDisk ",
            "Kunai\tSnecko Eye;Kunai",
            "OldCoin\r\nOddlySmoothStone");

        Assert.Equal(["Vajra", "Akabeko", "DataDisk"], rules.ForcedRelicIds);
        Assert.Equal(["Kunai", "Snecko Eye"], rules.AllowedRelicIds);
        Assert.Equal(["OldCoin", "OddlySmoothStone"], rules.BlockedRelicIds);
        Assert.True(rules.HasAnyRule);
        Assert.True(rules.HasForcedIds);
        Assert.True(rules.HasAllowList);
        Assert.True(rules.HasBlockList);
    }

    [Fact]
    public void EmptyRulesAllowNormalRandomRelicsButDoNotForceSpecificRelics()
    {
        RelicPoolRules rules = RelicPoolRules.Empty;

        Assert.False(rules.HasAnyRule);
        Assert.True(rules.AllowsNormalRandom("AnyCurrentSts2Relic"));
        Assert.False(rules.AllowsForcedCandidate("AnyCurrentSts2Relic"));
    }

    [Fact]
    public void BlockListWinsOverForcedAndAllowedRelicsCaseInsensitively()
    {
        RelicPoolRules rules = RelicPoolRules.FromStrings(
            "Vajra,OldCoin",
            "Vajra,OddlySmoothStone",
            "oldcoin;oddlysmoothstone");

        Assert.True(rules.AllowsForcedCandidate("Vajra"));
        Assert.False(rules.AllowsForcedCandidate("OldCoin"));
        Assert.False(rules.AllowsForcedCandidate("MissingRelic"));
        Assert.True(rules.AllowsNormalRandom("vajra"));
        Assert.False(rules.AllowsNormalRandom("OddlySmoothStone"));
        Assert.False(rules.AllowsNormalRandom("AnyOtherRelic"));
    }

    [Fact]
    public void ValidatesConfiguredRelicIdsAgainstASts2RelicCatalog()
    {
        RelicPoolRules rules = RelicPoolRules.FromStrings(
            forcedRelicIds: "Vajra,MissingForced",
            allowedRelicIds: "kunai,MissingAllowed",
            blockedRelicIds: "OldCoin,MissingBlocked");

        RelicIdRuleValidation validation = RelicIdRuleValidator.Validate(
            rules,
            ["vajra", "Kunai", "OldCoin"]);

        Assert.False(validation.IsValid);
        Assert.Equal(["MissingForced"], validation.UnknownForcedRelicIds);
        Assert.Equal(["MissingAllowed"], validation.UnknownAllowedRelicIds);
        Assert.Equal(["MissingBlocked"], validation.UnknownBlockedRelicIds);
        Assert.Contains("MissingForced", validation.FriendlySummary);
        Assert.Contains("MissingAllowed", validation.FriendlySummary);
        Assert.Contains("MissingBlocked", validation.FriendlySummary);
    }

    [Fact]
    public void ValidRelicIdsProduceFriendlySuccessSummary()
    {
        RelicPoolRules rules = RelicPoolRules.FromStrings(
            forcedRelicIds: "Vajra",
            allowedRelicIds: "Kunai",
            blockedRelicIds: "OldCoin");

        RelicIdRuleValidation validation = RelicIdRuleValidator.Validate(
            rules,
            ["Vajra", "Kunai", "OldCoin"]);

        Assert.True(validation.IsValid);
        Assert.Equal("遗物 ID 校验：全部有效。", validation.FriendlySummary);
    }
}
