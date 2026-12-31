using System.Collections.Generic;
using Verse;

namespace GeneDataCenterOMWTweaks
{
    public class GameComponent_GDC_OMW_Tweaks : GameComponent
    {
        public string search = "";
        public string metMin = "";
        public string metMax = "";
        public string cpxMin = "";
        public string cpxMax = "";
        public bool architeOnly;
        public bool showHidden;

        // defNames, so that removing a gene mod leaves no load errors.
        public HashSet<string> hiddenGenes = new HashSet<string>();

        public GameComponent_GDC_OMW_Tweaks(Game game)
        {
        }

        // Added again on demand, since preparing to remove the mod takes it out of the game.
        public static GameComponent_GDC_OMW_Tweaks Instance
        {
            get
            {
                var component = Current.Game.GetComponent<GameComponent_GDC_OMW_Tweaks>();
                if (component == null)
                {
                    component = new GameComponent_GDC_OMW_Tweaks(Current.Game);
                    Current.Game.components.Add(component);
                }
                return component;
            }
        }

        // Clearing the fields is not enough: a save that names this class logs errors without the mod.
        public static void RemoveFromGame()
        {
            Current.Game.components.RemoveAll(c => c is GameComponent_GDC_OMW_Tweaks);
            foreach (var map in Find.Maps)
            {
                foreach (var building in map.listerBuildings.allBuildingsColonist)
                {
                    building.GetComp<CompGeneQueue>()?.Clear();
                }
            }
        }

        public bool IsHidden(GeneDef gene) => hiddenGenes.Contains(gene.defName);

        public void ClearFilters()
        {
            search = metMin = metMax = cpxMin = cpxMax = "";
            architeOnly = false;
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref search, "search", "");
            Scribe_Values.Look(ref metMin, "metMin", "");
            Scribe_Values.Look(ref metMax, "metMax", "");
            Scribe_Values.Look(ref cpxMin, "cpxMin", "");
            Scribe_Values.Look(ref cpxMax, "cpxMax", "");
            Scribe_Values.Look(ref architeOnly, "architeOnly");
            Scribe_Values.Look(ref showHidden, "showHidden");
            Scribe_Collections.Look(ref hiddenGenes, "hiddenGenes", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                hiddenGenes ??= new HashSet<string>();
            }
        }
    }
}
