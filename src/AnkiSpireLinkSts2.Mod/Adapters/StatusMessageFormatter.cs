using AnkiSpireLinkSts2.Core.Anki;
using AnkiSpireLinkSts2.Core.Rewards;

namespace AnkiSpireLinkSts2.Mod.Adapters;

public static class StatusMessageFormatter
{
    public static string StartingReview(string? deckName) =>
        string.IsNullOrWhiteSpace(deckName)
            ? "Anki 状态：AnkiConnect 连接中；模式：手动选择牌组。游戏会暂停等待答题，请切到 Anki 完成复习，答完后自动继续。"
            : $"Anki 状态：AnkiConnect 连接中；模式：固定牌组 {deckName.Trim()}。游戏会暂停等待答题，请切到 Anki 完成复习，答完后自动继续。";

    public static string Accepted(AnkiEase ease) =>
        $"Anki {ease} 已通过：牌会继续打出，奖励稍后结算。";

    public static string RewardOnlyAccepted(RewardOnlyMode mode) =>
        $"仅奖励模式：{FriendlyRewardOnlyMode(mode)}，不打开 Anki；奖励稍后结算。";

    public static string Failure(ReviewFailureReason reason, string? detail) =>
        reason switch
        {
            ReviewFailureReason.AnkiUnavailable => "Anki 失败：AnkiConnect 未响应。请打开 Anki，并确认 AnkiConnect 插件已安装。",
            ReviewFailureReason.DeckUnavailable => DeckFailure(detail),
            ReviewFailureReason.NoActiveCard => "Anki 失败：没有检测到当前复习卡。请在 Anki 里选择一张复习卡后重试。",
            ReviewFailureReason.Cancelled => "Anki 失败：本次复习已取消，请重新出牌重试。",
            ReviewFailureReason.Exception => ExceptionFailure(detail),
            _ => "Anki 失败：未知原因，请重新出牌重试。"
        };

    public static string Skipped(string reason) =>
        $"Anki 未触发：{FriendlySkipReason(reason)}";

    private static string ExceptionFailure(string? detail) =>
        string.IsNullOrWhiteSpace(detail)
            ? "Anki 失败：发生异常，请查看 godot.log。"
            : $"Anki 失败：{detail.Trim()}";

    private static string DeckFailure(string? detail) =>
        string.IsNullOrWhiteSpace(detail)
            ? "Anki 失败：固定牌组没有打开。请检查牌组名，或把固定牌组名称留空后在 Anki 里手动选择。"
            : $"Anki 失败：固定牌组没有打开。{detail.Trim()}";

    private static string FriendlySkipReason(string reason)
    {
        string trimmed = reason.Trim();
        if (trimmed.StartsWith("card type ", StringComparison.Ordinal))
        {
            return "卡牌类型不支持。只有攻击、技能、能力牌会触发。";
        }

        return trimmed switch
        {
            "owner is null" => "这张牌没有玩家归属。",
            "missing combat context" => "当前不在可识别的战斗状态。",
            "review already pending" => "这张牌已经在等待 Anki 结果。",
            "combat review limit reached" => "本场战斗 Anki 次数已用完；这张牌会正常打出。",
            "turn review limit reached" => "本回合已完成 1 次 Anki；这张牌会正常打出。",
            "card cannot play selected target" => "当前目标不合法，牌本来也不能这样打出。",
            "mod disabled" => "模组已关闭。",
            _ => string.IsNullOrWhiteSpace(trimmed) ? "未提供原因。" : trimmed
        };
    }

    private static string FriendlyRewardOnlyMode(RewardOnlyMode mode) =>
        RewardOnlyPolicy.DisplayName(mode);
}
