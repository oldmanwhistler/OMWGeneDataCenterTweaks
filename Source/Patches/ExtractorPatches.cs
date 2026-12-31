using System.Linq;
using System.Reflection;
using GeneDataCenter;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace GeneDataCenterOMWTweaks.Patches
{
    public static class ExtractorFilter
    {
        private static readonly System.Action<Building_GeneExtractor> Cancel =
            AccessTools.MethodDelegate<System.Action<Building_GeneExtractor>>(AccessTools.Method(typeof(Building_GeneExtractor), "Cancel"));

        // Set only while Finish picks genes, for the weight patch.
        public static bool Picking;

        public static bool Applies(Building_GeneExtractor extractor) =>
            GeneDataCenterOMWTweaksMod.Settings.extractorIgnoreDigitized
            && extractor.Spawned
            && GameComponent_GeneData.Instance != null
            && extractor.Map.listerBuildings.AllBuildingsColonistOfDef(GDC_DefOf.GDC_GeneDataCenter).Any();

        public static bool NothingNew(Pawn pawn)
        {
            var database = GameComponent_GeneData.Instance;
            // The same genes the extractor itself can pick from.
            return pawn.genes != null && !pawn.genes.GenesListForReading.Any(g => g.def.biostatArc == 0
                && g.def.endogeneCategory != EndogeneCategory.Melanin
                && g.def.biostatMet >= GeneTuning.BiostatRange.min && g.def.biostatMet <= GeneTuning.BiostatRange.max
                && !database.Contains(g.def));
        }

        public static void TurnOut(Building_GeneExtractor extractor, Pawn pawn)
        {
            Cancel(extractor);
            Messages.Message("GDCUI_ExtractorNothingNew".Translate(pawn.Named("PAWN")), pawn,
                MessageTypeDefOf.NeutralEvent, historical: false);
        }
    }

    [HarmonyPatch(typeof(Building_GeneExtractor), nameof(Building_GeneExtractor.CanAcceptPawn))]
    public static class ExtractorAcceptPatch
    {
        public static void Postfix(Building_GeneExtractor __instance, Pawn pawn, ref AcceptanceReport __result)
        {
            if (__result.Accepted && ExtractorFilter.Applies(__instance) && ExtractorFilter.NothingNew(pawn))
            {
                __result = "GDCUI_NoUndigitizedGenes".Translate(pawn.Named("PAWN"));
            }
        }
    }

    // The library can fill while a chosen colonist is still on the way, who would then be waited for forever.
    [HarmonyPatch(typeof(Building_GeneExtractor), "Tick")]
    public static class ExtractorTickPatch
    {
        public static void Postfix(Building_GeneExtractor __instance)
        {
            if (!__instance.IsHashIntervalTick(250) || __instance.Working)
            {
                return;
            }
            var pawn = __instance.SelectedPawn;
            if (pawn == null || !ExtractorFilter.Applies(__instance) || !ExtractorFilter.NothingNew(pawn))
            {
                return;
            }
            if (pawn.CurJobDef == JobDefOf.EnterBuilding && pawn.CurJob.targetA.Thing == __instance)
            {
                pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
            }
            ExtractorFilter.TurnOut(__instance, pawn);
        }
    }

    [HarmonyPatch(typeof(Building_GeneExtractor), "Finish")]
    public static class ExtractorFinishPatch
    {
        public static bool Prefix(Building_GeneExtractor __instance)
        {
            var pawn = __instance.innerContainer.FirstOrDefault() as Pawn;
            if (pawn == null || !ExtractorFilter.Applies(__instance))
            {
                return true;
            }
            if (ExtractorFilter.NothingNew(pawn))
            {
                ExtractorFilter.TurnOut(__instance, pawn);
                return false;
            }
            ExtractorFilter.Picking = true;
            return true;
        }

        public static void Finalizer() => ExtractorFilter.Picking = false;
    }

    // Finish weighs genes with a local function, which the compiler names itself.
    [HarmonyPatch]
    public static class ExtractorWeightPatch
    {
        public static MethodBase TargetMethod() => AccessTools.FirstInner(typeof(Building_GeneExtractor),
                t => AccessTools.GetDeclaredMethods(t).Any(IsSelectionWeight))
            is System.Type inner
            ? AccessTools.GetDeclaredMethods(inner).First(IsSelectionWeight)
            : null!;

        private static bool IsSelectionWeight(MethodInfo method) => method.Name.Contains("SelectionWeight");

        public static void Postfix(Gene __0, ref float __result)
        {
            if (ExtractorFilter.Picking && GameComponent_GeneData.Instance.Contains(__0.def))
            {
                __result = 0f;
            }
        }
    }

    [HarmonyPatch(typeof(CompGeneDataCenter), nameof(CompGeneDataCenter.Digitize))]
    public static class DigitizedMessagePatch
    {
        public static bool Prefix(Genepack pack)
        {
            if (GeneDataCenterOMWTweaksMod.Settings.digitizedMessage)
            {
                return true;
            }
            // Digitize only stores the pack and says so.
            GameComponent_GeneData.Instance?.Store(pack);
            return false;
        }
    }
}
