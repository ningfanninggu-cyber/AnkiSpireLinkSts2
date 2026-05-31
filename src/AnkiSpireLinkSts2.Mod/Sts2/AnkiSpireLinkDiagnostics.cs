using System.Reflection;
using AnkiSpireLinkSts2.Core.Anki;
using AnkiSpireLinkSts2.Core.Rewards;
using AnkiSpireLinkSts2.Mod.Adapters;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace AnkiSpireLinkSts2.Mod.Sts2;

internal static class AnkiSpireLinkDiagnostics
{
    private static readonly object Gate = new();
    private static string lastFailureReason = "暂无";
    private static string lastSkippedReason = "暂无";

    public static void RecordFailure(ReviewFailureReason reason, string? detail)
    {
        string formatted = StatusMessageFormatter.Failure(reason, detail);
        const string prefix = "Anki 失败：";
        string cleaned = formatted.StartsWith(prefix, StringComparison.Ordinal)
            ? formatted[prefix.Length..]
            : formatted;

        lock (Gate)
        {
            lastFailureReason = cleaned.Trim();
        }

        AnkiSpireLinkUiConfig.UpdateSelfCheckSnapshot();
    }

    public static void RecordSkipped(string reason)
    {
        string formatted = StatusMessageFormatter.Skipped(reason);
        const string prefix = "Anki 未触发：";
        string cleaned = formatted.StartsWith(prefix, StringComparison.Ordinal)
            ? formatted[prefix.Length..]
            : formatted;

        lock (Gate)
        {
            lastSkippedReason = cleaned.Trim();
        }

        AnkiSpireLinkUiConfig.UpdateSelfCheckSnapshot();
    }

    public static string BuildCurrentSelfCheckStatus()
    {
        (int manualPlay, int uiPlay) = ManualPlayPatchPrefixCounts();
        AnkiSpireLinkConfig config = AnkiSpireLinkConfig.Current;

        return BuildSelfCheckStatus(
            config.Enabled,
            config.TriggerMode,
            config.DeckName,
            config.SwitchFocusToAnki,
            config.RewardOnlyMode,
            config.CustomRewardOnlySettings(),
            config.RewardDeliveryTiming,
            config.RandomRelicChancePercent,
            config.AnkiReviewRelicChancePercent,
            config.RelicChanceForRewardOnlyMode(config.RewardOnlyMode),
            config.RelicRewardMode,
            config.ForcedRelicIds,
            config.AllowedRelicIds,
            config.BlockedRelicIds,
            Sts2RelicCatalogExporter.TryBuildValidationSummary(config),
            config.ShowRewardMessages,
            config.ShowStatusMessages,
            config.ShowRewardStatusPower,
            config.RewardDisplayPauseMilliseconds,
            config.MaxAnkiReviewsPerCombat,
            config.LimitAnkiToOncePerTurn,
            AnkiSpireLinkUiConfig.ActiveConfig is not null,
            manualPlay,
            uiPlay,
            LastFailureReason(),
            LastSkippedReason(),
            config.UseCustomAnkiReviewRewards,
            config.CustomAnkiRewardSummary(),
            config.AnkiRelicChanceSummary());
    }

    internal static string BuildSelfCheckStatus(
        bool enabled,
        AnkiTriggerMode triggerMode,
        int randomRelicChancePercent,
        int maxAnkiReviewsPerCombat,
        bool limitAnkiToOncePerTurn,
        bool baseLibMenuRegistered,
        int manualPlayHookPrefixes,
        int uiPlayHookPrefixes,
        string lastFailure) =>
        BuildSelfCheckStatus(
            enabled,
            triggerMode,
            "",
            true,
            RewardOnlyMode.LightPractice,
            RewardOnlyCustomSettings.Default,
            RewardDeliveryTiming.Immediate,
            randomRelicChancePercent,
            randomRelicChancePercent,
            randomRelicChancePercent,
            RelicRewardMode.WeightedRandom,
            "",
            "",
            "",
            "遗物 ID 校验：未设置自定义遗物 ID。",
            showRewardMessages: true,
            showStatusMessages: true,
            showRewardStatusPower: true,
            rewardDisplayPauseMilliseconds: 1800,
            maxAnkiReviewsPerCombat,
            limitAnkiToOncePerTurn,
            baseLibMenuRegistered,
            manualPlayHookPrefixes,
            uiPlayHookPrefixes,
            lastFailure,
            "暂无");

    internal static string BuildSelfCheckStatus(
        bool enabled,
        AnkiTriggerMode triggerMode,
        string deckName,
        bool switchFocusToAnki,
        RewardOnlyMode rewardOnlyMode,
        RewardDeliveryTiming rewardDeliveryTiming,
        int randomRelicChancePercent,
        int ankiReviewRelicChancePercent,
        int rewardOnlyRelicChancePercent,
        RelicRewardMode relicRewardMode,
        string forcedRelicIds,
        string allowedRelicIds,
        string blockedRelicIds,
        string relicIdValidationSummary,
        bool showRewardMessages,
        bool showStatusMessages,
        bool showRewardStatusPower,
        int rewardDisplayPauseMilliseconds,
        int maxAnkiReviewsPerCombat,
        bool limitAnkiToOncePerTurn,
        bool baseLibMenuRegistered,
        int manualPlayHookPrefixes,
        int uiPlayHookPrefixes,
        string lastFailure,
        string lastSkipped) =>
        BuildSelfCheckStatus(
            enabled,
            triggerMode,
            deckName,
            switchFocusToAnki,
            rewardOnlyMode,
            RewardOnlyCustomSettings.Default,
            rewardDeliveryTiming,
            randomRelicChancePercent,
            ankiReviewRelicChancePercent,
            rewardOnlyRelicChancePercent,
            relicRewardMode,
            forcedRelicIds,
            allowedRelicIds,
            blockedRelicIds,
            relicIdValidationSummary,
            showRewardMessages,
            showStatusMessages,
            showRewardStatusPower,
            rewardDisplayPauseMilliseconds,
            maxAnkiReviewsPerCombat,
            limitAnkiToOncePerTurn,
            baseLibMenuRegistered,
            manualPlayHookPrefixes,
            uiPlayHookPrefixes,
            lastFailure,
            lastSkipped);

    internal static string BuildSelfCheckStatus(
        bool enabled,
        AnkiTriggerMode triggerMode,
        string deckName,
        bool switchFocusToAnki,
        RewardOnlyMode rewardOnlyMode,
        RewardOnlyCustomSettings? customRewardOnlySettings,
        RewardDeliveryTiming rewardDeliveryTiming,
        int randomRelicChancePercent,
        int ankiReviewRelicChancePercent,
        int rewardOnlyRelicChancePercent,
        RelicRewardMode relicRewardMode,
        string forcedRelicIds,
        string allowedRelicIds,
        string blockedRelicIds,
        string relicIdValidationSummary,
        bool showRewardMessages,
        bool showStatusMessages,
        bool showRewardStatusPower,
        int rewardDisplayPauseMilliseconds,
        int maxAnkiReviewsPerCombat,
        bool limitAnkiToOncePerTurn,
        bool baseLibMenuRegistered,
        int manualPlayHookPrefixes,
        int uiPlayHookPrefixes,
        string lastFailure,
        string lastSkipped,
        bool useCustomAnkiReviewRewards = false,
        string? customAnkiReviewRewardSummary = null,
        string? ankiEaseRelicChanceSummary = null)
    {
        string ankiRelicSummary = string.IsNullOrWhiteSpace(ankiEaseRelicChanceSummary)
            ? $"Again={Math.Clamp(ankiReviewRelicChancePercent, 0, 100)}%; Hard={Math.Clamp(ankiReviewRelicChancePercent, 0, 100)}%; Good={Math.Clamp(ankiReviewRelicChancePercent, 0, 100)}%; Easy={Math.Clamp(ankiReviewRelicChancePercent, 0, 100)}%"
            : ankiEaseRelicChanceSummary.Trim();
        string hookStatus = manualPlayHookPrefixes > 0 && uiPlayHookPrefixes > 0
            ? "已安装"
            : $"未完整安装（TryManualPlay={manualPlayHookPrefixes}, NCardPlay.TryPlayCard={uiPlayHookPrefixes}）";

        return string.Join(
            Environment.NewLine,
            BuildAssemblyIdentitySummary(),
            $"配置 schema：{AnkiSpireLinkConfig.Current.ConfigSchemaVersion}",
            $"Mod：{(enabled ? "已启用" : "已关闭")}",
            $"BaseLib 菜单：{(baseLibMenuRegistered ? "已注册" : "未注册")}",
            $"出牌 hook：{hookStatus}",
            $"当前模式：{FriendlyTriggerMode(triggerMode)}",
            CurrentPlayFlow(triggerMode, deckName, switchFocusToAnki),
            $"Anki 四档固定奖励：{(useCustomAnkiReviewRewards ? "自定义" : "原版")}",
            useCustomAnkiReviewRewards
                ? $"Anki 自定义奖励：{CleanLastFailure(customAnkiReviewRewardSummary)}"
                : "Anki 自定义奖励：未启用",
            $"仅奖励玩法：{FriendlyRewardOnlyMode(rewardOnlyMode)}",
            CustomRewardOnlySummary(rewardOnlyMode, customRewardOnlySettings),
            "牌效结算方式：回响式多次结算",
            $"金币/遗物领取时机：{FriendlyRewardDeliveryTiming(rewardDeliveryTiming)}",
            DisplaySettingsSummary(
                showRewardMessages,
                showStatusMessages,
                showRewardStatusPower,
                rewardDisplayPauseMilliseconds),
            DisplaySettingsAdvice(showRewardMessages, showStatusMessages, showRewardStatusPower),
            $"当前生效遗物概率：{ActiveRelicChancePercent(triggerMode, ankiReviewRelicChancePercent, rewardOnlyRelicChancePercent)}%",
            $"Anki 四档遗物概率：{ankiRelicSummary}",
            $"仅奖励遗物概率：{Math.Clamp(rewardOnlyRelicChancePercent, 0, 100)}%",
            $"遗物奖励模式：{FriendlyRelicRewardMode(relicRewardMode)}",
            $"遗物 ID 规则：强制={FriendlyRelicIds(forcedRelicIds)}；允许={FriendlyRelicIds(allowedRelicIds)}；屏蔽={FriendlyRelicIds(blockedRelicIds)}",
            CleanLastFailure(relicIdValidationSummary),
            RelicSettingsAdvice(
                triggerMode,
                ankiReviewRelicChancePercent,
                rewardOnlyRelicChancePercent,
                relicRewardMode,
                forcedRelicIds,
                allowedRelicIds,
                blockedRelicIds),
            $"每场战斗触发上限：{FriendlyCombatLimit(maxAnkiReviewsPerCombat)}",
            $"每回合最多 1 次：{(limitAnkiToOncePerTurn ? "开启" : "关闭")}",
            $"最近一次未触发原因：{CleanLastFailure(lastSkipped)}",
            $"最近一次失败原因：{CleanLastFailure(lastFailure)}");
    }

    private static string BuildAssemblyIdentitySummary()
    {
        Assembly assembly = typeof(AnkiSpireLinkDiagnostics).Assembly;
        string assemblyVersion = assembly.GetName().Version?.ToString() ?? "未知";
        string fileVersion = assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version ?? "未知";
        string informationalVersion =
            assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "未知";
        string buildTimeUtc = BuildTimeUtc(assembly.Location);
        return $"构建信息：程序集版本={assemblyVersion}；文件版本={fileVersion}；信息版本={informationalVersion}；构建时间(UTC)={buildTimeUtc}";
    }

    private static string BuildTimeUtc(string? assemblyLocation)
    {
        if (string.IsNullOrWhiteSpace(assemblyLocation) || !File.Exists(assemblyLocation))
        {
            return "未知";
        }

        return File.GetLastWriteTimeUtc(assemblyLocation).ToString("yyyy-MM-dd HH:mm:ss");
    }

    private static string LastFailureReason()
    {
        lock (Gate)
        {
            return lastFailureReason;
        }
    }

    private static string LastSkippedReason()
    {
        lock (Gate)
        {
            return lastSkippedReason;
        }
    }

    private static string CleanLastFailure(string? failure) =>
        string.IsNullOrWhiteSpace(failure) ? "暂无" : failure.Trim();

    private static string FriendlyTriggerMode(AnkiTriggerMode mode) =>
        mode is AnkiTriggerMode.RewardOnly ? "仅奖励" : "Anki 答题";

    private static string CurrentPlayFlow(
        AnkiTriggerMode triggerMode,
        string? deckName,
        bool switchFocusToAnki)
    {
        if (triggerMode is AnkiTriggerMode.RewardOnly)
        {
            return "当前流程：仅奖励，不打开 Anki、不等待 AnkiConnect。";
        }

        string deck = string.IsNullOrWhiteSpace(deckName) ? "手动选择" : deckName.Trim();
        string focus = switchFocusToAnki ? "答题时自动切到 Anki" : "答题时不自动切到 Anki";
        return $"当前流程：Anki 答题；牌组={deck}；{focus}。";
    }

    private static string FriendlyRewardOnlyMode(RewardOnlyMode mode) =>
        RewardOnlyPolicy.DisplayName(mode);

    private static string CustomRewardOnlySummary(
        RewardOnlyMode mode,
        RewardOnlyCustomSettings? customRewardOnlySettings) =>
        mode is RewardOnlyMode.Custom
            ? $"自定义固定奖励：{(customRewardOnlySettings ?? RewardOnlyCustomSettings.Default).Summary()}"
            : "自定义固定奖励：未启用";

    private static string FriendlyRewardDeliveryTiming(RewardDeliveryTiming timing) =>
        timing is RewardDeliveryTiming.PostCombat ? "战斗结束奖励界面" : "战斗中立即获得";

    private static string DisplaySettingsSummary(
        bool showRewardMessages,
        bool showStatusMessages,
        bool showRewardStatusPower,
        int rewardDisplayPauseMilliseconds) =>
        $"奖励显示：奖励气泡={FriendlyOnOff(showRewardMessages)}；状态提示={FriendlyOnOff(showStatusMessages)}；角色状态栏记录={FriendlyOnOff(showRewardStatusPower)}；展示停顿={Math.Clamp(rewardDisplayPauseMilliseconds, 0, 10000)} ms";

    private static string DisplaySettingsAdvice(
        bool showRewardMessages,
        bool showStatusMessages,
        bool showRewardStatusPower)
    {
        if (!showRewardMessages && !showStatusMessages && !showRewardStatusPower)
        {
            return "显示提醒：奖励气泡、状态提示、角色状态栏记录都已关闭，战斗中不会看到 Anki 奖励提示。";
        }

        if (!showRewardMessages && showRewardStatusPower)
        {
            return "显示提醒：奖励气泡已关闭，可通过角色状态栏记录查看奖励。";
        }

        if (!showStatusMessages)
        {
            return "显示提醒：状态提示已关闭，失败/跳过原因仍会写入日志和自检。";
        }

        return "显示提醒：无。";
    }

    private static string FriendlyOnOff(bool enabled) => enabled ? "开启" : "关闭";

    private static int ActiveRelicChancePercent(
        AnkiTriggerMode triggerMode,
        int ankiReviewRelicChancePercent,
        int rewardOnlyRelicChancePercent) =>
        Math.Clamp(
            triggerMode is AnkiTriggerMode.RewardOnly
                ? rewardOnlyRelicChancePercent
                : ankiReviewRelicChancePercent,
            0,
            100);

    private static string FriendlyRelicRewardMode(RelicRewardMode mode) =>
        mode switch
        {
            RelicRewardMode.Disabled => "关闭",
            RelicRewardMode.AlwaysCommon => "强制普通",
            RelicRewardMode.AlwaysUncommon => "强制罕见",
            RelicRewardMode.AlwaysRare => "强制稀有",
            _ => "按权重随机"
        };

    private static string FriendlyRelicIds(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "未设置" : value.Trim();

    private static string RelicSettingsAdvice(
        AnkiTriggerMode triggerMode,
        int ankiReviewRelicChancePercent,
        int rewardOnlyRelicChancePercent,
        RelicRewardMode relicRewardMode,
        string forcedRelicIds,
        string allowedRelicIds,
        string blockedRelicIds)
    {
        if (!HasCustomRelicIds(forcedRelicIds, allowedRelicIds, blockedRelicIds))
        {
            return "遗物设置提醒：无。";
        }

        if (relicRewardMode is RelicRewardMode.Disabled)
        {
            return "遗物设置提醒：遗物奖励模式已关闭，自定义遗物 ID 不会触发。";
        }

        int activeChance = triggerMode is AnkiTriggerMode.RewardOnly
            ? rewardOnlyRelicChancePercent
            : ankiReviewRelicChancePercent;
        if (Math.Clamp(activeChance, 0, 100) <= 0)
        {
            return "遗物设置提醒：当前模式遗物概率为 0%，自定义遗物 ID 不会触发。";
        }

        return "遗物设置提醒：自定义遗物 ID 会在随机遗物奖励触发时生效。";
    }

    private static bool HasCustomRelicIds(string? forcedRelicIds, string? allowedRelicIds, string? blockedRelicIds) =>
        !string.IsNullOrWhiteSpace(forcedRelicIds)
        || !string.IsNullOrWhiteSpace(allowedRelicIds)
        || !string.IsNullOrWhiteSpace(blockedRelicIds);

    private static string FriendlyCombatLimit(int maxAnkiReviewsPerCombat) =>
        maxAnkiReviewsPerCombat <= 0 ? "不限" : $"{maxAnkiReviewsPerCombat} 次";

    private static (int ManualPlay, int UiPlay) ManualPlayPatchPrefixCounts()
    {
        MethodInfo? manualPlayMethod = AccessTools.Method(
            typeof(CardModel),
            nameof(CardModel.TryManualPlay),
            [typeof(Creature)]);
        MethodInfo? uiPlayMethod = AccessTools.Method(
            typeof(NCardPlay),
            "TryPlayCard",
            [typeof(Creature)]);

        return (OwnedPrefixCount(manualPlayMethod), OwnedPrefixCount(uiPlayMethod));
    }

    private static int OwnedPrefixCount(MethodInfo? method) =>
        method is null
            ? 0
            : Harmony.GetPatchInfo(method)?.Prefixes.Count(patch => patch.owner == AnkiSpireLinkSts2Main.ModId) ?? 0;
}
