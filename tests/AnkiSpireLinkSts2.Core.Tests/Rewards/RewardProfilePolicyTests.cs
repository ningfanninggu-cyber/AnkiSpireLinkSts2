using AnkiSpireLinkSts2.Core.Rewards;

namespace AnkiSpireLinkSts2.Core.Tests.Rewards;

public class RewardProfilePolicyTests
{
    [Theory]
    [InlineData(RewardPresetProfile.LearningFocused)]
    [InlineData(RewardPresetProfile.Balanced)]
    [InlineData(RewardPresetProfile.PowerFantasy)]
    [InlineData(RewardPresetProfile.Hardcore)]
    public void PresetForReturnsConcretePresetForPlayerProfiles(RewardPresetProfile profile)
    {
        RewardProfilePreset? preset = RewardProfilePolicy.PresetFor(profile);

        Assert.NotNull(preset);
        Assert.Equal(profile, preset.Profile);
        Assert.False(string.IsNullOrWhiteSpace(preset.DisplayName));
        Assert.False(string.IsNullOrWhiteSpace(preset.Description));
    }

    [Fact]
    public void PresetForCustomReturnsNullSoManualSliderSettingsAreNotOverwritten()
    {
        Assert.Null(RewardProfilePolicy.PresetFor(RewardPresetProfile.Custom));
    }

    [Fact]
    public void LearningFocusedPresetKeepsRewardsSmallAndQueuesGoldAndRelics()
    {
        RewardProfilePreset preset = RewardProfilePolicy.PresetFor(RewardPresetProfile.LearningFocused)!;

        Assert.True(preset.UseCustomAnkiReviewRewards);
        Assert.Equal(new RewardOnlyCustomSettings(1, 2, 0, 0, 0, 0, 0, 0, 0), preset.AnkiAgainReward);
        Assert.Equal(new RewardOnlyCustomSettings(1, 4, 0, 0, 0, 0, 0, 0, 0), preset.AnkiHardReward);
        Assert.Equal(new RewardOnlyCustomSettings(1, 0, 0, 0, 1, 0, 0, 0, 0), preset.AnkiGoodReward);
        Assert.Equal(new RewardOnlyCustomSettings(1, 0, 0, 1, 1, 0, 0, 0, 0), preset.AnkiEasyReward);
        Assert.True(preset.QueueGoldAndRelicsUntilPostCombat);
        Assert.Equal(3, preset.AnkiReviewRelicChancePercent);
        Assert.Equal(RewardOnlyMode.LightPractice, preset.RewardOnlyMode);
    }

    [Fact]
    public void BalancedPresetKeepsTheCurrentOriginalRewardFeel()
    {
        RewardProfilePreset preset = RewardProfilePolicy.PresetFor(RewardPresetProfile.Balanced)!;

        Assert.False(preset.UseCustomAnkiReviewRewards);
        Assert.Equal(RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Again), preset.AnkiAgainReward);
        Assert.Equal(RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Hard), preset.AnkiHardReward);
        Assert.Equal(RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Good), preset.AnkiGoodReward);
        Assert.Equal(RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Easy), preset.AnkiEasyReward);
        Assert.False(preset.QueueGoldAndRelicsUntilPostCombat);
        Assert.Equal(8, preset.AnkiReviewRelicChancePercent);
        Assert.Equal(8, preset.RewardOnlyLightPracticeRelicChancePercent);
        Assert.Equal(8, preset.RewardOnlyStableResourcesRelicChancePercent);
        Assert.Equal(8, preset.RewardOnlyCardBurstRelicChancePercent);
        Assert.Equal(8, preset.RewardOnlyTreasureRushRelicChancePercent);
        Assert.Equal(8, preset.RewardOnlyCustomRelicChancePercent);
    }

    [Theory]
    [InlineData(RewardPresetProfile.LearningFocused)]
    [InlineData(RewardPresetProfile.Balanced)]
    [InlineData(RewardPresetProfile.PowerFantasy)]
    [InlineData(RewardPresetProfile.Hardcore)]
    public void PresetsStayInsideExistingConfigRanges(RewardPresetProfile profile)
    {
        RewardProfilePreset preset = RewardProfilePolicy.PresetFor(profile)!;

        AssertRewardInRange(preset.AnkiAgainReward);
        AssertRewardInRange(preset.AnkiHardReward);
        AssertRewardInRange(preset.AnkiGoodReward);
        AssertRewardInRange(preset.AnkiEasyReward);
        AssertRewardInRange(preset.RewardOnlyCustomReward);
        Assert.InRange(preset.AnkiReviewRelicChancePercent, 0, 100);
        Assert.InRange(preset.RewardOnlyLightPracticeRelicChancePercent, 0, 100);
        Assert.InRange(preset.RewardOnlyStableResourcesRelicChancePercent, 0, 100);
        Assert.InRange(preset.RewardOnlyCardBurstRelicChancePercent, 0, 100);
        Assert.InRange(preset.RewardOnlyTreasureRushRelicChancePercent, 0, 100);
        Assert.InRange(preset.RewardOnlyCustomRelicChancePercent, 0, 100);
        Assert.InRange(preset.CommonRelicWeight, 0, 100);
        Assert.InRange(preset.UncommonRelicWeight, 0, 100);
        Assert.InRange(preset.RareRelicWeight, 0, 100);
    }

    private static void AssertRewardInRange(RewardOnlyCustomSettings settings)
    {
        RewardOnlyCustomSettings normalized = settings.Normalize();
        Assert.Equal(settings, normalized);
    }
}
