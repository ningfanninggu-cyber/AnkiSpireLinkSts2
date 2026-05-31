using System.Reflection;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using AnkiSpireLinkSts2.Core.Rewards;

namespace AnkiSpireLinkSts2.Mod.Sts2;

public enum AnkiTriggerMode
{
    AnkiReview,
    RewardOnly
}

public enum RewardDeliveryTiming
{
    Immediate,
    PostCombat
}

internal sealed record AnkiSpireLinkConfig
{
    private const string ConfigFileName = "AnkiSpireLinkSts2.config";
    private const int CurrentConfigSchemaVersion = 4;

    private static readonly HashSet<string> LegacyConfigPropertyNames = new(StringComparer.Ordinal)
    {
        nameof(RewardOnlyEase),
        nameof(RandomRelicChancePercent),
        nameof(RelicChanceMultiplierPercent),
        nameof(RewardOnlyRelicChancePercent),
        "CardEffectMode"
    };

    public static AnkiSpireLinkConfig Current { get; private set; } = new();

    public static string ConfigFilePath => ConfigPath();

    public int ConfigSchemaVersion { get; init; } = CurrentConfigSchemaVersion;

    public bool Enabled { get; init; } = true;

    public AnkiTriggerMode TriggerMode { get; init; } = AnkiTriggerMode.AnkiReview;

    public AnkiEase RewardOnlyEase { get; init; } = AnkiEase.Good;

    public RewardOnlyMode RewardOnlyMode { get; init; } = RewardOnlyMode.LightPractice;

    public RewardDeliveryTiming RewardDeliveryTiming { get; init; } = RewardDeliveryTiming.Immediate;

    public bool UseCustomAnkiReviewRewards { get; init; } = false;

    public RewardOnlyCustomSettings CustomAnkiAgainReward { get; init; } =
        RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Again);

    public RewardOnlyCustomSettings CustomAnkiHardReward { get; init; } =
        RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Hard);

    public RewardOnlyCustomSettings CustomAnkiGoodReward { get; init; } =
        RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Good);

    public RewardOnlyCustomSettings CustomAnkiEasyReward { get; init; } =
        RewardPolicy.DefaultCustomSettingsFor(AnkiEase.Easy);

    public string DeckName { get; init; } = "";

    public bool SwitchFocusToAnki { get; init; } = true;

    public string AnkiApplicationName { get; init; } = "Anki";

    public string AnkiProcessName { get; init; } = "anki";

    public string GameApplicationName { get; init; } = "Slay the Spire 2";

    public string GameProcessName { get; init; } = "SlayTheSpire2";

    public int PollIntervalMilliseconds { get; init; } = 500;

    public int AnkiConnectStartupTimeoutSeconds { get; init; } = 60;

    public int InitialCardWaitTimeoutSeconds { get; init; } = 0;

    public bool ShowRewardMessages { get; init; } = true;

    public bool ShowStatusMessages { get; init; } = true;

    public bool ShowRewardStatusPower { get; init; } = true;

    public int RewardMessageSeconds { get; init; } = 6;

    public int StatusMessageSeconds { get; init; } = 3;

    public int RewardDisplayPauseMilliseconds { get; init; } = 1800;

    public int RandomRelicChancePercent { get; init; } = -1;

    public int? RelicChanceMultiplierPercent { get; init; }

    public int AnkiReviewRelicChancePercent { get; init; } = -1;

    public int AnkiAgainRelicChancePercent { get; init; } = -1;

    public int AnkiHardRelicChancePercent { get; init; } = -1;

    public int AnkiGoodRelicChancePercent { get; init; } = -1;

    public int AnkiEasyRelicChancePercent { get; init; } = -1;

    public int RewardOnlyRelicChancePercent { get; init; } = 8;

    public int RewardOnlyLightPracticeRelicChancePercent { get; init; } = -1;

    public int RewardOnlyStableResourcesRelicChancePercent { get; init; } = -1;

    public int RewardOnlyCardBurstRelicChancePercent { get; init; } = -1;

    public int RewardOnlyTreasureRushRelicChancePercent { get; init; } = -1;

    public int RewardOnlyCustomRelicChancePercent { get; init; } = -1;

    public int CustomRewardMultiplier { get; init; } = 1;

    public int CustomRewardBlock { get; init; } = 3;

    public int CustomRewardMaxHp { get; init; }

    public int CustomRewardEnergy { get; init; }

    public int CustomRewardDraw { get; init; } = 1;

    public int CustomRewardTemporaryStrength { get; init; }

    public int CustomRewardTemporaryDexterity { get; init; }

    public int CustomRewardHeal { get; init; }

    public int CustomRewardGold { get; init; }

    public RelicRewardMode RelicRewardMode { get; init; } = RelicRewardMode.WeightedRandom;

    public int CommonRelicWeight { get; init; } = 70;

    public int UncommonRelicWeight { get; init; } = 25;

    public int RareRelicWeight { get; init; } = 5;

    public string ForcedRelicIds { get; init; } = "";

    public string AllowedRelicIds { get; init; } = "";

    public string BlockedRelicIds { get; init; } = "";

    public int MaxAnkiReviewsPerCombat { get; init; } = 0;

    public bool LimitAnkiToOncePerTurn { get; init; } = false;

    public static void Initialize()
    {
        Current = Load();
        AnkiSpireLinkSts2Main.Logger.Info($"Config loaded. ConfigSchemaVersion={Current.ConfigSchemaVersion}, Enabled={Current.Enabled}, TriggerMode={Current.TriggerMode}, RewardOnlyMode={Current.RewardOnlyMode}, RewardDeliveryTiming={Current.RewardDeliveryTiming}, UseCustomAnkiReviewRewards={Current.UseCustomAnkiReviewRewards}, CustomAnkiRewards={Current.CustomAnkiRewardSummary()}, AnkiRelicChances={Current.AnkiRelicChanceSummary()}, DeckName='{Current.DeckName}', AnkiConnectStartupTimeoutSeconds={Current.AnkiConnectStartupTimeoutSeconds}, InitialCardWaitTimeoutSeconds={Current.InitialCardWaitTimeoutSeconds}, PollIntervalMilliseconds={Current.PollIntervalMilliseconds}, ShowRewardMessages={Current.ShowRewardMessages}, ShowStatusMessages={Current.ShowStatusMessages}, ShowRewardStatusPower={Current.ShowRewardStatusPower}, RewardMessageSeconds={Current.RewardMessageSeconds}, StatusMessageSeconds={Current.StatusMessageSeconds}, RewardDisplayPauseMilliseconds={Current.RewardDisplayPauseMilliseconds}, AnkiReviewRelicChancePercent={Current.AnkiReviewRelicChancePercent}, RewardOnlyLightPracticeRelicChancePercent={Current.RewardOnlyLightPracticeRelicChancePercent}, RewardOnlyStableResourcesRelicChancePercent={Current.RewardOnlyStableResourcesRelicChancePercent}, RewardOnlyCardBurstRelicChancePercent={Current.RewardOnlyCardBurstRelicChancePercent}, RewardOnlyTreasureRushRelicChancePercent={Current.RewardOnlyTreasureRushRelicChancePercent}, RewardOnlyCustomRelicChancePercent={Current.RewardOnlyCustomRelicChancePercent}, CustomReward={Current.CustomRewardOnlySettings().CompactSummary()}, RelicRewardMode={Current.RelicRewardMode}, CommonRelicWeight={Current.CommonRelicWeight}, UncommonRelicWeight={Current.UncommonRelicWeight}, RareRelicWeight={Current.RareRelicWeight}, ForcedRelicIds='{Current.ForcedRelicIds}', AllowedRelicIds='{Current.AllowedRelicIds}', BlockedRelicIds='{Current.BlockedRelicIds}', MaxAnkiReviewsPerCombat={Current.MaxAnkiReviewsPerCombat}, LimitAnkiToOncePerTurn={Current.LimitAnkiToOncePerTurn}.");
    }

    public static void UpdateFromUi(
        bool enabled,
        AnkiTriggerMode triggerMode,
        AnkiEase rewardOnlyEase,
        RewardOnlyMode rewardOnlyMode,
        RewardDeliveryTiming rewardDeliveryTiming,
        bool useCustomAnkiReviewRewards,
        RewardOnlyCustomSettings customAnkiAgainReward,
        RewardOnlyCustomSettings customAnkiHardReward,
        RewardOnlyCustomSettings customAnkiGoodReward,
        RewardOnlyCustomSettings customAnkiEasyReward,
        string? deckName,
        bool switchFocusToAnki,
        int ankiConnectStartupTimeoutSeconds,
        int initialCardWaitTimeoutSeconds,
        int pollIntervalMilliseconds,
        string? ankiApplicationName,
        string? ankiProcessName,
        string? gameApplicationName,
        string? gameProcessName,
        bool showRewardMessages,
        bool showStatusMessages,
        bool showRewardStatusPower,
        int rewardMessageSeconds,
        int statusMessageSeconds,
        int rewardDisplayPauseMilliseconds,
        int randomRelicChancePercent,
        int ankiReviewRelicChancePercent,
        int ankiAgainRelicChancePercent,
        int ankiHardRelicChancePercent,
        int ankiGoodRelicChancePercent,
        int ankiEasyRelicChancePercent,
        int rewardOnlyRelicChancePercent,
        int rewardOnlyLightPracticeRelicChancePercent,
        int rewardOnlyStableResourcesRelicChancePercent,
        int rewardOnlyCardBurstRelicChancePercent,
        int rewardOnlyTreasureRushRelicChancePercent,
        int rewardOnlyCustomRelicChancePercent,
        int customRewardMultiplier,
        int customRewardBlock,
        int customRewardMaxHp,
        int customRewardEnergy,
        int customRewardDraw,
        int customRewardTemporaryStrength,
        int customRewardTemporaryDexterity,
        int customRewardHeal,
        int customRewardGold,
        RelicRewardMode relicRewardMode,
        int commonRelicWeight,
        int uncommonRelicWeight,
        int rareRelicWeight,
        string? forcedRelicIds,
        string? allowedRelicIds,
        string? blockedRelicIds,
        int maxAnkiReviewsPerCombat,
        bool limitAnkiToOncePerTurn)
    {
        Current = Normalize(Current with
        {
            Enabled = enabled,
            TriggerMode = triggerMode,
            RewardOnlyEase = rewardOnlyEase,
            RewardOnlyMode = rewardOnlyMode,
            RewardDeliveryTiming = rewardDeliveryTiming,
            UseCustomAnkiReviewRewards = useCustomAnkiReviewRewards,
            CustomAnkiAgainReward = customAnkiAgainReward,
            CustomAnkiHardReward = customAnkiHardReward,
            CustomAnkiGoodReward = customAnkiGoodReward,
            CustomAnkiEasyReward = customAnkiEasyReward,
            DeckName = deckName ?? "",
            SwitchFocusToAnki = switchFocusToAnki,
            AnkiApplicationName = ankiApplicationName ?? "",
            AnkiProcessName = ankiProcessName ?? "",
            GameApplicationName = gameApplicationName ?? "",
            GameProcessName = gameProcessName ?? "",
            AnkiConnectStartupTimeoutSeconds = ankiConnectStartupTimeoutSeconds,
            InitialCardWaitTimeoutSeconds = initialCardWaitTimeoutSeconds,
            PollIntervalMilliseconds = pollIntervalMilliseconds,
            ShowRewardMessages = showRewardMessages,
            ShowStatusMessages = showStatusMessages,
            ShowRewardStatusPower = showRewardStatusPower,
            RewardMessageSeconds = rewardMessageSeconds,
            StatusMessageSeconds = statusMessageSeconds,
            RewardDisplayPauseMilliseconds = rewardDisplayPauseMilliseconds,
            RandomRelicChancePercent = randomRelicChancePercent,
            AnkiReviewRelicChancePercent = ankiReviewRelicChancePercent,
            AnkiAgainRelicChancePercent = ankiAgainRelicChancePercent,
            AnkiHardRelicChancePercent = ankiHardRelicChancePercent,
            AnkiGoodRelicChancePercent = ankiGoodRelicChancePercent,
            AnkiEasyRelicChancePercent = ankiEasyRelicChancePercent,
            RewardOnlyRelicChancePercent = rewardOnlyRelicChancePercent,
            RewardOnlyLightPracticeRelicChancePercent = rewardOnlyLightPracticeRelicChancePercent,
            RewardOnlyStableResourcesRelicChancePercent = rewardOnlyStableResourcesRelicChancePercent,
            RewardOnlyCardBurstRelicChancePercent = rewardOnlyCardBurstRelicChancePercent,
            RewardOnlyTreasureRushRelicChancePercent = rewardOnlyTreasureRushRelicChancePercent,
            RewardOnlyCustomRelicChancePercent = rewardOnlyCustomRelicChancePercent,
            CustomRewardMultiplier = customRewardMultiplier,
            CustomRewardBlock = customRewardBlock,
            CustomRewardMaxHp = customRewardMaxHp,
            CustomRewardEnergy = customRewardEnergy,
            CustomRewardDraw = customRewardDraw,
            CustomRewardTemporaryStrength = customRewardTemporaryStrength,
            CustomRewardTemporaryDexterity = customRewardTemporaryDexterity,
            CustomRewardHeal = customRewardHeal,
            CustomRewardGold = customRewardGold,
            RelicRewardMode = relicRewardMode,
            CommonRelicWeight = commonRelicWeight,
            UncommonRelicWeight = uncommonRelicWeight,
            RareRelicWeight = rareRelicWeight,
            ForcedRelicIds = forcedRelicIds ?? "",
            AllowedRelicIds = allowedRelicIds ?? "",
            BlockedRelicIds = blockedRelicIds ?? "",
            RelicChanceMultiplierPercent = null,
            MaxAnkiReviewsPerCombat = maxAnkiReviewsPerCombat,
            LimitAnkiToOncePerTurn = limitAnkiToOncePerTurn
        });

        TryWriteIfChanged(ConfigPath(), Current);
    }

    private static AnkiSpireLinkConfig Load() =>
        Load(
            ConfigPath(),
            Environment.GetEnvironmentVariable,
            message => AnkiSpireLinkSts2Main.Logger.Warn(message));

    private static AnkiSpireLinkConfig Load(string path, Func<string, string?> environmentVariable) =>
        Load(path, environmentVariable, _ => { });

    private static AnkiSpireLinkConfig Load(
        string path,
        Func<string, string?> environmentVariable,
        Action<string> warn)
    {
        AnkiSpireLinkConfig config = new();
        try
        {
            if (File.Exists(path))
            {
                string rawConfig = File.ReadAllText(path);
                WarnLegacyConfigMigrationIfNeeded(rawConfig, warn);
                config = JsonSerializer.Deserialize<AnkiSpireLinkConfig>(
                    rawConfig,
                    JsonOptions()) ?? new AnkiSpireLinkConfig();
                config = Normalize(config);
                TryWriteIfChanged(path, config);
            }
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                config = Normalize(config);
                File.WriteAllText(path, JsonSerializer.Serialize(config, JsonOptions()));
            }
        }
        catch (Exception exception)
        {
            warn($"Failed to load config; using defaults. {exception.Message}");
            TryBackupInvalidConfig(path, warn);
            config = Normalize(new AnkiSpireLinkConfig());
            TryWriteIfChanged(path, config);
        }

        AnkiSpireLinkConfig normalized = Normalize(config);
        return normalized with
        {
            DeckName = EnvironmentOverride("ANKI_SPIRE_LINK_STS2_DECK", normalized.DeckName, environmentVariable),
        };
    }

    private static JsonSerializerOptions JsonOptions()
    {
        JsonSerializerOptions options = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver
            {
                Modifiers =
                {
                    typeInfo =>
                    {
                        if (typeInfo.Type != typeof(AnkiSpireLinkConfig))
                        {
                            return;
                        }

                        foreach (JsonPropertyInfo property in typeInfo.Properties)
                        {
                            if (LegacyConfigPropertyNames.Contains(property.Name))
                            {
                                property.ShouldSerialize = static (_, _) => false;
                            }
                        }
                    }
                }
            }
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }

    private static string ConfigPath()
    {
        string? assemblyPath = Assembly.GetExecutingAssembly().Location;
        string directory = string.IsNullOrWhiteSpace(assemblyPath)
            ? AppContext.BaseDirectory
            : Path.GetDirectoryName(assemblyPath)!;
        return Path.Combine(directory, ConfigFileName);
    }

    private static string EnvironmentOverride(string variable, string? fallback, Func<string, string?> environmentVariable)
    {
        string? value = environmentVariable(variable);
        return string.IsNullOrWhiteSpace(value) ? CleanString(fallback, "") : value.Trim();
    }

    private static AnkiSpireLinkConfig Normalize(AnkiSpireLinkConfig config)
    {
        int normalizedAnkiReviewRelicChance = NormalizeRandomRelicChancePercent(
            config.AnkiReviewRelicChancePercent >= 0 ? config.AnkiReviewRelicChancePercent : config.RandomRelicChancePercent,
            config.RelicChanceMultiplierPercent);

        return config with
        {
            ConfigSchemaVersion = CurrentConfigSchemaVersion,
            AnkiApplicationName = CleanString(config.AnkiApplicationName, "Anki"),
            AnkiProcessName = CleanString(config.AnkiProcessName, "anki"),
            GameApplicationName = CleanString(config.GameApplicationName, "Slay the Spire 2"),
            GameProcessName = CleanString(config.GameProcessName, "SlayTheSpire2"),
            DeckName = CleanString(config.DeckName, ""),
            TriggerMode = ValidEnum(config.TriggerMode) ? config.TriggerMode : AnkiTriggerMode.AnkiReview,
            RewardOnlyEase = ValidEnum(config.RewardOnlyEase) ? config.RewardOnlyEase : AnkiEase.Good,
            RewardOnlyMode = ValidEnum(config.RewardOnlyMode) ? config.RewardOnlyMode : RewardOnlyMode.LightPractice,
            RewardDeliveryTiming = ValidEnum(config.RewardDeliveryTiming) ? config.RewardDeliveryTiming : RewardDeliveryTiming.Immediate,
            CustomAnkiAgainReward = NormalizeCustomRewardSettings(config.CustomAnkiAgainReward, AnkiEase.Again),
            CustomAnkiHardReward = NormalizeCustomRewardSettings(config.CustomAnkiHardReward, AnkiEase.Hard),
            CustomAnkiGoodReward = NormalizeCustomRewardSettings(config.CustomAnkiGoodReward, AnkiEase.Good),
            CustomAnkiEasyReward = NormalizeCustomRewardSettings(config.CustomAnkiEasyReward, AnkiEase.Easy),
            PollIntervalMilliseconds = Math.Max(100, config.PollIntervalMilliseconds),
            AnkiConnectStartupTimeoutSeconds = NormalizeAnkiConnectStartupTimeout(config.AnkiConnectStartupTimeoutSeconds),
            InitialCardWaitTimeoutSeconds = Math.Max(0, config.InitialCardWaitTimeoutSeconds),
            RewardMessageSeconds = Math.Clamp(config.RewardMessageSeconds, 1, 30),
            StatusMessageSeconds = Math.Clamp(config.StatusMessageSeconds, 1, 30),
            RewardDisplayPauseMilliseconds = Math.Clamp(config.RewardDisplayPauseMilliseconds, 0, 10000),
            RandomRelicChancePercent = NormalizeRandomRelicChancePercent(config.RandomRelicChancePercent, config.RelicChanceMultiplierPercent),
            AnkiReviewRelicChancePercent = normalizedAnkiReviewRelicChance,
            AnkiAgainRelicChancePercent = NormalizeAnkiEaseRelicChancePercent(config.AnkiAgainRelicChancePercent, normalizedAnkiReviewRelicChance),
            AnkiHardRelicChancePercent = NormalizeAnkiEaseRelicChancePercent(config.AnkiHardRelicChancePercent, normalizedAnkiReviewRelicChance),
            AnkiGoodRelicChancePercent = NormalizeAnkiEaseRelicChancePercent(config.AnkiGoodRelicChancePercent, normalizedAnkiReviewRelicChance),
            AnkiEasyRelicChancePercent = NormalizeAnkiEaseRelicChancePercent(config.AnkiEasyRelicChancePercent, normalizedAnkiReviewRelicChance),
            RewardOnlyRelicChancePercent = Math.Clamp(config.RewardOnlyRelicChancePercent, 0, 100),
            RewardOnlyLightPracticeRelicChancePercent = NormalizeRewardOnlyModeRelicChancePercent(
                config.RewardOnlyLightPracticeRelicChancePercent,
                config.RewardOnlyRelicChancePercent),
            RewardOnlyStableResourcesRelicChancePercent = NormalizeRewardOnlyModeRelicChancePercent(
                config.RewardOnlyStableResourcesRelicChancePercent,
                config.RewardOnlyRelicChancePercent),
            RewardOnlyCardBurstRelicChancePercent = NormalizeRewardOnlyModeRelicChancePercent(
                config.RewardOnlyCardBurstRelicChancePercent,
                config.RewardOnlyRelicChancePercent),
            RewardOnlyTreasureRushRelicChancePercent = NormalizeRewardOnlyModeRelicChancePercent(
                config.RewardOnlyTreasureRushRelicChancePercent,
                config.RewardOnlyRelicChancePercent),
            RewardOnlyCustomRelicChancePercent = NormalizeRewardOnlyModeRelicChancePercent(
                config.RewardOnlyCustomRelicChancePercent,
                config.RewardOnlyRelicChancePercent),
            CustomRewardMultiplier = Math.Clamp(config.CustomRewardMultiplier, 1, 5),
            CustomRewardBlock = Math.Clamp(config.CustomRewardBlock, 0, 99),
            CustomRewardMaxHp = Math.Clamp(config.CustomRewardMaxHp, 0, 20),
            CustomRewardEnergy = Math.Clamp(config.CustomRewardEnergy, 0, 10),
            CustomRewardDraw = Math.Clamp(config.CustomRewardDraw, 0, 10),
            CustomRewardTemporaryStrength = Math.Clamp(config.CustomRewardTemporaryStrength, 0, 20),
            CustomRewardTemporaryDexterity = Math.Clamp(config.CustomRewardTemporaryDexterity, 0, 20),
            CustomRewardHeal = Math.Clamp(config.CustomRewardHeal, 0, 50),
            CustomRewardGold = Math.Clamp(config.CustomRewardGold, 0, 999),
            RelicRewardMode = ValidEnum(config.RelicRewardMode) ? config.RelicRewardMode : RelicRewardMode.WeightedRandom,
            CommonRelicWeight = Math.Clamp(config.CommonRelicWeight, 0, 100),
            UncommonRelicWeight = Math.Clamp(config.UncommonRelicWeight, 0, 100),
            RareRelicWeight = Math.Clamp(config.RareRelicWeight, 0, 100),
            ForcedRelicIds = CleanString(config.ForcedRelicIds, ""),
            AllowedRelicIds = CleanString(config.AllowedRelicIds, ""),
            BlockedRelicIds = CleanString(config.BlockedRelicIds, ""),
            RelicChanceMultiplierPercent = null,
            MaxAnkiReviewsPerCombat = Math.Clamp(config.MaxAnkiReviewsPerCombat, 0, 50)
        };
    }

    public int RelicChanceForAnkiEase(AnkiEase ease) =>
        ease switch
        {
            AnkiEase.Easy => AnkiEasyRelicChancePercent,
            AnkiEase.Good => AnkiGoodRelicChancePercent,
            AnkiEase.Hard => AnkiHardRelicChancePercent,
            _ => AnkiAgainRelicChancePercent
        };

    public int RelicChanceForRewardOnlyMode(RewardOnlyMode mode) =>
        mode switch
        {
            RewardOnlyMode.StableResources => RewardOnlyStableResourcesRelicChancePercent,
            RewardOnlyMode.CardBurst => RewardOnlyCardBurstRelicChancePercent,
            RewardOnlyMode.TreasureRush => RewardOnlyTreasureRushRelicChancePercent,
            RewardOnlyMode.Custom => RewardOnlyCustomRelicChancePercent,
            _ => RewardOnlyLightPracticeRelicChancePercent
        };

    public RewardOnlyCustomSettings CustomRewardOnlySettings() =>
        new RewardOnlyCustomSettings(
            CustomRewardMultiplier,
            CustomRewardBlock,
            CustomRewardMaxHp,
            CustomRewardEnergy,
            CustomRewardDraw,
            CustomRewardTemporaryStrength,
            CustomRewardTemporaryDexterity,
            CustomRewardHeal,
            CustomRewardGold).Normalize();

    public ReviewReward RewardForAnkiEase(AnkiEase ease) =>
        UseCustomAnkiReviewRewards
            ? RewardPolicy.RewardFor(ease, CustomAnkiRewardSettings(ease))
            : RewardPolicy.RewardFor(ease);

    public RewardOnlyCustomSettings CustomAnkiRewardSettings(AnkiEase ease) =>
        ease switch
        {
            AnkiEase.Easy => CustomAnkiEasyReward.Normalize(),
            AnkiEase.Good => CustomAnkiGoodReward.Normalize(),
            AnkiEase.Hard => CustomAnkiHardReward.Normalize(),
            _ => CustomAnkiAgainReward.Normalize()
        };

    public string CustomAnkiRewardSummary() =>
        $"Again={CustomAnkiAgainReward.CompactSummary()}; Hard={CustomAnkiHardReward.CompactSummary()}; Good={CustomAnkiGoodReward.CompactSummary()}; Easy={CustomAnkiEasyReward.CompactSummary()}";

    public string AnkiRelicChanceSummary() =>
        $"Again={AnkiAgainRelicChancePercent}%; Hard={AnkiHardRelicChancePercent}%; Good={AnkiGoodRelicChancePercent}%; Easy={AnkiEasyRelicChancePercent}%";

    private static string CleanString(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

    private static int NormalizeAnkiConnectStartupTimeout(int seconds) =>
        seconds <= 0 ? 60 : seconds;

    private static bool ValidEnum<TEnum>(TEnum value)
        where TEnum : struct, Enum =>
        Enum.IsDefined(value);

    private static int NormalizeRandomRelicChancePercent(int percent, int? legacyMultiplierPercent)
    {
        if (percent >= 0)
        {
            return Math.Clamp(percent, 0, 100);
        }

        int legacyMultiplier = Math.Clamp(legacyMultiplierPercent ?? 100, 0, 1000);
        return Math.Clamp((8 * legacyMultiplier) / 100, 0, 100);
    }

    private static int NormalizeRewardOnlyModeRelicChancePercent(int percent, int fallbackPercent) =>
        percent >= 0
            ? Math.Clamp(percent, 0, 100)
            : Math.Clamp(fallbackPercent, 0, 100);

    private static int NormalizeAnkiEaseRelicChancePercent(int percent, int fallbackPercent) =>
        percent >= 0
            ? Math.Clamp(percent, 0, 100)
            : Math.Clamp(fallbackPercent, 0, 100);

    private static RewardOnlyCustomSettings NormalizeCustomRewardSettings(
        RewardOnlyCustomSettings? settings,
        AnkiEase defaultEase) =>
        (settings ?? RewardPolicy.DefaultCustomSettingsFor(defaultEase)).Normalize();

    private static void WarnLegacyConfigMigrationIfNeeded(string rawConfig, Action<string> warn)
    {
        string[] legacyProperties = LegacyConfigPropertiesPresent(rawConfig);
        if (legacyProperties.Length > 0)
        {
            warn($"Migrated legacy config fields to schema {CurrentConfigSchemaVersion}: {string.Join(", ", legacyProperties)}.");
        }
    }

    private static string[] LegacyConfigPropertiesPresent(string rawConfig)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(rawConfig);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return [];
            }

            return LegacyConfigPropertyNames
                .Where(propertyName => document.RootElement.TryGetProperty(propertyName, out _))
                .ToArray();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static void WriteIfChanged(string path, AnkiSpireLinkConfig config)
    {
        string serialized = JsonSerializer.Serialize(config, JsonOptions());
        if (!File.Exists(path) || !string.Equals(File.ReadAllText(path), serialized, StringComparison.Ordinal))
        {
            File.WriteAllText(path, serialized);
        }
    }

    private static void TryWriteIfChanged(string path, AnkiSpireLinkConfig config)
    {
        try
        {
            WriteIfChanged(path, config);
        }
        catch (Exception exception)
        {
            AnkiSpireLinkSts2Main.Logger.Warn($"Failed to backfill config defaults. {exception.Message}");
        }
    }

    private static void TryBackupInvalidConfig(string path, Action<string> warn)
    {
        try
        {
            if (!File.Exists(path))
            {
                return;
            }

            string backupPath = NextInvalidConfigBackupPath(path);
            File.Copy(path, backupPath, overwrite: false);
            warn($"Backed up unreadable config to {backupPath}.");
        }
        catch (Exception exception)
        {
            warn($"Failed to back up unreadable config. {exception.Message}");
        }
    }

    private static string NextInvalidConfigBackupPath(string path)
    {
        string timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        string candidate = $"{path}.invalid-{timestamp}";
        int suffix = 1;
        while (File.Exists(candidate))
        {
            candidate = $"{path}.invalid-{timestamp}-{suffix}";
            suffix++;
        }

        return candidate;
    }
}
