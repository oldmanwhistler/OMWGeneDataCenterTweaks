using UnityEngine;
using Verse;

namespace GeneDataCenterOMWTweaks
{
    public class GeneDataCenterOMWTweaksMod : Mod
    {
        public static Settings Settings { get; private set; } = null!;

        public GeneDataCenterOMWTweaksMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<Settings>();
        }

        public override string SettingsCategory() => Content.Name;

        public override void DoSettingsWindowContents(Rect inRect) => Settings.DoWindowContents(inRect);
    }
}
