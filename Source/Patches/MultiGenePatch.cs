using GeneDataCenter;
using HarmonyLib;
using RimWorld;

namespace GeneDataCenterOMWTweaks.Patches
{
    // Every way into a job, auto digitize included, asks this.
    [HarmonyPatch(typeof(CompGeneDigitizer), nameof(CompGeneDigitizer.IsBlockedMultiGene))]
    public static class MultiGenePatch
    {
        public static void Postfix(Genepack genepack, ref bool __result)
        {
            var mode = GeneDataCenterOMWTweaksMod.Settings.multiGene;
            if (mode == MultiGeneMode.AlwaysAllow)
            {
                __result = false;
            }
            else if (mode == MultiGeneMode.AlwaysIgnore && genepack?.GeneSet?.GenesListForReading.Count > 1)
            {
                __result = true;
            }
        }
    }
}
