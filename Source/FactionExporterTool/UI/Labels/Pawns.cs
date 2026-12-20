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
    private static string XenotypeLabel(string defName)
    {
        XenotypeDef def = DefDatabase<XenotypeDef>.GetNamedSilentFail(defName);
        if (def == null)
        {
            return Blank(defName);
        }

        string label = string.IsNullOrEmpty(def.label) ? def.defName : def.label.CapitalizeFirst();
        return label + " - " + ModSourceLabel(def.modContentPack);
    }

    private static string XenotypePickerLabel(string defName)
    {
        XenotypeDef def = DefDatabase<XenotypeDef>.GetNamedSilentFail(defName);
        if (def == null)
        {
            return Blank(defName);
        }

        return string.IsNullOrEmpty(def.label) ? def.defName : def.label.CapitalizeFirst();
    }

    private static string XenotypeTooltipText(string defName)
    {
        return DefTooltipText(DefDatabase<XenotypeDef>.GetNamedSilentFail(defName));
    }

    private static string XenotypeSourceKey(string defName)
    {
        XenotypeDef def = DefDatabase<XenotypeDef>.GetNamedSilentFail(defName);
        return ModSourceKey(def?.modContentPack);
    }

    private static string XenotypeSourceLabel(string defName)
    {
        XenotypeDef def = DefDatabase<XenotypeDef>.GetNamedSilentFail(defName);
        return ModSourceLabel(def?.modContentPack);
    }

    private static string SkillLabel(string defName)
    {
        SkillDef def = DefDatabase<SkillDef>.GetNamedSilentFail(defName);
        if (def == null)
        {
            return Blank(defName);
        }

        string label = string.IsNullOrWhiteSpace(def.label) ? def.defName : def.label.CapitalizeFirst();
        return label + " (" + def.defName + ")";
    }

    private static string TraitLabel(PawnRoleTraitDraft trait)
    {
        TraitDef def = DefDatabase<TraitDef>.GetNamedSilentFail(trait?.traitDefName);
        if (def == null)
        {
            return Blank(trait?.traitDefName);
        }

        string label = PlayerFacingDefLabel(def);
        if (HasTraitDegreeChoices(def.defName))
        {
            label += " - " + TraitDegreeChoiceLabel(def, trait.degree);
        }
        return label + " (" + def.defName + ")";
    }

    private static string HealthProfileLabel(PawnRoleHealthProfile profile)
    {
        return profile switch
        {
            PawnRoleHealthProfile.Template => "Template default",
            PawnRoleHealthProfile.None => "None",
            PawnRoleHealthProfile.Light => "Light",
            PawnRoleHealthProfile.Standard => "Standard",
            PawnRoleHealthProfile.Heavy => "Heavy",
            PawnRoleHealthProfile.Elite => "Elite",
            PawnRoleHealthProfile.Prosthetics => "Prosthetics",
            PawnRoleHealthProfile.BasicImplants => "Basic implants",
            PawnRoleHealthProfile.Bionics => "Bionics",
            PawnRoleHealthProfile.CombatBionics => "Combat bionics",
            PawnRoleHealthProfile.RoyalImplants => "Royal implants",
            PawnRoleHealthProfile.Custom => "Custom",
            _ => profile.ToString()
        };
    }

    private static string AugmentThingLabel(string defName)
    {
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
        return def == null ? Blank(defName) : PlayerFacingDefLabel(def);
    }

    private static string PawnKindLabel(string defName)
    {
        PawnKindDef def = DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
        if (def == null)
        {
            return Blank(defName);
        }

        string label = string.IsNullOrEmpty(def.label) ? def.defName : def.label.CapitalizeFirst();
        return label + " (" + def.defName + ")";
    }

    private static string PawnKindShortLabel(string defName)
    {
        PawnKindDef def = DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
        return def == null || string.IsNullOrEmpty(def.label) ? Blank(defName) : def.label.CapitalizeFirst();
    }
}
