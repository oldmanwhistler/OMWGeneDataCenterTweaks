using GeneDataCenter;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace GeneDataCenterOMWTweaks
{
    public enum MultiGeneMode
    {
        Default,
        AlwaysIgnore,
        AlwaysAllow
    }

    public class Settings : ModSettings
    {
        public const int DefaultWorkPercent = 100;
        public const int MaxWorkPercent = 1000;

        private const float ControlWidth = 340f;
        private static readonly Color HeadingColor = new Color(0.79f, 0.71f, 0.54f);
        private static readonly Color DimColor = new Color(0.6f, 0.63f, 0.65f);
        private static readonly Color HeadingLine = new Color(0.38f, 0.42f, 0.48f);
        private static readonly Color RowLine = new Color(0.2f, 0.23f, 0.26f);

        public int workPercent = DefaultWorkPercent;
        public MultiGeneMode multiGene = MultiGeneMode.Default;
        public bool digitizedMessage = true;
        public bool extractorIgnoreDigitized;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref workPercent, "workPercent", DefaultWorkPercent);
            Scribe_Values.Look(ref multiGene, "multiGene", MultiGeneMode.Default);
            Scribe_Values.Look(ref digitizedMessage, "digitizedMessage", true);
            Scribe_Values.Look(ref extractorIgnoreDigitized, "extractorIgnoreDigitized");
        }

        public void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Small;
            var y = inRect.y;
            Heading(inRect, ref y, "GDCUI_SectionDigitizing".Translate());
            WorkTimeRow(inRect, ref y);
            MultiGeneRow(inRect, ref y);
            CheckboxRow(inRect, ref y, "GDCUI_SettingDigitizedMessage".Translate(), null, ref digitizedMessage);
            y += 10f;
            Heading(inRect, ref y, "GDCUI_SectionExtractors".Translate());
            CheckboxRow(inRect, ref y, "GDCUI_SettingExtractorIgnore".Translate(),
                "GDCUI_SettingExtractorIgnoreDesc".Translate(), ref extractorIgnoreDigitized);
            y += 10f;
            Heading(inRect, ref y, "GDCUI_SectionRemoval".Translate());
            RemovalRow(inRect, ref y);
        }

        private void WorkTimeRow(Rect inRect, ref float y)
        {
            var control = Row(inRect, ref y, "GDCUI_SettingWorkPercent".Translate(),
                "GDCUI_SettingWorkPercentDesc".Translate(), 28f);
            var reset = new Rect(control.xMax - 64f, control.y, 64f, control.height);
            var percent = new Rect(reset.x - 66f, control.y, 56f, control.height);
            var slider = new Rect(percent.x - 196f, control.y, 190f, control.height);
            workPercent = Mathf.RoundToInt(Widgets.HorizontalSlider(slider, workPercent, 0f, MaxWorkPercent,
                middleAlignment: true, roundTo: 5f));
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(percent, (workPercent / 100f).ToStringPercent());
            Text.Anchor = TextAnchor.UpperLeft;
            var changed = workPercent != DefaultWorkPercent;
            GUI.color = changed ? Color.white : Color.gray;
            if (Widgets.ButtonText(reset, "GDCUI_SettingReset".Translate(), active: changed))
            {
                workPercent = DefaultWorkPercent;
            }
            GUI.color = Color.white;
        }

        private void MultiGeneRow(Rect inRect, ref float y)
        {
            const float line = 26f;
            var control = Row(inRect, ref y, "GDCUI_SettingMultiGene".Translate(),
                "GDCUI_SettingMultiGeneDesc".Translate(), line * 3f);
            var top = control.y;
            Text.Anchor = TextAnchor.MiddleLeft;
            foreach (var mode in (MultiGeneMode[])System.Enum.GetValues(typeof(MultiGeneMode)))
            {
                var label = new Rect(control.x + 32f, top, control.width - 32f, line);
                Widgets.Label(label, Label(mode));
                if (Widgets.RadioButton(control.x, top + 1f, multiGene == mode) | Widgets.ButtonInvisible(label))
                {
                    multiGene = mode;
                }
                top += line;
            }
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private static void RemovalRow(Rect inRect, ref float y)
        {
            // There is no save to clear from the main menu.
            if (Current.ProgramState != ProgramState.Playing)
            {
                Row(inRect, ref y, null, "GDCUI_PrepareRemovalNoGame".Translate(), 0f);
                return;
            }
            var control = Row(inRect, ref y, null, "GDCUI_PrepareRemovalDesc".Translate(), 34f);
            if (Widgets.ButtonText(new Rect(control.xMax - 260f, control.y, 260f, control.height),
                    "GDCUI_PrepareRemoval".Translate()))
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "GDCUI_PrepareRemovalConfirm".Translate(), PrepareRemoval, destructive: true));
            }
        }

        private static void Heading(Rect inRect, ref float y, string label)
        {
            GUI.color = HeadingColor;
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 24f), label);
            GUI.color = Color.white;
            Widgets.DrawLineHorizontal(inRect.x, y + 24f, inRect.width, HeadingLine);
            y += 25f;
        }

        // Draws a row's text and the line under it, and returns the space on the right for its control.
        private static Rect Row(Rect inRect, ref float y, string? label, string? description, float controlHeight)
        {
            var width = inRect.width - ControlWidth - 24f;
            var labelHeight = label == null ? 0f : Text.CalcHeight(label, width);
            var descriptionHeight = description == null ? 0f : Text.CalcHeight(description, width);
            var height = Mathf.Max(labelHeight + descriptionHeight, controlHeight);
            var top = y + 6f;
            var textTop = top + (height - labelHeight - descriptionHeight) / 2f;
            if (label != null)
            {
                Widgets.Label(new Rect(inRect.x, textTop, width, labelHeight), label);
            }
            if (description != null)
            {
                GUI.color = DimColor;
                Widgets.Label(new Rect(inRect.x, textTop + labelHeight, width, descriptionHeight), description);
                GUI.color = Color.white;
            }
            y = top + height + 6f;
            Widgets.DrawLineHorizontal(inRect.x, y, inRect.width, RowLine);
            y += 1f;
            return new Rect(inRect.xMax - ControlWidth, top + (height - controlHeight) / 2f, ControlWidth, controlHeight);
        }

        // A click anywhere on the row toggles, as on the game's own checkbox rows.
        private static void CheckboxRow(Rect inRect, ref float y, string label, string? description, ref bool value)
        {
            var top = y;
            var control = Row(inRect, ref y, label, description, 24f);
            Widgets.Checkbox(control.xMax - 24f, control.y, ref value);
            if (Widgets.ButtonInvisible(new Rect(inRect.x, top, inRect.width - 30f, y - top)))
            {
                value = !value;
                (value ? SoundDefOf.Checkbox_TurnedOn : SoundDefOf.Checkbox_TurnedOff).PlayOneShotOnCamera();
            }
        }

        private static void PrepareRemoval()
        {
            GameComponent_GDC_OMW_Tweaks.RemoveFromGame();
            Find.WindowStack.Add(new Dialog_MessageBox("GDCUI_PrepareRemovalDone".Translate()));
        }

        private static string Label(MultiGeneMode mode)
        {
            var key = "GDCUI_MultiGene" + mode;
            if (mode == MultiGeneMode.Default)
            {
                key += GeneDataCenterMod.Settings?.AllowMultiGenePacks ?? true ? "Allowed" : "Ignored";
            }
            return key.Translate();
        }
    }
}
