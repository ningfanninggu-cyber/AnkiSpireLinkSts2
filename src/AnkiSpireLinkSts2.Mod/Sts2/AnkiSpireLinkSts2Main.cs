using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace AnkiSpireLinkSts2.Mod.Sts2;

[ModInitializer(nameof(Initialize))]
public static class AnkiSpireLinkSts2Main
{
    public const string ModId = "AnkiSpireLinkSts2";

    public static Logger Logger { get; } = new(ModId, LogType.Generic);

    public static void Initialize()
    {
        AnkiSpireLinkConfig.Initialize();

        Harmony harmony = new(ModId);
        harmony.PatchAll();
        AnkiSpireLinkUiLocalization.TryInstall();

        AnkiSpireLinkUiConfig.Register();
        LogManualPlayPatchStatus();

        ModHelper.SubscribeForCombatStateHooks(ModId, _ => AnkiCombatHookModel.Models);
        Logger.Info("Anki Spire Link 2 initialized.");
    }

    private static void LogManualPlayPatchStatus()
    {
        System.Reflection.MethodInfo? manualPlayMethod = AccessTools.Method(
            typeof(CardModel),
            nameof(CardModel.TryManualPlay),
            [typeof(Creature)]);
        int manualPlayPrefixCount = Harmony.GetPatchInfo(manualPlayMethod)?.Prefixes.Count(patch => patch.owner == ModId) ?? 0;

        System.Reflection.MethodInfo? uiPlayMethod = AccessTools.Method(
            typeof(NCardPlay),
            "TryPlayCard",
            [typeof(Creature)]);
        int uiPlayPrefixCount = Harmony.GetPatchInfo(uiPlayMethod)?.Prefixes.Count(patch => patch.owner == ModId) ?? 0;

        Logger.Info($"Manual card play patch prefixes installed: TryManualPlay={manualPlayPrefixCount}, NCardPlay.TryPlayCard={uiPlayPrefixCount}.");
    }
}
