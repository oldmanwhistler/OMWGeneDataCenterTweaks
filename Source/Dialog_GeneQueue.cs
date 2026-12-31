using System;
using System.Collections.Generic;
using System.Linq;
using GeneDataCenter;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace GeneDataCenterOMWTweaks
{
    public class Dialog_GeneQueue : Window
    {
        private const float SideWidth = 250f;
        private const float RowHeight = 90f;
        private const float RowStep = 96f;
        private const float LineHeight = 26f;
        private const float InfoWidth = 170f;

        private readonly CompGeneDigitizer digitizer;
        private readonly CompGeneQueue queue;
        private readonly GameComponent_GDC_OMW_Tweaks state = GameComponent_GDC_OMW_Tweaks.Instance;
        private readonly List<Genepack> packs;
        private readonly List<Genepack> shown = new List<Genepack>();
        private readonly HashSet<Genepack> ticked = new HashSet<Genepack>();
        private readonly List<GeneDef> hidden = new List<GeneDef>();

        private string hiddenSearch = "";
        private float tickedWork;
        private bool dirty = true;
        private Vector2 packScroll;
        private Vector2 hiddenScroll;
        private Vector2 queueScroll;

        public override Vector2 InitialSize => new Vector2(1040f, Mathf.Min(720f, UI.screenHeight));

        public Dialog_GeneQueue(CompGeneDigitizer digitizer)
        {
            this.digitizer = digitizer;
            queue = digitizer.parent.GetComp<CompGeneQueue>();
            var database = GameComponent_GeneData.Instance;
            bool ignoreMultiGene = GeneDataCenterOMWTweaksMod.Settings.multiGene == MultiGeneMode.AlwaysIgnore;
            packs = WithoutDuplicates(digitizer.Candidates(includeDone: true))
                .Where(p => !ignoreMultiGene || p.GeneSet.GenesListForReading.Count == 1)
                .OrderBy(p => digitizer.CanDigitize(p) ? 0 : 1)
                .ThenByDescending(p => database?.NewGeneCount(p.GeneSet) ?? 0)
                .ThenBy(p => p.LabelNoCount, StringComparer.Ordinal)
                .ToList();
            forcePause = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            closeOnAccept = false;
            doCloseX = true;
        }

        private bool IsPending(Genepack pack) => digitizer.Pack == pack || queue.Queue.Contains(pack);

        // One pack for each set of genes, and no multi-gene pack whose genes all come in single-gene packs.
        private IEnumerable<Genepack> WithoutDuplicates(List<Genepack> all)
        {
            var singles = new HashSet<GeneDef>(all.Select(p => p.GeneSet.GenesListForReading)
                .Where(genes => genes.Count == 1)
                .Select(genes => genes[0]));
            return all
                .Where(p => p.GeneSet.GenesListForReading.Count == 1 || !p.GeneSet.GenesListForReading.All(singles.Contains))
                .GroupBy(p => string.Join(",", p.GeneSet.GenesListForReading.Select(g => g.defName).OrderBy(n => n, StringComparer.Ordinal)))
                // The copy being digitized or queued has to be the one shown, or its twin could be queued too.
                .Select(copies => copies.OrderBy(p => digitizer.Pack == p ? 0 : queue.Queue.Contains(p) ? 1 : digitizer.CanDigitize(p) ? 2 : 3).First());
        }

        private bool CanTick(Genepack pack) => !IsPending(pack) && digitizer.CanDigitize(pack);

        private void Refresh()
        {
            dirty = false;
            hidden.Clear();
            foreach (var defName in state.hiddenGenes)
            {
                var gene = DefDatabase<GeneDef>.GetNamedSilentFail(defName);
                if (gene != null && Contains(gene.label, hiddenSearch))
                {
                    hidden.Add(gene);
                }
            }
            hidden.SortBy(g => g.label);
            shown.Clear();
            shown.AddRange(packs.Where(Matches));
        }

        private static bool Contains(string text, string part) =>
            text.IndexOf(part, StringComparison.CurrentCultureIgnoreCase) >= 0;

        private static bool InRange(int value, string min, string max) =>
            (!int.TryParse(min, out int low) || value >= low) && (!int.TryParse(max, out int high) || value <= high);

        private bool Matches(Genepack pack)
        {
            var set = pack.GeneSet;
            if (set == null)
            {
                return false;
            }
            var genes = set.GenesListForReading;
            if (state.search.Length > 0 && !genes.Any(g => Contains(g.label, state.search)))
            {
                return false;
            }
            if (!InRange(set.MetabolismTotal, state.metMin, state.metMax)
                || !InRange(set.ComplexityTotal, state.cpxMin, state.cpxMax)
                || (state.architeOnly && set.ArchitesTotal <= 0))
            {
                return false;
            }
            if (state.showHidden)
            {
                return true;
            }
            var database = GameComponent_GeneData.Instance;
            var fresh = genes.Where(g => database == null || !database.Contains(g)).ToList();
            return !(fresh.Count > 0 ? fresh : genes).All(state.IsHidden);
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (dirty)
            {
                Refresh();
            }
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, inRect.width, 35f), "GDC_DigitizeGenepack".Translate());
            Text.Font = GameFont.Small;
            var body = new Rect(0f, 40f, inRect.width, inRect.height - 40f);
            DrawSide(new Rect(0f, body.y, SideWidth, body.height));
            DrawMain(new Rect(SideWidth + 14f, body.y, body.width - SideWidth - 14f, body.height));
        }

        private void TextFilter(Rect rect, ref string value, string placeholder)
        {
            string text = Widgets.TextField(rect, value);
            if (text.Length == 0)
            {
                GUI.color = ColoredText.SubtleGrayColor;
                Widgets.Label(new Rect(rect.x + 6f, rect.y + 2f, rect.width - 6f, rect.height), placeholder);
                GUI.color = Color.white;
            }
            if (text != value)
            {
                value = text;
                dirty = true;
                packScroll = Vector2.zero;
            }
        }

        private void Toggle(Rect rect, string label, ref bool value)
        {
            TickBox(new Rect(rect.x, rect.y + 2f, 20f, 20f), value, true);
            Widgets.Label(new Rect(rect.x + 28f, rect.y + 2f, rect.width - 28f, rect.height), label);
            Widgets.DrawHighlightIfMouseover(rect);
            if (Widgets.ButtonInvisible(rect))
            {
                value = !value;
                dirty = true;
            }
        }

        // The game's checkbox draws a red cross when off, which on a pack row reads as "not possible".
        private static void TickBox(Rect rect, bool on, bool enabled)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.05f, 0.07f, 0.08f));
            GUI.color = enabled ? new Color(0.55f, 0.6f, 0.65f) : new Color(0.3f, 0.3f, 0.3f);
            Widgets.DrawBox(rect);
            GUI.color = Color.white;
            if (on)
            {
                GUI.DrawTexture(rect.ContractedBy(2f), Widgets.CheckboxOnTex);
            }
        }

        private void Range(float y, string label, ref string min, ref string max)
        {
            Widgets.Label(new Rect(0f, y + 3f, 100f, 24f), label);
            TextFilter(new Rect(106f, y, 58f, 26f), ref min, "GDCUI_Min".Translate());
            Widgets.Label(new Rect(172f, y + 3f, 20f, 24f), "GDCUI_To".Translate());
            TextFilter(new Rect(192f, y, 58f, 26f), ref max, "GDCUI_Max".Translate());
        }

        private void DrawSide(Rect rect)
        {
            float y = rect.y;
            TextFilter(new Rect(0f, y, rect.width, 28f), ref state.search, "GDCUI_SearchGene".Translate());
            y += 34f;
            Range(y, "GDCUI_Metabolism".Translate(), ref state.metMin, ref state.metMax);
            y += 30f;
            Range(y, "Complexity".Translate().CapitalizeFirst(), ref state.cpxMin, ref state.cpxMax);
            y += 32f;
            Toggle(new Rect(0f, y, rect.width, 24f), "GDCUI_ArchiteOnly".Translate(), ref state.architeOnly);
            y += 28f;
            Widgets.Label(new Rect(0f, y + 3f, 140f, 24f), "GDCUI_Showing".Translate(shown.Count, packs.Count));
            if (Widgets.ButtonText(new Rect(rect.width - 100f, y, 100f, 26f), "GDCUI_ClearFilters".Translate()))
            {
                state.ClearFilters();
                dirty = true;
            }
            y += 32f;
            float half = (rect.yMax - y) / 2f;
            DrawHidden(new Rect(0f, y, rect.width, half - 4f));
            DrawQueue(new Rect(0f, y + half + 4f, rect.width, half - 4f));
        }

        private void DrawHidden(Rect rect)
        {
            Widgets.DrawLineHorizontal(rect.x, rect.y, rect.width);
            Widgets.Label(new Rect(rect.x, rect.y + 7f, 140f, 24f), "GDCUI_Hidden".Translate(state.hiddenGenes.Count));
            if (state.hiddenGenes.Count > 0 && Widgets.ButtonText(new Rect(rect.xMax - 100f, rect.y + 5f, 100f, 26f), "GDCUI_UnhideAll".Translate()))
            {
                state.hiddenGenes.Clear();
                dirty = true;
            }
            TextFilter(new Rect(rect.x, rect.y + 35f, rect.width, 26f), ref hiddenSearch, "GDCUI_FindHidden".Translate());
            var outRect = new Rect(rect.x, rect.y + 65f, rect.width, rect.height - 93f);
            DrawList(outRect, ref hiddenScroll, hidden.Count, LineHeight, (i, line) =>
            {
                var gene = hidden[i];
                LineLabel(new Rect(line.x, line.y, line.width - 76f, line.height), gene.LabelCap, gene.LabelCap + "\n\n" + gene.DescriptionFull);
                if (Widgets.ButtonText(new Rect(line.xMax - 72f, line.y + 1f, 72f, 24f), "GDCUI_Unhide".Translate()))
                {
                    state.hiddenGenes.Remove(gene.defName);
                    dirty = true;
                }
            });
            Toggle(new Rect(rect.x, rect.yMax - 24f, rect.width, 24f), "GDCUI_ShowHidden".Translate(), ref state.showHidden);
        }

        private void DrawQueue(Rect rect)
        {
            var list = queue.Queue;
            Widgets.DrawLineHorizontal(rect.x, rect.y, rect.width);
            Widgets.Label(new Rect(rect.x, rect.y + 7f, 140f, 24f), "GDCUI_Queue".Translate(list.Count));
            if (list.Count > 0 && Widgets.ButtonText(new Rect(rect.xMax - 100f, rect.y + 5f, 100f, 26f), "GDCUI_ClearQueue".Translate()))
            {
                list.Clear();
            }
            float y = rect.y + 35f;
            var current = digitizer.Pack;
            if (current != null)
            {
                string name = PackName(current);
                string percent = digitizer.ProgressPercent.ToStringPercent();
                // Measured apart from the name, so that only the name is shortened.
                float percentWidth = Text.CalcSize(percent).x + 2f;
                float nameWidth = Mathf.Min(Text.CalcSize(name).x + 2f, rect.width - 36f - percentWidth);
                LineLabel(new Rect(rect.x, y, nameWidth, 24f), name, name);
                LineLabel(new Rect(rect.x + nameWidth + 4f, y, percentWidth, 24f), percent, name);
                if (Widgets.ButtonText(new Rect(rect.xMax - 28f, y, 28f, 24f), "✕"))
                {
                    queue.CancelCurrent();
                }
                Widgets.FillableBar(new Rect(rect.x, y + 27f, rect.width, 6f), digitizer.ProgressPercent);
                y += 38f;
            }
            var outRect = new Rect(rect.x, y, rect.width, rect.yMax - y);
            int remove = -1;
            DrawList(outRect, ref queueScroll, list.Count, LineHeight, (i, line) =>
            {
                string name = PackName(list[i]);
                LineLabel(new Rect(line.x, line.y, line.width - 32f, line.height), (i + 1) + ". " + name, name);
                if (Widgets.ButtonText(new Rect(line.xMax - 28f, line.y + 1f, 28f, 24f), "✕"))
                {
                    remove = i;
                }
            });
            if (remove >= 0)
            {
                list.RemoveAt(remove);
            }
        }

        private static string PackName(Genepack pack) =>
            pack.GeneSet.GenesListForReading.Select(g => g.label).ToCommaList().CapitalizeFirst();

        private static void LineLabel(Rect rect, string text, string tip)
        {
            Text.Anchor = TextAnchor.MiddleLeft;
            Text.WordWrap = false;
            Widgets.Label(rect, text.Truncate(rect.width));
            Text.WordWrap = true;
            Text.Anchor = TextAnchor.UpperLeft;
            if (Mouse.IsOver(rect))
            {
                TooltipHandler.TipRegion(rect, tip);
            }
        }

        // Only the rows in view are drawn: these lists can run to hundreds of entries.
        private static void DrawList(Rect outRect, ref Vector2 scroll, int count, float step, Action<int, Rect> draw)
        {
            var view = new Rect(0f, 0f, outRect.width - 16f, count * step);
            Widgets.BeginScrollView(outRect, ref scroll, view);
            int first = Mathf.Max(0, Mathf.FloorToInt(scroll.y / step));
            int last = Mathf.Min(count, Mathf.CeilToInt((scroll.y + outRect.height) / step));
            for (int i = first; i < last && i < count; i++)
            {
                draw(i, new Rect(0f, i * step, view.width, step));
            }
            Widgets.EndScrollView();
        }

        private void DrawMain(Rect rect)
        {
            GUI.color = ColoredText.SubtleGrayColor;
            Widgets.Label(new Rect(rect.x, rect.y, rect.width, 24f), "GDCUI_Hint".Translate());
            GUI.color = Color.white;
            var outRect = new Rect(rect.x, rect.y + 28f, rect.width, rect.height - 74f);
            if (shown.Count == 0)
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(outRect, packs.Count == 0 ? "GDC_NothingToDigitize".Translate() : "GDCUI_NoMatch".Translate());
                Text.Anchor = TextAnchor.UpperLeft;
            }
            else
            {
                DrawList(outRect, ref packScroll, shown.Count, RowStep,
                    (i, line) => DrawRow(shown[i], new Rect(line.x, line.y, line.width, RowHeight)));
            }
            DrawBottom(new Rect(rect.x, rect.yMax - 38f, rect.width, 38f));
        }

        private void SetTicked(Genepack pack, bool on)
        {
            if (on ? ticked.Add(pack) : ticked.Remove(pack))
            {
                tickedWork += on ? CompGeneDigitizer.WorkFor(pack) : -CompGeneDigitizer.WorkFor(pack);
            }
        }

        private static string Period(float ticks) => Mathf.RoundToInt(ticks).ToStringTicksToPeriod();

        private void DrawRow(Genepack pack, Rect rect)
        {
            var database = GameComponent_GeneData.Instance;
            bool can = CanTick(pack);
            bool on = ticked.Contains(pack);
            Widgets.DrawHighlight(rect);
            GUI.color = on ? new Color(0.45f, 0.85f, 1f) : new Color(1f, 1f, 1f, 0.1f);
            Widgets.DrawBox(rect, on ? 2 : 1);
            GUI.color = Color.white;

            TickBox(new Rect(rect.x + 10f, rect.y + 35f, 20f, 20f), on, can);

            var set = pack.GeneSet;
            float x = rect.x + 40f;
            float top = rect.y + (rect.height - GeneCreationDialogBase.GeneSize.y) / 2f;
            GeneUIUtility.DrawBiostats(set.ComplexityTotal, set.MetabolismTotal, set.ArchitesTotal, ref x, top - 4f, 4f);
            x += 14f;

            var genes = set.GenesListForReading;
            float limit = rect.xMax - InfoWidth;
            for (int i = 0; i < genes.Count; i++)
            {
                var tile = new Rect(x, top, GeneCreationDialogBase.GeneSize.x, GeneCreationDialogBase.GeneSize.y);
                if (tile.xMax > limit)
                {
                    var more = new Rect(x, top + 24f, 32f, 24f);
                    Widgets.Label(more, "+" + (genes.Count - i));
                    TooltipHandler.TipRegion(more, genes.Skip(i).Select(g => g.label).ToLineList());
                    break;
                }
                DrawGene(genes[i], tile, database == null || !database.Contains(genes[i]));
                x += GeneCreationDialogBase.GeneSize.x + 4f;
            }

            var info = new Rect(limit + 8f, rect.y + 6f, InfoWidth - 36f, 22f);
            Widgets.InfoCardButton(rect.xMax - 28f, rect.y + 4f, pack);
            GUI.color = ColoredText.SubtleGrayColor;
            string bank = (pack.ParentHolder as CompGenepackContainer)?.parent.LabelCap ?? "";
            LineLabel(info, bank, bank);
            GUI.color = Color.white;
            var detail = new Rect(info.x, info.y + 24f, InfoWidth - 8f, 52f);
            if (IsPending(pack))
            {
                Widgets.Label(detail, (digitizer.Pack == pack ? "GDCUI_Digitizing" : "GDCUI_Queued").Translate());
            }
            else if (can)
            {
                Widgets.Label(detail, "GDC_NewGenes".Translate(database?.NewGeneCount(set) ?? genes.Count, genes.Count) + "\n"
                    + "GDC_WorkTime".Translate(Period(CompGeneDigitizer.WorkFor(pack))));
            }
            else if (database != null && database.HasNewGenes(set) && CompGeneDigitizer.IsBlockedMultiGene(pack))
            {
                Text.Font = GameFont.Tiny;
                Widgets.Label(detail, CompGeneDigitizer.MultiGeneBlockedText());
                Text.Font = GameFont.Small;
            }
            else
            {
                Widgets.Label(detail, (database != null && database.HasNewGenes(set) ? "GDC_PackInUse" : "GDC_AlreadyDigitized").Translate());
            }

            if (can && Widgets.ButtonInvisible(rect))
            {
                SetTicked(pack, !on);
            }
        }

        private void DrawGene(GeneDef gene, Rect tile, bool isNew)
        {
            bool isHidden = state.IsHidden(gene);
            var hide = new Rect(tile.x, tile.y, 42f, 20f);
            bool hover = Mouse.IsOver(tile);
            // Read the click first: the gene tile below takes it for its info card otherwise.
            if (hover && Widgets.ButtonInvisible(hide))
            {
                if (!state.hiddenGenes.Remove(gene.defName))
                {
                    state.hiddenGenes.Add(gene.defName);
                }
                dirty = true;
            }
            GeneUIUtility.DrawGeneDef(gene, tile, GeneType.Xenogene,
                () => isNew ? null : (string)"GDC_AlreadyDigitizedGene".Translate(), overridden: !isNew || isHidden);
            Text.Font = GameFont.Tiny;
            if (isNew)
            {
                GUI.color = Dialog_DigitizeGenepack.NewColor;
                Text.Anchor = TextAnchor.UpperRight;
                Widgets.Label(new Rect(tile.x, tile.y, tile.width - 2f, 18f), "GDC_New".Translate());
                GUI.color = Color.white;
                Text.Anchor = TextAnchor.UpperLeft;
            }
            if (hover)
            {
                Widgets.DrawAtlas(hide, Widgets.ButtonBGAtlas);
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(hide, (isHidden ? "GDCUI_Unhide" : "GDCUI_Hide").Translate());
                Text.Anchor = TextAnchor.UpperLeft;
            }
            Text.Font = GameFont.Small;
        }

        private void DrawBottom(Rect rect)
        {
            if (Widgets.ButtonText(new Rect(rect.x, rect.y, 130f, rect.height), "Close".Translate()))
            {
                Close();
            }
            if (Widgets.ButtonText(new Rect(rect.x + 150f, rect.y + 5f, 130f, 28f), "GDCUI_TickAll".Translate()))
            {
                foreach (var pack in shown)
                {
                    if (CanTick(pack))
                    {
                        SetTicked(pack, true);
                    }
                }
            }
            if (ticked.Count > 0)
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(new Rect(rect.x + 290f, rect.y, rect.width - 290f - 200f, rect.height),
                    "GDCUI_Ticked".Translate(ticked.Count, Period(tickedWork)));
                Text.Anchor = TextAnchor.UpperLeft;
            }
            var add = new Rect(rect.xMax - 190f, rect.y, 190f, rect.height);
            if (Widgets.ButtonText(add, "GDCUI_Add".Translate(ticked.Count), active: ticked.Count > 0) && ticked.Count > 0)
            {
                queue.Queue.AddRange(packs.Where(p => ticked.Contains(p) && !IsPending(p)));
                ticked.Clear();
                tickedWork = 0f;
                queue.StartNext();
                SoundDefOf.StartRecombining.PlayOneShotOnCamera();
            }
        }
    }
}
