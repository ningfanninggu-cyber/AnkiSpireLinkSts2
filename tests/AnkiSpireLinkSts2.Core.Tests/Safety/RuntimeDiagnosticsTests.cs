extern alias ModAssembly;

using System.Reflection;
using ModAssembly::AnkiSpireLinkSts2.Core.Rewards;
using ModAssembly::AnkiSpireLinkSts2.Mod.Sts2;

namespace AnkiSpireLinkSts2.Core.Tests.Safety;

public class RuntimeDiagnosticsTests
{
    [Fact]
    public void SelfCheckStatusUsesPlayerFriendlyChineseRuntimeState()
    {
        Type diagnosticsType = typeof(AnkiSpireLinkSts2Main).Assembly.GetType(
            "AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkDiagnostics",
            throwOnError: true)!;
        MethodInfo build = diagnosticsType.GetMethod(
            "BuildSelfCheckStatus",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            types:
            [
                typeof(bool),
                typeof(AnkiTriggerMode),
                typeof(string),
                typeof(bool),
                typeof(RewardOnlyMode),
                typeof(RewardDeliveryTiming),
                typeof(int),
                typeof(int),
                typeof(int),
                typeof(RelicRewardMode),
                typeof(string),
                typeof(string),
                typeof(string),
                typeof(string),
                typeof(bool),
                typeof(bool),
                typeof(bool),
                typeof(int),
                typeof(int),
                typeof(bool),
                typeof(bool),
                typeof(int),
                typeof(int),
                typeof(string),
                typeof(string)
            ],
            modifiers: null)!;

        string status = (string)build.Invoke(
            null,
            [
                true,
                AnkiTriggerMode.RewardOnly,
                "",
                false,
                RewardOnlyMode.CardBurst,
                RewardDeliveryTiming.PostCombat,
                42,
                12,
                34,
                RelicRewardMode.AlwaysRare,
                "Vajra",
                "Kunai",
                "OldCoin",
                "遗物 ID 校验：全部有效。",
                true,
                false,
                true,
                1800,
                3,
                true,
                true,
                1,
                1,
                "AnkiConnect 未响应",
                "本回合已完成 1 次 Anki；这张牌会正常打出。"
            ])!;

        Assert.Contains("Mod：已启用", status, StringComparison.Ordinal);
        Assert.Contains("BaseLib 菜单：已注册", status, StringComparison.Ordinal);
        Assert.Contains("出牌 hook：已安装", status, StringComparison.Ordinal);
        Assert.Contains("当前模式：仅奖励", status, StringComparison.Ordinal);
        Assert.Contains("当前流程：仅奖励，不打开 Anki、不等待 AnkiConnect。", status, StringComparison.Ordinal);
        Assert.Contains("仅奖励玩法：牌效爆发", status, StringComparison.Ordinal);
        Assert.Contains("牌效结算方式：回响式多次结算", status, StringComparison.Ordinal);
        Assert.Contains("金币/遗物领取时机：战斗结束奖励界面", status, StringComparison.Ordinal);
        Assert.Contains("奖励显示：奖励气泡=开启；状态提示=关闭；角色状态栏记录=开启；展示停顿=1800 ms", status, StringComparison.Ordinal);
        Assert.DoesNotContain("当前随机遗物概率", status, StringComparison.Ordinal);
        Assert.Contains("当前生效遗物概率：34%", status, StringComparison.Ordinal);
        Assert.Contains("Anki 四档遗物概率：Again=12%; Hard=12%; Good=12%; Easy=12%", status, StringComparison.Ordinal);
        Assert.Contains("仅奖励遗物概率：34%", status, StringComparison.Ordinal);
        Assert.Contains("遗物奖励模式：强制稀有", status, StringComparison.Ordinal);
        Assert.Contains("遗物 ID 规则：强制=Vajra；允许=Kunai；屏蔽=OldCoin", status, StringComparison.Ordinal);
        Assert.Contains("遗物 ID 校验：全部有效。", status, StringComparison.Ordinal);
        Assert.Contains("每场战斗触发上限：3 次", status, StringComparison.Ordinal);
        Assert.Contains("每回合最多 1 次：开启", status, StringComparison.Ordinal);
        Assert.Contains("最近一次未触发原因：本回合已完成 1 次 Anki；这张牌会正常打出。", status, StringComparison.Ordinal);
        Assert.Contains("最近一次失败原因：AnkiConnect 未响应", status, StringComparison.Ordinal);
    }

    [Fact]
    public void SelfCheckStatusIncludesBuildAndConfigIdentity()
    {
        string status = BuildSelfCheckStatus(
            AnkiTriggerMode.AnkiReview,
            ankiReviewRelicChancePercent: 8,
            rewardOnlyRelicChancePercent: 8,
            RelicRewardMode.WeightedRandom);

        Assert.Contains("构建信息：程序集版本=", status, StringComparison.Ordinal);
        Assert.Contains("文件版本=", status, StringComparison.Ordinal);
        Assert.Contains("构建时间(UTC)=", status, StringComparison.Ordinal);
        Assert.Contains("配置 schema：4", status, StringComparison.Ordinal);
    }

    [Fact]
    public void SelfCheckStatusExplainsWhenRelicIdRulesCannotTrigger()
    {
        string disabledRelics = BuildSelfCheckStatus(
            AnkiTriggerMode.AnkiReview,
            ankiReviewRelicChancePercent: 100,
            rewardOnlyRelicChancePercent: 100,
            RelicRewardMode.Disabled,
            forcedRelicIds: "Vajra");
        string zeroChance = BuildSelfCheckStatus(
            AnkiTriggerMode.RewardOnly,
            ankiReviewRelicChancePercent: 100,
            rewardOnlyRelicChancePercent: 0,
            RelicRewardMode.WeightedRandom,
            forcedRelicIds: "Vajra");

        Assert.Contains("遗物设置提醒：遗物奖励模式已关闭，自定义遗物 ID 不会触发。", disabledRelics, StringComparison.Ordinal);
        Assert.Contains("遗物设置提醒：当前模式遗物概率为 0%，自定义遗物 ID 不会触发。", zeroChance, StringComparison.Ordinal);
    }

    [Fact]
    public void SelfCheckStatusWarnsWhenAllInCombatDisplaysAreDisabled()
    {
        string status = BuildSelfCheckStatus(
            AnkiTriggerMode.AnkiReview,
            ankiReviewRelicChancePercent: 7,
            rewardOnlyRelicChancePercent: 42,
            RelicRewardMode.WeightedRandom,
            showRewardMessages: false,
            showStatusMessages: false,
            showRewardStatusPower: false);

        Assert.Contains("当前生效遗物概率：7%", status, StringComparison.Ordinal);
        Assert.Contains("显示提醒：奖励气泡、状态提示、角色状态栏记录都已关闭，战斗中不会看到 Anki 奖励提示。", status, StringComparison.Ordinal);
    }

    [Fact]
    public void SelfCheckStatusExplainsAnkiReviewDeckAndFocusFlow()
    {
        string manualDeck = BuildSelfCheckStatus(
            AnkiTriggerMode.AnkiReview,
            ankiReviewRelicChancePercent: 8,
            rewardOnlyRelicChancePercent: 8,
            RelicRewardMode.WeightedRandom,
            deckName: "",
            switchFocusToAnki: true);
        string fixedDeckNoFocus = BuildSelfCheckStatus(
            AnkiTriggerMode.AnkiReview,
            ankiReviewRelicChancePercent: 8,
            rewardOnlyRelicChancePercent: 8,
            RelicRewardMode.WeightedRandom,
            deckName: "Japanese::Daily",
            switchFocusToAnki: false);

        Assert.Contains("当前流程：Anki 答题；牌组=手动选择；答题时自动切到 Anki。", manualDeck, StringComparison.Ordinal);
        Assert.Contains("当前流程：Anki 答题；牌组=Japanese::Daily；答题时不自动切到 Anki。", fixedDeckNoFocus, StringComparison.Ordinal);
    }

    private static string BuildSelfCheckStatus(
        AnkiTriggerMode triggerMode,
        int ankiReviewRelicChancePercent,
        int rewardOnlyRelicChancePercent,
        RelicRewardMode relicRewardMode,
        string forcedRelicIds = "",
        string allowedRelicIds = "",
        string blockedRelicIds = "",
        bool showRewardMessages = true,
        bool showStatusMessages = true,
        bool showRewardStatusPower = true,
        string deckName = "",
        bool switchFocusToAnki = true,
        RewardDeliveryTiming rewardDeliveryTiming = RewardDeliveryTiming.Immediate)
    {
        Type diagnosticsType = typeof(AnkiSpireLinkSts2Main).Assembly.GetType(
            "AnkiSpireLinkSts2.Mod.Sts2.AnkiSpireLinkDiagnostics",
            throwOnError: true)!;
        MethodInfo build = diagnosticsType.GetMethod(
            "BuildSelfCheckStatus",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            types:
            [
                typeof(bool),
                typeof(AnkiTriggerMode),
                typeof(string),
                typeof(bool),
                typeof(RewardOnlyMode),
                typeof(RewardDeliveryTiming),
                typeof(int),
                typeof(int),
                typeof(int),
                typeof(RelicRewardMode),
                typeof(string),
                typeof(string),
                typeof(string),
                typeof(string),
                typeof(bool),
                typeof(bool),
                typeof(bool),
                typeof(int),
                typeof(int),
                typeof(bool),
                typeof(bool),
                typeof(int),
                typeof(int),
                typeof(string),
                typeof(string)
            ],
            modifiers: null)!;

        return (string)build.Invoke(
            null,
            [
                true,
                triggerMode,
                deckName,
                switchFocusToAnki,
                RewardOnlyMode.LightPractice,
                rewardDeliveryTiming,
                8,
                ankiReviewRelicChancePercent,
                rewardOnlyRelicChancePercent,
                relicRewardMode,
                forcedRelicIds,
                allowedRelicIds,
                blockedRelicIds,
                "遗物 ID 校验：全部有效。",
                showRewardMessages,
                showStatusMessages,
                showRewardStatusPower,
                1800,
                0,
                false,
                true,
                1,
                1,
                "暂无",
                "暂无"
            ])!;
    }
}
