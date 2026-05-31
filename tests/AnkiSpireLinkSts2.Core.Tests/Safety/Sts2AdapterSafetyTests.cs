using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AnkiSpireLinkSts2.Core.Tests.Safety;

public class Sts2AdapterSafetyTests
{
    private static readonly string[] ForbiddenSts1Tokens =
    {
        "com.megacrit.cardcrawl",
        "AbstractDungeon",
        "AbstractRelic",
        "RelicTier",
        "ModTheSpire",
        "BaseMod"
    };

    [Fact]
    public void SourceFilesDoNotReferenceSts1JavaApi()
    {
        string root = FindRepositoryRoot();
        string[] files = Directory
            .EnumerateFiles(Path.Combine(root, "src"), "*", SearchOption.AllDirectories)
            .Where(path => !PathHasSegment(path, "bin") && !PathHasSegment(path, "obj"))
            .Where(path => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        List<string> violations = new();
        foreach (string file in files)
        {
            string text = File.ReadAllText(file);
            foreach (string token in ForbiddenSts1Tokens)
            {
                if (text.Contains(token, StringComparison.Ordinal))
                {
                    violations.Add($"{Path.GetRelativePath(root, file)} contains forbidden STS1 token {token}");
                }
            }
        }

        Assert.Empty(violations);
    }

    [Fact]
    public void ModManifestMarksThisAsGameplayAffecting()
    {
        string root = FindRepositoryRoot();
        string manifestPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "AnkiSpireLinkSts2.json");

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(manifestPath));

        Assert.Equal("AnkiSpireLinkSts2", document.RootElement.GetProperty("id").GetString());
        Assert.True(document.RootElement.GetProperty("affects_gameplay").GetBoolean());
        Assert.True(document.RootElement.GetProperty("has_dll").GetBoolean());
    }

    [Fact]
    public void ModVersionIsSingleSourcedAcrossManifestAndAssemblies()
    {
        string root = FindRepositoryRoot();
        string propsPath = Path.Combine(root, "Directory.Build.props");
        string manifestPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "AnkiSpireLinkSts2.json");

        Assert.True(File.Exists(propsPath), "The mod version should be centralized in Directory.Build.props.");

        string props = File.ReadAllText(propsPath);
        string manifest = File.ReadAllText(manifestPath);
        using JsonDocument document = JsonDocument.Parse(manifest);
        string manifestVersion = document.RootElement.GetProperty("version").GetString()
            ?? throw new InvalidOperationException("Manifest version is required.");

        Assert.Matches("^v\\d+\\.\\d+\\.\\d+$", manifestVersion);
        string semanticVersion = manifestVersion.TrimStart('v');

        Assert.DoesNotContain("\"version\": \"v0.1.0\"", manifest, StringComparison.Ordinal);
        Assert.Contains($"<VersionPrefix>{semanticVersion}</VersionPrefix>", props, StringComparison.Ordinal);
        Assert.Contains($"<AssemblyVersion>{semanticVersion}.0</AssemblyVersion>", props, StringComparison.Ordinal);
        Assert.Contains($"<FileVersion>{semanticVersion}.0</FileVersion>", props, StringComparison.Ordinal);
        Assert.Contains($"<InformationalVersion>{semanticVersion}</InformationalVersion>", props, StringComparison.Ordinal);
    }

    [Fact]
    public void ProjectBuildDefaultsDoNotHardcodeOneDeveloperHomeDirectory()
    {
        string root = FindRepositoryRoot();
        string projectPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "AnkiSpireLinkSts2.Mod.csproj");
        string source = File.ReadAllText(projectPath);

        Assert.DoesNotContain("/Users/a17/", source, StringComparison.Ordinal);
        Assert.Contains("$(HOME)/Library/Application Support/Steam/steamapps/common/Slay the Spire 2", source, StringComparison.Ordinal);
        Assert.Contains("C:\\Program Files (x86)\\Steam\\steamapps\\common\\Slay the Spire 2", source, StringComparison.Ordinal);
    }

    [Fact]
    public void InstalledModFolderDoesNotExposeSidecarJsonOrCoreAssembly()
    {
        string installedModPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Library",
            "Application Support",
            "Steam",
            "steamapps",
            "common",
            "Slay the Spire 2",
            "SlayTheSpire2.app",
            "Contents",
            "MacOS",
            "mods",
            "AnkiSpireLinkSts2");
        if (!Directory.Exists(installedModPath))
        {
            return;
        }

        string[] jsonFiles = Directory.GetFiles(installedModPath, "*.json", SearchOption.TopDirectoryOnly);

        Assert.Equal(new[] { "AnkiSpireLinkSts2.json" }, jsonFiles.Select(Path.GetFileName).Order().ToArray());
        Assert.False(File.Exists(Path.Combine(installedModPath, "AnkiSpireLinkSts2.Core.dll")));
        Assert.True(File.Exists(Path.Combine(installedModPath, "AnkiSpireLinkSts2.config")));
    }

    [Fact]
    public void CombatHookKeepsReviewPendingUntilTheLastCardPlayInSeries()
    {
        string root = FindRepositoryRoot();
        string hookPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatHookModel.cs");
        string source = File.ReadAllText(hookPath);

        Assert.Contains("cardPlay.IsLastInSeries", source, StringComparison.Ordinal);
        Assert.DoesNotContain("cardPlay.IsFirstInSeries", source, StringComparison.Ordinal);
    }

    [Fact]
    public void CombatHookUsesTheModelDbCanonicalInstance()
    {
        string root = FindRepositoryRoot();
        string hookPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatHookModel.cs");
        string mainPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkSts2Main.cs");
        string source = File.ReadAllText(hookPath);
        string main = File.ReadAllText(mainPath);

        Assert.Contains("public sealed class AnkiCombatHookModel", source, StringComparison.Ordinal);
        Assert.Contains("public AnkiCombatHookModel()", source, StringComparison.Ordinal);
        Assert.Contains("ModelDb.GetByIdOrNull<AnkiCombatHookModel>", source, StringComparison.Ordinal);
        Assert.Contains("Anki combat hook model is not available from ModelDb yet", source, StringComparison.Ordinal);
        Assert.DoesNotContain("ModelDb.Inject(typeof(AnkiCombatHookModel))", source, StringComparison.Ordinal);
        Assert.DoesNotContain("EnsureRegistered", source, StringComparison.Ordinal);
        Assert.DoesNotContain("new AnkiCombatHookModel", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Instance = new", source, StringComparison.Ordinal);
        Assert.DoesNotContain("AnkiCombatHookModel.EnsureRegistered();", main, StringComparison.Ordinal);
        Assert.Contains("ModHelper.SubscribeForCombatStateHooks", main, StringComparison.Ordinal);
    }

    [Fact]
    public void DefaultMacFocusTargetUsesTheRealBundleDisplayName()
    {
        string root = FindRepositoryRoot();
        string configPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkConfig.cs");
        string source = File.ReadAllText(configPath);

        Assert.Contains("GameApplicationName { get; init; } = \"Slay the Spire 2\"", source, StringComparison.Ordinal);
        Assert.Contains("AnkiProcessName { get; init; } = \"anki\"", source, StringComparison.Ordinal);
        Assert.Contains("GameProcessName { get; init; } = \"SlayTheSpire2\"", source, StringComparison.Ordinal);
        Assert.Contains("ConfigSchemaVersion { get; init; } = CurrentConfigSchemaVersion", source, StringComparison.Ordinal);
        Assert.Contains("TriggerMode { get; init; } = AnkiTriggerMode.AnkiReview", source, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyEase { get; init; } = AnkiEase.Good", source, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyMode { get; init; } = RewardOnlyMode.LightPractice", source, StringComparison.Ordinal);
        Assert.Contains("AnkiConnectStartupTimeoutSeconds { get; init; } = 60", source, StringComparison.Ordinal);
        Assert.Contains("InitialCardWaitTimeoutSeconds { get; init; } = 0", source, StringComparison.Ordinal);
        Assert.Contains("ShowRewardMessages { get; init; } = true", source, StringComparison.Ordinal);
        Assert.Contains("ShowStatusMessages { get; init; } = true", source, StringComparison.Ordinal);
        Assert.Contains("ShowRewardStatusPower { get; init; } = true", source, StringComparison.Ordinal);
        Assert.Contains("RewardMessageSeconds { get; init; } = 6", source, StringComparison.Ordinal);
        Assert.Contains("StatusMessageSeconds { get; init; } = 3", source, StringComparison.Ordinal);
        Assert.Contains("RewardDisplayPauseMilliseconds { get; init; } = 1800", source, StringComparison.Ordinal);
        Assert.Contains("RandomRelicChancePercent { get; init; } = -1", source, StringComparison.Ordinal);
        Assert.Contains("AnkiReviewRelicChancePercent { get; init; } = -1", source, StringComparison.Ordinal);
        Assert.Contains("AnkiAgainRelicChancePercent { get; init; } = -1", source, StringComparison.Ordinal);
        Assert.Contains("AnkiHardRelicChancePercent { get; init; } = -1", source, StringComparison.Ordinal);
        Assert.Contains("AnkiGoodRelicChancePercent { get; init; } = -1", source, StringComparison.Ordinal);
        Assert.Contains("AnkiEasyRelicChancePercent { get; init; } = -1", source, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyRelicChancePercent { get; init; } = 8", source, StringComparison.Ordinal);
        Assert.Contains("LegacyConfigPropertyNames", source, StringComparison.Ordinal);
        Assert.Contains("RelicRewardMode { get; init; } = RelicRewardMode.WeightedRandom", source, StringComparison.Ordinal);
        Assert.Contains("ForcedRelicIds { get; init; } = \"\"", source, StringComparison.Ordinal);
        Assert.Contains("AllowedRelicIds { get; init; } = \"\"", source, StringComparison.Ordinal);
        Assert.Contains("BlockedRelicIds { get; init; } = \"\"", source, StringComparison.Ordinal);
        Assert.Contains("MaxAnkiReviewsPerCombat { get; init; } = 0", source, StringComparison.Ordinal);
        Assert.Contains("LimitAnkiToOncePerTurn { get; init; } = false", source, StringComparison.Ordinal);
        Assert.Contains("ConfigSchemaVersion={Current.ConfigSchemaVersion}", source, StringComparison.Ordinal);
        Assert.Contains("TriggerMode={Current.TriggerMode}", source, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyMode={Current.RewardOnlyMode}", source, StringComparison.Ordinal);
        Assert.Contains("AnkiConnectStartupTimeoutSeconds={Current.AnkiConnectStartupTimeoutSeconds}", source, StringComparison.Ordinal);
        Assert.Contains("InitialCardWaitTimeoutSeconds={Current.InitialCardWaitTimeoutSeconds}", source, StringComparison.Ordinal);
        Assert.Contains("ShowRewardMessages={Current.ShowRewardMessages}", source, StringComparison.Ordinal);
        Assert.Contains("ShowStatusMessages={Current.ShowStatusMessages}", source, StringComparison.Ordinal);
        Assert.Contains("ShowRewardStatusPower={Current.ShowRewardStatusPower}", source, StringComparison.Ordinal);
        Assert.Contains("RewardDisplayPauseMilliseconds={Current.RewardDisplayPauseMilliseconds}", source, StringComparison.Ordinal);
        Assert.Contains("AnkiReviewRelicChancePercent={Current.AnkiReviewRelicChancePercent}", source, StringComparison.Ordinal);
        Assert.Contains("AnkiRelicChances={Current.AnkiRelicChanceSummary()}", source, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyLightPracticeRelicChancePercent={Current.RewardOnlyLightPracticeRelicChancePercent}", source, StringComparison.Ordinal);
        Assert.Contains("RelicRewardMode={Current.RelicRewardMode}", source, StringComparison.Ordinal);
        Assert.Contains("ForcedRelicIds='{Current.ForcedRelicIds}'", source, StringComparison.Ordinal);
        Assert.Contains("AllowedRelicIds='{Current.AllowedRelicIds}'", source, StringComparison.Ordinal);
        Assert.Contains("BlockedRelicIds='{Current.BlockedRelicIds}'", source, StringComparison.Ordinal);
        Assert.Contains("MaxAnkiReviewsPerCombat={Current.MaxAnkiReviewsPerCombat}", source, StringComparison.Ordinal);
        Assert.Contains("LimitAnkiToOncePerTurn={Current.LimitAnkiToOncePerTurn}", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ConfigLoaderBackfillsNewDefaultsIntoExistingConfigFiles()
    {
        string root = FindRepositoryRoot();
        string configPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkConfig.cs");
        string source = File.ReadAllText(configPath);

        Assert.Contains("TryWriteIfChanged(path, config)", source, StringComparison.Ordinal);
        Assert.Contains("Normalize(config)", source, StringComparison.Ordinal);
        Assert.Contains("JsonSerializer.Serialize(config, JsonOptions())", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ConfigLoaderWritesNormalizedDefaultsWhenCreatingMissingConfig()
    {
        string root = FindRepositoryRoot();
        string configPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkConfig.cs");
        string source = File.ReadAllText(configPath);

        int missingFileWrite = source.IndexOf("File.WriteAllText(path, JsonSerializer.Serialize(config, JsonOptions()))", StringComparison.Ordinal);
        int normalizeBeforeMissingFileWrite = source.LastIndexOf("config = Normalize(config);", missingFileWrite, StringComparison.Ordinal);

        Assert.True(missingFileWrite > 0, "Config creation should write a config file when one is missing.");
        Assert.True(normalizeBeforeMissingFileWrite > 0, "Missing config creation should write normalized defaults, not raw compatibility sentinels.");
    }

    [Fact]
    public void ConfigBackfillFailureDoesNotDiscardLoadedConfig()
    {
        string root = FindRepositoryRoot();
        string configPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkConfig.cs");
        string source = File.ReadAllText(configPath);

        Assert.Contains("private static void TryWriteIfChanged", source, StringComparison.Ordinal);
        Assert.Contains("Failed to backfill config defaults", source, StringComparison.Ordinal);
        Assert.Contains("WriteIfChanged(path, config);", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ConfigLoaderNormalizesNullPlatformFocusNames()
    {
        string root = FindRepositoryRoot();
        string configPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkConfig.cs");
        string source = File.ReadAllText(configPath);

        Assert.Contains("CleanString(config.AnkiApplicationName, \"Anki\")", source, StringComparison.Ordinal);
        Assert.Contains("CleanString(config.AnkiProcessName, \"anki\")", source, StringComparison.Ordinal);
        Assert.Contains("CleanString(config.GameApplicationName, \"Slay the Spire 2\")", source, StringComparison.Ordinal);
        Assert.Contains("CleanString(config.GameProcessName, \"SlayTheSpire2\")", source, StringComparison.Ordinal);
        Assert.Contains("DeckName = CleanString(config.DeckName, \"\")", source, StringComparison.Ordinal);
        Assert.Contains("EnvironmentOverride(\"ANKI_SPIRE_LINK_STS2_DECK\", normalized.DeckName, environmentVariable)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void BaseLibConfigPanelIsRegisteredForMainMenuSettings()
    {
        string root = FindRepositoryRoot();
        string projectPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "AnkiSpireLinkSts2.Mod.csproj");
        string mainPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkSts2Main.cs");
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string uiLocalizationPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiLocalization.cs");

        Assert.True(File.Exists(uiConfigPath), "The mod should provide a BaseLib SimpleModConfig so it appears in Mod Config.");
        Assert.True(File.Exists(uiLocalizationPath), "The mod should provide Chinese labels for the BaseLib config menu.");

        string project = File.ReadAllText(projectPath);
        string main = File.ReadAllText(mainPath);
        string uiConfig = File.ReadAllText(uiConfigPath);
        string uiLocalization = File.ReadAllText(uiLocalizationPath);

        Assert.Contains("<Reference Include=\"BaseLib\">", project, StringComparison.Ordinal);
        Assert.Contains("$(ModsPath)BaseLib/BaseLib.dll", project, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkUiConfig.Register();", main, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkUiLocalization.TryInstall();", main, StringComparison.Ordinal);
        Assert.Contains("SimpleModConfig", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ModConfigRegistry.Register(AnkiSpireLinkSts2Main.ModId", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ConfigChanged +=", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static bool Enabled", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static AnkiTriggerMode TriggerMode", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static RewardOnlyMode RewardOnlyMode", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static string DeckName", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int AnkiConnectStartupTimeoutSeconds", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigSlider(5, 300, 5, Format = \"{0:0} s\")]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigSlider(0, 3600, 30, Format = \"{0:0 s;;不限时}\")]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static bool ShowRewardMessages", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static bool ShowStatusMessages", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static bool ShowRewardStatusPower", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int RewardMessageSeconds", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int StatusMessageSeconds", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int RewardDisplayPauseMilliseconds", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int AnkiReviewRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static AnkiEase AnkiRewardEditEase", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int AnkiAgainRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int AnkiHardRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int AnkiGoodRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int AnkiEasyRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int RewardOnlyRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int RewardOnlyLightPracticeRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int RewardOnlyStableResourcesRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int RewardOnlyCardBurstRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int RewardOnlyTreasureRushRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static RelicRewardMode RelicRewardMode", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int CommonRelicWeight", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int UncommonRelicWeight", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int RareRelicWeight", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static string ForcedRelicIds", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static string AllowedRelicIds", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static string BlockedRelicIds", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ExportRelicIdList", uiConfig, StringComparison.Ordinal);
        Assert.Contains("Sts2RelicCatalogExporter.WriteRelicIdList", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigSlider(0, 100, 1, Format = \"{0:0}%\")]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int MaxAnkiReviewsPerCombat", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static bool LimitAnkiToOncePerTurn", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static string AnkiApplicationName", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static string AnkiProcessName", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static string GameApplicationName", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static string GameProcessName", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ConfigButton", uiConfig, StringComparison.Ordinal);
        Assert.Contains("TestAnkiConnect", uiConfig, StringComparison.Ordinal);
        Assert.Contains("OpenLogDirectory", uiConfig, StringComparison.Ordinal);
        Assert.Contains("OpenConfigFile", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ResetRecommendedSettings", uiConfig, StringComparison.Ordinal);
        Assert.Contains("RefreshSelfCheckStatus", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ShowCurrentRewardRules", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ShowAnkiRewardRules", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ShowRewardOnlyRules", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ShowRelicRewardRules", uiConfig, StringComparison.Ordinal);
        Assert.Contains("UpdateSelfCheckSnapshot", uiConfig, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkDiagnostics.BuildCurrentSelfCheckStatus", uiConfig, StringComparison.Ordinal);
        Assert.Contains("MenuActionResult", uiConfig, StringComparison.Ordinal);
        Assert.Contains("正在测试 AnkiConnect", uiConfig, StringComparison.Ordinal);
        Assert.Contains("HttpAnkiConnectTransport", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ANKISPIRELINKSTS2.mod_title", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("Anki 杀戮尖塔 2 联动", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("显示与提示", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("诊断与高级", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("出牌触发模式", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("仅奖励，不打开 Anki", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("仅奖励玩法", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("回响式多次结算", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("Good 遗物概率", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("仅奖励遗物概率", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("轻量练习遗物概率", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("稳定资源遗物概率", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("牌效爆发遗物概率", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("掉宝模式遗物概率", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("遗物奖励模式", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("显示角色状态栏记录", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("每场战斗最多触发", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("每回合最多 1 次", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("测试 AnkiConnect", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("打开日志目录", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("打开配置文件", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("重置为推荐设置", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("刷新自检状态", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("查看当前奖励规则", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("查看仅奖励玩法说明", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("最近一次未触发原因", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("奖励显示开关", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("当前流程", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("0% 表示永不随机给遗物", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("启用模组", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("固定牌组名称", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("等待当前卡片", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("显示状态提示", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("奖励展示停顿", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("LocManager.Initialize", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("SetLanguageInternal", uiLocalization, StringComparison.Ordinal);
    }

    [Fact]
    public void MenuExplanationButtonsWriteOpenableHelpFilesInsteadOfRelyingOnlyOnPopups()
    {
        string root = FindRepositoryRoot();
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string uiLocalizationPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiLocalization.cs");
        string uiConfig = File.ReadAllText(uiConfigPath);
        string uiLocalization = File.ReadAllText(uiLocalizationPath);

        Assert.Contains("using MegaCrit.Sts2.Core.Localization;", uiConfig, StringComparison.Ordinal);
        Assert.Contains("using MegaCrit.Sts2.Core.Nodes.CommonUi;", uiConfig, StringComparison.Ordinal);
        Assert.Contains("using MegaCrit.Sts2.Core.Nodes.Multiplayer;", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ShowMenuInformation", uiConfig, StringComparison.Ordinal);
        Assert.Contains("WriteMenuHelpFile", uiConfig, StringComparison.Ordinal);
        Assert.Contains("TryOpenPath(path)", uiConfig, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkSts2-说明", uiConfig, StringComparison.Ordinal);
        Assert.Contains("NGenericPopup.Create()", uiConfig, StringComparison.Ordinal);
        Assert.Contains("WaitForConfirmation", uiConfig, StringComparison.Ordinal);
        Assert.Contains("NModalContainer.Instance.Add", uiConfig, StringComparison.Ordinal);
        Assert.DoesNotContain("SetMenuActionResult(message, showPopup: true)", uiConfig, StringComparison.Ordinal);
        Assert.Contains("AnkiConnectTroubleshootingMessage($\"测试失败：{exception.Message}\")", uiConfig, StringComparison.Ordinal);
        Assert.Contains("可能原因：1. Anki 没打开", uiConfig, StringComparison.Ordinal);
        Assert.Contains("showPopup: true", uiConfig, StringComparison.Ordinal);
        Assert.Contains("NGenericPopup was not created", uiConfig, StringComparison.Ordinal);
        Assert.DoesNotContain("NErrorPopup.Create", uiConfig, StringComparison.Ordinal);
        Assert.Contains("\"当前奖励规则\"", uiConfig, StringComparison.Ordinal);
        Assert.Contains("\"Anki 答题奖励\"", uiConfig, StringComparison.Ordinal);
        Assert.Contains("\"仅奖励玩法说明\"", uiConfig, StringComparison.Ordinal);
        Assert.Contains("\"遗物奖励说明\"", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ANKISPIRELINKSTS2.menu_popup.title", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("ANKISPIRELINKSTS2.menu_popup.body", uiLocalization, StringComparison.Ordinal);
    }

    [Fact]
    public void RelicIdValidationShortCircuitsBeforeReadingSts2CatalogWhenNoCustomRules()
    {
        string root = FindRepositoryRoot();
        string exporterPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "Sts2RelicCatalogExporter.cs");
        string exporter = File.ReadAllText(exporterPath);
        int rulesIndex = exporter.IndexOf("RelicPoolRules rules = RelicPoolRules.FromStrings", StringComparison.Ordinal);
        int shortCircuitIndex = exporter.IndexOf("if (!rules.HasAnyRule)", StringComparison.Ordinal);
        int modelDbIndex = exporter.IndexOf("CurrentRelicIds()", StringComparison.Ordinal);

        Assert.True(rulesIndex >= 0, "Relic validation should parse menu relic ID rules.");
        Assert.True(shortCircuitIndex > rulesIndex, "Empty relic ID rules should be checked immediately after parsing.");
        Assert.True(modelDbIndex > shortCircuitIndex, "Empty relic ID rules must not read the STS2 model database.");
        Assert.Contains("HasAnyConfiguredRule: false", exporter, StringComparison.Ordinal);
    }

    [Fact]
    public void MenuActionResultIsCompactedBeforeBaseLibValidatesTextInput()
    {
        string root = FindRepositoryRoot();
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string uiConfig = File.ReadAllText(uiConfigPath);

        Assert.Contains("const int MaxMenuActionResultLength = 900;", uiConfig, StringComparison.Ordinal);
        Assert.Contains("set => menuActionResult = CompactMenuActionResult(value);", uiConfig, StringComparison.Ordinal);
        Assert.Contains("private static string CompactMenuActionResult", uiConfig, StringComparison.Ordinal);
        Assert.Contains("string.Join(\" | \", compactLines)", uiConfig, StringComparison.Ordinal);
        Assert.Contains("return compact.Length <= MaxMenuActionResultLength", uiConfig, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryBaseLibMenuItemHasChineseTitleAndHoverHelp()
    {
        string root = FindRepositoryRoot();
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string uiLocalizationPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiLocalization.cs");
        string uiConfig = File.ReadAllText(uiConfigPath);
        string uiLocalization = File.ReadAllText(uiLocalizationPath);
        HashSet<string> localizationKeys = Regex
            .Matches(uiLocalization, "\\[\"(?<key>[^\"]+)\"\\]\\s*=")
            .Select(match => match.Groups["key"].Value)
            .ToHashSet(StringComparer.Ordinal);

        string[] menuProperties = Regex
            .Matches(uiConfig, "public static [^\\n{]+\\s+(?<name>\\w+)\\s*\\{")
            .Select(match => match.Groups["name"].Value)
            .Where(name => !string.Equals(name, "ActiveConfig", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        foreach (string property in menuProperties)
        {
            AssertLocalizationKey(localizationKeys, $"{MenuKey(property)}.title");
            AssertLocalizationKey(localizationKeys, $"{MenuKey(property)}.hover.desc");
        }

        MatchCollection buttonMatches = Regex.Matches(
            uiConfig,
            "\\[ConfigButton\\(\"(?<button>[^\"]+)\"\\)\\]\\s*public static (?:async\\s+)?void\\s+(?<method>\\w+)\\s*\\(");

        foreach (Match match in buttonMatches)
        {
            string method = match.Groups["method"].Value;
            string button = match.Groups["button"].Value;
            AssertLocalizationKey(localizationKeys, $"{MenuKey(method)}.title");
            AssertLocalizationKey(localizationKeys, $"{MenuKey(button)}.title");
            AssertLocalizationKey(localizationKeys, $"{MenuKey(method)}.hover.desc");
        }

        string[] sections = Regex
            .Matches(uiConfig, "\\[ConfigSection\\(\"(?<section>[^\"]+)\"\\)\\]")
            .Select(match => match.Groups["section"].Value)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        foreach (string section in sections)
        {
            AssertLocalizationKey(localizationKeys, $"{MenuKey(section)}.title");
        }

        Assert.Equal(94, menuProperties.Length);
        Assert.Equal(12, buttonMatches.Count);
        Assert.Equal(10, sections.Length);
    }

    [Fact]
    public void EveryBaseLibButtonGivesVisibleFeedback()
    {
        string root = FindRepositoryRoot();
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string uiConfig = File.ReadAllText(uiConfigPath);
        MatchCollection buttonMatches = Regex.Matches(
            uiConfig,
            "\\[ConfigButton\\(\"(?<button>[^\"]+)\"\\)\\]\\s*public static (?:async\\s+)?void\\s+(?<method>\\w+)\\s*\\([^)]*\\)\\s*\\{");

        foreach (Match match in buttonMatches)
        {
            string method = match.Groups["method"].Value;
            string body = MethodBodyFromOpeningBrace(uiConfig, match.Index);
            bool hasFeedback = body.Contains("ShowMenuInformation", StringComparison.Ordinal)
                || body.Contains("SetMenuActionResult", StringComparison.Ordinal);
            Assert.True(hasFeedback, $"{method} must update the menu result or open the txt/popup help.");
        }

        Assert.Equal(12, buttonMatches.Count);
    }

    [Fact]
    public void RewardPresetButtonSynchronizesRuntimeConfigImmediately()
    {
        string root = FindRepositoryRoot();
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string uiConfig = File.ReadAllText(uiConfigPath);
        int methodIndex = uiConfig.IndexOf("public static void ApplyRewardPresetProfile()", StringComparison.Ordinal);
        Assert.True(methodIndex >= 0, "Expected ApplyRewardPresetProfile button handler.");
        string body = MethodBodyFromOpeningBrace(uiConfig, methodIndex);

        int applyIndex = body.IndexOf("ApplyRewardPreset(preset);", StringComparison.Ordinal);
        int syncIndex = body.IndexOf("SyncRuntimeConfig();", StringComparison.Ordinal);

        Assert.True(applyIndex >= 0, "Applying a preset must still update the UI fields.");
        Assert.True(
            syncIndex > applyIndex,
            "Applying a preset must immediately sync AnkiSpireLinkConfig.Current; otherwise the menu looks changed but the next card still uses old rewards.");
    }

    [Fact]
    public void WindowsDiagnosticsReportInstalledDllVersionAndTimestamp()
    {
        string root = FindRepositoryRoot();
        string healthCheckPath = Path.Combine(root, "packaging", "windows-one-click", "Check-AnkiSpireLinkSts2.ps1");
        string diagnosticReportPath = Path.Combine(root, "packaging", "windows-one-click", "Export-AnkiSpireLinkSts2-DiagnosticReport.ps1");

        string healthCheck = File.ReadAllText(healthCheckPath);
        string diagnosticReport = File.ReadAllText(diagnosticReportPath);

        Assert.Contains("Get-FileIdentity", healthCheck, StringComparison.Ordinal);
        Assert.Contains("Mod DLL identity", healthCheck, StringComparison.Ordinal);
        Assert.Contains("BaseLib DLL identity", healthCheck, StringComparison.Ordinal);
        Assert.Contains("ProductVersion", healthCheck, StringComparison.Ordinal);
        Assert.Contains("LastWriteTimeUtc", healthCheck, StringComparison.Ordinal);

        Assert.Contains("Get-FileIdentity", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("Mod DLL identity", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("BaseLib DLL identity", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("ProductVersion", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("LastWriteTimeUtc", diagnosticReport, StringComparison.Ordinal);
    }

    [Fact]
    public void WindowsInstallerComparesBaseLibManifestVersionsBeforeKeepingExistingInstall()
    {
        string root = FindRepositoryRoot();
        string installerPath = Path.Combine(root, "packaging", "windows-one-click", "Install-AnkiSpireLinkSts2.ps1");
        string healthCheckPath = Path.Combine(root, "packaging", "windows-one-click", "Check-AnkiSpireLinkSts2.ps1");
        string diagnosticReportPath = Path.Combine(root, "packaging", "windows-one-click", "Export-AnkiSpireLinkSts2-DiagnosticReport.ps1");

        string installer = File.ReadAllText(installerPath);
        string healthCheck = File.ReadAllText(healthCheckPath);
        string diagnosticReport = File.ReadAllText(diagnosticReportPath);

        Assert.Contains("function Get-ModManifestVersion", installer, StringComparison.Ordinal);
        Assert.Contains("function Compare-VersionText", installer, StringComparison.Ordinal);
        Assert.Contains("$bundledBaseLibVersion = Get-ModManifestVersion (Join-Path $PayloadBaseLibPath \"BaseLib.json\")", installer, StringComparison.Ordinal);
        Assert.Contains("$installedBaseLibVersion = Get-ModManifestVersion (Join-Path $targetPath \"BaseLib.json\")", installer, StringComparison.Ordinal);
        Assert.Contains("Compare-VersionText $installedBaseLibVersion $bundledBaseLibVersion", installer, StringComparison.Ordinal);
        Assert.Contains("BaseLib already installed", installer, StringComparison.Ordinal);
        Assert.Contains("newer or equal to bundled", installer, StringComparison.Ordinal);
        Assert.Contains("older than bundled", installer, StringComparison.Ordinal);

        foreach (string script in new[] { healthCheck, diagnosticReport })
        {
            Assert.Contains("function Get-ModManifestVersion", script, StringComparison.Ordinal);
            Assert.Contains("BaseLib manifest version", script, StringComparison.Ordinal);
            Assert.Contains("Mod manifest version", script, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void WindowsDiagnosticReportRedactsLocalIdentityAndPaths()
    {
        string root = FindRepositoryRoot();
        string diagnosticReportPath = Path.Combine(root, "packaging", "windows-one-click", "Export-AnkiSpireLinkSts2-DiagnosticReport.ps1");
        string diagnosticReport = File.ReadAllText(diagnosticReportPath);

        Assert.Contains("function Redact-DiagnosticText", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("$env:USERPROFILE", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("$env:USERNAME", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("Redact-DiagnosticText $Message", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("privacy-note.txt", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("$raw = Get-Content -LiteralPath $Source -Raw", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("Redact-DiagnosticText $raw", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("$redactedLog = Redact-DiagnosticText $log", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("Set-Content -LiteralPath (Join-Path $logDir \"godot.log\")", diagnosticReport, StringComparison.Ordinal);
        Assert.DoesNotContain("Copy-Item -LiteralPath $Source -Destination $Destination -Force", diagnosticReport, StringComparison.Ordinal);
        Assert.DoesNotContain("Copy-Item -LiteralPath $logPath -Destination", diagnosticReport, StringComparison.Ordinal);
    }

    [Fact]
    public void BaseLibConfigMenuUsesFocusedSectionsAndContextualVisibility()
    {
        string root = FindRepositoryRoot();
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string uiLocalizationPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiLocalization.cs");

        string uiConfig = File.ReadAllText(uiConfigPath);
        string uiLocalization = File.ReadAllText(uiLocalizationPath);

        string[] sections =
        [
            "GeneralMode",
            "AnkiReview",
            "LearningPace",
            "RewardOnly",
            "RewardStrength",
            "RelicRewards",
            "RelicPoolAdvanced",
            "DisplayHints",
            "AdvancedDiagnostics"
        ];

        Assert.Contains("public enum AnkiSpireLinkSettingsPage", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigSection(\"SettingsPage\")]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static AnkiSpireLinkSettingsPage SettingsPage", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRecommendedSettingsPageVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRecommendedAnkiReviewSettingsVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("private static bool IsRecommendedRewardOnlySettingsVisible()", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRecommendedOrRewardsRewardOnlySettingsVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRecommendedAnkiReviewOrDiagnosticsSettingsVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigButton(\"RefreshAnkiDeckListButton\")]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("client.DeckNamesAsync", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRewardsSettingsPageVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static RewardPresetProfile RewardPresetToApply", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigButton(\"ApplyRewardPresetProfileButton\")]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("RewardProfilePolicy.PresetFor", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRewardsAnkiReviewSettingsVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRewardsCustomAnkiAgainSettingsVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRewardsCustomAnkiHardSettingsVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRewardsCustomAnkiGoodSettingsVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRewardsCustomAnkiEasySettingsVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRewardsRewardOnlySettingsVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRewardsCustomRewardOnlySettingsVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRelicsSettingsPageVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRelicsWeightedRelicModeAdvancedVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRelicsRelicIdFilterAdvancedVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsDiagnosticsSettingsPageVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsDiagnosticsAnkiReviewAdvancedSettingsVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsDiagnosticsWindowFocusAdvancedSettingsVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("SettingsPage = AnkiSpireLinkSettingsPage.Recommended;", uiConfig, StringComparison.Ordinal);

        foreach (string section in sections)
        {
            Assert.Contains($"[ConfigSection(\"{section}\")]", uiConfig, StringComparison.Ordinal);
        }

        Assert.Contains("设置页面", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("推荐设置", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("奖励编辑", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("遗物高级", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("诊断排错", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("总开关与玩法模式", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("Anki 答题设置", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("学习节奏", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("仅奖励玩法", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("奖励强度", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("选择奖励预设", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("应用选中奖励预设", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("刷新 Anki 牌组列表", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("复制真实牌组名", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("学习优先", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("平衡", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("爽玩", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("硬核", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("遗物奖励", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("遗物池高级", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("显示与提示", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("诊断与高级", uiLocalization, StringComparison.Ordinal);
    }

    [Fact]
    public void ConfigMenuHidesExpertControlsBehindAdvancedSettingsToggle()
    {
        string root = FindRepositoryRoot();
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string uiLocalizationPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiLocalization.cs");

        string uiConfig = File.ReadAllText(uiConfigPath);
        string uiLocalization = File.ReadAllText(uiLocalizationPath);

        Assert.Contains("private static bool showAdvancedSettings;", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static bool ShowAdvancedSettings", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRelicsWeightedRelicModeAdvancedVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsRelicsRelicIdFilterAdvancedVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsDiagnosticsAnkiReviewAdvancedSettingsVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("[ConfigVisibleIf(nameof(IsDiagnosticsWindowFocusAdvancedSettingsVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("IsRelicsSettingsPageVisible() && ShowAdvancedSettings && IsWeightedRelicModeVisible()", uiConfig, StringComparison.Ordinal);
        Assert.Contains("IsRelicsSettingsPageVisible() && ShowAdvancedSettings && IsRelicIdFilterVisible()", uiConfig, StringComparison.Ordinal);
        Assert.Contains("IsDiagnosticsSettingsPageVisible() && ShowAdvancedSettings && IsAnkiReviewModeVisible()", uiConfig, StringComparison.Ordinal);
        Assert.Contains("IsDiagnosticsSettingsPageVisible() && ShowAdvancedSettings;", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ShowAdvancedSettings = false;", uiConfig, StringComparison.Ordinal);

        Assert.Contains("显示高级设置", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("普通使用保持关闭", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("遗物权重", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("窗口/进程名", uiLocalization, StringComparison.Ordinal);
    }

    [Fact]
    public void BaseLibConfigMenuIsGroupedByPlayerFacingWorkflow()
    {
        string root = FindRepositoryRoot();
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string uiLocalizationPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiLocalization.cs");

        string uiConfig = File.ReadAllText(uiConfigPath);
        string uiLocalization = File.ReadAllText(uiLocalizationPath);

        string[] playerSections =
        [
            "GeneralMode",
            "AnkiReview",
            "LearningPace",
            "RewardOnly",
            "RewardStrength",
            "RelicRewards",
            "RelicPoolAdvanced",
            "DisplayHints",
            "AdvancedDiagnostics"
        ];

        foreach (string section in playerSections)
        {
            Assert.Contains($"[ConfigSection(\"{section}\")]", uiConfig, StringComparison.Ordinal);
        }

        string[] retiredEngineeringSections =
        [
            "AnkiReviewCustomRewards",
            "RewardOnlyCustom",
            "CardRewards",
            "RewardDisplay",
            "Basic",
            "RewardRules",
            "DisplayPace",
            "RelicSettings",
            "WindowFocus",
            "DiagnosticsHelp"
        ];

        foreach (string section in retiredEngineeringSections)
        {
            Assert.DoesNotContain($"[ConfigSection(\"{section}\")]", uiConfig, StringComparison.Ordinal);
        }

        Assert.Contains("总开关与玩法模式", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("Anki 答题设置", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("学习节奏", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("仅奖励玩法", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("奖励强度", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("遗物奖励", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("遗物池高级", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("显示与提示", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("诊断与高级", uiLocalization, StringComparison.Ordinal);

        Assert.True(
            uiConfig.IndexOf("[ConfigSection(\"RewardStrength\")]", StringComparison.Ordinal)
                < uiConfig.IndexOf("public static bool UseCustomAnkiReviewRewards", StringComparison.Ordinal),
            "Anki custom reward controls should stay inside the 奖励强度 workflow.");
        Assert.True(
            uiConfig.IndexOf("[ConfigSection(\"RewardStrength\")]", StringComparison.Ordinal)
                < uiConfig.IndexOf("public static int AnkiGoodRelicChancePercent", StringComparison.Ordinal),
            "Anki per-ease relic chance controls should stay with the matching Anki reward editor.");
        Assert.True(
            uiConfig.IndexOf("[ConfigSection(\"RewardOnly\")]", StringComparison.Ordinal)
                < uiConfig.IndexOf("public static int CustomRewardMultiplier", StringComparison.Ordinal),
            "Reward-only custom reward controls should stay inside the 仅奖励玩法 workflow.");
        Assert.True(
            uiConfig.IndexOf("[ConfigSection(\"LearningPace\")]", StringComparison.Ordinal)
                < uiConfig.IndexOf("public static int MaxAnkiReviewsPerCombat", StringComparison.Ordinal),
            "Review pace controls should live in 学习节奏, not display settings.");
        Assert.True(
            uiConfig.IndexOf("[ConfigSection(\"RelicRewards\")]", StringComparison.Ordinal)
                < uiConfig.IndexOf("public static int AnkiReviewRelicChancePercent", StringComparison.Ordinal),
            "Relic chance controls should live in 遗物奖励, not general reward rules.");
        Assert.True(
            uiConfig.IndexOf("[ConfigSection(\"RelicPoolAdvanced\")]", StringComparison.Ordinal)
                < uiConfig.IndexOf("public static string ForcedRelicIds", StringComparison.Ordinal),
            "Relic ID filters should live in 遗物池高级.");
        Assert.True(
            uiConfig.IndexOf("[ConfigSection(\"DisplayHints\")]", StringComparison.Ordinal)
                < uiConfig.IndexOf("public static bool ShowRewardMessages", StringComparison.Ordinal),
            "Reward/status message controls should live in 显示与提示.");
        Assert.True(
            uiConfig.IndexOf("public static async void RefreshAnkiDeckList", StringComparison.Ordinal)
                > uiConfig.IndexOf("public static string DeckName", StringComparison.Ordinal)
                && uiConfig.IndexOf("public static async void RefreshAnkiDeckList", StringComparison.Ordinal)
                < uiConfig.IndexOf("public static async void TestAnkiConnect", StringComparison.Ordinal),
            "The Anki deck-list refresh button should sit directly near the fixed deck-name field.");
        Assert.True(
            uiConfig.IndexOf("public static async void TestAnkiConnect", StringComparison.Ordinal)
                < uiConfig.IndexOf("[ConfigSection(\"LearningPace\")]", StringComparison.Ordinal),
            "The AnkiConnect test button should stay near Anki connection settings.");
        Assert.True(
            uiConfig.IndexOf("public static void ShowRewardOnlyRules", StringComparison.Ordinal)
                < uiConfig.IndexOf("[ConfigSection(\"RewardStrength\")]", StringComparison.Ordinal),
            "The reward-only explanation button should stay near reward-only mode.");
        Assert.True(
            uiConfig.IndexOf("public static void ShowAnkiRewardRules", StringComparison.Ordinal)
                < uiConfig.IndexOf("[ConfigSection(\"RelicRewards\")]", StringComparison.Ordinal),
            "The Anki reward explanation button should stay near Anki reward controls.");
        Assert.True(
            uiConfig.IndexOf("public static void ShowRelicRewardRules", StringComparison.Ordinal)
                < uiConfig.IndexOf("[ConfigSection(\"RelicPoolAdvanced\")]", StringComparison.Ordinal),
            "The relic reward explanation button should stay near relic probability controls.");
        Assert.True(
            uiConfig.IndexOf("public static void ExportRelicIdList", StringComparison.Ordinal)
                > uiConfig.IndexOf("[ConfigSection(\"RelicPoolAdvanced\")]", StringComparison.Ordinal),
            "The relic ID export button should stay near relic ID filters.");
    }

    [Fact]
    public void BaseLibConfigMenuShowsTopSummaryAndHumanReadableAnkiTroubleshooting()
    {
        string root = FindRepositoryRoot();
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string uiLocalizationPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiLocalization.cs");

        string uiConfig = File.ReadAllText(uiConfigPath);
        string uiLocalization = File.ReadAllText(uiLocalizationPath);

        int generalModeIndex = uiConfig.IndexOf("[ConfigSection(\"GeneralMode\")]", StringComparison.Ordinal);
        int currentSettingsSummaryIndex = uiConfig.IndexOf("public static string CurrentSettingsSummary", StringComparison.Ordinal);
        int quickStartHintIndex = uiConfig.IndexOf("public static string QuickStartHint", StringComparison.Ordinal);
        int showRulesIndex = uiConfig.IndexOf("public static void ShowCurrentRewardRules", StringComparison.Ordinal);

        Assert.True(generalModeIndex >= 0, "GeneralMode section should exist.");
        Assert.True(currentSettingsSummaryIndex > generalModeIndex, "The current settings summary should appear at the top of GeneralMode.");
        Assert.True(quickStartHintIndex > currentSettingsSummaryIndex, "The quick-start hint should sit directly under the current summary.");
        Assert.True(showRulesIndex > quickStartHintIndex, "The current rules button should come after the top summary and hint.");

        Assert.Contains("BuildCurrentSettingsSummary", uiConfig, StringComparison.Ordinal);
        Assert.Contains("当前模式：", uiConfig, StringComparison.Ordinal);
        Assert.Contains("牌组：", uiConfig, StringComparison.Ordinal);
        Assert.Contains("每场：", uiConfig, StringComparison.Ordinal);
        Assert.Contains("每回合：", uiConfig, StringComparison.Ordinal);
        Assert.Contains("Good：", uiConfig, StringComparison.Ordinal);
        Assert.Contains("Easy：", uiConfig, StringComparison.Ordinal);
        Assert.Contains("遗物概率：", uiConfig, StringComparison.Ordinal);
        Assert.Contains("首次使用推荐", uiConfig, StringComparison.Ordinal);

        Assert.Contains("AnkiConnectTroubleshootingMessage", uiConfig, StringComparison.Ordinal);
        Assert.Contains("可能原因", uiConfig, StringComparison.Ordinal);
        Assert.Contains("Anki 没打开", uiConfig, StringComparison.Ordinal);
        Assert.Contains("AnkiConnect 插件没安装", uiConfig, StringComparison.Ordinal);
        Assert.Contains("防火墙", uiConfig, StringComparison.Ordinal);
        Assert.Contains("下一步", uiConfig, StringComparison.Ordinal);

        Assert.Contains("当前配置摘要", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("首次使用推荐", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("只改“出牌触发模式”和“固定牌组名称”", uiLocalization, StringComparison.Ordinal);
    }

    [Fact]
    public void RewardEditorShowsActiveAnkiGradeSummaryBeforeGradeSpecificSliders()
    {
        string root = FindRepositoryRoot();
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string uiLocalizationPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiLocalization.cs");

        string uiConfig = File.ReadAllText(uiConfigPath);
        string uiLocalization = File.ReadAllText(uiLocalizationPath);

        int useCustomIndex = uiConfig.IndexOf("public static bool UseCustomAnkiReviewRewards", StringComparison.Ordinal);
        int guideIndex = uiConfig.IndexOf("public static string AnkiRewardEditorGuide", StringComparison.Ordinal);
        int editEaseIndex = uiConfig.IndexOf("public static AnkiEase AnkiRewardEditEase", StringComparison.Ordinal);
        int summaryIndex = uiConfig.IndexOf("public static string ActiveAnkiRewardEditorSummary", StringComparison.Ordinal);
        int firstRelicSliderIndex = uiConfig.IndexOf("public static int AnkiAgainRelicChancePercent", StringComparison.Ordinal);

        Assert.True(useCustomIndex > 0, "The custom Anki reward switch should exist.");
        Assert.True(guideIndex > useCustomIndex, "The reward editor guide should sit directly under the custom reward switch.");
        Assert.True(editEaseIndex > guideIndex, "The grade selector should sit after the guide.");
        Assert.True(summaryIndex > editEaseIndex, "The active grade summary should sit directly under the grade selector.");
        Assert.True(firstRelicSliderIndex > summaryIndex, "Grade-specific relic and reward sliders should appear after the active grade summary.");

        Assert.Contains("[ConfigVisibleIf(nameof(IsRewardsAnkiReviewSettingsVisible))]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("get => BuildActiveAnkiRewardEditorSummary();", uiConfig, StringComparison.Ordinal);
        Assert.Contains("当前正在编辑", uiConfig, StringComparison.Ordinal);
        Assert.Contains("四档独立保存", uiConfig, StringComparison.Ordinal);
        Assert.Contains("CurrentAnkiRelicChancePercentFor(AnkiRewardEditEase)", uiConfig, StringComparison.Ordinal);
        Assert.Contains("FriendlyEase(AnkiRewardEditEase)", uiConfig, StringComparison.Ordinal);

        Assert.Contains("奖励编辑提示", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("当前 Anki 档位摘要", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("改 Hard 不会改 Good", uiLocalization, StringComparison.Ordinal);
        Assert.Contains("遗物概率和固定奖励都会按当前档位单独保存", uiLocalization, StringComparison.Ordinal);
    }

    [Fact]
    public void PlayerFacingHelpNoLongerMentionsRemovedNumericMultiplierMode()
    {
        string root = FindRepositoryRoot();
        string[] playerFacingFiles =
        [
            Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs"),
            Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiLocalization.cs"),
            Path.Combine(root, "README.md"),
            Path.Combine(root, "使用说明.md"),
            Path.Combine(root, "完整中文操作说明书.md"),
            Path.Combine(root, "packaging", "windows-one-click", "00-先看这个-安装步骤.txt"),
            Path.Combine(root, "packaging", "windows-one-click", "使用说明-中文.txt")
        ];

        foreach (string file in playerFacingFiles)
        {
            Assert.DoesNotContain("数值倍率", File.ReadAllText(file), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void DesktopFocusControllerSupportsMacAndWindowsWithoutCrossCallingTools()
    {
        string root = FindRepositoryRoot();
        string controllerPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "DesktopApplicationController.cs");

        Assert.True(File.Exists(controllerPath), "DesktopApplicationController.cs should own cross-platform focus switching.");

        string source = File.ReadAllText(controllerPath);
        Assert.Contains("OperatingSystem.IsMacOS()", source, StringComparison.Ordinal);
        Assert.Contains("OperatingSystem.IsWindows()", source, StringComparison.Ordinal);
        Assert.Contains("MacFocusScript(applicationName, processName)", source, StringComparison.Ordinal);
        Assert.Contains("\"/usr/bin/osascript\"", source, StringComparison.Ordinal);
        Assert.Contains("tell application", source, StringComparison.Ordinal);
        Assert.Contains("to activate", source, StringComparison.Ordinal);
        Assert.Contains("FocusCommandTimeout", source, StringComparison.Ordinal);
        Assert.Contains("Task.WhenAny", source, StringComparison.Ordinal);
        Assert.Contains("TryKillProcess(process)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("System Events", source, StringComparison.Ordinal);
        Assert.Contains("\"/usr/bin/open\"", source, StringComparison.Ordinal);
        Assert.Contains("\"powershell.exe\"", source, StringComparison.Ordinal);
        Assert.Contains("WScript.Shell", source, StringComparison.Ordinal);
        Assert.Contains("AppActivate", source, StringComparison.Ordinal);
        Assert.Contains("Get-Process -Name", source, StringComparison.Ordinal);
        Assert.Contains("MainWindowHandle -ne 0", source, StringComparison.Ordinal);
        Assert.Contains("WindowsFocusScript(applicationName, processName)", source, StringComparison.Ordinal);
        Assert.Contains("SupportsFocusSwitching()", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DesktopFocusControllerEscapesWindowsScriptArguments()
    {
        string root = FindRepositoryRoot();
        string controllerPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "DesktopApplicationController.cs");
        string source = File.ReadAllText(controllerPath);

        Assert.Contains("EscapePowerShellSingleQuotedLiteral(string value)", source, StringComparison.Ordinal);
        Assert.Contains("EscapePowerShellSingleQuotedLiteral(applicationName)", source, StringComparison.Ordinal);
        Assert.Contains("EscapePowerShellSingleQuotedLiteral(WindowsProcessNameForLookup(processName))", source, StringComparison.Ordinal);
        Assert.Contains("WindowsProcessNameForLookup(string processName)", source, StringComparison.Ordinal);
        Assert.Contains("value.Replace(\"'\", \"''\", StringComparison.Ordinal)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void CoordinatorUsesDesktopFocusControllerInsteadOfMacOnlyController()
    {
        string root = FindRepositoryRoot();
        string coordinatorPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatReviewCoordinator.cs");
        string source = File.ReadAllText(coordinatorPath);

        Assert.Contains("new DesktopApplicationController", source, StringComparison.Ordinal);
        Assert.DoesNotContain("new MacApplicationController", source, StringComparison.Ordinal);
    }

    [Fact]
    public void RewardGatewayShowsConfigurableCombatBubbleAndCoordinatorPausesForReading()
    {
        string root = FindRepositoryRoot();
        string gatewayPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "Sts2GameRewardGateway.cs");
        string coordinatorPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatReviewCoordinator.cs");

        string gateway = File.ReadAllText(gatewayPath);
        string coordinator = File.ReadAllText(coordinatorPath);

        Assert.Contains("Sts2SpeechBubbleGateway.TryShow", gateway, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkConfig.Current.ShowRewardMessages", gateway, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkConfig.Current.RewardMessageSeconds", gateway, StringComparison.Ordinal);
        Assert.Contains("RewardMessageFormatter.Format", coordinator, StringComparison.Ordinal);
        Assert.Contains("RewardMessageFormatter.HistoryEntry", coordinator, StringComparison.Ordinal);
        Assert.Contains("RewardHistory.Add", coordinator, StringComparison.Ordinal);
        Assert.Contains("PauseAfterRewardDisplayAsync", coordinator, StringComparison.Ordinal);
        Assert.Contains("RewardDisplayPauseMilliseconds", coordinator, StringComparison.Ordinal);
    }

    [Fact]
    public void SpeechBubblesAreAttachedToTheCombatVfxContainer()
    {
        string root = FindRepositoryRoot();
        string helperPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "Sts2SpeechBubbleGateway.cs");
        string rewardGatewayPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "Sts2GameRewardGateway.cs");
        string statusGatewayPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "Sts2StatusMessageGateway.cs");

        Assert.True(File.Exists(helperPath), "NSpeechBubbleVfx.Create only instantiates a node; the mod must add it to the combat VFX container.");

        string helper = File.ReadAllText(helperPath);
        string rewardGateway = File.ReadAllText(rewardGatewayPath);
        string statusGateway = File.ReadAllText(statusGatewayPath);

        Assert.Contains("NSpeechBubbleVfx.Create", helper, StringComparison.Ordinal);
        Assert.Contains("NCombatRoom.Instance", helper, StringComparison.Ordinal);
        Assert.Contains("CombatVfxContainer", helper, StringComparison.Ordinal);
        Assert.Contains("GodotTreeExtensions.AddChildSafely", helper, StringComparison.Ordinal);
        Assert.DoesNotContain("NSpeechBubbleVfx.Create", rewardGateway, StringComparison.Ordinal);
        Assert.DoesNotContain("NSpeechBubbleVfx.Create", statusGateway, StringComparison.Ordinal);
        Assert.Contains("Sts2SpeechBubbleGateway.TryShow", rewardGateway, StringComparison.Ordinal);
        Assert.Contains("Sts2SpeechBubbleGateway.TryShow", statusGateway, StringComparison.Ordinal);
    }

    [Fact]
    public void RewardSummaryPowerShowsAnkiRewardsInTheCreatureStatusBarWithoutGameplayHooks()
    {
        string root = FindRepositoryRoot();
        string powerPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiRewardSummaryPower.cs");
        string trackerPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiRewardStatusTracker.cs");
        string coordinatorPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatReviewCoordinator.cs");
        string hookPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatHookModel.cs");
        string localizationPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiLocalization.cs");

        Assert.True(File.Exists(powerPath), "The mod should expose a native STS2 power so rewards can be seen in the creature status bar.");
        Assert.True(File.Exists(trackerPath), "Reward status bookkeeping should stay outside reward application.");

        string power = File.ReadAllText(powerPath);
        string tracker = File.ReadAllText(trackerPath);
        string coordinator = File.ReadAllText(coordinatorPath);
        string hook = File.ReadAllText(hookPath);
        string localization = File.ReadAllText(localizationPath);

        Assert.Contains("public sealed class AnkiRewardSummaryPower : CustomPowerModel", power, StringComparison.Ordinal);
        Assert.Contains("IAddDumbVariablesToPowerDescription", power, StringComparison.Ordinal);
        Assert.Contains("public AnkiRewardSummaryPower()", power, StringComparison.Ordinal);
        Assert.Contains("CustomPackedIconPath", power, StringComparison.Ordinal);
        Assert.Contains("CustomBigIconPath", power, StringComparison.Ordinal);
        Assert.Contains("BaseLib/images/powers/baselib-power_temp_up.png", power, StringComparison.Ordinal);
        Assert.Contains("PowerLoc", power, StringComparison.Ordinal);
        Assert.Contains("AnkiRewardStatusTracker.GetSnapshot", power, StringComparison.Ordinal);
        Assert.Contains("AnkiRewardTurnCount", power, StringComparison.Ordinal);
        Assert.Contains("AnkiRewardRecent", power, StringComparison.Ordinal);
        Assert.Contains("PowerType.None", power, StringComparison.Ordinal);
        Assert.Contains("PowerStackType.Counter", power, StringComparison.Ordinal);
        Assert.Contains("ShouldPlayVfx => false", power, StringComparison.Ordinal);
        Assert.Contains("PowerCmd.Apply<AnkiRewardSummaryPower>", tracker, StringComparison.Ordinal);
        Assert.Contains("AnkiRewardStatusSnapshot", tracker, StringComparison.Ordinal);
        Assert.Contains("RecentForTooltip", tracker, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkConfig.Current.ShowRewardStatusPower", tracker, StringComparison.Ordinal);
        Assert.Contains("AnkiRewardStatusTracker.RecordAsync", coordinator, StringComparison.Ordinal);
        Assert.Contains("AnkiRewardStatusTracker.ClearCombat", coordinator, StringComparison.Ordinal);
        Assert.Contains("AnkiRewardStatusTracker.ResetTurn", hook, StringComparison.Ordinal);
        Assert.Contains("GetTable(\"powers\").MergeWith", localization, StringComparison.Ordinal);
        Assert.Contains("Anki 奖励记录", localization, StringComparison.Ordinal);
    }

    [Fact]
    public void CoordinatorAppliesConfigurableLearningPaceLimits()
    {
        string root = FindRepositoryRoot();
        string coordinatorPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatReviewCoordinator.cs");
        string hookPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatHookModel.cs");

        string coordinator = File.ReadAllText(coordinatorPath);
        string hook = File.ReadAllText(hookPath);

        Assert.Contains("ReviewPaceLimiter", coordinator, StringComparison.Ordinal);
        Assert.Contains("PaceLimiter.BlockReason", coordinator, StringComparison.Ordinal);
        Assert.Contains("MaxAnkiReviewsPerCombat", coordinator, StringComparison.Ordinal);
        Assert.Contains("LimitAnkiToOncePerTurn", coordinator, StringComparison.Ordinal);
        Assert.Contains("PaceLimiter.RecordAcceptedReview", coordinator, StringComparison.Ordinal);
        Assert.Contains("PaceLimiter.ForgetAcceptedReview", coordinator, StringComparison.Ordinal);
        Assert.Contains("PaceLimiter.ResetTurn", coordinator, StringComparison.Ordinal);
        Assert.Contains("PaceLimiter.ResetCombat", coordinator, StringComparison.Ordinal);
        Assert.Contains("ResetTurnPace", hook, StringComparison.Ordinal);
    }

    [Fact]
    public void CoordinatorShowsPlayerFacingAnkiStatusBubblesForStartFailureAndSkippedCards()
    {
        string root = FindRepositoryRoot();
        string coordinatorPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatReviewCoordinator.cs");
        string statusGatewayPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "Sts2StatusMessageGateway.cs");
        string formatterPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Adapters", "StatusMessageFormatter.cs");

        Assert.True(File.Exists(statusGatewayPath), "Status bubbles should be isolated from reward application.");
        Assert.True(File.Exists(formatterPath), "Status text should be formatted in a testable adapter.");

        string coordinator = File.ReadAllText(coordinatorPath);
        string statusGateway = File.ReadAllText(statusGatewayPath);
        string formatter = File.ReadAllText(formatterPath);

        Assert.Contains("StatusMessageFormatter.StartingReview", coordinator, StringComparison.Ordinal);
        Assert.Contains("StatusMessageFormatter.Failure", coordinator, StringComparison.Ordinal);
        Assert.Contains("StatusMessageFormatter.Skipped", coordinator, StringComparison.Ordinal);
        Assert.Contains("StatusMessageFormatter.Accepted", coordinator, StringComparison.Ordinal);
        Assert.Contains("Sts2StatusMessageGateway.TryShowForCard", coordinator, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkConfig.Current.ShowStatusMessages", statusGateway, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkConfig.Current.StatusMessageSeconds", statusGateway, StringComparison.Ordinal);
        Assert.Contains("Sts2SpeechBubbleGateway.TryShow", statusGateway, StringComparison.Ordinal);
        Assert.Contains("AnkiConnect 未响应", formatter, StringComparison.Ordinal);
        Assert.Contains("没有检测到当前复习卡", formatter, StringComparison.Ordinal);
    }

    [Fact]
    public void RewardOnlyModeQueuesRewardsBeforeAnyAnkiConnectSession()
    {
        string root = FindRepositoryRoot();
        string coordinator = File.ReadAllText(Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatReviewCoordinator.cs"));
        string config = File.ReadAllText(Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkConfig.cs"));
        string formatter = File.ReadAllText(Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Adapters", "StatusMessageFormatter.cs"));

        int rewardOnlyBranch = coordinator.IndexOf("TriggerMode is AnkiTriggerMode.RewardOnly", StringComparison.Ordinal);
        int ankiTransportCreation = coordinator.IndexOf("using HttpAnkiConnectTransport transport", StringComparison.Ordinal);

        Assert.True(rewardOnlyBranch >= 0, "The coordinator should have an explicit reward-only branch.");
        Assert.True(ankiTransportCreation > rewardOnlyBranch, "Reward-only mode must return before creating AnkiConnect transport.");
        Assert.Contains("AcceptRewardOnlyReview", coordinator, StringComparison.Ordinal);
        Assert.Contains("StatusMessageFormatter.RewardOnlyAccepted", coordinator, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkDiagnostics.RecordSkipped", coordinator, StringComparison.Ordinal);
        Assert.Contains("public enum AnkiTriggerMode", config, StringComparison.Ordinal);
        Assert.Contains("不打开 Anki", formatter, StringComparison.Ordinal);
    }

    [Fact]
    public void ProjectFileHasWindowsBuildAndInstallDefaults()
    {
        string root = FindRepositoryRoot();
        string projectPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "AnkiSpireLinkSts2.Mod.csproj");
        string source = File.ReadAllText(projectPath);

        Assert.Contains("'$(OS)' == 'Windows_NT'", source, StringComparison.Ordinal);
        Assert.Contains("data_sts2_windows_x86_64", source, StringComparison.Ordinal);
        Assert.Contains("$(Sts2Path)/mods/", source, StringComparison.Ordinal);
        Assert.Contains("C:\\Program Files (x86)\\Steam\\steamapps\\common\\Slay the Spire 2", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ProjectCopiesDefaultConfigOnlyWhenMissing()
    {
        string root = FindRepositoryRoot();
        string projectPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "AnkiSpireLinkSts2.Mod.csproj");
        string source = File.ReadAllText(projectPath);
        string defaultConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "AnkiSpireLinkSts2.config");

        Assert.True(File.Exists(defaultConfigPath), "A fresh Windows/macOS install should receive a default config before first launch.");
        Assert.Contains("AnkiSpireLinkSts2.config", source, StringComparison.Ordinal);
        Assert.Contains("!Exists('$(ModsPath)$(ModId)/AnkiSpireLinkSts2.config')", source, StringComparison.Ordinal);
        Assert.Contains("!Exists('$(TargetDir)$(TargetName).pdb')", source, StringComparison.Ordinal);
        Assert.Contains("$(ModsPath)$(ModId)/$(TargetName).pdb", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DefaultConfigFileUsesCurrentSchemaAndDoesNotShowLegacyFields()
    {
        string root = FindRepositoryRoot();
        string defaultConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "AnkiSpireLinkSts2.config");
        string source = File.ReadAllText(defaultConfigPath);

        using JsonDocument document = JsonDocument.Parse(source);
        JsonElement rootElement = document.RootElement;
        Assert.Equal(4, rootElement.GetProperty("ConfigSchemaVersion").GetInt32());
        Assert.Equal(8, rootElement.GetProperty("AnkiReviewRelicChancePercent").GetInt32());
        Assert.Equal(8, rootElement.GetProperty("AnkiAgainRelicChancePercent").GetInt32());
        Assert.Equal(8, rootElement.GetProperty("AnkiHardRelicChancePercent").GetInt32());
        Assert.Equal(8, rootElement.GetProperty("AnkiGoodRelicChancePercent").GetInt32());
        Assert.Equal(8, rootElement.GetProperty("AnkiEasyRelicChancePercent").GetInt32());
        Assert.Equal(8, rootElement.GetProperty("RewardOnlyLightPracticeRelicChancePercent").GetInt32());
        Assert.Equal(8, rootElement.GetProperty("RewardOnlyStableResourcesRelicChancePercent").GetInt32());
        Assert.Equal(8, rootElement.GetProperty("RewardOnlyCardBurstRelicChancePercent").GetInt32());
        Assert.Equal(8, rootElement.GetProperty("RewardOnlyTreasureRushRelicChancePercent").GetInt32());
        Assert.Equal(8, rootElement.GetProperty("RewardOnlyCustomRelicChancePercent").GetInt32());
        Assert.DoesNotContain("\"RewardOnlyEase\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"RandomRelicChancePercent\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"RelicChanceMultiplierPercent\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"RewardOnlyRelicChancePercent\"", source, StringComparison.Ordinal);
    }

    [Fact]
    public void WindowsOneClickInstallerInstallsBundledBaseLibAndPreservesUserConfig()
    {
        string root = FindRepositoryRoot();
        string installerPath = Path.Combine(root, "packaging", "windows-one-click", "Install-AnkiSpireLinkSts2.ps1");
        string launcherPath = Path.Combine(root, "packaging", "windows-one-click", "Install-AnkiSpireLinkSts2.bat");
        string healthCheckPath = Path.Combine(root, "packaging", "windows-one-click", "Check-AnkiSpireLinkSts2.ps1");
        string healthCheckLauncherPath = Path.Combine(root, "packaging", "windows-one-click", "Check-AnkiSpireLinkSts2.bat");
        string diagnosticReportPath = Path.Combine(root, "packaging", "windows-one-click", "Export-AnkiSpireLinkSts2-DiagnosticReport.ps1");
        string diagnosticReportLauncherPath = Path.Combine(root, "packaging", "windows-one-click", "导出诊断报告.bat");
        string startHerePath = Path.Combine(root, "packaging", "windows-one-click", "00-先看这个-安装步骤.txt");
        string readmePath = Path.Combine(root, "packaging", "windows-one-click", "使用说明-中文.txt");

        Assert.True(File.Exists(installerPath), "The Windows one-click package should include a PowerShell installer.");
        Assert.True(File.Exists(launcherPath), "The Windows one-click package should include a double-click .bat launcher.");
        Assert.True(File.Exists(healthCheckPath), "The Windows one-click package should include a PowerShell health check.");
        Assert.True(File.Exists(healthCheckLauncherPath), "The Windows one-click package should include a double-click health check launcher.");
        Assert.True(File.Exists(diagnosticReportPath), "The Windows one-click package should include a PowerShell diagnostic report exporter.");
        Assert.True(File.Exists(diagnosticReportLauncherPath), "The Windows one-click package should include a Chinese double-click diagnostic report launcher.");
        Assert.True(File.Exists(startHerePath), "The Windows one-click package should include a first-file Chinese step-by-step guide.");
        Assert.True(File.Exists(readmePath), "The Windows one-click package should include a local usage note.");

        string installer = File.ReadAllText(installerPath);
        string launcher = File.ReadAllText(launcherPath);
        string healthCheck = File.ReadAllText(healthCheckPath);
        string healthCheckLauncher = File.ReadAllText(healthCheckLauncherPath);
        string diagnosticReport = File.ReadAllText(diagnosticReportPath);
        string diagnosticReportLauncher = File.ReadAllText(diagnosticReportLauncherPath);
        string startHere = File.ReadAllText(startHerePath);
        string readme = File.ReadAllText(readmePath);

        Assert.Contains("$ModId = \"AnkiSpireLinkSts2\"", installer, StringComparison.Ordinal);
        Assert.Contains("libraryfolders.vdf", installer, StringComparison.Ordinal);
        Assert.Contains("SlayTheSpire2.exe", installer, StringComparison.Ordinal);
        Assert.Contains("data_sts2_windows_x86_64", installer, StringComparison.Ordinal);
        Assert.Contains("BaseLib.dll", installer, StringComparison.Ordinal);
        Assert.Contains("BaseLib.json", installer, StringComparison.Ordinal);
        Assert.Contains("BaseLib.pck", installer, StringComparison.Ordinal);
        Assert.Contains("BaseLib already installed; keeping existing folder.", installer, StringComparison.Ordinal);
        Assert.Contains("Keeping existing config", installer, StringComparison.Ordinal);
        Assert.Contains("$ModId.config", installer, StringComparison.Ordinal);
        Assert.Contains("while (Test-Path -LiteralPath $backupPath)", installer, StringComparison.Ordinal);
        Assert.Contains("foreach ($file in (Get-ChildItem -LiteralPath $PayloadModPath -File))", installer, StringComparison.Ordinal);
        Assert.Contains("foreach ($file in (Get-ChildItem -LiteralPath $PayloadBaseLibPath -File))", installer, StringComparison.Ordinal);
        Assert.Contains("continue", installer, StringComparison.Ordinal);
        Assert.DoesNotContain("Get-ChildItem -LiteralPath $PayloadModPath -File | ForEach-Object", installer, StringComparison.Ordinal);
        Assert.Contains("Read-Host", installer, StringComparison.Ordinal);
        Assert.Contains("Start-Process", installer, StringComparison.Ordinal);
        Assert.Contains("-Verb RunAs", installer, StringComparison.Ordinal);
        Assert.Contains("Remove-Item", installer, StringComparison.Ordinal);
        Assert.Contains("Check-AnkiSpireLinkSts2.bat", installer, StringComparison.Ordinal);
        Assert.Contains("-ExecutionPolicy Bypass", launcher, StringComparison.Ordinal);
        Assert.Contains("-ExecutionPolicy Bypass", healthCheckLauncher, StringComparison.Ordinal);
        Assert.Contains("-ExecutionPolicy Bypass", diagnosticReportLauncher, StringComparison.Ordinal);
        Assert.Contains("Invoke-RestMethod", healthCheck, StringComparison.Ordinal);
        Assert.Contains("127.0.0.1:8765", healthCheck, StringComparison.Ordinal);
        Assert.Contains("ConvertFrom-Json", healthCheck, StringComparison.Ordinal);
        Assert.Contains("TriggerMode", healthCheck, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyMode", healthCheck, StringComparison.Ordinal);
        Assert.Contains("CardResolution=NativeEchoStyle", healthCheck, StringComparison.Ordinal);
        Assert.Contains("RewardDeliveryTiming", healthCheck, StringComparison.Ordinal);
        Assert.Contains("ConfigSchemaVersion", healthCheck, StringComparison.Ordinal);
        Assert.Contains("AnkiReviewRelicChancePercent", healthCheck, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyModeFallbackRelicChancePercent", healthCheck, StringComparison.Ordinal);
        Assert.Contains("Current play flow:", healthCheck, StringComparison.Ordinal);
        Assert.Contains("Current mode relic chance:", healthCheck, StringComparison.Ordinal);
        Assert.Contains("Gold and relic rewards will be queued into the post-combat reward screen.", healthCheck, StringComparison.Ordinal);
        Assert.Contains("RelicRewardMode", healthCheck, StringComparison.Ordinal);
        Assert.Contains("ForcedRelicIds", healthCheck, StringComparison.Ordinal);
        Assert.Contains("AllowedRelicIds", healthCheck, StringComparison.Ordinal);
        Assert.Contains("BlockedRelicIds", healthCheck, StringComparison.Ordinal);
        Assert.Contains("Custom relic ID rules are configured but RelicRewardMode is Disabled.", healthCheck, StringComparison.Ordinal);
        Assert.Contains("Custom relic ID rules are configured but the current mode relic chance is 0%.", healthCheck, StringComparison.Ordinal);
        Assert.Contains("Reward and status speech bubbles are both disabled.", healthCheck, StringComparison.Ordinal);
        Assert.Contains("MaxAnkiReviewsPerCombat", healthCheck, StringComparison.Ordinal);
        Assert.Contains("LimitAnkiToOncePerTurn", healthCheck, StringComparison.Ordinal);
        Assert.Contains("Loaded mod manifest AnkiSpireLinkSts2", healthCheck, StringComparison.Ordinal);
        Assert.Contains("Registered BaseLib config panel for Anki Spire Link 2", healthCheck, StringComparison.Ordinal);
        Assert.Contains("Manual card play patch prefixes installed: TryManualPlay=1, NCardPlay.TryPlayCard=1", healthCheck, StringComparison.Ordinal);
        Assert.Contains("Compress-Archive", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkSts2-DiagnosticReport", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkSts2.config", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("godot.log", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("BaseLib.dll", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkSts2.dll", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("Invoke-RestMethod", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyMode", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("CardResolution=NativeEchoStyle", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("RewardDeliveryTiming", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("ConfigSchemaVersion", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("AnkiReviewRelicChancePercent", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyModeFallbackRelicChancePercent", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("Current play flow:", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("$switchFocusToAnki = if ($null -ne $config.SwitchFocusToAnki) { $config.SwitchFocusToAnki } else { $true }", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("$focusMode = if ($switchFocusToAnki -eq $true)", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("Current mode relic chance:", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("Gold and relic rewards will be queued into the post-combat reward screen.", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("RelicRewardMode", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("ForcedRelicIds", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("AllowedRelicIds", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("BlockedRelicIds", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("Custom relic ID rules are configured but RelicRewardMode is Disabled.", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("奖励预设", startHere, StringComparison.Ordinal);
        Assert.Contains("学习优先", startHere, StringComparison.Ordinal);
        Assert.Contains("刷新 Anki 牌组列表", startHere, StringComparison.Ordinal);
        Assert.Contains("应用选中奖励预设", readme, StringComparison.Ordinal);
        Assert.Contains("自定义不会覆盖", readme, StringComparison.Ordinal);
        Assert.Contains("复制真实牌组名", readme, StringComparison.Ordinal);
        Assert.Contains("Custom relic ID rules are configured but the current mode relic chance is 0%.", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("Reward and status speech bubbles are both disabled.", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("Manual card play patch prefixes installed: TryManualPlay=1, NCardPlay.TryPlayCard=1", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("Hook loaded: TryManualPlay=", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("anki-related-lines.txt", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("Loaded mod manifest AnkiSpireLinkSts2", diagnosticReport, StringComparison.Ordinal);
        Assert.Contains("不要直接在压缩包预览里运行", startHere, StringComparison.Ordinal);
        Assert.Contains("Check-AnkiSpireLinkSts2.bat", startHere, StringComparison.Ordinal);
        Assert.Contains("导出诊断报告.bat", startHere, StringComparison.Ordinal);
        Assert.Contains("最近一次未触发原因", startHere, StringComparison.Ordinal);
        Assert.Contains("导出遗物 ID 清单", startHere, StringComparison.Ordinal);
        Assert.Contains("anki-related-lines.txt", startHere, StringComparison.Ordinal);
        Assert.Contains("第一次测试顺序", startHere, StringComparison.Ordinal);
        Assert.Contains("默认不限制你的答题时间", startHere, StringComparison.Ordinal);
        Assert.Contains("如果主页模组配置里只看到 BaseLib", startHere, StringComparison.Ordinal);
        Assert.Contains("Manual card play patch prefixes installed", startHere, StringComparison.Ordinal);
        Assert.Contains("Check-AnkiSpireLinkSts2.bat", readme, StringComparison.Ordinal);
        Assert.Contains("导出诊断报告.bat", readme, StringComparison.Ordinal);
        Assert.Contains("最近一次未触发原因", readme, StringComparison.Ordinal);
        Assert.Contains("Anki 相关日志切片", readme, StringComparison.Ordinal);
        Assert.Contains("00-先看这个-安装步骤.txt", readme, StringComparison.Ordinal);
    }

    [Fact]
    public void WindowsOneClickPackageBuilderStagesModAndBaseLibPayloads()
    {
        string root = FindRepositoryRoot();
        string packageScriptPath = Path.Combine(root, "tools", "build-windows-one-click-package.sh");

        Assert.True(File.Exists(packageScriptPath), "The Windows one-click package should be reproducible.");

        string script = File.ReadAllText(packageScriptPath);

        Assert.Contains("AnkiSpireLinkSts2-Windows-OneClick-With-BaseLib.zip", script, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkSts2-windows-manual-install.zip", script, StringComparison.Ordinal);
        Assert.Contains("windows-manual-install", script, StringComparison.Ordinal);
        Assert.Contains("packaging/windows-one-click", script, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkSts2.Mod.csproj", script, StringComparison.Ordinal);
        Assert.Contains("-c Release", script, StringComparison.Ordinal);
        Assert.Contains("-t:Rebuild", script, StringComparison.Ordinal);
        Assert.Contains("/p:DebugType=none", script, StringComparison.Ordinal);
        Assert.Contains("/p:DebugSymbols=false", script, StringComparison.Ordinal);
        Assert.Contains("BaseLib.dll", script, StringComparison.Ordinal);
        Assert.Contains("BaseLib.json", script, StringComparison.Ordinal);
        Assert.Contains("BaseLib.pck", script, StringComparison.Ordinal);
        Assert.Contains("mods/BaseLib", script, StringComparison.Ordinal);
        Assert.Contains("mods/AnkiSpireLinkSts2", script, StringComparison.Ordinal);
        Assert.Contains("command -v python3", script, StringComparison.Ordinal);
        Assert.Contains("zipfile.ZipFile", script, StringComparison.Ordinal);
        Assert.Contains("ZipInfo.from_file", script, StringComparison.Ordinal);
        Assert.DoesNotContain("ditto -c -k", script, StringComparison.Ordinal);
    }

    [Fact]
    public void WindowsDiagnosticsNormalizeRelicChanceDefaultsLikeRuntimeConfig()
    {
        string root = FindRepositoryRoot();
        string packagePath = Path.Combine(root, "packaging", "windows-one-click");
        string healthCheck = File.ReadAllText(Path.Combine(packagePath, "Check-AnkiSpireLinkSts2.ps1"));
        string diagnosticReport = File.ReadAllText(Path.Combine(packagePath, "Export-AnkiSpireLinkSts2-DiagnosticReport.ps1"));

        foreach (string script in new[] { healthCheck, diagnosticReport })
        {
            Assert.Contains("function Normalize-IntegerRange", script, StringComparison.Ordinal);
            Assert.Contains("function Resolve-RandomRelicChancePercent", script, StringComparison.Ordinal);
            Assert.Contains("function Resolve-AnkiEaseRelicChancePercent", script, StringComparison.Ordinal);
            Assert.Contains("Normalize-IntegerRange $config.RelicChanceMultiplierPercent 100 0 1000", script, StringComparison.Ordinal);
            Assert.Contains("Normalize-IntegerRange $config.RandomRelicChancePercent 8 0 100", script, StringComparison.Ordinal);
            Assert.Contains("Normalize-IntegerRange $config.AnkiReviewRelicChancePercent $randomRelicChancePercent 0 100", script, StringComparison.Ordinal);
            Assert.Contains("Resolve-AnkiEaseRelicChancePercent $config.AnkiGoodRelicChancePercent $ankiReviewRelicChancePercent", script, StringComparison.Ordinal);
            Assert.Contains("Normalize-IntegerRange $config.RewardOnlyRelicChancePercent 8 0 100", script, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void ManualPlayGateDoesNotBlockSinglePlayerOnLocalContext()
    {
        string root = FindRepositoryRoot();
        string coordinatorPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatReviewCoordinator.cs");
        string source = File.ReadAllText(coordinatorPath);

        Assert.DoesNotContain("LocalContext.IsMine", source, StringComparison.Ordinal);
        Assert.Contains("owner is null", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ManualPlayGateUsesTheOwnerCombatStateFallback()
    {
        string root = FindRepositoryRoot();
        string coordinatorPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatReviewCoordinator.cs");
        string source = File.ReadAllText(coordinatorPath);

        Assert.Contains("HasCombatContext(card, owner)", source, StringComparison.Ordinal);
        Assert.Contains("card.CombatState is not null || owner.Creature.CombatState is not null", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ManualPlayGateLogsSkippedReasonsForLiveDiagnosis()
    {
        string root = FindRepositoryRoot();
        string coordinatorPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatReviewCoordinator.cs");
        string source = File.ReadAllText(coordinatorPath);

        Assert.Contains("Anki review gate skipped", source, StringComparison.Ordinal);
        Assert.Contains("ReviewBlockReason(card, target)", source, StringComparison.Ordinal);
        Assert.Contains("mod disabled", source, StringComparison.Ordinal);
        Assert.Contains("missing combat context", source, StringComparison.Ordinal);
        Assert.Contains("card cannot play selected target", source, StringComparison.Ordinal);
    }

    [Fact]
    public void DualPlayHooksDoNotOverwriteAcceptedStatusWithPendingSkipMessage()
    {
        string root = FindRepositoryRoot();
        string coordinatorPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatReviewCoordinator.cs");
        string source = File.ReadAllText(coordinatorPath);

        Assert.Contains("ShouldShowSkippedStatus(blockReason)", source, StringComparison.Ordinal);
        Assert.Contains("!string.Equals(blockReason, \"review already pending\", StringComparison.Ordinal)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void UiConfigDoesNotExposeInternalStateAsAPublicConfigProperty()
    {
        string root = FindRepositoryRoot();
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string source = File.ReadAllText(uiConfigPath);

        Assert.Contains("internal static AnkiSpireLinkUiConfig? ActiveConfig", source, StringComparison.Ordinal);
        Assert.DoesNotContain("public static AnkiSpireLinkUiConfig? ActiveConfig", source, StringComparison.Ordinal);
    }

    [Fact]
    public void StartupLogsWhetherTheManualPlayPatchWasInstalled()
    {
        string root = FindRepositoryRoot();
        string mainPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkSts2Main.cs");
        string source = File.ReadAllText(mainPath);

        Assert.Contains("Harmony.GetPatchInfo(manualPlayMethod)", source, StringComparison.Ordinal);
        Assert.Contains("Harmony.GetPatchInfo(uiPlayMethod)", source, StringComparison.Ordinal);
        Assert.Contains("Manual card play patch prefixes installed", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ManualPlayPatchHooksTheUiPlayGateBeforeTheInlineableCardModelMethod()
    {
        string root = FindRepositoryRoot();
        string patchPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiManualPlayPatch.cs");
        string source = File.ReadAllText(patchPath);

        Assert.Contains("[HarmonyPatch(typeof(NCardPlay), \"TryPlayCard\")]", source, StringComparison.Ordinal);
        Assert.Contains("__instance.CancelPlayCard();", source, StringComparison.Ordinal);
        Assert.Contains("AccessTools.PropertyGetter(typeof(NCardPlay), \"Card\")", source, StringComparison.Ordinal);
        Assert.Contains("CardFrom(__instance)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Postfix(NCardPlay __instance, bool __result)", source, StringComparison.Ordinal);
        Assert.Contains("private static void Postfix(CardModel __instance, bool __result)", source, StringComparison.Ordinal);
        Assert.Contains("ForgetPendingReview(__instance)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("__instance.Holder?.CardModel", source, StringComparison.Ordinal);
    }

    [Fact]
    public void CombatHookUsesOnlyNativeCardPlayCountForReviewedCardBoosts()
    {
        string root = FindRepositoryRoot();
        string hookPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatHookModel.cs");
        string coordinatorPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatReviewCoordinator.cs");
        string statMultiplierPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Core", "Cards", "CardStatMultiplier.cs");
        string oldGatePath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Core", "Gameplay", "CardPlayReviewGate.cs");
        string rewardPolicyPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Core", "Rewards", "RewardPolicy.cs");
        string hook = File.ReadAllText(hookPath);
        string coordinator = File.ReadAllText(coordinatorPath);
        string rewardPolicy = File.ReadAllText(rewardPolicyPath);

        Assert.False(File.Exists(statMultiplierPath));
        Assert.False(File.Exists(oldGatePath));
        Assert.DoesNotContain("ModifyDamageMultiplicative", hook, StringComparison.Ordinal);
        Assert.DoesNotContain("ModifyBlockMultiplicative", hook, StringComparison.Ordinal);
        Assert.DoesNotContain("ModifyXValue", hook, StringComparison.Ordinal);
        Assert.DoesNotContain("MultiplierFor", hook, StringComparison.Ordinal);
        Assert.DoesNotContain("MultiplierFor", coordinator, StringComparison.Ordinal);
        Assert.DoesNotContain("MultiplierFor", rewardPolicy, StringComparison.Ordinal);
        Assert.Contains("ModifyCardPlayCount", hook, StringComparison.Ordinal);
        Assert.Contains("AnkiCombatReviewCoordinator.ExtraPlayCountFor(card)", hook, StringComparison.Ordinal);
        Assert.Contains("pending.Reward.Multiplier - 1", coordinator, StringComparison.Ordinal);
        Assert.DoesNotContain("? 1", coordinator, StringComparison.Ordinal);
    }

    [Fact]
    public void CombatHookCanAddMultipleFreeCardResolutionsForReviewedCards()
    {
        string root = FindRepositoryRoot();
        string hookPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatHookModel.cs");
        string source = File.ReadAllText(hookPath);

        Assert.Contains("ModifyCardPlayCount", source, StringComparison.Ordinal);
        Assert.Contains("AfterModifyingCardPlayCount", source, StringComparison.Ordinal);
        Assert.Contains("AnkiCombatReviewCoordinator.ExtraPlayCountFor(card)", source, StringComparison.Ordinal);
        Assert.Contains("AnkiCombatReviewCoordinator.MarkExtraPlayApplied(card, modifiedPlayCount - playCount)", source, StringComparison.Ordinal);
        Assert.Contains("AnkiCombatReviewCoordinator.RecordExtraPlayApplied(card)", source, StringComparison.Ordinal);
        Assert.Contains("playCount + extraPlays", source, StringComparison.Ordinal);
        Assert.Contains("modifiedPlayCount > playCount", source, StringComparison.Ordinal);
        Assert.DoesNotContain("playCount == 1", source, StringComparison.Ordinal);
        Assert.DoesNotContain("CreateClone", source, StringComparison.Ordinal);
        Assert.DoesNotContain("CreateDupe", source, StringComparison.Ordinal);
        Assert.DoesNotContain("AutoPlay", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ExtraPlayStatusMessageOnlyShowsAfterAnkiActuallyChangedPlayCount()
    {
        string root = FindRepositoryRoot();
        string coordinatorPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatReviewCoordinator.cs");
        string coordinator = File.ReadAllText(coordinatorPath);

        Assert.Contains("private static readonly Dictionary<CardModel, int> AppliedExtraPlayCounts", coordinator, StringComparison.Ordinal);
        Assert.Contains("public static void MarkExtraPlayApplied(CardModel card, int extraPlayCount)", coordinator, StringComparison.Ordinal);
        Assert.Contains("AppliedExtraPlayCounts[card] = Math.Max(extraPlayCount, 1)", coordinator, StringComparison.Ordinal);
        Assert.Contains("if (!AppliedExtraPlayCounts.Remove(card, out extraPlayCount))", coordinator, StringComparison.Ordinal);
        Assert.Contains("ExtraPlayMessage(extraPlayCount)", coordinator, StringComparison.Ordinal);
        Assert.Contains("return;", coordinator, StringComparison.Ordinal);
        Assert.Contains("AppliedExtraPlayCounts.Remove(cardPlay.Card)", coordinator, StringComparison.Ordinal);
        Assert.Contains("AppliedExtraPlayCounts.Remove(card)", coordinator, StringComparison.Ordinal);
        Assert.Contains("AppliedExtraPlayCounts.Clear()", coordinator, StringComparison.Ordinal);
    }

    [Fact]
    public void PendingReviewGateExpiresStaleAcceptedReviewsInsteadOfBlockingForever()
    {
        string root = FindRepositoryRoot();
        string coordinatorPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatReviewCoordinator.cs");
        string coordinator = File.ReadAllText(coordinatorPath);

        Assert.Contains("PendingReviewStaleAfter", coordinator, StringComparison.Ordinal);
        Assert.Contains("DateTimeOffset.UtcNow", coordinator, StringComparison.Ordinal);
        Assert.Contains("QueuedAt", coordinator, StringComparison.Ordinal);
        Assert.Contains("ForgetStalePendingReviewLocked(card)", coordinator, StringComparison.Ordinal);
        Assert.Contains("PaceLimiter.ForgetAcceptedReview()", coordinator, StringComparison.Ordinal);
    }

    [Fact]
    public void PlayerFacingExtraResolutionSlidersUseExtraCountsNotTotalCounts()
    {
        string root = FindRepositoryRoot();
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string localizationPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiLocalization.cs");
        string formatterPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Adapters", "RewardMessageFormatter.cs");
        string uiConfig = File.ReadAllText(uiConfigPath);
        string localization = File.ReadAllText(localizationPath);
        string formatter = File.ReadAllText(formatterPath);

        Assert.Contains("ExtraResolutionsFromMultiplier", uiConfig, StringComparison.Ordinal);
        Assert.Contains("MultiplierFromExtraResolutions", uiConfig, StringComparison.Ordinal);
        Assert.Equal(5, CountOccurrences(uiConfig, "[ConfigSlider(0, 4, 1, Format = \"额外 {0:0} 次\")]"));
        Assert.DoesNotContain("[ConfigSlider(1, 5, 1, Format = \"{0:0} 次\")]", uiConfig, StringComparison.Ordinal);
        Assert.Contains("额外结算次数", localization, StringComparison.Ordinal);
        Assert.Contains("0=不额外结算", localization, StringComparison.Ordinal);
        Assert.Contains("2=额外结算2次，总共3次", localization, StringComparison.Ordinal);
        Assert.Contains("额外结算", formatter, StringComparison.Ordinal);
        Assert.DoesNotContain("牌效结算{Math.Clamp", formatter, StringComparison.Ordinal);
    }

    [Fact]
    public void RelicGrantFailuresExposeAPlayerReadableReason()
    {
        string root = FindRepositoryRoot();
        string gatewayPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "Sts2GameRewardGateway.cs");
        string formatterPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Adapters", "RewardMessageFormatter.cs");
        string gateway = File.ReadAllText(gatewayPath);
        string formatter = File.ReadAllText(formatterPath);

        Assert.Contains("SetRelicFailure", gateway, StringComparison.Ordinal);
        Assert.Contains("遗物未发放", gateway, StringComparison.Ordinal);
        Assert.Contains("当前没有可用的玩家遗物池", gateway, StringComparison.Ordinal);
        Assert.Contains("候选遗物被白名单/黑名单过滤", gateway, StringComparison.Ordinal);
        Assert.Contains("指定遗物都不可用", gateway, StringComparison.Ordinal);
        Assert.Contains("return trimmed.StartsWith(Prefix", formatter, StringComparison.Ordinal);
    }

    [Fact]
    public void TemporaryStatRewardsUseNativeSts2TemporaryPowerModels()
    {
        string root = FindRepositoryRoot();
        string gatewayPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "Sts2GameRewardGateway.cs");
        string coordinatorPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatReviewCoordinator.cs");
        string hookPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatHookModel.cs");
        string temporaryStrengthPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiTemporaryStrengthPower.cs");
        string temporaryDexterityPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiTemporaryDexterityPower.cs");

        string gateway = File.ReadAllText(gatewayPath);
        string coordinator = File.ReadAllText(coordinatorPath);
        string hook = File.ReadAllText(hookPath);

        Assert.True(File.Exists(temporaryStrengthPath));
        Assert.True(File.Exists(temporaryDexterityPath));
        Assert.Contains("PowerCmd.Apply<AnkiTemporaryStrengthPower>", gateway, StringComparison.Ordinal);
        Assert.Contains("PowerCmd.Apply<AnkiTemporaryDexterityPower>", gateway, StringComparison.Ordinal);
        Assert.DoesNotContain("PowerCmd.Apply<StrengthPower>(player.Creature, amount", gateway, StringComparison.Ordinal);
        Assert.DoesNotContain("PowerCmd.Apply<DexterityPower>(player.Creature, amount", gateway, StringComparison.Ordinal);
        Assert.DoesNotContain("TrackTemporaryStrength", gateway, StringComparison.Ordinal);
        Assert.DoesNotContain("TrackTemporaryDexterity", gateway, StringComparison.Ordinal);
        Assert.DoesNotContain("TemporaryPowerByPlayer", coordinator, StringComparison.Ordinal);
        Assert.DoesNotContain("RemoveTemporaryPowersForSideAsync", coordinator, StringComparison.Ordinal);
        Assert.DoesNotContain("RemoveTemporaryPowersForSideAsync", hook, StringComparison.Ordinal);
    }

    [Fact]
    public void RewardOnlyModeUsesRewardOnlyPolicyInsteadOfAnkiEase()
    {
        string root = FindRepositoryRoot();
        string coordinatorPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiCombatReviewCoordinator.cs");
        string formatterPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Adapters", "StatusMessageFormatter.cs");
        string coordinator = File.ReadAllText(coordinatorPath);
        string formatter = File.ReadAllText(formatterPath);

        Assert.Contains("RewardOnlyPolicy.FixedRewardFor", coordinator, StringComparison.Ordinal);
        Assert.Contains("CreateRewardOnlyRandomReward", coordinator, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyPolicy.DisplayName(mode)", coordinator, StringComparison.Ordinal);
        Assert.Contains("StatusMessageFormatter.RewardOnlyAccepted(mode)", coordinator, StringComparison.Ordinal);
        Assert.DoesNotContain("RewardOnlyEase;\n        ReviewReward reward = RewardPolicy.RewardFor(ease)", coordinator, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyMode mode", formatter, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyPolicy.DisplayName(mode)", formatter, StringComparison.Ordinal);
    }

    [Fact]
    public void ConfigMenuExposesDedicatedRewardAndRelicControls()
    {
        string root = FindRepositoryRoot();
        string configPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkConfig.cs");
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string localizationPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiLocalization.cs");

        string config = File.ReadAllText(configPath);
        string uiConfig = File.ReadAllText(uiConfigPath);
        string localization = File.ReadAllText(localizationPath);

        Assert.Contains("RewardOnlyMode { get; init; } = RewardOnlyMode.LightPractice", config, StringComparison.Ordinal);
        Assert.Contains("AnkiReviewRelicChancePercent { get; init; } = -1", config, StringComparison.Ordinal);
        Assert.Contains("AnkiAgainRelicChancePercent { get; init; } = -1", config, StringComparison.Ordinal);
        Assert.Contains("AnkiHardRelicChancePercent { get; init; } = -1", config, StringComparison.Ordinal);
        Assert.Contains("AnkiGoodRelicChancePercent { get; init; } = -1", config, StringComparison.Ordinal);
        Assert.Contains("AnkiEasyRelicChancePercent { get; init; } = -1", config, StringComparison.Ordinal);
        Assert.Contains("RelicChanceForAnkiEase", config, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyRelicChancePercent { get; init; } = 8", config, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyLightPracticeRelicChancePercent { get; init; } = -1", config, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyStableResourcesRelicChancePercent { get; init; } = -1", config, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyCardBurstRelicChancePercent { get; init; } = -1", config, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyTreasureRushRelicChancePercent { get; init; } = -1", config, StringComparison.Ordinal);
        Assert.Contains("RelicChanceForRewardOnlyMode", config, StringComparison.Ordinal);
        Assert.Contains("RelicRewardMode { get; init; } = RelicRewardMode.WeightedRandom", config, StringComparison.Ordinal);
        Assert.Contains("CommonRelicWeight { get; init; } = 70", config, StringComparison.Ordinal);
        Assert.Contains("UncommonRelicWeight { get; init; } = 25", config, StringComparison.Ordinal);
        Assert.Contains("RareRelicWeight { get; init; } = 5", config, StringComparison.Ordinal);
        Assert.Contains("ForcedRelicIds { get; init; } = \"\"", config, StringComparison.Ordinal);
        Assert.Contains("AllowedRelicIds { get; init; } = \"\"", config, StringComparison.Ordinal);
        Assert.Contains("BlockedRelicIds { get; init; } = \"\"", config, StringComparison.Ordinal);
        Assert.Contains("public static RewardOnlyMode RewardOnlyMode", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static RewardDeliveryTiming RewardDeliveryTiming", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int AnkiReviewRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int AnkiAgainRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int AnkiHardRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int AnkiGoodRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int AnkiEasyRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int RewardOnlyRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int RewardOnlyLightPracticeRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int RewardOnlyStableResourcesRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int RewardOnlyCardBurstRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static int RewardOnlyTreasureRushRelicChancePercent", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static RelicRewardMode RelicRewardMode", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static string ForcedRelicIds", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static string AllowedRelicIds", uiConfig, StringComparison.Ordinal);
        Assert.Contains("public static string BlockedRelicIds", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ExportRelicIdList", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ShowCurrentRewardRules", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ShowRewardOnlyRules", uiConfig, StringComparison.Ordinal);
        Assert.Contains("ShowRelicRewardRules", uiConfig, StringComparison.Ordinal);
        Assert.Contains("仅奖励玩法", localization, StringComparison.Ordinal);
        Assert.Contains("金币/遗物领取时机", localization, StringComparison.Ordinal);
        Assert.Contains("Good 遗物概率", localization, StringComparison.Ordinal);
        Assert.Contains("仅奖励遗物概率", localization, StringComparison.Ordinal);
        Assert.Contains("轻量练习遗物概率", localization, StringComparison.Ordinal);
        Assert.Contains("稳定资源遗物概率", localization, StringComparison.Ordinal);
        Assert.Contains("牌效爆发遗物概率", localization, StringComparison.Ordinal);
        Assert.Contains("掉宝模式遗物概率", localization, StringComparison.Ordinal);
        Assert.Contains("普通遗物权重", localization, StringComparison.Ordinal);
        Assert.Contains("强制遗物 ID", localization, StringComparison.Ordinal);
        Assert.Contains("允许遗物 ID", localization, StringComparison.Ordinal);
        Assert.Contains("屏蔽遗物 ID", localization, StringComparison.Ordinal);
        Assert.Contains("导出遗物 ID 清单", localization, StringComparison.Ordinal);
        Assert.Contains("查看当前奖励规则", localization, StringComparison.Ordinal);
    }

    [Fact]
    public void CardEffectModeIsLegacyOnlyAndNotAPlayerFacingSetting()
    {
        string root = FindRepositoryRoot();
        string configPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkConfig.cs");
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string defaultConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "AnkiSpireLinkSts2.config");
        string profilePresetPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Core", "Rewards", "RewardProfilePreset.cs");
        string profilePolicyPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Core", "Rewards", "RewardProfilePolicy.cs");
        string localizationPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiLocalization.cs");

        string config = File.ReadAllText(configPath);
        string uiConfig = File.ReadAllText(uiConfigPath);
        string defaultConfig = File.ReadAllText(defaultConfigPath);
        string profilePreset = File.ReadAllText(profilePresetPath);
        string profilePolicy = File.ReadAllText(profilePolicyPath);
        string localization = File.ReadAllText(localizationPath);

        Assert.Contains("CurrentConfigSchemaVersion = 4", config, StringComparison.Ordinal);
        Assert.Contains("\"CardEffectMode\"", config, StringComparison.Ordinal);
        Assert.DoesNotContain("public CardEffectMode CardEffectMode", config, StringComparison.Ordinal);
        Assert.DoesNotContain("public static CardEffectMode CardEffectMode", uiConfig, StringComparison.Ordinal);
        Assert.DoesNotContain("\"CardEffectMode\"", defaultConfig, StringComparison.Ordinal);
        Assert.DoesNotContain("CardEffectMode", profilePreset, StringComparison.Ordinal);
        Assert.DoesNotContain("CardEffectMode", profilePolicy, StringComparison.Ordinal);
        Assert.DoesNotContain("NumericMultiplier", profilePolicy, StringComparison.Ordinal);
        Assert.DoesNotContain("ANKISPIRELINKSTS2-CARD_EFFECT_MODE", localization, StringComparison.Ordinal);
        Assert.DoesNotContain("牌效强化方式", uiConfig, StringComparison.Ordinal);
        Assert.DoesNotContain("牌效强化：", uiConfig, StringComparison.Ordinal);
        Assert.Contains("牌效结算方式", uiConfig, StringComparison.Ordinal);
    }

    [Fact]
    public void PostCombatRewardDeliveryUsesNativeCombatRoomExtraRewards()
    {
        string root = FindRepositoryRoot();
        string configPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkConfig.cs");
        string uiConfigPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiConfig.cs");
        string localizationPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkUiLocalization.cs");
        string diagnosticsPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "AnkiSpireLinkDiagnostics.cs");
        string gatewayPath = Path.Combine(root, "src", "AnkiSpireLinkSts2.Mod", "Sts2", "Sts2GameRewardGateway.cs");

        string config = File.ReadAllText(configPath);
        string uiConfig = File.ReadAllText(uiConfigPath);
        string localization = File.ReadAllText(localizationPath);
        string diagnostics = File.ReadAllText(diagnosticsPath);
        string gateway = File.ReadAllText(gatewayPath);

        Assert.Contains("public enum RewardDeliveryTiming", config, StringComparison.Ordinal);
        Assert.Contains("RewardDeliveryTiming { get; init; } = RewardDeliveryTiming.Immediate", config, StringComparison.Ordinal);
        Assert.Contains("RewardDeliveryTiming={Current.RewardDeliveryTiming}", config, StringComparison.Ordinal);
        Assert.Contains("public static RewardDeliveryTiming RewardDeliveryTiming", uiConfig, StringComparison.Ordinal);
        Assert.Contains("金币/遗物领取时机", localization, StringComparison.Ordinal);
        Assert.Contains("战斗中立即获得", localization, StringComparison.Ordinal);
        Assert.Contains("战斗结束奖励界面", localization, StringComparison.Ordinal);
        Assert.Contains("金币/遗物领取时机", diagnostics, StringComparison.Ordinal);
        Assert.Contains("MegaCrit.Sts2.Core.Rewards", gateway, StringComparison.Ordinal);
        Assert.Contains("MegaCrit.Sts2.Core.Rooms", gateway, StringComparison.Ordinal);
        Assert.Contains("RewardDeliveryTiming.PostCombat", gateway, StringComparison.Ordinal);
        Assert.Contains("new GoldReward(amount, player)", gateway, StringComparison.Ordinal);
        Assert.Contains("new RelicReward(relic, player)", gateway, StringComparison.Ordinal);
        Assert.Contains("combatRoom.AddExtraReward(player, reward)", gateway, StringComparison.Ordinal);
        Assert.Contains("PlayerCmd.GainGold(amount, player)", gateway, StringComparison.Ordinal);
        Assert.Contains("RelicCmd.Obtain(relic, player)", gateway, StringComparison.Ordinal);
    }

    [Fact]
    public void ReadmeDocumentsTheActualHookDeckFlowAndLogPath()
    {
        string root = FindRepositoryRoot();
        string source = File.ReadAllText(Path.Combine(root, "README.md"));

        Assert.Contains("NCardPlay.TryPlayCard", source, StringComparison.Ordinal);
        Assert.Contains("CardModel.TryManualPlay", source, StringComparison.Ordinal);
        Assert.Contains("The mod no longer multiplies damage, block, or X values", source, StringComparison.Ordinal);
        Assert.Contains("DeckName: \"\"", source, StringComparison.Ordinal);
        Assert.Contains("AnkiConnectStartupTimeoutSeconds\": 60", source, StringComparison.Ordinal);
        Assert.Contains("InitialCardWaitTimeoutSeconds\": 0", source, StringComparison.Ordinal);
        Assert.Contains("ShowRewardMessages\": true", source, StringComparison.Ordinal);
        Assert.Contains("ShowRewardStatusPower\": true", source, StringComparison.Ordinal);
        Assert.Contains("TriggerMode\": \"AnkiReview\"", source, StringComparison.Ordinal);
        Assert.Contains("ConfigSchemaVersion\": 4", source, StringComparison.Ordinal);
        Assert.DoesNotContain("RewardOnlyEase\": \"Good\"", source, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyMode\": \"LightPractice\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("CardEffectMode\": \"ExtraPlay\"", source, StringComparison.Ordinal);
        Assert.Contains("RewardDeliveryTiming\": \"Immediate\"", source, StringComparison.Ordinal);
        Assert.Contains("ShowStatusMessages\": true", source, StringComparison.Ordinal);
        Assert.Contains("RewardMessageSeconds\": 6", source, StringComparison.Ordinal);
        Assert.Contains("StatusMessageSeconds\": 3", source, StringComparison.Ordinal);
        Assert.Contains("RewardDisplayPauseMilliseconds\": 1800", source, StringComparison.Ordinal);
        Assert.Contains("AnkiReviewRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.Contains("AnkiAgainRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.Contains("AnkiHardRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.Contains("AnkiGoodRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.Contains("AnkiEasyRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.Contains("RewardOnlyLightPracticeRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.DoesNotContain("RandomRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.DoesNotContain("RewardOnlyRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.Contains("RelicRewardMode\": \"WeightedRandom\"", source, StringComparison.Ordinal);
        Assert.Contains("ForcedRelicIds\": \"\"", source, StringComparison.Ordinal);
        Assert.Contains("AllowedRelicIds\": \"\"", source, StringComparison.Ordinal);
        Assert.Contains("BlockedRelicIds\": \"\"", source, StringComparison.Ordinal);
        Assert.Contains("STS2 `RelicModel.Id.Entry`", source, StringComparison.Ordinal);
        Assert.Contains("ForcedRelicIds", source, StringComparison.Ordinal);
        Assert.Contains("AllowedRelicIds", source, StringComparison.Ordinal);
        Assert.Contains("BlockedRelicIds", source, StringComparison.Ordinal);
        Assert.Contains("Export relic ID list", source, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkSts2-relic-ids.txt", source, StringComparison.Ordinal);
        Assert.Contains("MaxAnkiReviewsPerCombat\": 0", source, StringComparison.Ordinal);
        Assert.Contains("LimitAnkiToOncePerTurn\": false", source, StringComparison.Ordinal);
        Assert.Contains("means unlimited", source, StringComparison.Ordinal);
        Assert.Contains("Test AnkiConnect", source, StringComparison.Ordinal);
        Assert.Contains("Open log directory", source, StringComparison.Ordinal);
        Assert.Contains("Open config file", source, StringComparison.Ordinal);
        Assert.Contains("Reset recommended settings", source, StringComparison.Ordinal);
        Assert.Contains("RewardOnly", source, StringComparison.Ordinal);
        Assert.Contains("Reward-only modes are intentionally different from Anki ratings", source, StringComparison.Ordinal);
        Assert.Contains("ModifyCardPlayCount", source, StringComparison.Ordinal);
        Assert.Contains("post-combat reward screen", source, StringComparison.Ordinal);
        Assert.Contains("0% to 100% slider", source, StringComparison.Ordinal);
        Assert.Contains("skip reasons", source, StringComparison.Ordinal);
        Assert.Contains("per combat", source, StringComparison.Ordinal);
        Assert.Contains("once per turn", source, StringComparison.Ordinal);
        Assert.Contains("latest five", source, StringComparison.Ordinal);
        Assert.Contains("silent failure", source, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkSts2-Windows-OneClick-With-BaseLib.zip", source, StringComparison.Ordinal);
        Assert.Contains("00-先看这个-安装步骤.txt", source, StringComparison.Ordinal);
        Assert.Contains("Check-AnkiSpireLinkSts2.bat", source, StringComparison.Ordinal);
        Assert.Contains("Install-AnkiSpireLinkSts2.bat", source, StringComparison.Ordinal);
        Assert.Contains("bundled `BaseLib`", source, StringComparison.Ordinal);
        Assert.Contains("AnkiProcessName", source, StringComparison.Ordinal);
        Assert.Contains("GameProcessName", source, StringComparison.Ordinal);
        Assert.Contains("C:\\Program Files (x86)\\Steam\\steamapps\\common\\Slay the Spire 2\\mods\\AnkiSpireLinkSts2", source, StringComparison.Ordinal);
        Assert.Contains("%APPDATA%\\SlayTheSpire2\\logs\\godot.log", source, StringComparison.Ordinal);
        Assert.Contains("SlayTheSpire2/logs/godot.log", source, StringComparison.Ordinal);
    }

    [Fact]
    public void ChineseUsageGuideExplainsManualDeckSelectionAndVerification()
    {
        string root = FindRepositoryRoot();
        string source = File.ReadAllText(Path.Combine(root, "使用说明.md"));

        Assert.Contains("不需要改配置", source, StringComparison.Ordinal);
        Assert.Contains("\"TriggerMode\": \"AnkiReview\"", source, StringComparison.Ordinal);
        Assert.Contains("\"ConfigSchemaVersion\": 4", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"RewardOnlyEase\": \"Good\"", source, StringComparison.Ordinal);
        Assert.Contains("\"RewardOnlyMode\": \"LightPractice\"", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"CardEffectMode\": \"ExtraPlay\"", source, StringComparison.Ordinal);
        Assert.Contains("\"RewardDeliveryTiming\": \"Immediate\"", source, StringComparison.Ordinal);
        Assert.Contains("\"DeckName\": \"\"", source, StringComparison.Ordinal);
        Assert.Contains("\"AnkiConnectStartupTimeoutSeconds\": 60", source, StringComparison.Ordinal);
        Assert.Contains("\"InitialCardWaitTimeoutSeconds\": 0", source, StringComparison.Ordinal);
        Assert.Contains("\"ShowRewardMessages\": true", source, StringComparison.Ordinal);
        Assert.Contains("\"ShowRewardStatusPower\": true", source, StringComparison.Ordinal);
        Assert.Contains("\"ShowStatusMessages\": true", source, StringComparison.Ordinal);
        Assert.Contains("\"RewardMessageSeconds\": 6", source, StringComparison.Ordinal);
        Assert.Contains("\"StatusMessageSeconds\": 3", source, StringComparison.Ordinal);
        Assert.Contains("\"RewardDisplayPauseMilliseconds\": 1800", source, StringComparison.Ordinal);
        Assert.Contains("\"AnkiReviewRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.Contains("\"AnkiAgainRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.Contains("\"AnkiHardRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.Contains("\"AnkiGoodRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.Contains("\"AnkiEasyRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.Contains("\"RewardOnlyLightPracticeRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"RandomRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.DoesNotContain("\"RewardOnlyRelicChancePercent\": 8", source, StringComparison.Ordinal);
        Assert.Contains("\"RelicRewardMode\": \"WeightedRandom\"", source, StringComparison.Ordinal);
        Assert.Contains("\"ForcedRelicIds\": \"\"", source, StringComparison.Ordinal);
        Assert.Contains("\"AllowedRelicIds\": \"\"", source, StringComparison.Ordinal);
        Assert.Contains("\"BlockedRelicIds\": \"\"", source, StringComparison.Ordinal);
        Assert.Contains("STS2 的 RelicModel.Id.Entry", source, StringComparison.Ordinal);
        Assert.Contains("ForcedRelicIds", source, StringComparison.Ordinal);
        Assert.Contains("AllowedRelicIds", source, StringComparison.Ordinal);
        Assert.Contains("BlockedRelicIds", source, StringComparison.Ordinal);
        Assert.Contains("导出遗物 ID 清单", source, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkSts2-relic-ids.txt", source, StringComparison.Ordinal);
        Assert.Contains("\"MaxAnkiReviewsPerCombat\": 0", source, StringComparison.Ordinal);
        Assert.Contains("\"LimitAnkiToOncePerTurn\": false", source, StringComparison.Ordinal);
        Assert.Contains("不限时", source, StringComparison.Ordinal);
        Assert.Contains("不是答题倒计时", source, StringComparison.Ordinal);
        Assert.Contains("0 会显示成“不限时”", source, StringComparison.Ordinal);
        Assert.Contains("测试 AnkiConnect", source, StringComparison.Ordinal);
        Assert.Contains("刷新 Anki 牌组列表", source, StringComparison.Ordinal);
        Assert.Contains("复制真实牌组名", source, StringComparison.Ordinal);
        Assert.Contains("打开日志目录", source, StringComparison.Ordinal);
        Assert.Contains("打开配置文件", source, StringComparison.Ordinal);
        Assert.Contains("重置为推荐设置", source, StringComparison.Ordinal);
        Assert.Contains("仅奖励模式", source, StringComparison.Ordinal);
        Assert.Contains("仅奖励玩法现在是专属四档", source, StringComparison.Ordinal);
        Assert.Contains("ModifyCardPlayCount", source, StringComparison.Ordinal);
        Assert.Contains("奖励预设", source, StringComparison.Ordinal);
        Assert.Contains("学习优先", source, StringComparison.Ordinal);
        Assert.Contains("平衡", source, StringComparison.Ordinal);
        Assert.Contains("爽玩", source, StringComparison.Ordinal);
        Assert.Contains("硬核", source, StringComparison.Ordinal);
        Assert.Contains("应用选中奖励预设", source, StringComparison.Ordinal);
        Assert.Contains("战斗结束奖励界面", source, StringComparison.Ordinal);
        Assert.Contains("0% 到 100%", source, StringComparison.Ordinal);
        Assert.Contains("每场战斗最多触发", source, StringComparison.Ordinal);
        Assert.Contains("每回合最多 1 次", source, StringComparison.Ordinal);
        Assert.Contains("Windows 傻瓜安装包", source, StringComparison.Ordinal);
        Assert.Contains("AnkiSpireLinkSts2-Windows-OneClick-With-BaseLib.zip", source, StringComparison.Ordinal);
        Assert.Contains("00-先看这个-安装步骤.txt", source, StringComparison.Ordinal);
        Assert.Contains("Check-AnkiSpireLinkSts2.bat", source, StringComparison.Ordinal);
        Assert.Contains("Install-AnkiSpireLinkSts2.bat", source, StringComparison.Ordinal);
        Assert.Contains("缺 BaseLib 时会自动装", source, StringComparison.Ordinal);
        Assert.Contains("奖励气泡", source, StringComparison.Ordinal);
        Assert.Contains("角色状态栏记录", source, StringComparison.Ordinal);
        Assert.Contains("本次 Anki 奖励总结", source, StringComparison.Ordinal);
        Assert.Contains("本次仅奖励总结", source, StringComparison.Ordinal);
        Assert.Contains("最近 5 次奖励", source, StringComparison.Ordinal);
        Assert.Contains("随机奖励：未触发", source, StringComparison.Ordinal);
        Assert.Contains("状态提示", source, StringComparison.Ordinal);
        Assert.Contains("奖励展示停顿", source, StringComparison.Ordinal);
        Assert.Contains("Windows", source, StringComparison.Ordinal);
        Assert.Contains("AnkiProcessName", source, StringComparison.Ordinal);
        Assert.Contains("GameProcessName", source, StringComparison.Ordinal);
        Assert.Contains("C:\\Program Files (x86)\\Steam\\steamapps\\common\\Slay the Spire 2\\mods\\AnkiSpireLinkSts2", source, StringComparison.Ordinal);
        Assert.Contains("%APPDATA%\\SlayTheSpire2\\logs\\godot.log", source, StringComparison.Ordinal);
        Assert.Contains("AnkiConnect", source, StringComparison.Ordinal);
        Assert.Contains("回响式多次结算", source, StringComparison.Ordinal);
        Assert.Contains("godot.log", source, StringComparison.Ordinal);
    }

    [Fact]
    public void LiveAnkiSmokeScriptCreatesAndDeletesOnlyItsTemporaryDeck()
    {
        string root = FindRepositoryRoot();
        string source = File.ReadAllText(Path.Combine(root, "tools", "live-anki-smoke.mjs"));

        Assert.Contains("AnkiSpireLinkSts2 Smoke", source, StringComparison.Ordinal);
        Assert.Contains("createDeck", source, StringComparison.Ordinal);
        Assert.Contains("guiDeckReview", source, StringComparison.Ordinal);
        Assert.Contains("guiAnswerCard", source, StringComparison.Ordinal);
        Assert.Contains("deleteDecks", source, StringComparison.Ordinal);
        Assert.Contains("cardsToo: true", source, StringComparison.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "AnkiSpireLinkSts2.sln")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate AnkiSpireLinkSts2.sln.");
    }

    private static bool PathHasSegment(string path, string segment) =>
        path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(part => string.Equals(part, segment, StringComparison.OrdinalIgnoreCase));

    private static string MethodBodyFromOpeningBrace(string source, int methodStartIndex)
    {
        int openBraceIndex = source.IndexOf('{', methodStartIndex);
        Assert.True(openBraceIndex >= 0, "Expected method opening brace.");
        int depth = 1;
        int index = openBraceIndex + 1;
        while (index < source.Length && depth > 0)
        {
            if (source[index] == '{')
            {
                depth++;
            }
            else if (source[index] == '}')
            {
                depth--;
            }

            index++;
        }

        Assert.True(depth == 0, "Expected method body to close.");
        return source[(openBraceIndex + 1)..(index - 1)];
    }

    private static void AssertLocalizationKey(HashSet<string> localizationKeys, string key) =>
        Assert.True(localizationKeys.Contains(key), $"Missing BaseLib localization key: {key}");

    private static int CountOccurrences(string haystack, string needle)
    {
        int count = 0;
        int startIndex = 0;
        while (true)
        {
            int index = haystack.IndexOf(needle, startIndex, StringComparison.Ordinal);
            if (index < 0)
            {
                return count;
            }

            count++;
            startIndex = index + needle.Length;
        }
    }

    private static string MenuKey(string memberName) => $"ANKISPIRELINKSTS2-{ToScreamingSnakeCase(memberName)}";

    private static string ToScreamingSnakeCase(string value)
    {
        StringBuilder builder = new(value.Length + 8);
        for (int index = 0; index < value.Length; index++)
        {
            char current = value[index];
            char? previous = index > 0 ? value[index - 1] : null;
            char? next = index + 1 < value.Length ? value[index + 1] : null;
            bool startsNewWord = index > 0
                && char.IsUpper(current)
                && (previous is char previousChar && char.IsLower(previousChar)
                    || next is char nextChar && char.IsLower(nextChar));
            if (startsNewWord)
            {
                builder.Append('_');
            }

            builder.Append(char.ToUpperInvariant(current));
        }

        return builder.ToString();
    }
}
