using GeneDataCenter;
using HarmonyLib;
using UnityEngine;

namespace GeneDataCenterOMWTweaks.Patches
{
    [HarmonyPatch(typeof(CompGeneDigitizer), nameof(CompGeneDigitizer.WorkFor))]
    public static class WorkTimePatch
    {
        public static void Postfix(ref float __result)
        {
            if (__result <= 0f)
            {
                return;
            }
            // Gene Data Center reads 0 total work as 0% done, so an order at 0% would never finish.
            __result = Mathf.Max(1f, __result * GeneDataCenterOMWTweaksMod.Settings.workPercent / 100f);
        }
    }
}
