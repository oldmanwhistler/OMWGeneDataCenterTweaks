using System;
using System.Collections.Generic;
using GeneDataCenter;
using HarmonyLib;
using RimWorld;
using Verse;

namespace GeneDataCenterOMWTweaks
{
    public class CompGeneQueue : ThingComp
    {
        private static readonly AccessTools.FieldRef<CompGeneDigitizer, float> WorkDone =
            AccessTools.FieldRefAccess<CompGeneDigitizer, float>("workDone");
        private static readonly AccessTools.FieldRef<CompGeneDigitizer, bool> AutoPicked =
            AccessTools.FieldRefAccess<CompGeneDigitizer, bool>("autoPicked");
        // Gene Data Center's own cancel, which also switches auto digitize off.
        private static readonly Action<CompGeneDigitizer> CancelByPlayer =
            AccessTools.MethodDelegate<Action<CompGeneDigitizer>>(AccessTools.Method(typeof(CompGeneDigitizer), "CancelByPlayer"));

        private List<Genepack> queue = new List<Genepack>();

        // Work already done on packs that were interrupted and went back into the queue.
        private Dictionary<Genepack, float> savedWork = new Dictionary<Genepack, float>();
        private List<Genepack> savedWorkPacks;
        private List<float> savedWorkAmounts;

        public List<Genepack> Queue => queue;

        private CompGeneDigitizer Digitizer => parent.GetComp<CompGeneDigitizer>();

        public bool CurrentWasAutoPicked => AutoPicked(Digitizer);

        public void StartNext()
        {
            var digitizer = Digitizer;
            Prune();
            // Auto digitize picks a pack inside Finish, so an untouched pick of its own gives way to the queue.
            bool busy = digitizer.HasOrder && !(AutoPicked(digitizer) && WorkDone(digitizer) <= 0f);
            if (busy || queue.Count == 0)
            {
                return;
            }
            var inBanks = new HashSet<Genepack>(digitizer.Candidates(includeDone: true));
            for (int i = 0; i < queue.Count; i++)
            {
                var pack = queue[i];
                // A pack that is in use or cut off from the pipes stays queued for later.
                if (inBanks.Contains(pack) && digitizer.CanDigitize(pack))
                {
                    queue.RemoveAt(i);
                    digitizer.StartByPlayer(pack);
                    if (savedWork.TryGetValue(pack, out float done))
                    {
                        WorkDone(digitizer) = done;
                        savedWork.Remove(pack);
                    }
                    return;
                }
            }
        }

        public void SetAside(Genepack pack, float done)
        {
            if (!queue.Contains(pack))
            {
                queue.Insert(0, pack);
            }
            if (done > 0f)
            {
                savedWork[pack] = done;
            }
        }

        private void SwapOutBlockedPack()
        {
            var digitizer = Digitizer;
            var current = digitizer.Pack;
            if (current == null || !CompGeneDataCenter.UsedByWorkingAssembler(current, parent.Map))
            {
                return;
            }
            var inBanks = new HashSet<Genepack>(digitizer.Candidates(includeDone: true));
            if (!queue.Any(p => inBanks.Contains(p) && digitizer.CanDigitize(p)))
            {
                return;
            }
            SetAside(current, WorkDone(digitizer));
            digitizer.Cancel();
        }

        public void Clear()
        {
            queue.Clear();
            savedWork.Clear();
        }

        public void CancelAll()
        {
            Clear();
            CancelByPlayer(Digitizer);
        }

        public void CancelCurrent()
        {
            CancelByPlayer(Digitizer);
            StartNext();
        }

        private void Prune()
        {
            var database = GameComponent_GeneData.Instance;
            queue.RemoveAll(p => p == null || p.Destroyed || (parent.Spawned && p.MapHeld != parent.Map)
                || (database != null && !database.HasNewGenes(p.GeneSet)));
            savedWork.RemoveAll(pair => !queue.Contains(pair.Key));
        }

        public override void CompTickRare()
        {
            if (queue.Count > 0)
            {
                SwapOutBlockedPack();
                StartNext();
            }
        }

        public override void PostExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                // A pack that was sold or destroyed is no longer deep saved, so a reference to it would fail to load.
                // A data center in gravship flight has no map either, and its packs are saved with it.
                queue.RemoveAll(p => p == null || p.Destroyed || (p.MapHeld == null && parent.MapHeld != null));
                savedWork.RemoveAll(pair => !queue.Contains(pair.Key));
            }
            Scribe_Collections.Look(ref queue, "gdcuiQueue", LookMode.Reference);
            Scribe_Collections.Look(ref savedWork, "gdcuiSavedWork", LookMode.Reference, LookMode.Value,
                ref savedWorkPacks, ref savedWorkAmounts);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                queue ??= new List<Genepack>();
                queue.RemoveAll(p => p == null);
                savedWork ??= new Dictionary<Genepack, float>();
            }
        }
    }
}
