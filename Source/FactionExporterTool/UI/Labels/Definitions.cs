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
    private static string TraderKindLabel(string defName)
    {
        TraderKindDef def = DefDatabase<TraderKindDef>.GetNamedSilentFail(defName);
        if (def == null)
        {
            return Blank(defName);
        }

        return PlayerFacingTraderChoiceLabel(def);
    }

    private static string TraderKindTooltipText(string defName)
    {
        return DefTooltipText(DefDatabase<TraderKindDef>.GetNamedSilentFail(defName));
    }

    private static string GroupKindLabel(string defName)
    {
        PawnGroupKindDef def = DefDatabase<PawnGroupKindDef>.GetNamedSilentFail(defName);
        if (def == null)
        {
            return Blank(defName);
        }

        string label = string.IsNullOrEmpty(def.label) ? def.defName : def.label.CapitalizeFirst();
        return label + " (" + def.defName + ")";
    }

    private static string DefName(Def def)
    {
        return def == null ? "none" : def.defName;
    }

    private static string Blank(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? "none" : value;
    }

    private string StartedFromDisplayName()
    {
        if (draft?.IsBlankTemplate == true)
        {
            return "Blank";
        }
        FactionDef source = SourceFactionDefForDraft();
        if (source != null)
        {
            return DisplayName(source);
        }

        return Blank(FactionTechPreset.Get(draft?.techPresetKey)?.Label ?? draft?.techPresetKey);
    }
}
