using MegaCrit.Sts2.Core.Models;

namespace AnkiSpireLinkSts2.Mod.Sts2;

internal static class Sts2StatusMessageGateway
{
    public static void TryShowForCard(CardModel? card, string message)
    {
        string trimmed = message.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return;
        }

        AnkiSpireLinkSts2Main.Logger.Info(trimmed);
        if (!AnkiSpireLinkConfig.Current.ShowStatusMessages)
        {
            return;
        }

        if (card?.Owner?.Creature is null)
        {
            return;
        }

        Sts2SpeechBubbleGateway.TryShow(
            card.Owner.Creature,
            trimmed,
            AnkiSpireLinkConfig.Current.StatusMessageSeconds,
            "status");
    }
}
