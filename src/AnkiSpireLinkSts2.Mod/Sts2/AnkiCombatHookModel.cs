using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace AnkiSpireLinkSts2.Mod.Sts2;

public sealed class AnkiCombatHookModel : AbstractModel
{
    private static bool warnedMissingModel;

    public AnkiCombatHookModel()
    {
    }

    public static IReadOnlyList<AbstractModel> Models
    {
        get
        {
            AnkiCombatHookModel? model = ModelDb.GetByIdOrNull<AnkiCombatHookModel>(ModelDb.GetId<AnkiCombatHookModel>());
            if (model is null)
            {
                if (!warnedMissingModel)
                {
                    warnedMissingModel = true;
                    AnkiSpireLinkSts2Main.Logger.Warn("Anki combat hook model is not available from ModelDb yet; rewards will wait for STS2 model initialization.");
                }

                return Array.Empty<AbstractModel>();
            }

            return [model];
        }
    }

    public override bool ShouldReceiveCombatHooks => true;

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
    {
        int extraPlays = AnkiCombatReviewCoordinator.ExtraPlayCountFor(card);
        if (extraPlays <= 0)
        {
            return playCount;
        }

        int modifiedPlayCount = Math.Clamp(playCount + extraPlays, 1, 5);
        if (modifiedPlayCount > playCount)
        {
            AnkiCombatReviewCoordinator.MarkExtraPlayApplied(card, modifiedPlayCount - playCount);
        }

        return modifiedPlayCount;
    }

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        AnkiCombatReviewCoordinator.RecordExtraPlayApplied(card);
        return Task.CompletedTask;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (!cardPlay.IsLastInSeries)
        {
            return Task.CompletedTask;
        }

        return AnkiCombatReviewCoordinator.ApplyRewardsForPlayedCardAsync(context, cardPlay);
    }

    public override Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
    {
        AnkiCombatReviewCoordinator.ResetTurnPace();
        AnkiRewardStatusTracker.ResetTurn(side);
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        AnkiCombatReviewCoordinator.ClearCombatState();
        return Task.CompletedTask;
    }
}
