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
    private static string PawnGroupSummary(FactionExportDraft preview)
    {
        if (preview?.pawnGroups == null || preview.pawnGroups.Count == 0)
        {
            return "none";
        }

        return string.Join(", ", preview.pawnGroups
            .GroupBy(maker => maker?.kindDefName ?? "none")
            .OrderBy(group => group.Key)
            .Select(group => group.Key + ": " + group.Count()));
    }

    private static string XenotypeSummary(FactionExportDraft preview)
    {
        List<string> parts = (preview?.xenotypeChances ?? new List<XenotypeChanceDraft>())
            .Where(chance => chance.chance > 0.0001f)
            .Select(chance => chance.xenotypeDefName + " " + chance.chance.ToStringPercent())
            .ToList();

        return parts.Count == 0 ? "none" : string.Join(", ", parts);
    }

    private static string TraderSummary(FactionExportDraft preview)
    {
        if (preview == null)
        {
            return "none";
        }

        List<string> parts = new List<string>();
        AddStringSummary(parts, "base", preview.baseTraderKindDefNames);
        AddStringSummary(parts, "caravan", preview.caravanTraderKindDefNames);
        AddStringSummary(parts, "visitor", preview.visitorTraderKindDefNames);
        AddStringSummary(parts, "orbital", preview.orbitalTraderKindDefNames);
        return parts.Count == 0 ? "none" : string.Join("; ", parts);
    }

    private static string CultureSummary(FactionExportDraft preview)
    {
        if (preview == null)
        {
            return "none";
        }

        List<string> parts = new List<string>();
        if (preview.allowedCultureDefNames.Count > 0)
        {
            parts.Add("cultures: " + string.Join(", ", preview.allowedCultureDefNames));
        }
        AddStringSummary(parts, "required", preview.requiredMemeDefNames);
        AddStringSummary(parts, "allowed", preview.allowedMemeDefNames);
        if (!preview.UsesAllowedMemeFilter)
        {
            AddStringSummary(parts, "blocked", preview.disallowedMemeDefNames);
        }
        AddStringSummary(parts, "styles", preview.styleCategoryDefNames);
        return parts.Count == 0 ? "none" : string.Join("; ", parts);
    }

    private string DraftCultureSummary()
    {
        List<string> parts = new List<string>();
        if (draft.allowedCultureDefNames.Count > 0)
        {
            parts.Add("cultures: " + string.Join(", ", draft.allowedCultureDefNames));
        }
        if (ModsConfig.IdeologyActive)
        {
            AddStringSummary(parts, "required", draft.requiredMemeDefNames);
            AddStringSummary(parts, "allowed", draft.allowedMemeDefNames);
            if (!draft.UsesAllowedMemeFilter)
            {
                AddStringSummary(parts, "blocked", draft.disallowedMemeDefNames);
            }
            AddStringSummary(parts, "styles", draft.styleCategoryDefNames);
        }
        return parts.Count == 0 ? "none" : string.Join("; ", parts);
    }

    private string DraftLoadoutSummary()
    {
        if (draft.loadouts.Count == 0)
        {
            return "starting pawn's gear";
        }

        return string.Join("; ", draft.loadouts.Select(loadout =>
        {
            List<string> parts = new List<string>();
            AddStringSummary(parts, "weapons", loadout.weaponTags);
            AddStringSummary(parts, "apparel", loadout.apparelTags);
            string summary = parts.Count == 0 ? "inherit" : string.Join(", ", parts);
            return LoadoutLabel(loadout.id) + ": " + summary;
        }));
    }

    private static string ColorSummary(List<Color> colors)
    {
        if (colors == null || colors.Count == 0)
        {
            return "inherit";
        }

        return string.Join(", ", colors.Select(ColorText));
    }

    private static string ColorText(Color color)
    {
        return "(" + color.r.ToString("0.###") + ", " + color.g.ToString("0.###") + ", " + color.b.ToString("0.###") + ")";
    }

    private static void AddStringSummary(List<string> parts, string label, List<string> values)
    {
        if (values != null && values.Count > 0)
        {
            parts.Add(label + ": " + string.Join(", ", values));
        }
    }

    private static string WorldGenSummary(FactionExportDraft preview)
    {
        return "settlement weight " + preview.settlementGenerationWeight.ToString("0.###")
            + ", required " + preview.requiredCountAtGameStart
            + ", starting " + preview.startingCountAtWorldCreation
            + ", maximum factions " + preview.maxConfigurableAtWorldCreation;
    }

    private static string BehaviorSummary(FactionExportDraft preview)
    {
        List<string> flags = new List<string>();
        if (preview.hidden) flags.Add("hidden");
        if (preview.humanlikeFaction) flags.Add("humanlike");
        if (preview.canMakeRandomly) flags.Add("random");
        if (preview.relationMode == FactionRelationMode.Hostile) flags.Add("natural enemy");
        if (preview.relationMode == FactionRelationMode.PermanentEnemy) flags.Add("permanent enemy");
        if (preview.canSiege) flags.Add("sieges");
        if (preview.canStageAttacks) flags.Add("staged attacks");
        return flags.Count == 0 ? "none" : string.Join(", ", flags);
    }

    private static string TemplateFlavor(string defName)
    {
        return defName switch
        {
            "OutlanderCivil" => "Neutral modern settlements.",
            "OutlanderRough" => "Hostile modern settlements.",
            "TribeCivil" => "Tribal settlements with trade.",
            "TribeRough" => "Hostile tribal settlements.",
            "TribeSavage" => "Permanently hostile tribal raiders.",
            "Pirate" => "Permanently hostile raiders.",
            "Empire" => "Ultratech faction with royal titles and honor.",
            "TradersGuild" => "Trade faction from Odyssey.",
            _ => "A starting point from the base game.",
        };
    }

    private static string GroupTitle(PawnGroupMakerDraft group)
    {
        return string.IsNullOrEmpty(group.kindDefName) ? "Group" : group.kindDefName;
    }

    private static string GroupSummary(PawnGroupMakerDraft group)
    {
        return "commonality " + group.commonality.ToString("0.###")
            + ", options " + WeightedListSummary(group.options)
            + ", traders " + WeightedListSummary(group.traders)
            + ", carriers " + WeightedListSummary(group.carriers)
            + ", guards " + WeightedListSummary(group.guards);
    }

    private static string WeightedListSummary(List<WeightedDefDraft> values)
    {
        if (values == null || values.Count == 0)
        {
            return "none";
        }

        IEnumerable<string> preview = values.Take(4).Select(value => value.defName + " " + value.weight.ToString("0.###"));
        string suffix = values.Count > 4 ? " +" + (values.Count - 4) : string.Empty;
        return string.Join(", ", preview) + suffix;
    }

    private static string WeightedListFull(List<WeightedDefDraft> values)
    {
        if (values == null || values.Count == 0)
        {
            return "none";
        }

        return string.Join(", ", values.Select(value => value.defName + " " + value.weight.ToString("0.###")));
    }

}
