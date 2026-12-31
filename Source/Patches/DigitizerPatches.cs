using System.Collections.Generic;
using GeneDataCenter;
using HarmonyLib;
using RimWorld;
using Verse;

namespace GeneDataCenterOMWTweaks.Patches
{
    [HarmonyPatch(typeof(CompGeneDigitizer), "OpenMenu")]
    public static class OpenMenuPatch
    {
        public static bool Prefix(CompGeneDigitizer __instance)
        {
            Find.WindowStack.Add(new Dialog_GeneQueue(__instance));
            return false;
        }
    }

    [HarmonyPatch(typeof(CompGeneDigitizer), nameof(CompGeneDigitizer.Finish))]
    public static class FinishPatch
    {
        public static void Postfix(CompGeneDigitizer __instance)
        {
            __instance.parent.GetComp<CompGeneQueue>()?.StartNext();
        }
    }

    [HarmonyPatch(typeof(CompGeneDigitizer), "CancelWithMessage")]
    public static class CancelWithMessagePatch
    {
        public static void Prefix(CompGeneDigitizer __instance, float ___workDone, out (Genepack pack, float done) __state)
        {
            __state = (__instance.Pack, ___workDone);
        }

        public static void Postfix(CompGeneDigitizer __instance, (Genepack pack, float done) __state)
        {
            var queue = __instance.parent.GetComp<CompGeneQueue>();
            if (queue == null)
            {
                return;
            }
            // Gene Data Center also cancels for a pack that is only cut off for a while.
            var pack = __state.pack;
            if (pack != null && !pack.Destroyed
                && (GameComponent_GeneData.Instance?.HasNewGenes(pack.GeneSet) ?? false))
            {
                queue.SetAside(pack, __state.done);
            }
            queue.StartNext();
        }
    }

    [HarmonyPatch(typeof(CompGeneDigitizer), nameof(CompGeneDigitizer.CompGetGizmosExtra))]
    public static class GizmoPatch
    {
        private static CachedTexture DigitizeTex() =>
            (CachedTexture)AccessTools.Field(typeof(CompGeneDigitizer), "DigitizeTex").GetValue(null);

        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, CompGeneDigitizer __instance)
        {
            var queue = __instance.parent.GetComp<CompGeneQueue>();
            string cancelLabel = "GDC_CancelDigitize".Translate();
            string digitizeLabel = "GDC_DigitizeGenepack".Translate();
            foreach (var gizmo in __result)
            {
                if (queue != null && gizmo is Command_Action command)
                {
                    if (command.defaultLabel == cancelLabel)
                    {
                        // Gene Data Center shows no digitize button while an order of yours runs.
                        if (!queue.CurrentWasAutoPicked)
                        {
                            yield return new Command_Action
                            {
                                defaultLabel = digitizeLabel,
                                defaultDesc = "GDCUI_OpenQueueDesc".Translate(),
                                icon = DigitizeTex().Texture,
                                action = () => Find.WindowStack.Add(new Dialog_GeneQueue(__instance)),
                            };
                        }
                        command.action = queue.CancelAll;
                    }
                    else if (command.defaultLabel == digitizeLabel && queue.Queue.Count > 0)
                    {
                        command.Disabled = false;
                    }
                }
                yield return gizmo;
            }
        }
    }
}
