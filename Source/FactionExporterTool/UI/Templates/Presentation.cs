using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RimWorld;
using UnityEngine;
using Verse;

#pragma warning disable 0618

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow : Window
{
    private static List<FactionDef> GetBaseFactionTemplates()
    {
        int factionDefCount = DefDatabase<FactionDef>.DefCount;
        if (cachedBaseFactionTemplates != null && cachedBaseFactionDefCount == factionDefCount)
        {
            return cachedBaseFactionTemplates;
        }

        cachedBaseFactionTemplates = new List<FactionDef> { BlankFactionTemplate };
        cachedBaseFactionTemplates.AddRange(DefDatabase<FactionDef>.AllDefsListForReading
            .Where(IsFactionTemplate)
            .OrderBy(def => SourceName(def), StringComparer.OrdinalIgnoreCase)
            .ThenBy(def => DisplayName(def), StringComparer.OrdinalIgnoreCase)
            .ThenBy(def => def.defName, StringComparer.Ordinal));
        PristinePresetDrafts.Clear();
        cachedBaseFactionDefCount = factionDefCount;
        return cachedBaseFactionTemplates;
    }

    private static bool IsFactionTemplate(FactionDef def) => def != null && !IsBlankTemplateChoice(def)
        && def.humanlikeFaction && !def.isPlayer && !def.hidden
        && (def.basicMemberKind?.race == null || def.basicMemberKind.race.race?.Humanlike == true);

    private static bool IsBlankTemplateChoice(FactionDef def)
    {
        return ReferenceEquals(def, BlankFactionTemplate)
            || string.Equals(def?.defName, BlankTemplateDefName, StringComparison.Ordinal);
    }

    private static bool IsOfficialDef(FactionDef def)
    {
        string packageId = def?.modContentPack?.PackageId;
        return !string.IsNullOrEmpty(packageId) && packageId.StartsWith("ludeon.rimworld", StringComparison.OrdinalIgnoreCase);
    }

    private static IEnumerable<FactionDef> FilterTemplates(IEnumerable<FactionDef> templates, string search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return templates;
        }

        string needle = search.Trim();
        return templates.Where(def => DisplayName(def).IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0 || def.defName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0 || Blank(def.categoryTag).IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0);
    }

    private static void DrawIconAndTitle(float width, ref float y, FactionDef def)
    {
        Rect iconRect = new Rect(0f, y, 64f, 64f);
        Texture2D icon = def.FactionIcon;
        if (icon != null)
        {
            Widgets.DrawTextureFitted(iconRect, icon, 1f);
        }
        else
        {
            Widgets.DrawBox(iconRect);
        }

        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(76f, y + 4f, width - 76f, 28f), DisplayName(def));
        Text.Font = GameFont.Small;
        Widgets.Label(new Rect(76f, y + 34f, width - 76f, 24f), def.defName);
        y += 74f;
    }

    private static void DrawField(float width, ref float y, string label, string value, float height = 24f)
    {
        string displayValue = string.IsNullOrEmpty(value) ? "none" : value;
        float valueWidth = Math.Max(80f, width - 130f);
        float actualHeight = Math.Max(height, WrappedTextHeight(displayValue, valueWidth));
        GUI.color = Color.gray;
        Widgets.Label(new Rect(0f, y, 120f, actualHeight), label);
        GUI.color = Color.white;
        Widgets.Label(new Rect(130f, y, valueWidth, actualHeight), displayValue);
        y += actualHeight + 4f;
    }

    private static float PresetDetailsHeight(float width, FactionDef preset, bool showCreateButton)
    {
        if (preset == null)
        {
            return 32f;
        }

        FactionExportDraft preview = PristinePresetDraft(preset);
        float valueWidth = Math.Max(80f, width - 130f);
        float height = 74f;
        height += FieldTotalHeight(preview.techLevel.ToString(), valueWidth);
        height += FieldTotalHeight(CultureSummary(preview), valueWidth, 54f);
        height += FieldTotalHeight(XenotypeSummary(preview), valueWidth, 54f);
        height += FieldTotalHeight(PawnGroupSummary(preview), valueWidth, 54f);
        height += FieldTotalHeight(TraderSummary(preview), valueWidth, 54f);
        height += FieldTotalHeight(WorldGenSummary(preview), valueWidth, 44f);
        height += FieldTotalHeight(BehaviorSummary(preview), valueWidth);
        height += FieldTotalHeight(string.IsNullOrWhiteSpace(preview.description) ? "none" : preview.description, valueWidth, 90f);
        height += showCreateButton ? 48f : 14f;
        return height;
    }

    private static float FieldTotalHeight(string value, float valueWidth, float minHeight = 24f)
    {
        string displayValue = string.IsNullOrEmpty(value) ? "none" : value;
        return Math.Max(minHeight, WrappedTextHeight(displayValue, valueWidth)) + 4f;
    }

    private static void DrawSingleLineLabel(Rect rect, string value)
    {
        bool oldWordWrap = Text.WordWrap;
        Text.WordWrap = false;
        Widgets.Label(rect, value ?? string.Empty);
        Text.WordWrap = oldWordWrap;
    }

    private static void DrawDynamicField(float width, ref float y, string label, string value)
    {
        DrawField(width, ref y, label, value, 24f);
    }

    private static float DynamicFieldHeight(string value, float valueWidth)
    {
        return WrappedTextHeight(string.IsNullOrEmpty(value) ? "none" : value, valueWidth) + 4f;
    }

    private static float WrappedTextHeight(string value, float width)
    {
        return Math.Max(24f, Text.CalcHeight(string.IsNullOrEmpty(value) ? "none" : value, width));
    }

    private static void DrawStringList(float width, ref float y, string label, List<string> values)
    {
        DrawField(width, ref y, label, values == null || values.Count == 0 ? "none" : string.Join(", ", values), 44f);
    }

    private static string DisplayName(FactionDef def)
    {
        if (def == null)
        {
            return "none";
        }

        string category = Blank(def.categoryTag);
        string label = string.IsNullOrEmpty(def.label) ? def.defName : def.label.CapitalizeFirst();
        return category == "none" ? label : category + " - " + label;
    }

    private static FactionExportDraft PristinePresetDraft(FactionDef preset)
    {
        string key = preset?.defName ?? BlankTemplateDefName;
        if (!PristinePresetDrafts.TryGetValue(key, out FactionExportDraft preview))
        {
            preview = IsBlankTemplateChoice(preset)
                ? FactionExportDraft.CreateBlank()
                : FactionExportDraft.FromTemplate(preset);
            PristinePresetDrafts.Add(key, preview);
        }
        return preview;
    }

    private static string SourceName(FactionDef def)
    {
        if (def?.modContentPack == null)
        {
            return "none";
        }

        return def.modContentPack.Name;
    }

}
