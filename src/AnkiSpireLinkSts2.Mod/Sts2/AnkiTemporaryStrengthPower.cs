using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace AnkiSpireLinkSts2.Mod.Sts2;

public sealed class AnkiTemporaryStrengthPower : TemporaryStrengthPower
{
    public override AbstractModel OriginModel => this;

    public override LocString Title => new("powers", "AnkiTemporaryStrengthPower.title");

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<StrengthPower>()];
}
