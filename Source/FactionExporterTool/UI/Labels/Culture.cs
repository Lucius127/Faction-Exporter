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
    private static string CultureLabel(string defName)
    {
        CultureDef def = DefDatabase<CultureDef>.GetNamedSilentFail(defName);
        if (def == null)
        {
            return Blank(defName);
        }

        return string.IsNullOrEmpty(def.label) ? HumanizeDefName(def.defName) : def.label.CapitalizeFirst();
    }

    private static string CultureExportLabel(string defName)
    {
        CultureDef def = DefDatabase<CultureDef>.GetNamedSilentFail(defName);
        return def == null || string.IsNullOrEmpty(def.label) ? Blank(defName) : def.label.CapitalizeFirst();
    }

    private static string CultureTooltipText(string defName)
    {
        return DefTooltipText(DefDatabase<CultureDef>.GetNamedSilentFail(defName));
    }

    private static string MemeLabel(string defName, HashSet<string> duplicateLabels = null)
    {
        MemeDef def = DefDatabase<MemeDef>.GetNamedSilentFail(defName);
        if (def == null)
        {
            return Blank(defName);
        }

        string label = PlayerFacingDefLabel(def);
        if (duplicateLabels != null && duplicateLabels.Contains(label))
        {
            return label + " - " + ModSourceLabel(def.modContentPack);
        }

        return label;
    }

    private static HashSet<string> DuplicateMemeLabels(IEnumerable<string> defNames, MemeCategory category)
    {
        return DuplicateDefLabels((defNames ?? Enumerable.Empty<string>())
            .Where(value => MemeMatchesCategory(value, category))
            .Select(value => DefDatabase<MemeDef>.GetNamedSilentFail(value))
            .Where(def => def != null));
    }

    private static string MemeExportLabel(string defName)
    {
        MemeDef def = DefDatabase<MemeDef>.GetNamedSilentFail(defName);
        return def == null || string.IsNullOrEmpty(def.label) ? Blank(defName) : def.label.CapitalizeFirst();
    }

    private static string MemeTooltipText(string defName)
    {
        MemeDef def = DefDatabase<MemeDef>.GetNamedSilentFail(defName);
        if (def == null)
        {
            return string.Empty;
        }

        string definition = def.category == MemeCategory.Structure ? StructureCategoryHelpText : MemeCategoryHelpText;
        string description = DefTooltipText(def);
        return definition + (description.Length > 0 ? "\n\n" + description : string.Empty);
    }

    private static string StyleCategoryLabel(string defName)
    {
        StyleCategoryDef def = DefDatabase<StyleCategoryDef>.GetNamedSilentFail(defName);
        if (def == null)
        {
            return Blank(defName);
        }

        return string.IsNullOrEmpty(def.label) ? HumanizeDefName(def.defName) : def.label.CapitalizeFirst();
    }

    private static string StyleExportLabel(string defName)
    {
        StyleCategoryDef def = DefDatabase<StyleCategoryDef>.GetNamedSilentFail(defName);
        return def == null || string.IsNullOrEmpty(def.label) ? Blank(defName) : def.label.CapitalizeFirst();
    }

    private static string StyleCategoryTooltipText(string defName)
    {
        StyleCategoryDef def = DefDatabase<StyleCategoryDef>.GetNamedSilentFail(defName);
        string description = DefTooltipText(def);
        if (!string.IsNullOrWhiteSpace(description))
        {
            return description;
        }

        if (def == null)
        {
            return string.Empty;
        }

        return "No description";
    }

    private static string BackstoryCategoryLabel(string category)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return "none";
        }

        switch (category)
        {
            case "ImperialCommon":
                return "Imperial common";
            case "ImperialFighter":
                return "Imperial fighters";
            case "ImperialRoyal":
                return "Imperial noble";
        }

        string spaced = Regex.Replace(category.Replace('_', ' ').Replace('-', ' '), "([a-z])([A-Z])", "$1 $2");
        return spaced.CapitalizeFirst();
    }

    private static string PreceptLabel(string defName)
    {
        PreceptDef def = DefDatabase<PreceptDef>.GetNamedSilentFail(defName);
        return def == null ? Blank(defName) : PlayerFacingDefLabel(def);
    }

    private static string PreceptTooltipText(string defName)
    {
        return DefTooltipText(DefDatabase<PreceptDef>.GetNamedSilentFail(defName));
    }
}
