using HarmonyLib;
using Verse;

namespace GeneDataCenterOMWTweaks
{
    [StaticConstructorOnStartup]
    public static class HarmonyInit
    {
        static HarmonyInit()
        {
            new Harmony("oldmanwhistler.GeneDataCenterOMWTweaks").PatchAll();
        }
    }
}
