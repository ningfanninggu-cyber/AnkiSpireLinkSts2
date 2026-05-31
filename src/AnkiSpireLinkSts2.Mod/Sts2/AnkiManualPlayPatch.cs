using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace AnkiSpireLinkSts2.Mod.Sts2;

[HarmonyPatch(typeof(NCardPlay), "TryPlayCard")]
internal static class AnkiCardPlayUiPatch
{
    private static readonly MethodInfo? CardGetter = AccessTools.PropertyGetter(typeof(NCardPlay), "Card");

    private static bool Prefix(NCardPlay __instance, Creature? target)
    {
        CardModel? card = CardFrom(__instance);
        if (card is null)
        {
            AnkiSpireLinkSts2Main.Logger.Warn("Anki UI card play patch saw no card on NCardPlay.");
            return true;
        }

        if (!AnkiCombatReviewCoordinator.ShouldReviewBeforeManualPlay(card, target))
        {
            return true;
        }

        bool accepted = AnkiCombatReviewCoordinator.ReviewBeforeManualPlay(card);
        if (!accepted)
        {
            __instance.CancelPlayCard();
            return false;
        }

        if (!card.CanPlayTargeting(target))
        {
            AnkiCombatReviewCoordinator.ForgetPendingReview(card);
        }

        return true;
    }

    private static CardModel? CardFrom(NCardPlay cardPlay)
    {
        try
        {
            return CardGetter?.Invoke(cardPlay, null) as CardModel;
        }
        catch (Exception exception)
        {
            AnkiSpireLinkSts2Main.Logger.Warn($"Could not read NCardPlay.Card for Anki review gate: {exception.Message}");
            return null;
        }
    }
}

[HarmonyPatch(typeof(CardModel), nameof(CardModel.TryManualPlay))]
internal static class AnkiManualPlayPatch
{
    private static bool Prefix(CardModel __instance, Creature? target, ref bool __result)
    {
        if (!AnkiCombatReviewCoordinator.ShouldReviewBeforeManualPlay(__instance, target))
        {
            return true;
        }

        bool accepted = AnkiCombatReviewCoordinator.ReviewBeforeManualPlay(__instance);
        if (!accepted)
        {
            __result = false;
            return false;
        }

        if (!__instance.CanPlayTargeting(target))
        {
            AnkiCombatReviewCoordinator.ForgetPendingReview(__instance);
        }

        return true;
    }

    private static void Postfix(CardModel __instance, bool __result)
    {
        if (!__result)
        {
            AnkiCombatReviewCoordinator.ForgetPendingReview(__instance);
        }
    }
}
