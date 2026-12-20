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
    private const float BehaviorSectionPadding = 12f;
    private const float BehaviorSectionHeaderHeight = 36f;
    private const float BehaviorSectionGap = 12f;

    private void DrawBehaviorEditor(Rect rect)
    {
        float viewWidth = rect.width - 16f;
        float viewHeight = Math.Max(BehaviorEditorHeight(viewWidth), rect.height);
        Rect viewRect = new Rect(0f, 0f, viewWidth, viewHeight);
        Widgets.BeginScrollView(rect, ref detailScroll, viewRect);
        float columnWidth = BehaviorColumnWidth(viewWidth);
        float bodyWidth = columnWidth - BehaviorSectionPadding * 2f;
        float sectionY = 0f;
        float relationHeight = RelationSettingsHeight(bodyWidth);
        BeginBehaviorSection(0f, sectionY, columnWidth, relationHeight, "Relations");
        float y = 0f;
        DrawBehaviorChoice(bodyWidth, ref y, "Starts toward player", FactionRelationModeLabel(draft.relationMode), ShowFactionRelationModeMenu);
        DrawBehaviorHelp(bodyWidth, ref y, FactionRelationModeDescription(draft.relationMode));
        GUI.EndGroup();
        sectionY += BehaviorSectionHeight(relationHeight) + BehaviorSectionGap;

        float locationsHeight = LayerSettingsHeight(bodyWidth);
        BeginBehaviorSection(0f, sectionY, columnWidth, locationsHeight, "Locations");
        y = 0f;
        DrawLayerSettings(bodyWidth, ref y);
        GUI.EndGroup();
        sectionY += BehaviorSectionHeight(locationsHeight) + BehaviorSectionGap;

        float tacticsHeight = RaidTacticsHeight();
        BeginBehaviorSection(0f, sectionY, columnWidth, tacticsHeight, "Raid tactics");
        y = 0f;
        DrawBehaviorToggle(bodyWidth, ref y, "Allow sieges", ref draft.canSiege);
        DrawBehaviorToggle(bodyWidth, ref y, "Allow staging before an attack", ref draft.canStageAttacks);
        y += 8f;
        DrawDefNameListEditor(
            bodyWidth,
            ref y,
            "Blocked strategies",
            draft.disallowedRaidStrategyDefNames,
            RaidStrategyLabel,
            ShowAddRaidStrategyMenu,
            RaidStrategyTooltipText,
            "No strategies blocked");
        GUI.EndGroup();
        sectionY += BehaviorSectionHeight(tacticsHeight) + BehaviorSectionGap;

        bool twoColumns = columnWidth < viewWidth;
        BeginBehaviorSection(twoColumns ? columnWidth + BehaviorSectionGap : 0f, twoColumns ? 0f : sectionY,
            columnWidth, RaidRosterHeight(bodyWidth), "Combat pawns");
        y = 0f;
        DrawRaidRoster(bodyWidth, ref y);
        GUI.EndGroup();

        Widgets.EndScrollView();
    }

    private float BehaviorEditorHeight(float width)
    {
        float columnWidth = BehaviorColumnWidth(width);
        float bodyWidth = columnWidth - BehaviorSectionPadding * 2f;
        float settingsHeight = BehaviorSectionHeight(RelationSettingsHeight(bodyWidth)) + BehaviorSectionGap
            + BehaviorSectionHeight(LayerSettingsHeight(bodyWidth)) + BehaviorSectionGap
            + BehaviorSectionHeight(RaidTacticsHeight());
        float rosterHeight = BehaviorSectionHeight(RaidRosterHeight(bodyWidth));
        return columnWidth < width ? Math.Max(settingsHeight, rosterHeight) : settingsHeight + BehaviorSectionGap + rosterHeight;
    }

    private static float BehaviorColumnWidth(float width) => width >= 900f ? (width - BehaviorSectionGap) / 2f : width;

    private static float BehaviorSectionHeight(float bodyHeight) => BehaviorSectionPadding * 2f + BehaviorSectionHeaderHeight + bodyHeight;

    private float RelationSettingsHeight(float width) => 34f + WrappedTextHeight(FactionRelationModeDescription(draft.relationMode), width) + 8f;

    private float RaidTacticsHeight() => 34f * 2f + 8f + DefNameListHeight(draft.disallowedRaidStrategyDefNames);

    private static void BeginBehaviorSection(float x, float y, float width, float bodyHeight, string title)
    {
        Rect section = new Rect(x, y, width, BehaviorSectionHeight(bodyHeight));
        Widgets.DrawMenuSection(section);
        Rect inner = section.ContractedBy(BehaviorSectionPadding);
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(inner.x, inner.y, inner.width, 28f), title);
        Text.Font = GameFont.Small;
        GUI.BeginGroup(new Rect(inner.x, inner.y + BehaviorSectionHeaderHeight, inner.width, bodyHeight));
    }

    private static void DrawBehaviorChoice(float width, ref float y, string label, string value, Action showMenu)
    {
        float labelWidth = Math.Min(180f, width * 0.45f);
        Rect labelRect = new Rect(0f, y + 4f, labelWidth - 8f, 24f);
        Widgets.Label(labelRect, label.Truncate(labelRect.width));
        if (Widgets.ButtonText(new Rect(labelWidth, y, width - labelWidth, 28f), value)) showMenu();
        y += 34f;
    }

    private static void DrawBehaviorToggle(float width, ref float y, string label, ref bool value)
    {
        Widgets.CheckboxLabeled(new Rect(0f, y, width, 28f), label, ref value, placeCheckboxNearText: true);
        y += 34f;
    }

    private static void DrawBehaviorHelp(float width, ref float y, string text)
    {
        float height = WrappedTextHeight(text, width);
        GUI.color = Color.gray;
        Widgets.Label(new Rect(0f, y, width, height), text);
        GUI.color = Color.white;
        y += height + 8f;
    }

    private void ShowFactionRelationModeMenu()
    {
        List<FloatMenuOption> options = new[]
            {
                FactionRelationMode.Neutral,
                FactionRelationMode.Hostile,
                FactionRelationMode.PermanentEnemy
            }
            .Select(mode => new FloatMenuOption(FactionRelationModeLabel(mode), delegate
            {
                InvalidateValidation();
                draft.relationMode = mode;
            }))
            .ToList();
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private void ShowAddRaidStrategyMenu()
    {
        HashSet<string> selected = new HashSet<string>(
            draft.disallowedRaidStrategyDefNames.Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim()),
            StringComparer.OrdinalIgnoreCase);
        List<RaidStrategyDef> choices = DefDatabase<RaidStrategyDef>.AllDefsListForReading
            .Where(IsBlockableRaidStrategy)
            .Where(def => !selected.Contains(def.defName))
            .OrderBy(RaidStrategyLabel)
            .ToList();
        ShowGroupedDefMenu(
            "Choose blocked raid strategy",
            choices,
            RaidStrategyLabel,
            RaidStrategyDetail,
            AddBlockedRaidStrategy,
            "No additional raid strategies are available");
    }

    private void AddBlockedRaidStrategy(RaidStrategyDef def)
    {
        string defName = def?.defName?.Trim();
        if (string.IsNullOrWhiteSpace(defName)
            || draft.disallowedRaidStrategyDefNames.Any(value => string.Equals(
                value?.Trim(), defName, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        draft.disallowedRaidStrategyDefNames.Add(defName);
    }

    private static bool IsBlockableRaidStrategy(RaidStrategyDef def)
    {
        if (def == null
            || string.IsNullOrWhiteSpace(def.defName)
            || def.workerClass == null
            || !typeof(RaidStrategyWorker).IsAssignableFrom(def.workerClass)
            || def.arriveModes.NullOrEmpty()
            || def.selectionWeightPerPointsCurve == null
            || def.selectionWeightPerPointsCurve.PointsCount == 0
            || !StrategyCanReceiveAutomaticWeight(def))
        {
            return false;
        }

        return !string.Equals(def.defName, "ImmediateAttack", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(def.defName, "ImmediateAttackFriendly", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(def.defName, "EmergeFromWater", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(def.defName, "PsychicRitualSiege", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(def.defName, "ShamblerAssault", StringComparison.OrdinalIgnoreCase);
    }

    private static bool StrategyCanReceiveAutomaticWeight(RaidStrategyDef def)
    {
        return def.selectionWeightPerPointsCurve.Evaluate(0f) > 0f
            || def.selectionWeightPerPointsCurve.Points.Any(point => point.x > 0f && point.y > 0f);
    }

    private static string RaidStrategyLabel(RaidStrategyDef def)
    {
        return def == null ? "Unknown strategy" : PlayerFacingDefLabel(def);
    }

    private static string RaidStrategyLabel(string defName)
    {
        RaidStrategyDef def = DefDatabase<RaidStrategyDef>.GetNamedSilentFail(defName);
        return def == null ? Blank(defName) : RaidStrategyLabel(def);
    }

    private static string RaidStrategyDetail(RaidStrategyDef def)
    {
        if (def == null)
        {
            return string.Empty;
        }
        string packageId = def.modContentPack?.PackageId;
        return !string.IsNullOrWhiteSpace(packageId)
            && !packageId.StartsWith("ludeon.rimworld", StringComparison.OrdinalIgnoreCase)
            ? "Raid type added by a mod."
            : string.Empty;
    }

    private static string RaidStrategyTooltipText(string defName)
    {
        RaidStrategyDef def = DefDatabase<RaidStrategyDef>.GetNamedSilentFail(defName);
        string source = def?.modContentPack?.Name;
        return string.IsNullOrWhiteSpace(source)
            ? Blank(defName)
            : RaidStrategyLabel(def) + "\n" + def.defName + "\n" + source;
    }

    private static string FactionRelationModeLabel(FactionRelationMode mode)
    {
        return mode switch
        {
            FactionRelationMode.Neutral => "Neutral",
            FactionRelationMode.Hostile => "Hostile",
            FactionRelationMode.PermanentEnemy => "Permanent enemy",
            _ => "Choose relation"
        };
    }

    private static string FactionRelationModeDescription(FactionRelationMode mode)
    {
        return mode switch
        {
            FactionRelationMode.Neutral => "Starts neutral. Relations can improve or worsen.",
            FactionRelationMode.Hostile => "Starts hostile. Peace is possible.",
            FactionRelationMode.PermanentEnemy => "Starts hostile and can never make peace with the player.",
            _ => "Choose the starting relation with the player."
        };
    }

}
