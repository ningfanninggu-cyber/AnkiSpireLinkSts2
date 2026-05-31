using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace AnkiSpireLinkSts2.Mod.Sts2;

internal static class Sts2SpeechBubbleGateway
{
    public static bool TryShow(Creature? speaker, string message, double secondsToDisplay, string source)
    {
        string trimmed = message.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return false;
        }

        if (speaker is null)
        {
            AnkiSpireLinkSts2Main.Logger.Warn($"Cannot show Anki {source} speech bubble because the speaker is missing: {trimmed}");
            return false;
        }

        try
        {
            NCombatRoom? combatRoom = NCombatRoom.Instance;
            if (combatRoom is null)
            {
                AnkiSpireLinkSts2Main.Logger.Warn($"Cannot show Anki {source} speech bubble because there is no active combat room: {trimmed}");
                return false;
            }

            NSpeechBubbleVfx? bubble = NSpeechBubbleVfx.Create(
                trimmed,
                speaker,
                secondsToDisplay,
                VfxColor.Gold);
            if (bubble is null)
            {
                AnkiSpireLinkSts2Main.Logger.Warn($"Cannot show Anki {source} speech bubble because STS2 returned no bubble node: {trimmed}");
                return false;
            }

            GodotTreeExtensions.AddChildSafely(combatRoom.CombatVfxContainer, bubble);
            AnkiSpireLinkSts2Main.Logger.Info($"Displayed Anki {source} speech bubble for {secondsToDisplay:0.##}s: {trimmed}");
            return true;
        }
        catch (Exception exception)
        {
            AnkiSpireLinkSts2Main.Logger.Warn($"Failed to show Anki {source} speech bubble: {exception.Message}");
            return false;
        }
    }
}
