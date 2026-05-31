using BaseLib.Abstracts;
using BaseLib.Patches.Localization;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace AnkiSpireLinkSts2.Mod.Sts2;

public sealed class AnkiRewardSummaryPower : CustomPowerModel, IAddDumbVariablesToPowerDescription
{
    public AnkiRewardSummaryPower()
    {
    }

    public override string? CustomPackedIconPath => "BaseLib/images/powers/baselib-power_temp_up.png";

    public override string? CustomBigIconPath => "BaseLib/images/powers/big/baselib-power_temp_up_big.png";

    public override string? CustomBigBetaIconPath => CustomBigIconPath;

    public override List<(string, string)>? Localization => new PowerLoc(
        "Anki 奖励记录",
        "本场战斗已获得 [blue]{Amount}[/blue] 次 Anki 奖励；本回合 [blue]{AnkiRewardTurnCount}[/blue] 次。\n最近奖励：\n{AnkiRewardRecent}\n临时力量、临时敏捷等实际加成仍会用游戏自己的状态图标显示。",
        "本场 Anki 奖励 [blue]{Amount}[/blue] 次；本回合 [blue]{AnkiRewardTurnCount}[/blue] 次。最近奖励：{AnkiRewardLatest}");

    public override PowerType Type => PowerType.None;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override bool ShouldPlayVfx => false;

    public override bool ShouldReceiveCombatHooks => false;

    public void AddDumbVariablesToPowerDescription(LocString description)
    {
        AnkiRewardStatusSnapshot snapshot = AnkiRewardStatusTracker.GetSnapshot(Owner);
        description.Add("AnkiRewardTurnCount", snapshot.TurnCount.ToString(System.Globalization.CultureInfo.InvariantCulture));
        description.Add("AnkiRewardLatest", snapshot.Latest);
        description.Add("AnkiRewardRecent", snapshot.RecentForTooltip);
    }
}
