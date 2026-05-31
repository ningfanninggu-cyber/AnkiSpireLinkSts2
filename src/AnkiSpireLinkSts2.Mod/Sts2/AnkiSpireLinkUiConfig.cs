using BaseLib.Config;
using System.Text;
using AnkiSpireLinkSts2.Core.Anki;
using AnkiSpireLinkSts2.Core.Rewards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace AnkiSpireLinkSts2.Mod.Sts2;

public enum AnkiSpireLinkSettingsPage
{
    Recommended,
    Rewards,
    Relics,
    Diagnostics
}

[ConfigHoverTipsByDefault]
internal sealed class AnkiSpireLinkUiConfig : SimpleModConfig
{
    private const int MaxMenuActionResultLength = 900;
    private const int MaxDeckNamesToDisplay = 120;

    private static AnkiSpireLinkUiConfig? activeConfig;
    private static AnkiSpireLinkSettingsPage settingsPage = AnkiSpireLinkSettingsPage.Recommended;
    private static bool showAdvancedSettings;
    private static bool enabled = true;
    private static AnkiTriggerMode triggerMode = AnkiTriggerMode.AnkiReview;
    private static AnkiEase rewardOnlyEase = AnkiEase.Good;
    private static RewardOnlyMode rewardOnlyMode = RewardOnlyMode.LightPractice;
    private static RewardDeliveryTiming rewardDeliveryTiming = RewardDeliveryTiming.Immediate;
    private static RewardPresetProfile rewardPresetToApply = RewardPresetProfile.Balanced;
    private static bool useCustomAnkiReviewRewards;
    private static AnkiEase ankiRewardEditEase = AnkiEase.Good;
    private static RewardOnlyCustomSettings customAnkiAgainReward = RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Again);
    private static RewardOnlyCustomSettings customAnkiHardReward = RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Hard);
    private static RewardOnlyCustomSettings customAnkiGoodReward = RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Good);
    private static RewardOnlyCustomSettings customAnkiEasyReward = RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Easy);
    private static bool switchFocusToAnki = true;
    private static string deckName = "";
    private static string ankiApplicationName = "Anki";
    private static string ankiProcessName = "anki";
    private static string gameApplicationName = "Slay the Spire 2";
    private static string gameProcessName = "SlayTheSpire2";
    private static int ankiConnectStartupTimeoutSeconds = 60;
    private static int initialCardWaitTimeoutSeconds;
    private static int pollIntervalMilliseconds = 500;
    private static bool showRewardMessages = true;
    private static bool showStatusMessages = true;
    private static bool showRewardStatusPower = true;
    private static int rewardMessageSeconds = 6;
    private static int statusMessageSeconds = 3;
    private static int rewardDisplayPauseMilliseconds = 1800;
    private static int randomRelicChancePercent = 8;
    private static int ankiReviewRelicChancePercent = 8;
    private static int ankiAgainRelicChancePercent = 8;
    private static int ankiHardRelicChancePercent = 8;
    private static int ankiGoodRelicChancePercent = 8;
    private static int ankiEasyRelicChancePercent = 8;
    private static int rewardOnlyRelicChancePercent = 8;
    private static int rewardOnlyLightPracticeRelicChancePercent = 8;
    private static int rewardOnlyStableResourcesRelicChancePercent = 8;
    private static int rewardOnlyCardBurstRelicChancePercent = 8;
    private static int rewardOnlyTreasureRushRelicChancePercent = 8;
    private static int rewardOnlyCustomRelicChancePercent = 8;
    private static int customRewardMultiplier = 1;
    private static int customRewardBlock = 3;
    private static int customRewardMaxHp;
    private static int customRewardEnergy;
    private static int customRewardDraw = 1;
    private static int customRewardTemporaryStrength;
    private static int customRewardTemporaryDexterity;
    private static int customRewardHeal;
    private static int customRewardGold;
    private static RelicRewardMode relicRewardMode = RelicRewardMode.WeightedRandom;
    private static int commonRelicWeight = 70;
    private static int uncommonRelicWeight = 25;
    private static int rareRelicWeight = 5;
    private static string forcedRelicIds = "";
    private static string allowedRelicIds = "";
    private static string blockedRelicIds = "";
    private static int maxAnkiReviewsPerCombat;
    private static bool limitAnkiToOncePerTurn;
    private static string menuActionResult = "尚未运行诊断。";

    [ConfigSection("SettingsPage")]
    public static AnkiSpireLinkSettingsPage SettingsPage
    {
        get => settingsPage;
        set => settingsPage = Enum.IsDefined(value) ? value : AnkiSpireLinkSettingsPage.Recommended;
    }

    [ConfigSection("SettingsPage")]
    public static bool ShowAdvancedSettings
    {
        get => showAdvancedSettings;
        set => showAdvancedSettings = value;
    }

    [ConfigSection("GeneralMode")]
    [ConfigVisibleIf(nameof(IsRecommendedSettingsPageVisible))]
    public static bool Enabled
    {
        get => enabled;
        set => enabled = value;
    }

    [ConfigVisibleIf(nameof(IsRecommendedSettingsPageVisible))]
    public static AnkiTriggerMode TriggerMode
    {
        get => triggerMode;
        set => triggerMode = value;
    }

    [ConfigIgnoreRestoreDefaults]
    [ConfigVisibleIf(nameof(IsRecommendedSettingsPageVisible))]
    [ConfigTextInput(TextInputPreset.Anything)]
    public static string CurrentSettingsSummary
    {
        get => BuildCurrentSettingsSummary();
        set { }
    }

    [ConfigIgnoreRestoreDefaults]
    [ConfigVisibleIf(nameof(IsRecommendedSettingsPageVisible))]
    [ConfigTextInput(TextInputPreset.Anything)]
    public static string QuickStartHint
    {
        get => "首次使用推荐：只改“出牌触发模式”和“固定牌组名称”；其他奖励、遗物和诊断项先保持默认。";
        set { }
    }

    [ConfigVisibleIf(nameof(IsRecommendedSettingsPageVisible))]
    [ConfigButton("ShowCurrentRewardRulesButton")]
    public static void ShowCurrentRewardRules()
    {
        ShowMenuInformation(
            "当前奖励规则",
            string.Join("\n", new[]
            {
                $"模式：{FriendlyTriggerMode(TriggerMode)}",
                $"仅奖励玩法：{FriendlyRewardOnlyMode(RewardOnlyMode)}",
                "牌效结算方式：回响式多次结算",
                $"金币/遗物领取时机：{FriendlyRewardDeliveryTiming(RewardDeliveryTiming)}",
                $"Anki 四档固定奖励：{(UseCustomAnkiReviewRewards ? "自定义" : "原版")}",
                $"Anki 自定义奖励：{CustomAnkiRewardSummary()}",
                $"Anki 四档遗物概率：{AnkiRelicChanceSummary()}",
                $"仅奖励遗物概率：轻量 {RewardOnlyLightPracticeRelicChancePercent}% / 稳定 {RewardOnlyStableResourcesRelicChancePercent}% / 爆发 {RewardOnlyCardBurstRelicChancePercent}% / 掉宝 {RewardOnlyTreasureRushRelicChancePercent}% / 自定义 {RewardOnlyCustomRelicChancePercent}%",
                $"自定义固定奖励：{CurrentCustomRewardSettings().Summary()}",
                $"遗物模式：{FriendlyRelicRewardMode(RelicRewardMode)}",
                $"普通/罕见/稀有权重：{CommonRelicWeight}/{UncommonRelicWeight}/{RareRelicWeight}",
                FriendlyRelicIdRules()
            }));
    }

    [ConfigSection("AnkiReview")]
    [ConfigVisibleIf(nameof(IsRecommendedAnkiReviewSettingsVisible))]
    public static bool SwitchFocusToAnki
    {
        get => switchFocusToAnki;
        set => switchFocusToAnki = value;
    }

    [ConfigVisibleIf(nameof(IsRecommendedAnkiReviewSettingsVisible))]
    [ConfigTextInput(TextInputPreset.Anything)]
    public static string DeckName
    {
        get => deckName;
        set => deckName = value ?? "";
    }

    [ConfigVisibleIf(nameof(IsRecommendedAnkiReviewOrDiagnosticsSettingsVisible))]
    [ConfigButton("RefreshAnkiDeckListButton")]
    public static async void RefreshAnkiDeckList()
    {
        try
        {
            SetMenuActionResult("正在读取 Anki 牌组列表...");
            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(5));
            using HttpAnkiConnectTransport transport = new();
            AnkiConnectClient client = new(transport);
            IReadOnlyList<string> deckNames = await client.DeckNamesAsync(timeout.Token);
            if (deckNames.Count == 0)
            {
                SetMenuActionResult(AnkiConnectTroubleshootingMessage("没有读取到牌组列表"), showPopup: true);
                return;
            }

            ShowMenuInformation("Anki 牌组列表", FormatAnkiDeckList(deckNames));
        }
        catch (OperationCanceledException)
        {
            SetMenuActionResult(AnkiConnectTroubleshootingMessage("读取牌组列表超时"), showPopup: true);
        }
        catch (Exception exception)
        {
            SetMenuActionResult(AnkiConnectTroubleshootingMessage($"读取牌组列表失败：{exception.Message}"), showPopup: true);
        }
    }

    [ConfigVisibleIf(nameof(IsRecommendedAnkiReviewSettingsVisible))]
    [ConfigSlider(5, 300, 5, Format = "{0:0} s")]
    public static int AnkiConnectStartupTimeoutSeconds
    {
        get => ankiConnectStartupTimeoutSeconds;
        set => ankiConnectStartupTimeoutSeconds = value <= 0 ? 60 : value;
    }

    [ConfigVisibleIf(nameof(IsRecommendedAnkiReviewSettingsVisible))]
    [ConfigSlider(0, 3600, 30, Format = "{0:0 s;;不限时}")]
    public static int InitialCardWaitTimeoutSeconds
    {
        get => initialCardWaitTimeoutSeconds;
        set => initialCardWaitTimeoutSeconds = Math.Max(0, value);
    }

    [ConfigVisibleIf(nameof(IsRecommendedAnkiReviewOrDiagnosticsSettingsVisible))]
    [ConfigButton("TestAnkiConnectButton")]
    public static async void TestAnkiConnect()
    {
        try
        {
            SetMenuActionResult("正在测试 AnkiConnect...");
            using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(3));
            using HttpAnkiConnectTransport transport = new();
            AnkiConnectClient client = new(transport);
            bool available = await client.IsAvailableAsync(timeout.Token);
            SetMenuActionResult(available
                ? "AnkiConnect：已连接。"
                : AnkiConnectTroubleshootingMessage("未连接"),
                showPopup: true);
        }
        catch (OperationCanceledException)
        {
            SetMenuActionResult(
                AnkiConnectTroubleshootingMessage("测试超时"),
                showPopup: true);
        }
        catch (Exception exception)
        {
            SetMenuActionResult(AnkiConnectTroubleshootingMessage($"测试失败：{exception.Message}"), showPopup: true);
        }
    }

    [ConfigSection("LearningPace")]
    [ConfigVisibleIf(nameof(IsRecommendedSettingsPageVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int MaxAnkiReviewsPerCombat
    {
        get => maxAnkiReviewsPerCombat;
        set => maxAnkiReviewsPerCombat = Math.Clamp(value, 0, 50);
    }

    [ConfigVisibleIf(nameof(IsRecommendedSettingsPageVisible))]
    public static bool LimitAnkiToOncePerTurn
    {
        get => limitAnkiToOncePerTurn;
        set => limitAnkiToOncePerTurn = value;
    }

    [ConfigSection("RewardOnly")]
    [ConfigVisibleIf(nameof(IsRecommendedOrRewardsRewardOnlySettingsVisible))]
    public static RewardOnlyMode RewardOnlyMode
    {
        get => rewardOnlyMode;
        set => rewardOnlyMode = value;
    }

    [ConfigVisibleIf(nameof(IsRewardsRewardOnlySettingsVisible))]
    [ConfigButton("ShowRewardOnlyRulesButton")]
    public static void ShowRewardOnlyRules()
    {
        ShowMenuInformation(
            "仅奖励玩法说明",
            string.Join("\n", new[]
            {
                "仅奖励模式不使用 Again/Hard/Good/Easy。",
                RewardOnlyPolicy.DescriptionFor(RewardOnlyMode.LightPractice, RewardOnlyLightPracticeRelicChancePercent),
                RewardOnlyPolicy.DescriptionFor(RewardOnlyMode.StableResources, RewardOnlyStableResourcesRelicChancePercent),
                RewardOnlyPolicy.DescriptionFor(RewardOnlyMode.CardBurst, RewardOnlyCardBurstRelicChancePercent),
                RewardOnlyPolicy.DescriptionFor(RewardOnlyMode.TreasureRush, RewardOnlyTreasureRushRelicChancePercent),
                RewardOnlyPolicy.DescriptionFor(RewardOnlyMode.Custom, RewardOnlyCustomRelicChancePercent, CurrentCustomRewardSettings())
            }));
    }

    [ConfigVisibleIf(nameof(IsRewardsCustomRewardOnlySettingsVisible))]
    [ConfigSlider(0, 4, 1, Format = "额外 {0:0} 次")]
    public static int CustomRewardMultiplier
    {
        get => ExtraResolutionsFromMultiplier(customRewardMultiplier);
        set => customRewardMultiplier = MultiplierFromExtraResolutions(value);
    }

    [ConfigVisibleIf(nameof(IsRewardsCustomRewardOnlySettingsVisible))]
    [ConfigSlider(0, 99, 1, Format = "{0:0}")]
    public static int CustomRewardBlock
    {
        get => customRewardBlock;
        set => customRewardBlock = Math.Clamp(value, 0, 99);
    }

    [ConfigVisibleIf(nameof(IsRewardsCustomRewardOnlySettingsVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int CustomRewardMaxHp
    {
        get => customRewardMaxHp;
        set => customRewardMaxHp = Math.Clamp(value, 0, 20);
    }

    [ConfigVisibleIf(nameof(IsRewardsCustomRewardOnlySettingsVisible))]
    [ConfigSlider(0, 10, 1, Format = "{0:0}")]
    public static int CustomRewardEnergy
    {
        get => customRewardEnergy;
        set => customRewardEnergy = Math.Clamp(value, 0, 10);
    }

    [ConfigVisibleIf(nameof(IsRewardsCustomRewardOnlySettingsVisible))]
    [ConfigSlider(0, 10, 1, Format = "{0:0}")]
    public static int CustomRewardDraw
    {
        get => customRewardDraw;
        set => customRewardDraw = Math.Clamp(value, 0, 10);
    }

    [ConfigVisibleIf(nameof(IsRewardsCustomRewardOnlySettingsVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int CustomRewardTemporaryStrength
    {
        get => customRewardTemporaryStrength;
        set => customRewardTemporaryStrength = Math.Clamp(value, 0, 20);
    }

    [ConfigVisibleIf(nameof(IsRewardsCustomRewardOnlySettingsVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int CustomRewardTemporaryDexterity
    {
        get => customRewardTemporaryDexterity;
        set => customRewardTemporaryDexterity = Math.Clamp(value, 0, 20);
    }

    [ConfigVisibleIf(nameof(IsRewardsCustomRewardOnlySettingsVisible))]
    [ConfigSlider(0, 50, 1, Format = "{0:0}")]
    public static int CustomRewardHeal
    {
        get => customRewardHeal;
        set => customRewardHeal = Math.Clamp(value, 0, 50);
    }

    [ConfigVisibleIf(nameof(IsRewardsCustomRewardOnlySettingsVisible))]
    [ConfigSlider(0, 999, 1, Format = "{0:0}")]
    public static int CustomRewardGold
    {
        get => customRewardGold;
        set => customRewardGold = Math.Clamp(value, 0, 999);
    }

    [ConfigSection("RewardStrength")]
    [ConfigVisibleIf(nameof(IsRewardsSettingsPageVisible))]
    public static RewardPresetProfile RewardPresetToApply
    {
        get => rewardPresetToApply;
        set => rewardPresetToApply = Enum.IsDefined(value) ? value : RewardPresetProfile.Balanced;
    }

    [ConfigVisibleIf(nameof(IsRewardsSettingsPageVisible))]
    [ConfigButton("ApplyRewardPresetProfileButton")]
    public static void ApplyRewardPresetProfile()
    {
        RewardProfilePreset? preset = RewardProfilePolicy.PresetFor(RewardPresetToApply);
        if (preset is null)
        {
            SetMenuActionResult("自定义奖励预设不会覆盖任何滑条；请直接调整 Anki 四档、仅奖励自定义奖励和遗物概率。", showPopup: true);
            return;
        }

        ApplyRewardPreset(preset);
        SyncRuntimeConfig();
        SetMenuActionResult(
            $"已应用奖励预设：{preset.DisplayName}。{preset.Description}",
            showPopup: true);
    }

    [ConfigVisibleIf(nameof(IsRewardsSettingsPageVisible))]
    public static RewardDeliveryTiming RewardDeliveryTiming
    {
        get => rewardDeliveryTiming;
        set => rewardDeliveryTiming = value;
    }

    [ConfigVisibleIf(nameof(IsRewardsAnkiReviewSettingsVisible))]
    public static bool UseCustomAnkiReviewRewards
    {
        get => useCustomAnkiReviewRewards;
        set => useCustomAnkiReviewRewards = value;
    }

    [ConfigIgnoreRestoreDefaults]
    [ConfigVisibleIf(nameof(IsRewardsAnkiReviewSettingsVisible))]
    [ConfigTextInput(TextInputPreset.Anything)]
    public static string AnkiRewardEditorGuide
    {
        get => "Anki 四档奖励是四套独立设置：先选“正在编辑的 Anki 档位”，下方只显示当前档位的遗物概率和固定奖励滑条。改 Hard 不会改 Good。";
        set { }
    }

    [ConfigVisibleIf(nameof(IsRewardsAnkiReviewSettingsVisible))]
    public static AnkiEase AnkiRewardEditEase
    {
        get => ankiRewardEditEase;
        set => ankiRewardEditEase = Enum.IsDefined(value) ? value : AnkiEase.Good;
    }

    [ConfigIgnoreRestoreDefaults]
    [ConfigVisibleIf(nameof(IsRewardsAnkiReviewSettingsVisible))]
    [ConfigTextInput(TextInputPreset.Anything)]
    public static string ActiveAnkiRewardEditorSummary
    {
        get => BuildActiveAnkiRewardEditorSummary();
        set { }
    }

    [ConfigVisibleIf(nameof(IsRewardsAnkiAgainSettingsVisible))]
    [ConfigSlider(0, 100, 1, Format = "{0:0}%")]
    public static int AnkiAgainRelicChancePercent
    {
        get => ankiAgainRelicChancePercent;
        set => ankiAgainRelicChancePercent = Math.Clamp(value, 0, 100);
    }

    [ConfigVisibleIf(nameof(IsRewardsAnkiHardSettingsVisible))]
    [ConfigSlider(0, 100, 1, Format = "{0:0}%")]
    public static int AnkiHardRelicChancePercent
    {
        get => ankiHardRelicChancePercent;
        set => ankiHardRelicChancePercent = Math.Clamp(value, 0, 100);
    }

    [ConfigVisibleIf(nameof(IsRewardsAnkiGoodSettingsVisible))]
    [ConfigSlider(0, 100, 1, Format = "{0:0}%")]
    public static int AnkiGoodRelicChancePercent
    {
        get => ankiGoodRelicChancePercent;
        set => ankiGoodRelicChancePercent = Math.Clamp(value, 0, 100);
    }

    [ConfigVisibleIf(nameof(IsRewardsAnkiEasySettingsVisible))]
    [ConfigSlider(0, 100, 1, Format = "{0:0}%")]
    public static int AnkiEasyRelicChancePercent
    {
        get => ankiEasyRelicChancePercent;
        set => ankiEasyRelicChancePercent = Math.Clamp(value, 0, 100);
    }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiAgainSettingsVisible))]
    [ConfigSlider(0, 4, 1, Format = "额外 {0:0} 次")]
    public static int CustomAnkiAgainRewardMultiplier { get => ExtraResolutionsFromMultiplier(CustomAnkiRewardSettingsFor(AnkiEase.Again).Multiplier); set => UpdateCustomAnkiReward(AnkiEase.Again, settings => settings with { Multiplier = MultiplierFromExtraResolutions(value) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiAgainSettingsVisible))]
    [ConfigSlider(0, 99, 1, Format = "{0:0}")]
    public static int CustomAnkiAgainRewardBlock { get => CustomAnkiRewardSettingsFor(AnkiEase.Again).Block; set => UpdateCustomAnkiReward(AnkiEase.Again, settings => settings with { Block = Math.Clamp(value, 0, 99) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiAgainSettingsVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int CustomAnkiAgainRewardMaxHp { get => CustomAnkiRewardSettingsFor(AnkiEase.Again).MaxHp; set => UpdateCustomAnkiReward(AnkiEase.Again, settings => settings with { MaxHp = Math.Clamp(value, 0, 20) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiAgainSettingsVisible))]
    [ConfigSlider(0, 10, 1, Format = "{0:0}")]
    public static int CustomAnkiAgainRewardEnergy { get => CustomAnkiRewardSettingsFor(AnkiEase.Again).Energy; set => UpdateCustomAnkiReward(AnkiEase.Again, settings => settings with { Energy = Math.Clamp(value, 0, 10) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiAgainSettingsVisible))]
    [ConfigSlider(0, 10, 1, Format = "{0:0}")]
    public static int CustomAnkiAgainRewardDraw { get => CustomAnkiRewardSettingsFor(AnkiEase.Again).Draw; set => UpdateCustomAnkiReward(AnkiEase.Again, settings => settings with { Draw = Math.Clamp(value, 0, 10) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiAgainSettingsVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int CustomAnkiAgainRewardTemporaryStrength { get => CustomAnkiRewardSettingsFor(AnkiEase.Again).TemporaryStrength; set => UpdateCustomAnkiReward(AnkiEase.Again, settings => settings with { TemporaryStrength = Math.Clamp(value, 0, 20) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiAgainSettingsVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int CustomAnkiAgainRewardTemporaryDexterity { get => CustomAnkiRewardSettingsFor(AnkiEase.Again).TemporaryDexterity; set => UpdateCustomAnkiReward(AnkiEase.Again, settings => settings with { TemporaryDexterity = Math.Clamp(value, 0, 20) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiAgainSettingsVisible))]
    [ConfigSlider(0, 50, 1, Format = "{0:0}")]
    public static int CustomAnkiAgainRewardHeal { get => CustomAnkiRewardSettingsFor(AnkiEase.Again).Heal; set => UpdateCustomAnkiReward(AnkiEase.Again, settings => settings with { Heal = Math.Clamp(value, 0, 50) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiAgainSettingsVisible))]
    [ConfigSlider(0, 999, 1, Format = "{0:0}")]
    public static int CustomAnkiAgainRewardGold { get => CustomAnkiRewardSettingsFor(AnkiEase.Again).Gold; set => UpdateCustomAnkiReward(AnkiEase.Again, settings => settings with { Gold = Math.Clamp(value, 0, 999) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiHardSettingsVisible))]
    [ConfigSlider(0, 4, 1, Format = "额外 {0:0} 次")]
    public static int CustomAnkiHardRewardMultiplier { get => ExtraResolutionsFromMultiplier(CustomAnkiRewardSettingsFor(AnkiEase.Hard).Multiplier); set => UpdateCustomAnkiReward(AnkiEase.Hard, settings => settings with { Multiplier = MultiplierFromExtraResolutions(value) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiHardSettingsVisible))]
    [ConfigSlider(0, 99, 1, Format = "{0:0}")]
    public static int CustomAnkiHardRewardBlock { get => CustomAnkiRewardSettingsFor(AnkiEase.Hard).Block; set => UpdateCustomAnkiReward(AnkiEase.Hard, settings => settings with { Block = Math.Clamp(value, 0, 99) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiHardSettingsVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int CustomAnkiHardRewardMaxHp { get => CustomAnkiRewardSettingsFor(AnkiEase.Hard).MaxHp; set => UpdateCustomAnkiReward(AnkiEase.Hard, settings => settings with { MaxHp = Math.Clamp(value, 0, 20) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiHardSettingsVisible))]
    [ConfigSlider(0, 10, 1, Format = "{0:0}")]
    public static int CustomAnkiHardRewardEnergy { get => CustomAnkiRewardSettingsFor(AnkiEase.Hard).Energy; set => UpdateCustomAnkiReward(AnkiEase.Hard, settings => settings with { Energy = Math.Clamp(value, 0, 10) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiHardSettingsVisible))]
    [ConfigSlider(0, 10, 1, Format = "{0:0}")]
    public static int CustomAnkiHardRewardDraw { get => CustomAnkiRewardSettingsFor(AnkiEase.Hard).Draw; set => UpdateCustomAnkiReward(AnkiEase.Hard, settings => settings with { Draw = Math.Clamp(value, 0, 10) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiHardSettingsVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int CustomAnkiHardRewardTemporaryStrength { get => CustomAnkiRewardSettingsFor(AnkiEase.Hard).TemporaryStrength; set => UpdateCustomAnkiReward(AnkiEase.Hard, settings => settings with { TemporaryStrength = Math.Clamp(value, 0, 20) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiHardSettingsVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int CustomAnkiHardRewardTemporaryDexterity { get => CustomAnkiRewardSettingsFor(AnkiEase.Hard).TemporaryDexterity; set => UpdateCustomAnkiReward(AnkiEase.Hard, settings => settings with { TemporaryDexterity = Math.Clamp(value, 0, 20) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiHardSettingsVisible))]
    [ConfigSlider(0, 50, 1, Format = "{0:0}")]
    public static int CustomAnkiHardRewardHeal { get => CustomAnkiRewardSettingsFor(AnkiEase.Hard).Heal; set => UpdateCustomAnkiReward(AnkiEase.Hard, settings => settings with { Heal = Math.Clamp(value, 0, 50) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiHardSettingsVisible))]
    [ConfigSlider(0, 999, 1, Format = "{0:0}")]
    public static int CustomAnkiHardRewardGold { get => CustomAnkiRewardSettingsFor(AnkiEase.Hard).Gold; set => UpdateCustomAnkiReward(AnkiEase.Hard, settings => settings with { Gold = Math.Clamp(value, 0, 999) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiGoodSettingsVisible))]
    [ConfigSlider(0, 4, 1, Format = "额外 {0:0} 次")]
    public static int CustomAnkiGoodRewardMultiplier { get => ExtraResolutionsFromMultiplier(CustomAnkiRewardSettingsFor(AnkiEase.Good).Multiplier); set => UpdateCustomAnkiReward(AnkiEase.Good, settings => settings with { Multiplier = MultiplierFromExtraResolutions(value) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiGoodSettingsVisible))]
    [ConfigSlider(0, 99, 1, Format = "{0:0}")]
    public static int CustomAnkiGoodRewardBlock { get => CustomAnkiRewardSettingsFor(AnkiEase.Good).Block; set => UpdateCustomAnkiReward(AnkiEase.Good, settings => settings with { Block = Math.Clamp(value, 0, 99) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiGoodSettingsVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int CustomAnkiGoodRewardMaxHp { get => CustomAnkiRewardSettingsFor(AnkiEase.Good).MaxHp; set => UpdateCustomAnkiReward(AnkiEase.Good, settings => settings with { MaxHp = Math.Clamp(value, 0, 20) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiGoodSettingsVisible))]
    [ConfigSlider(0, 10, 1, Format = "{0:0}")]
    public static int CustomAnkiGoodRewardEnergy { get => CustomAnkiRewardSettingsFor(AnkiEase.Good).Energy; set => UpdateCustomAnkiReward(AnkiEase.Good, settings => settings with { Energy = Math.Clamp(value, 0, 10) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiGoodSettingsVisible))]
    [ConfigSlider(0, 10, 1, Format = "{0:0}")]
    public static int CustomAnkiGoodRewardDraw { get => CustomAnkiRewardSettingsFor(AnkiEase.Good).Draw; set => UpdateCustomAnkiReward(AnkiEase.Good, settings => settings with { Draw = Math.Clamp(value, 0, 10) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiGoodSettingsVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int CustomAnkiGoodRewardTemporaryStrength { get => CustomAnkiRewardSettingsFor(AnkiEase.Good).TemporaryStrength; set => UpdateCustomAnkiReward(AnkiEase.Good, settings => settings with { TemporaryStrength = Math.Clamp(value, 0, 20) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiGoodSettingsVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int CustomAnkiGoodRewardTemporaryDexterity { get => CustomAnkiRewardSettingsFor(AnkiEase.Good).TemporaryDexterity; set => UpdateCustomAnkiReward(AnkiEase.Good, settings => settings with { TemporaryDexterity = Math.Clamp(value, 0, 20) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiGoodSettingsVisible))]
    [ConfigSlider(0, 50, 1, Format = "{0:0}")]
    public static int CustomAnkiGoodRewardHeal { get => CustomAnkiRewardSettingsFor(AnkiEase.Good).Heal; set => UpdateCustomAnkiReward(AnkiEase.Good, settings => settings with { Heal = Math.Clamp(value, 0, 50) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiGoodSettingsVisible))]
    [ConfigSlider(0, 999, 1, Format = "{0:0}")]
    public static int CustomAnkiGoodRewardGold { get => CustomAnkiRewardSettingsFor(AnkiEase.Good).Gold; set => UpdateCustomAnkiReward(AnkiEase.Good, settings => settings with { Gold = Math.Clamp(value, 0, 999) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiEasySettingsVisible))]
    [ConfigSlider(0, 4, 1, Format = "额外 {0:0} 次")]
    public static int CustomAnkiEasyRewardMultiplier { get => ExtraResolutionsFromMultiplier(CustomAnkiRewardSettingsFor(AnkiEase.Easy).Multiplier); set => UpdateCustomAnkiReward(AnkiEase.Easy, settings => settings with { Multiplier = MultiplierFromExtraResolutions(value) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiEasySettingsVisible))]
    [ConfigSlider(0, 99, 1, Format = "{0:0}")]
    public static int CustomAnkiEasyRewardBlock { get => CustomAnkiRewardSettingsFor(AnkiEase.Easy).Block; set => UpdateCustomAnkiReward(AnkiEase.Easy, settings => settings with { Block = Math.Clamp(value, 0, 99) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiEasySettingsVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int CustomAnkiEasyRewardMaxHp { get => CustomAnkiRewardSettingsFor(AnkiEase.Easy).MaxHp; set => UpdateCustomAnkiReward(AnkiEase.Easy, settings => settings with { MaxHp = Math.Clamp(value, 0, 20) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiEasySettingsVisible))]
    [ConfigSlider(0, 10, 1, Format = "{0:0}")]
    public static int CustomAnkiEasyRewardEnergy { get => CustomAnkiRewardSettingsFor(AnkiEase.Easy).Energy; set => UpdateCustomAnkiReward(AnkiEase.Easy, settings => settings with { Energy = Math.Clamp(value, 0, 10) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiEasySettingsVisible))]
    [ConfigSlider(0, 10, 1, Format = "{0:0}")]
    public static int CustomAnkiEasyRewardDraw { get => CustomAnkiRewardSettingsFor(AnkiEase.Easy).Draw; set => UpdateCustomAnkiReward(AnkiEase.Easy, settings => settings with { Draw = Math.Clamp(value, 0, 10) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiEasySettingsVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int CustomAnkiEasyRewardTemporaryStrength { get => CustomAnkiRewardSettingsFor(AnkiEase.Easy).TemporaryStrength; set => UpdateCustomAnkiReward(AnkiEase.Easy, settings => settings with { TemporaryStrength = Math.Clamp(value, 0, 20) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiEasySettingsVisible))]
    [ConfigSlider(0, 20, 1, Format = "{0:0}")]
    public static int CustomAnkiEasyRewardTemporaryDexterity { get => CustomAnkiRewardSettingsFor(AnkiEase.Easy).TemporaryDexterity; set => UpdateCustomAnkiReward(AnkiEase.Easy, settings => settings with { TemporaryDexterity = Math.Clamp(value, 0, 20) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiEasySettingsVisible))]
    [ConfigSlider(0, 50, 1, Format = "{0:0}")]
    public static int CustomAnkiEasyRewardHeal { get => CustomAnkiRewardSettingsFor(AnkiEase.Easy).Heal; set => UpdateCustomAnkiReward(AnkiEase.Easy, settings => settings with { Heal = Math.Clamp(value, 0, 50) }); }

    [ConfigVisibleIf(nameof(IsRewardsCustomAnkiEasySettingsVisible))]
    [ConfigSlider(0, 999, 1, Format = "{0:0}")]
    public static int CustomAnkiEasyRewardGold { get => CustomAnkiRewardSettingsFor(AnkiEase.Easy).Gold; set => UpdateCustomAnkiReward(AnkiEase.Easy, settings => settings with { Gold = Math.Clamp(value, 0, 999) }); }

    [ConfigVisibleIf(nameof(IsRewardsAnkiReviewSettingsVisible))]
    [ConfigButton("ShowAnkiRewardRulesButton")]
    public static void ShowAnkiRewardRules()
    {
        ShowMenuInformation(
            "Anki 答题奖励",
            string.Join("\n", new[]
            {
                $"当前模式：{(UseCustomAnkiReviewRewards ? "使用自定义四档奖励" : "使用原版四档奖励")}",
                $"Again：{AnkiRewardSummary(AnkiEase.Again)}；遗物概率 {AnkiAgainRelicChancePercent}%",
                $"Hard：{AnkiRewardSummary(AnkiEase.Hard)}；遗物概率 {AnkiHardRelicChancePercent}%",
                $"Good：{AnkiRewardSummary(AnkiEase.Good)}；遗物概率 {AnkiGoodRelicChancePercent}%",
                $"Easy：{AnkiRewardSummary(AnkiEase.Easy)}；遗物概率 {AnkiEasyRelicChancePercent}%",
                "牌效结算固定使用 STS2 原生回响式多次结算；费用只扣一次，也不需要手里有第二张牌。",
                "菜单里的“额外结算次数”表示额外追加几次：0=正常，2=额外结算2次，总共3次，最高额外4次。"
            }));
    }

    [ConfigSection("RelicRewards")]
    [ConfigVisibleIf(nameof(IsLegacyAnkiReviewRelicChanceVisible))]
    [ConfigSlider(0, 100, 1, Format = "{0:0}%")]
    public static int AnkiReviewRelicChancePercent
    {
        get => ankiReviewRelicChancePercent;
        set => ankiReviewRelicChancePercent = Math.Clamp(value, 0, 100);
    }

    [ConfigVisibleIf(nameof(IsLegacyRewardOnlyRelicChanceVisible))]
    [ConfigSlider(0, 100, 1, Format = "{0:0}%")]
    public static int RewardOnlyRelicChancePercent
    {
        get => rewardOnlyRelicChancePercent;
        set => rewardOnlyRelicChancePercent = Math.Clamp(value, 0, 100);
    }

    [ConfigVisibleIf(nameof(IsRelicsSettingsPageVisible))]
    [ConfigSlider(0, 100, 1, Format = "{0:0}%")]
    public static int RewardOnlyLightPracticeRelicChancePercent
    {
        get => rewardOnlyLightPracticeRelicChancePercent;
        set => rewardOnlyLightPracticeRelicChancePercent = Math.Clamp(value, 0, 100);
    }

    [ConfigVisibleIf(nameof(IsRelicsSettingsPageVisible))]
    [ConfigSlider(0, 100, 1, Format = "{0:0}%")]
    public static int RewardOnlyStableResourcesRelicChancePercent
    {
        get => rewardOnlyStableResourcesRelicChancePercent;
        set => rewardOnlyStableResourcesRelicChancePercent = Math.Clamp(value, 0, 100);
    }

    [ConfigVisibleIf(nameof(IsRelicsSettingsPageVisible))]
    [ConfigSlider(0, 100, 1, Format = "{0:0}%")]
    public static int RewardOnlyCardBurstRelicChancePercent
    {
        get => rewardOnlyCardBurstRelicChancePercent;
        set => rewardOnlyCardBurstRelicChancePercent = Math.Clamp(value, 0, 100);
    }

    [ConfigVisibleIf(nameof(IsRelicsSettingsPageVisible))]
    [ConfigSlider(0, 100, 1, Format = "{0:0}%")]
    public static int RewardOnlyTreasureRushRelicChancePercent
    {
        get => rewardOnlyTreasureRushRelicChancePercent;
        set => rewardOnlyTreasureRushRelicChancePercent = Math.Clamp(value, 0, 100);
    }

    [ConfigVisibleIf(nameof(IsRelicsSettingsPageVisible))]
    [ConfigSlider(0, 100, 1, Format = "{0:0}%")]
    public static int RewardOnlyCustomRelicChancePercent
    {
        get => rewardOnlyCustomRelicChancePercent;
        set => rewardOnlyCustomRelicChancePercent = Math.Clamp(value, 0, 100);
    }

    [ConfigVisibleIf(nameof(IsRelicsSettingsPageVisible))]
    public static RelicRewardMode RelicRewardMode
    {
        get => relicRewardMode;
        set => relicRewardMode = value;
    }

    [ConfigVisibleIf(nameof(IsRelicsSettingsPageVisible))]
    [ConfigButton("ShowRelicRewardRulesButton")]
    public static void ShowRelicRewardRules()
    {
        ShowMenuInformation(
            "遗物奖励说明",
            string.Join("\n", new[]
            {
                "Anki 答题和仅奖励模式可以分别设置触发概率。",
                "金币/遗物领取时机可选战斗中立即获得，或排进 STS2 原生战斗结束奖励界面点击领取。",
                "遗物模式可关闭、按权重随机，或强制普通/罕见/稀有。",
                "普通/罕见/稀有权重全为 0 时会自动按 70/25/5 处理。",
                "强制/允许/屏蔽遗物 ID 使用 STS2 的 RelicModel.Id.Entry，可用逗号、分号或换行分隔。",
                "屏蔽列表优先级最高。"
            }));
    }

    [ConfigSection("RelicPoolAdvanced")]
    [ConfigVisibleIf(nameof(IsRelicsWeightedRelicModeAdvancedVisible))]
    [ConfigSlider(0, 100, 1, Format = "{0:0}")]
    public static int CommonRelicWeight
    {
        get => commonRelicWeight;
        set => commonRelicWeight = Math.Clamp(value, 0, 100);
    }

    [ConfigVisibleIf(nameof(IsRelicsWeightedRelicModeAdvancedVisible))]
    [ConfigSlider(0, 100, 1, Format = "{0:0}")]
    public static int UncommonRelicWeight
    {
        get => uncommonRelicWeight;
        set => uncommonRelicWeight = Math.Clamp(value, 0, 100);
    }

    [ConfigVisibleIf(nameof(IsRelicsWeightedRelicModeAdvancedVisible))]
    [ConfigSlider(0, 100, 1, Format = "{0:0}")]
    public static int RareRelicWeight
    {
        get => rareRelicWeight;
        set => rareRelicWeight = Math.Clamp(value, 0, 100);
    }

    [ConfigVisibleIf(nameof(IsRelicsRelicIdFilterAdvancedVisible))]
    [ConfigTextInput(TextInputPreset.Anything)]
    public static string ForcedRelicIds
    {
        get => forcedRelicIds;
        set => forcedRelicIds = value?.Trim() ?? "";
    }

    [ConfigVisibleIf(nameof(IsRelicsRelicIdFilterAdvancedVisible))]
    [ConfigTextInput(TextInputPreset.Anything)]
    public static string AllowedRelicIds
    {
        get => allowedRelicIds;
        set => allowedRelicIds = value?.Trim() ?? "";
    }

    [ConfigVisibleIf(nameof(IsRelicsRelicIdFilterAdvancedVisible))]
    [ConfigTextInput(TextInputPreset.Anything)]
    public static string BlockedRelicIds
    {
        get => blockedRelicIds;
        set => blockedRelicIds = value?.Trim() ?? "";
    }

    [ConfigVisibleIf(nameof(IsRelicsRelicIdFilterAdvancedVisible))]
    [ConfigButton("ExportRelicIdListButton")]
    public static void ExportRelicIdList()
    {
        try
        {
            string path = Sts2RelicCatalogExporter.WriteRelicIdList();
            SetMenuActionResult($"已导出遗物 ID 清单：{path}", showPopup: true);
        }
        catch (Exception exception)
        {
            SetMenuActionResult($"导出遗物 ID 清单失败：{exception.Message}", showPopup: true);
        }
    }

    [ConfigSection("DisplayHints")]
    [ConfigVisibleIf(nameof(IsRecommendedSettingsPageVisible))]
    public static bool ShowRewardMessages
    {
        get => showRewardMessages;
        set => showRewardMessages = value;
    }

    [ConfigVisibleIf(nameof(IsRecommendedSettingsPageVisible))]
    public static bool ShowStatusMessages
    {
        get => showStatusMessages;
        set => showStatusMessages = value;
    }

    [ConfigVisibleIf(nameof(IsRecommendedSettingsPageVisible))]
    public static bool ShowRewardStatusPower
    {
        get => showRewardStatusPower;
        set => showRewardStatusPower = value;
    }

    [ConfigVisibleIf(nameof(IsRecommendedSettingsPageVisible))]
    [ConfigSlider(1, 30, 1, Format = "{0:0} s")]
    public static int RewardMessageSeconds
    {
        get => rewardMessageSeconds;
        set => rewardMessageSeconds = Math.Clamp(value, 1, 30);
    }

    [ConfigVisibleIf(nameof(IsRecommendedSettingsPageVisible))]
    [ConfigSlider(1, 30, 1, Format = "{0:0} s")]
    public static int StatusMessageSeconds
    {
        get => statusMessageSeconds;
        set => statusMessageSeconds = Math.Clamp(value, 1, 30);
    }

    [ConfigVisibleIf(nameof(IsRecommendedSettingsPageVisible))]
    [ConfigSlider(0, 10000, 250, Format = "{0:0} ms")]
    public static int RewardDisplayPauseMilliseconds
    {
        get => rewardDisplayPauseMilliseconds;
        set => rewardDisplayPauseMilliseconds = Math.Clamp(value, 0, 10000);
    }

    [ConfigSection("AdvancedDiagnostics")]
    [ConfigVisibleIf(nameof(IsDiagnosticsAnkiReviewAdvancedSettingsVisible))]
    [ConfigSlider(100, 2000, 100, Format = "{0:0} ms")]
    public static int PollIntervalMilliseconds
    {
        get => pollIntervalMilliseconds;
        set => pollIntervalMilliseconds = Math.Max(100, value);
    }

    [ConfigVisibleIf(nameof(IsDiagnosticsWindowFocusAdvancedSettingsVisible))]
    [ConfigTextInput(TextInputPreset.Anything)]
    public static string AnkiApplicationName
    {
        get => ankiApplicationName;
        set => ankiApplicationName = string.IsNullOrWhiteSpace(value) ? "Anki" : value.Trim();
    }

    [ConfigVisibleIf(nameof(IsDiagnosticsWindowFocusAdvancedSettingsVisible))]
    [ConfigTextInput(TextInputPreset.Anything)]
    public static string AnkiProcessName
    {
        get => ankiProcessName;
        set => ankiProcessName = string.IsNullOrWhiteSpace(value) ? "anki" : value.Trim();
    }

    [ConfigVisibleIf(nameof(IsDiagnosticsWindowFocusAdvancedSettingsVisible))]
    [ConfigTextInput(TextInputPreset.Anything)]
    public static string GameApplicationName
    {
        get => gameApplicationName;
        set => gameApplicationName = string.IsNullOrWhiteSpace(value) ? "Slay the Spire 2" : value.Trim();
    }

    [ConfigVisibleIf(nameof(IsDiagnosticsWindowFocusAdvancedSettingsVisible))]
    [ConfigTextInput(TextInputPreset.Anything)]
    public static string GameProcessName
    {
        get => gameProcessName;
        set => gameProcessName = string.IsNullOrWhiteSpace(value) ? "SlayTheSpire2" : value.Trim();
    }

    [ConfigIgnoreRestoreDefaults]
    [ConfigVisibleIf(nameof(IsDiagnosticsSettingsPageVisible))]
    [ConfigTextInput(TextInputPreset.Anything)]
    public static string MenuActionResult
    {
        get => menuActionResult;
        set => menuActionResult = CompactMenuActionResult(value);
    }

    [ConfigVisibleIf(nameof(IsDiagnosticsSettingsPageVisible))]
    [ConfigButton("OpenLogDirectoryButton")]
    public static void OpenLogDirectory()
    {
        string path = LogDirectoryPath();
        Directory.CreateDirectory(path);
        SetMenuActionResult(TryOpenPath(path)
            ? $"已打开日志目录：{path}"
            : $"打开日志目录失败，请手动打开：{path}",
            showPopup: true);
    }

    [ConfigVisibleIf(nameof(IsDiagnosticsSettingsPageVisible))]
    [ConfigButton("OpenConfigFileButton")]
    public static void OpenConfigFile()
    {
        string path = AnkiSpireLinkConfig.ConfigFilePath;
        EnsureConfigFileExists(path);
        SetMenuActionResult(TryOpenPath(path)
            ? $"已打开配置文件：{path}"
            : $"打开配置文件失败，请手动打开：{path}",
            showPopup: true);
    }

    [ConfigVisibleIf(nameof(IsDiagnosticsSettingsPageVisible))]
    [ConfigButton("ResetRecommendedSettingsButton")]
    public static void ResetRecommendedSettings()
    {
        ApplyRecommendedSettings();
        SyncRuntimeConfig();
        SetMenuActionResult("已重置为推荐设置。", showPopup: true);
    }

    [ConfigVisibleIf(nameof(IsDiagnosticsSettingsPageVisible))]
    [ConfigButton("RefreshSelfCheckStatusButton")]
    public static void RefreshSelfCheckStatus()
    {
        ShowMenuInformation("自检状态", AnkiSpireLinkDiagnostics.BuildCurrentSelfCheckStatus());
    }

    internal static void UpdateSelfCheckSnapshot()
    {
        if (activeConfig is null)
        {
            return;
        }

        MenuActionResult = AnkiSpireLinkDiagnostics.BuildCurrentSelfCheckStatus();
    }

    public static void Register()
    {
        try
        {
            AnkiSpireLinkUiConfig config = new();
            config.ApplyFromRuntimeConfig(AnkiSpireLinkConfig.Current);
            config.ConfigChanged += (_, _) => SyncRuntimeConfig();
            config.OnConfigReloaded += SyncRuntimeConfig;

            ModConfigRegistry.Register(AnkiSpireLinkSts2Main.ModId, config);
            config.ApplyFromRuntimeConfig(AnkiSpireLinkConfig.Current);
            config.SaveDebounced();
            activeConfig = config;
            SetMenuActionResult(AnkiSpireLinkDiagnostics.BuildCurrentSelfCheckStatus());
            AnkiSpireLinkSts2Main.Logger.Info("Registered BaseLib config panel for Anki Spire Link 2.");
        }
        catch (Exception exception)
        {
            AnkiSpireLinkSts2Main.Logger.Warn($"Failed to register BaseLib config panel: {exception.Message}");
        }
    }

    private void ApplyFromRuntimeConfig(AnkiSpireLinkConfig config)
    {
        Enabled = config.Enabled;
        TriggerMode = config.TriggerMode;
        rewardOnlyEase = config.RewardOnlyEase;
        RewardOnlyMode = config.RewardOnlyMode;
        RewardDeliveryTiming = config.RewardDeliveryTiming;
        UseCustomAnkiReviewRewards = config.UseCustomAnkiReviewRewards;
        customAnkiAgainReward = config.CustomAnkiRewardSettings(AnkiEase.Again);
        customAnkiHardReward = config.CustomAnkiRewardSettings(AnkiEase.Hard);
        customAnkiGoodReward = config.CustomAnkiRewardSettings(AnkiEase.Good);
        customAnkiEasyReward = config.CustomAnkiRewardSettings(AnkiEase.Easy);
        DeckName = config.DeckName;
        SwitchFocusToAnki = config.SwitchFocusToAnki;
        AnkiApplicationName = config.AnkiApplicationName;
        AnkiProcessName = config.AnkiProcessName;
        GameApplicationName = config.GameApplicationName;
        GameProcessName = config.GameProcessName;
        AnkiConnectStartupTimeoutSeconds = config.AnkiConnectStartupTimeoutSeconds;
        InitialCardWaitTimeoutSeconds = config.InitialCardWaitTimeoutSeconds;
        PollIntervalMilliseconds = config.PollIntervalMilliseconds;
        ShowRewardMessages = config.ShowRewardMessages;
        ShowStatusMessages = config.ShowStatusMessages;
        ShowRewardStatusPower = config.ShowRewardStatusPower;
        RewardMessageSeconds = config.RewardMessageSeconds;
        StatusMessageSeconds = config.StatusMessageSeconds;
        RewardDisplayPauseMilliseconds = config.RewardDisplayPauseMilliseconds;
        randomRelicChancePercent = config.RandomRelicChancePercent;
        AnkiReviewRelicChancePercent = config.AnkiReviewRelicChancePercent;
        AnkiAgainRelicChancePercent = config.AnkiAgainRelicChancePercent;
        AnkiHardRelicChancePercent = config.AnkiHardRelicChancePercent;
        AnkiGoodRelicChancePercent = config.AnkiGoodRelicChancePercent;
        AnkiEasyRelicChancePercent = config.AnkiEasyRelicChancePercent;
        RewardOnlyRelicChancePercent = config.RewardOnlyRelicChancePercent;
        RewardOnlyLightPracticeRelicChancePercent = config.RewardOnlyLightPracticeRelicChancePercent;
        RewardOnlyStableResourcesRelicChancePercent = config.RewardOnlyStableResourcesRelicChancePercent;
        RewardOnlyCardBurstRelicChancePercent = config.RewardOnlyCardBurstRelicChancePercent;
        RewardOnlyTreasureRushRelicChancePercent = config.RewardOnlyTreasureRushRelicChancePercent;
        RewardOnlyCustomRelicChancePercent = config.RewardOnlyCustomRelicChancePercent;
        customRewardMultiplier = Math.Clamp(config.CustomRewardMultiplier, 1, 5);
        CustomRewardBlock = config.CustomRewardBlock;
        CustomRewardMaxHp = config.CustomRewardMaxHp;
        CustomRewardEnergy = config.CustomRewardEnergy;
        CustomRewardDraw = config.CustomRewardDraw;
        CustomRewardTemporaryStrength = config.CustomRewardTemporaryStrength;
        CustomRewardTemporaryDexterity = config.CustomRewardTemporaryDexterity;
        CustomRewardHeal = config.CustomRewardHeal;
        CustomRewardGold = config.CustomRewardGold;
        RelicRewardMode = config.RelicRewardMode;
        CommonRelicWeight = config.CommonRelicWeight;
        UncommonRelicWeight = config.UncommonRelicWeight;
        RareRelicWeight = config.RareRelicWeight;
        ForcedRelicIds = config.ForcedRelicIds;
        AllowedRelicIds = config.AllowedRelicIds;
        BlockedRelicIds = config.BlockedRelicIds;
        MaxAnkiReviewsPerCombat = config.MaxAnkiReviewsPerCombat;
        LimitAnkiToOncePerTurn = config.LimitAnkiToOncePerTurn;
    }

    private static bool IsRecommendedSettingsPageVisible() =>
        SettingsPage == AnkiSpireLinkSettingsPage.Recommended;

    private static bool IsRewardsSettingsPageVisible() =>
        SettingsPage == AnkiSpireLinkSettingsPage.Rewards;

    private static bool IsRelicsSettingsPageVisible() =>
        SettingsPage == AnkiSpireLinkSettingsPage.Relics;

    private static bool IsDiagnosticsSettingsPageVisible() =>
        SettingsPage == AnkiSpireLinkSettingsPage.Diagnostics;

    private static bool IsAnkiReviewModeVisible() =>
        TriggerMode == AnkiTriggerMode.AnkiReview;

    private static bool IsRewardOnlyModeVisible() =>
        TriggerMode == AnkiTriggerMode.RewardOnly;

    private static bool IsRecommendedAnkiReviewSettingsVisible() =>
        IsRecommendedSettingsPageVisible() && IsAnkiReviewModeVisible();

    private static bool IsRecommendedRewardOnlySettingsVisible() =>
        IsRecommendedSettingsPageVisible() && IsRewardOnlyModeVisible();

    private static bool IsRecommendedOrRewardsRewardOnlySettingsVisible() =>
        (IsRecommendedSettingsPageVisible() || IsRewardsSettingsPageVisible()) && IsRewardOnlyModeVisible();

    private static bool IsRecommendedAnkiReviewOrDiagnosticsSettingsVisible() =>
        IsRecommendedAnkiReviewSettingsVisible() || IsDiagnosticsSettingsPageVisible();

    private static bool IsRewardsAnkiReviewSettingsVisible() =>
        IsRewardsSettingsPageVisible() && IsAnkiReviewModeVisible();

    private static bool IsRewardsRewardOnlySettingsVisible() =>
        IsRewardsSettingsPageVisible() && IsRewardOnlyModeVisible();

    private static bool IsRewardsAnkiAgainSettingsVisible() =>
        IsRewardsAnkiReviewSettingsVisible() && AnkiRewardEditEase == AnkiEase.Again;

    private static bool IsRewardsAnkiHardSettingsVisible() =>
        IsRewardsAnkiReviewSettingsVisible() && AnkiRewardEditEase == AnkiEase.Hard;

    private static bool IsRewardsAnkiGoodSettingsVisible() =>
        IsRewardsAnkiReviewSettingsVisible() && AnkiRewardEditEase == AnkiEase.Good;

    private static bool IsRewardsAnkiEasySettingsVisible() =>
        IsRewardsAnkiReviewSettingsVisible() && AnkiRewardEditEase == AnkiEase.Easy;

    private static bool IsRewardsCustomAnkiAgainSettingsVisible() =>
        IsRewardsAnkiAgainSettingsVisible() && UseCustomAnkiReviewRewards;

    private static bool IsRewardsCustomAnkiHardSettingsVisible() =>
        IsRewardsAnkiHardSettingsVisible() && UseCustomAnkiReviewRewards;

    private static bool IsRewardsCustomAnkiGoodSettingsVisible() =>
        IsRewardsAnkiGoodSettingsVisible() && UseCustomAnkiReviewRewards;

    private static bool IsRewardsCustomAnkiEasySettingsVisible() =>
        IsRewardsAnkiEasySettingsVisible() && UseCustomAnkiReviewRewards;

    private static bool IsRewardsCustomRewardOnlySettingsVisible() =>
        IsRewardsRewardOnlySettingsVisible()
            && RewardOnlyMode == AnkiSpireLinkSts2.Core.Rewards.RewardOnlyMode.Custom;

    private static bool IsDiagnosticsAnkiReviewAdvancedSettingsVisible() =>
        IsDiagnosticsSettingsPageVisible() && ShowAdvancedSettings && IsAnkiReviewModeVisible();

    private static bool IsDiagnosticsWindowFocusAdvancedSettingsVisible() =>
        IsDiagnosticsSettingsPageVisible() && ShowAdvancedSettings;

    private static bool IsLegacyRewardOnlyRelicChanceVisible()
    {
        return false;
    }

    private static bool IsLegacyAnkiReviewRelicChanceVisible()
    {
        return false;
    }

    private static bool IsWeightedRelicModeVisible() =>
        RelicRewardMode == AnkiSpireLinkSts2.Core.Rewards.RelicRewardMode.WeightedRandom;

    private static bool IsRelicIdFilterVisible() =>
        RelicRewardMode != AnkiSpireLinkSts2.Core.Rewards.RelicRewardMode.Disabled;

    private static bool IsRelicsWeightedRelicModeAdvancedVisible() =>
        IsRelicsSettingsPageVisible() && ShowAdvancedSettings && IsWeightedRelicModeVisible();

    private static bool IsRelicsRelicIdFilterAdvancedVisible() =>
        IsRelicsSettingsPageVisible() && ShowAdvancedSettings && IsRelicIdFilterVisible();

    private static void SyncRuntimeConfig()
    {
        AnkiSpireLinkConfig.UpdateFromUi(
            Enabled,
            TriggerMode,
            rewardOnlyEase,
            RewardOnlyMode,
            RewardDeliveryTiming,
            UseCustomAnkiReviewRewards,
            customAnkiAgainReward,
            customAnkiHardReward,
            customAnkiGoodReward,
            customAnkiEasyReward,
            DeckName,
            SwitchFocusToAnki,
            AnkiConnectStartupTimeoutSeconds,
            InitialCardWaitTimeoutSeconds,
            PollIntervalMilliseconds,
            AnkiApplicationName,
            AnkiProcessName,
            GameApplicationName,
            GameProcessName,
            ShowRewardMessages,
            ShowStatusMessages,
            ShowRewardStatusPower,
            RewardMessageSeconds,
            StatusMessageSeconds,
            RewardDisplayPauseMilliseconds,
            randomRelicChancePercent,
            AnkiReviewRelicChancePercent,
            AnkiAgainRelicChancePercent,
            AnkiHardRelicChancePercent,
            AnkiGoodRelicChancePercent,
            AnkiEasyRelicChancePercent,
            RewardOnlyRelicChancePercent,
            RewardOnlyLightPracticeRelicChancePercent,
            RewardOnlyStableResourcesRelicChancePercent,
            RewardOnlyCardBurstRelicChancePercent,
            RewardOnlyTreasureRushRelicChancePercent,
            RewardOnlyCustomRelicChancePercent,
            customRewardMultiplier,
            CustomRewardBlock,
            CustomRewardMaxHp,
            CustomRewardEnergy,
            CustomRewardDraw,
            CustomRewardTemporaryStrength,
            CustomRewardTemporaryDexterity,
            CustomRewardHeal,
            CustomRewardGold,
            RelicRewardMode,
            CommonRelicWeight,
            UncommonRelicWeight,
            RareRelicWeight,
            ForcedRelicIds,
            AllowedRelicIds,
            BlockedRelicIds,
            MaxAnkiReviewsPerCombat,
            LimitAnkiToOncePerTurn);
    }

    private static void ApplyRecommendedSettings()
    {
        SettingsPage = AnkiSpireLinkSettingsPage.Recommended;
        ShowAdvancedSettings = false;
        RewardPresetToApply = RewardPresetProfile.Balanced;
        Enabled = true;
        TriggerMode = AnkiTriggerMode.AnkiReview;
        rewardOnlyEase = AnkiEase.Good;
        RewardOnlyMode = AnkiSpireLinkSts2.Core.Rewards.RewardOnlyMode.LightPractice;
        RewardDeliveryTiming = AnkiSpireLinkSts2.Mod.Sts2.RewardDeliveryTiming.Immediate;
        UseCustomAnkiReviewRewards = false;
        ankiRewardEditEase = AnkiEase.Good;
        customAnkiAgainReward = RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Again);
        customAnkiHardReward = RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Hard);
        customAnkiGoodReward = RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Good);
        customAnkiEasyReward = RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Easy);
        SwitchFocusToAnki = true;
        DeckName = "";
        AnkiApplicationName = "Anki";
        AnkiProcessName = "anki";
        GameApplicationName = "Slay the Spire 2";
        GameProcessName = "SlayTheSpire2";
        AnkiConnectStartupTimeoutSeconds = 60;
        InitialCardWaitTimeoutSeconds = 0;
        PollIntervalMilliseconds = 500;
        ShowRewardMessages = true;
        ShowStatusMessages = true;
        ShowRewardStatusPower = true;
        RewardMessageSeconds = 6;
        StatusMessageSeconds = 3;
        RewardDisplayPauseMilliseconds = 1800;
        randomRelicChancePercent = 8;
        AnkiReviewRelicChancePercent = 8;
        AnkiAgainRelicChancePercent = 8;
        AnkiHardRelicChancePercent = 8;
        AnkiGoodRelicChancePercent = 8;
        AnkiEasyRelicChancePercent = 8;
        RewardOnlyRelicChancePercent = 8;
        RewardOnlyLightPracticeRelicChancePercent = 8;
        RewardOnlyStableResourcesRelicChancePercent = 8;
        RewardOnlyCardBurstRelicChancePercent = 8;
        RewardOnlyTreasureRushRelicChancePercent = 8;
        RewardOnlyCustomRelicChancePercent = 8;
        customRewardMultiplier = 1;
        CustomRewardBlock = 3;
        CustomRewardMaxHp = 0;
        CustomRewardEnergy = 0;
        CustomRewardDraw = 1;
        CustomRewardTemporaryStrength = 0;
        CustomRewardTemporaryDexterity = 0;
        CustomRewardHeal = 0;
        CustomRewardGold = 0;
        RelicRewardMode = AnkiSpireLinkSts2.Core.Rewards.RelicRewardMode.WeightedRandom;
        CommonRelicWeight = 70;
        UncommonRelicWeight = 25;
        RareRelicWeight = 5;
        ForcedRelicIds = "";
        AllowedRelicIds = "";
        BlockedRelicIds = "";
        MaxAnkiReviewsPerCombat = 0;
        LimitAnkiToOncePerTurn = false;
    }

    private static void ApplyRewardPreset(RewardProfilePreset preset)
    {
        UseCustomAnkiReviewRewards = preset.UseCustomAnkiReviewRewards;
        customAnkiAgainReward = preset.AnkiAgainReward.Normalize();
        customAnkiHardReward = preset.AnkiHardReward.Normalize();
        customAnkiGoodReward = preset.AnkiGoodReward.Normalize();
        customAnkiEasyReward = preset.AnkiEasyReward.Normalize();
        RewardOnlyMode = preset.RewardOnlyMode;
        SetRewardOnlyCustomSettings(preset.RewardOnlyCustomReward);
        RewardDeliveryTiming = preset.QueueGoldAndRelicsUntilPostCombat
            ? RewardDeliveryTiming.PostCombat
            : RewardDeliveryTiming.Immediate;
        AnkiReviewRelicChancePercent = preset.AnkiReviewRelicChancePercent;
        AnkiAgainRelicChancePercent = preset.AnkiReviewRelicChancePercent;
        AnkiHardRelicChancePercent = preset.AnkiReviewRelicChancePercent;
        AnkiGoodRelicChancePercent = preset.AnkiReviewRelicChancePercent;
        AnkiEasyRelicChancePercent = preset.AnkiReviewRelicChancePercent;
        RewardOnlyLightPracticeRelicChancePercent = preset.RewardOnlyLightPracticeRelicChancePercent;
        RewardOnlyStableResourcesRelicChancePercent = preset.RewardOnlyStableResourcesRelicChancePercent;
        RewardOnlyCardBurstRelicChancePercent = preset.RewardOnlyCardBurstRelicChancePercent;
        RewardOnlyTreasureRushRelicChancePercent = preset.RewardOnlyTreasureRushRelicChancePercent;
        RewardOnlyCustomRelicChancePercent = preset.RewardOnlyCustomRelicChancePercent;
        RelicRewardMode = preset.RelicRewardMode;
        CommonRelicWeight = preset.CommonRelicWeight;
        UncommonRelicWeight = preset.UncommonRelicWeight;
        RareRelicWeight = preset.RareRelicWeight;
    }

    private static string FriendlyTriggerMode(AnkiTriggerMode mode) =>
        mode switch
        {
            AnkiTriggerMode.RewardOnly => "仅奖励",
            _ => "Anki 答题"
        };

    private static string BuildCurrentSettingsSummary()
    {
        string deck = TriggerMode is AnkiTriggerMode.RewardOnly
            ? "不使用 Anki"
            : string.IsNullOrWhiteSpace(DeckName)
                ? "使用 Anki 当前牌组"
                : DeckName.Trim();
        string combatLimit = MaxAnkiReviewsPerCombat <= 0
            ? "不限"
            : $"{MaxAnkiReviewsPerCombat} 次";
        string activeRelicChance = TriggerMode is AnkiTriggerMode.RewardOnly
            ? $"{RewardOnlyRelicChanceFor(RewardOnlyMode)}%"
            : AnkiRelicChanceSummary();
        string rewardSummary = TriggerMode is AnkiTriggerMode.RewardOnly
            ? $"仅奖励：{FriendlyRewardOnlyMode(RewardOnlyMode)}，{RewardOnlyPolicy.FixedRewardFor(RewardOnlyMode, CurrentCustomRewardSettings()).FallbackMessage}"
            : $"Good：{AnkiRewardSummary(AnkiEase.Good)} | Easy：{AnkiRewardSummary(AnkiEase.Easy)}";

        return string.Join(
            " | ",
            $"当前模式：{FriendlyTriggerMode(TriggerMode)}",
            $"牌组：{deck}",
            $"每场：{combatLimit}",
            $"每回合：{(LimitAnkiToOncePerTurn ? "最多 1 次" : "不限制")}",
            rewardSummary,
            $"遗物概率：{activeRelicChance}");
    }

    private static int RewardOnlyRelicChanceFor(RewardOnlyMode mode) =>
        mode switch
        {
            RewardOnlyMode.StableResources => RewardOnlyStableResourcesRelicChancePercent,
            RewardOnlyMode.CardBurst => RewardOnlyCardBurstRelicChancePercent,
            RewardOnlyMode.TreasureRush => RewardOnlyTreasureRushRelicChancePercent,
            RewardOnlyMode.Custom => RewardOnlyCustomRelicChancePercent,
            _ => RewardOnlyLightPracticeRelicChancePercent
        };

    private static string AnkiConnectTroubleshootingMessage(string status) =>
        string.Join(
            "\n",
            $"AnkiConnect：{status}。",
            "可能原因：1. Anki 没打开；2. AnkiConnect 插件没安装；3. 本地端口 8765 没响应；4. 防火墙或安全软件拦截了本地连接。",
            "下一步：打开 Anki，确认插件列表里有 AnkiConnect，然后再点“测试 AnkiConnect”。");

    private static string FormatAnkiDeckList(IReadOnlyList<string> deckNames)
    {
        List<string> lines = new()
        {
            $"共读取到 {deckNames.Count} 个 Anki 牌组。",
            "把下面任意一行完整复制到“固定牌组名称”。如果你经常换牌组，就让“固定牌组名称”保持留空。",
            ""
        };

        foreach (string deckName in deckNames.Take(MaxDeckNamesToDisplay))
        {
            lines.Add(deckName);
        }

        if (deckNames.Count > MaxDeckNamesToDisplay)
        {
            lines.Add("");
            lines.Add($"还有 {deckNames.Count - MaxDeckNamesToDisplay} 个牌组未显示；请在 Anki 里缩小或重命名后再刷新。");
        }

        return string.Join("\n", lines);
    }

    private static string FriendlyRewardOnlyMode(RewardOnlyMode mode) =>
        RewardOnlyPolicy.DisplayName(mode);

    private static RewardOnlyCustomSettings CurrentCustomRewardSettings() =>
        new(
            customRewardMultiplier,
            CustomRewardBlock,
            CustomRewardMaxHp,
            CustomRewardEnergy,
            CustomRewardDraw,
            CustomRewardTemporaryStrength,
            CustomRewardTemporaryDexterity,
            CustomRewardHeal,
            CustomRewardGold);

    private static void SetRewardOnlyCustomSettings(RewardOnlyCustomSettings settings)
    {
        RewardOnlyCustomSettings normalized = settings.Normalize();
        customRewardMultiplier = normalized.Multiplier;
        CustomRewardBlock = normalized.Block;
        CustomRewardMaxHp = normalized.MaxHp;
        CustomRewardEnergy = normalized.Energy;
        CustomRewardDraw = normalized.Draw;
        CustomRewardTemporaryStrength = normalized.TemporaryStrength;
        CustomRewardTemporaryDexterity = normalized.TemporaryDexterity;
        CustomRewardHeal = normalized.Heal;
        CustomRewardGold = normalized.Gold;
    }

    private static RewardOnlyCustomSettings CustomAnkiRewardSettingsFor(AnkiEase ease) =>
        ease switch
        {
            AnkiEase.Easy => customAnkiEasyReward.Normalize(),
            AnkiEase.Good => customAnkiGoodReward.Normalize(),
            AnkiEase.Hard => customAnkiHardReward.Normalize(),
            _ => customAnkiAgainReward.Normalize()
        };

    private static int ExtraResolutionsFromMultiplier(int multiplier) =>
        Math.Clamp(multiplier, 1, 5) - 1;

    private static int MultiplierFromExtraResolutions(int extraResolutions) =>
        Math.Clamp(extraResolutions, 0, 4) + 1;

    private static void UpdateCustomAnkiReward(
        AnkiEase ease,
        Func<RewardOnlyCustomSettings, RewardOnlyCustomSettings> update)
    {
        SetCustomAnkiRewardSettings(ease, update(CustomAnkiRewardSettingsFor(ease)));
    }

    private static void SetCustomAnkiRewardSettings(AnkiEase ease, RewardOnlyCustomSettings settings)
    {
        RewardOnlyCustomSettings normalized = settings.Normalize();
        switch (ease)
        {
            case AnkiEase.Easy:
                customAnkiEasyReward = normalized;
                break;
            case AnkiEase.Good:
                customAnkiGoodReward = normalized;
                break;
            case AnkiEase.Hard:
                customAnkiHardReward = normalized;
                break;
            default:
                customAnkiAgainReward = normalized;
                break;
        }
    }

    private static string CustomAnkiRewardSummary() =>
        $"Again {customAnkiAgainReward.CompactSummary()} / Hard {customAnkiHardReward.CompactSummary()} / Good {customAnkiGoodReward.CompactSummary()} / Easy {customAnkiEasyReward.CompactSummary()}";

    private static string AnkiRelicChanceSummary() =>
        $"Again {AnkiAgainRelicChancePercent}% / Hard {AnkiHardRelicChancePercent}% / Good {AnkiGoodRelicChancePercent}% / Easy {AnkiEasyRelicChancePercent}%";

    private static string BuildActiveAnkiRewardEditorSummary() =>
        $"当前正在编辑：{FriendlyEase(AnkiRewardEditEase)}；固定奖励：{AnkiRewardSummary(AnkiRewardEditEase)}；遗物概率：{CurrentAnkiRelicChancePercentFor(AnkiRewardEditEase)}%；四档独立保存。";

    private static string FriendlyEase(AnkiEase ease) =>
        ease switch
        {
            AnkiEase.Easy => "Easy",
            AnkiEase.Good => "Good",
            AnkiEase.Hard => "Hard",
            _ => "Again"
        };

    private static int CurrentAnkiRelicChancePercentFor(AnkiEase ease) =>
        ease switch
        {
            AnkiEase.Easy => AnkiEasyRelicChancePercent,
            AnkiEase.Good => AnkiGoodRelicChancePercent,
            AnkiEase.Hard => AnkiHardRelicChancePercent,
            _ => AnkiAgainRelicChancePercent
        };

    private static string AnkiRewardSummary(AnkiEase ease)
    {
        ReviewReward reward = UseCustomAnkiReviewRewards
            ? RewardPolicy.RewardFor(ease, CustomAnkiRewardSettingsFor(ease))
            : RewardPolicy.RewardFor(ease);

        return new RewardOnlyCustomSettings(
            reward.Multiplier,
            reward.Block,
            reward.MaxHp,
            reward.Energy,
            reward.Draw,
            reward.TemporaryStrength,
            reward.TemporaryDexterity,
            reward.Heal,
            reward.Gold).Summary();
    }

    private static string FriendlyRewardDeliveryTiming(RewardDeliveryTiming timing) =>
        timing is RewardDeliveryTiming.PostCombat ? "战斗结束奖励界面" : "战斗中立即获得";

    private static string FriendlyRelicRewardMode(RelicRewardMode mode) =>
        mode switch
        {
            RelicRewardMode.Disabled => "关闭",
            RelicRewardMode.AlwaysCommon => "强制普通",
            RelicRewardMode.AlwaysUncommon => "强制罕见",
            RelicRewardMode.AlwaysRare => "强制稀有",
            _ => "按权重随机"
        };

    private static string FriendlyRelicIdRules()
    {
        string forced = string.IsNullOrWhiteSpace(ForcedRelicIds) ? "未设置" : ForcedRelicIds;
        string allowed = string.IsNullOrWhiteSpace(AllowedRelicIds) ? "未设置" : AllowedRelicIds;
        string blocked = string.IsNullOrWhiteSpace(BlockedRelicIds) ? "未设置" : BlockedRelicIds;
        return $"遗物 ID 规则：强制={forced}；允许={allowed}；屏蔽={blocked}";
    }

    private static string LogDirectoryPath()
    {
        if (OperatingSystem.IsMacOS())
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Library",
                "Application Support",
                "SlayTheSpire2",
                "logs");
        }

        if (OperatingSystem.IsWindows())
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "SlayTheSpire2", "logs");
        }

        return Path.Combine(AppContext.BaseDirectory, "logs");
    }

    private static bool TryOpenPath(string path)
    {
        try
        {
            if (OperatingSystem.IsMacOS())
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "/usr/bin/open",
                    UseShellExecute = false,
                    ArgumentList = { path }
                });
                return true;
            }

            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
            return true;
        }
        catch (Exception exception)
        {
            AnkiSpireLinkSts2Main.Logger.Warn($"Failed to open {path}: {exception.Message}");
            return false;
        }
    }

    private static void EnsureConfigFileExists(string path)
    {
        if (File.Exists(path))
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            SyncRuntimeConfig();
        }
        catch (Exception exception)
        {
            AnkiSpireLinkSts2Main.Logger.Warn($"Failed to ensure config file exists at {path}: {exception.Message}");
        }
    }

    private static void ShowMenuInformation(string title, string message)
    {
        string formattedMessage = $"{title}：\n{message}";
        try
        {
            string path = WriteMenuHelpFile(title, formattedMessage);
            bool opened = TryOpenPath(path);
            string result = opened
                ? $"{formattedMessage}\n\n说明文件已生成并尝试打开：{path}"
                : $"{formattedMessage}\n\n说明文件已生成，但自动打开失败。请手动打开：{path}";
            SetMenuActionResult(result, showPopup: true);
        }
        catch (Exception exception)
        {
            AnkiSpireLinkSts2Main.Logger.Warn($"Failed to write menu help file: {exception.Message}");
            SetMenuActionResult(formattedMessage, showPopup: true);
        }
    }

    private static string WriteMenuHelpFile(string title, string message)
    {
        string directory = Path.Combine(
            Path.GetDirectoryName(AnkiSpireLinkConfig.ConfigFilePath)!,
            "AnkiSpireLinkSts2-说明");
        Directory.CreateDirectory(directory);
        string fileName = $"{SafeFileName(title)}.txt";
        string path = Path.Combine(directory, fileName);
        string document = string.Join(
            Environment.NewLine,
            "Anki 杀戮尖塔 2 联动",
            $"生成时间：{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}",
            "",
            message.Replace("\n", Environment.NewLine),
            "",
            "提示：如果游戏里点击按钮后没有弹窗，请到这个 txt 文件查看说明；Windows 上这是更稳定的显示方式。");
        File.WriteAllText(path, document, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        return path;
    }

    private static string SafeFileName(string value)
    {
        string trimmed = string.IsNullOrWhiteSpace(value) ? "说明" : value.Trim();
        foreach (char invalid in Path.GetInvalidFileNameChars())
        {
            trimmed = trimmed.Replace(invalid, '_');
        }

        return trimmed.Length == 0 ? "说明" : trimmed;
    }

    private static string CompactMenuActionResult(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return "";
        }

        string[] compactLines = message
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(CollapseInlineWhitespace)
            .Where(line => line.Length > 0)
            .ToArray();
        string compact = string.Join(" | ", compactLines);
        return compact.Length <= MaxMenuActionResultLength
            ? compact
            : compact[..(MaxMenuActionResultLength - 3)] + "...";
    }

    private static string CollapseInlineWhitespace(string value)
    {
        StringBuilder builder = new(value.Length);
        bool pendingSpace = false;
        foreach (char character in value)
        {
            if (char.IsWhiteSpace(character))
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (char.IsControl(character))
            {
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(character);
        }

        return builder.ToString().Trim();
    }

    private static void SetMenuActionResult(string message, bool showPopup = false)
    {
        MenuActionResult = message;
        AnkiSpireLinkSts2Main.Logger.Info(message);
        if (showPopup)
        {
            ShowMenuPopup(message);
        }

        activeConfig?.SaveDebounced();
    }

    private static void ShowMenuPopup(string message)
    {
        try
        {
            NGenericPopup? popup = NGenericPopup.Create();
            if (popup is null)
            {
                AnkiSpireLinkSts2Main.Logger.Warn("Menu feedback NGenericPopup was not created.");
                return;
            }

            if (NModalContainer.Instance is null)
            {
                AnkiSpireLinkSts2Main.Logger.Warn("Menu feedback popup skipped because NModalContainer is not ready.");
                return;
            }

            LocString title = new("settings_ui", "ANKISPIRELINKSTS2.menu_popup.title");
            LocString body = new("settings_ui", "ANKISPIRELINKSTS2.menu_popup.body");
            body.Add("body", message);
            _ = popup.WaitForConfirmation(
                body,
                title,
                noButton: null,
                yesButton: new LocString("main_menu_ui", "GENERIC_POPUP.ok"));
            NModalContainer.Instance.Add(popup, showBackstop: true);
        }
        catch (Exception exception)
        {
            AnkiSpireLinkSts2Main.Logger.Warn($"Failed to show menu feedback popup: {exception.Message}");
        }
    }

    internal static AnkiSpireLinkUiConfig? ActiveConfig => activeConfig;
}
