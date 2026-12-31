using System.Collections.Generic;
using System.Linq;
using LudeonTK;
using RimWorld;
using Verse;

namespace GeneDataCenterOMWTweaks
{
    public static class TestLab
    {
        private const int Rows = 4;
        private const int BanksPerRow = 10;
        private const int PowerCells = 5;

        [DebugAction("Gene Data Center OMW Tweaks", "Spawn test lab", actionType = DebugActionType.ToolMap,
            allowedGameStates = AllowedGameStates.PlayingOnMap, requiresBiotech = true)]
        private static void Spawn()
        {
            var map = Find.CurrentMap;
            var c = UI.MouseCell();
            var area = CellRect.FromLimits(c.x - 13, c.z - 11, c.x + 12, c.z + 4);
            var centerDef = DefDatabase<ThingDef>.GetNamed("GDC_GeneDataCenter");
            if (!area.InBounds(map))
            {
                Messages.Message("Click further from the map edge.", MessageTypeDefOf.RejectInput, false);
                return;
            }
            // Gene Data Center allows one per map, and spawning by code gets past its check.
            if (map.listerThings.ThingsOfDef(centerDef).Any())
            {
                Messages.Message("This map already has a gene data center.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            Clear(map, area);
            var center = Put(map, centerDef, c, Rot4.South);
            PutBanks(map, c);
            var pipe = DefDatabase<ThingDef>.GetNamed("GDC_GeneDataPipe");
            for (int z = c.z - 3; z <= c.z - 1; z++)
            {
                Put(map, pipe, new IntVec3(c.x + 4, 0, z), Rot4.North);
            }
            Put(map, pipe, new IntVec3(c.x + 5, 0, c.z - 1), Rot4.North);
            Put(map, pipe, new IntVec3(c.x + 4, 0, c.z - 4), Rot4.North, skipIfThere: true);
            Put(map, ThingDef.Named("GeneAssembler"), new IntVec3(c.x + 6, 0, c.z - 1), Rot4.South);
            Put(map, ThingDef.Named("GeneExtractor"), new IntVec3(c.x - 6, 0, c.z - 1), Rot4.South);
            PutPower(map, c);

            Find.Selector.ClearSelection();
            Find.Selector.Select(center);
        }

        private static void Clear(Map map, CellRect area)
        {
            foreach (var cell in area)
            {
                map.roofGrid.SetRoof(cell, null);
                map.terrainGrid.SetTerrain(cell, TerrainDefOf.Concrete);
                foreach (var thing in cell.GetThingList(map).ToList())
                {
                    if (thing.def.category != ThingCategory.Pawn && thing.def.destroyable)
                    {
                        thing.Destroy();
                    }
                }
            }
        }

        private static Thing Put(Map map, ThingDef def, IntVec3 cell, Rot4 rot, bool skipIfThere = false)
        {
            if (skipIfThere)
            {
                var there = cell.GetThingList(map).FirstOrDefault(t => t.def == def);
                if (there != null)
                {
                    return there;
                }
            }
            var thing = ThingMaker.MakeThing(def);
            if (def.CanHaveFaction)
            {
                thing.SetFaction(Faction.OfPlayer);
            }
            return GenSpawn.Spawn(thing, cell, map, rot);
        }

        // Four packs a bank, every second one of two genes, so some gene sets repeat.
        private static void PutBanks(Map map, IntVec3 c)
        {
            var pipe = DefDatabase<ThingDef>.GetNamed("GDC_GeneDataPipe");
            var genes = DefDatabase<GeneDef>.AllDefs
                .Where(g => g.biostatMet != 0 || g.biostatArc > 0)
                .OrderBy(g => g.defName)
                .ToList();
            for (int z = c.z - 3; z >= c.z - 10; z--)
            {
                Put(map, pipe, new IntVec3(c.x, 0, z), Rot4.North, skipIfThere: true);
            }
            int made = 0;
            for (int row = 0; row < Rows; row++)
            {
                int z = c.z - 4 - row * 2;
                for (int x = c.x - 10; x <= c.x + 10; x++)
                {
                    Put(map, pipe, new IntVec3(x, 0, z), Rot4.North, skipIfThere: true);
                }
                for (int i = 0; i < BanksPerRow; i++)
                {
                    var bank = (ThingWithComps)Put(map, ThingDef.Named("GeneBank"), new IntVec3(c.x - 10 + i * 2, 0, z), Rot4.North);
                    var holder = bank.GetComp<CompGenepackContainer>();
                    for (int slot = 0; slot < 4; slot++, made++)
                    {
                        var set = new List<GeneDef> { genes[made * 7 % genes.Count] };
                        if (slot == 1)
                        {
                            set.Add(genes[(made * 7 + 3) % genes.Count]);
                        }
                        var pack = (Genepack)ThingMaker.MakeThing(ThingDefOf.Genepack);
                        pack.Initialize(set);
                        holder.innerContainer.TryAdd(pack);
                    }
                }
            }
        }

        private static void PutPower(Map map, IntVec3 c)
        {
            for (int row = 0; row < Rows; row++)
            {
                for (int x = c.x - 11; x <= c.x + 10; x++)
                {
                    Put(map, ThingDefOf.PowerConduit, new IntVec3(x, 0, c.z - 4 - row * 2), Rot4.North);
                }
            }
            for (int z = c.z - 10; z <= c.z + 1; z++)
            {
                Put(map, ThingDefOf.PowerConduit, new IntVec3(c.x - 11, 0, z), Rot4.North, skipIfThere: true);
            }
            var cellDef = ThingDef.Named("VanometricPowerCell");
            for (int i = 0; i < PowerCells; i++)
            {
                Put(map, cellDef, new IntVec3(c.x - 12, 0, c.z - 8 + i * 2), Rot4.North);
            }
        }
    }
}
