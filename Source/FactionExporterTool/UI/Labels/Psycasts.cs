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
    private static string PsycastProfileLabel(PawnRolePsycastProfile profile)
    {
        return profile switch
        {
            PawnRolePsycastProfile.Template => "Template default",
            PawnRolePsycastProfile.None => "None",
            PawnRolePsycastProfile.Psylink1 => "Psylink level 1",
            PawnRolePsycastProfile.Psylink2 => "Psylink level 2",
            PawnRolePsycastProfile.Psylink3 => "Psylink level 3",
            PawnRolePsycastProfile.Psylink4 => "Psylink level 4",
            PawnRolePsycastProfile.Psylink5 => "Psylink level 5",
            PawnRolePsycastProfile.Psylink6 => "Psylink level 6",
            PawnRolePsycastProfile.Custom => "Custom",
            _ => profile.ToString()
        };
    }

    private static string PsycastAbilityLabel(string defName)
    {
        AbilityDef def = DefDatabase<AbilityDef>.GetNamedSilentFail(defName);
        return def == null ? Blank(defName) : PsycastAbilityLabel(def);
    }

    private static string PsycastAbilityLabel(AbilityDef def)
    {
        if (def == null)
        {
            return "Unknown ability";
        }

        string label = PlayerFacingDefLabel(def);
        return def.level > 0 ? label + " - level " + def.level : label;
    }

    private static string PsycastPathLabel(string defName)
    {
        AbilityCategoryDef def = DefDatabase<AbilityCategoryDef>.GetNamedSilentFail(defName);
        return def == null ? Blank(defName) : PlayerFacingDefLabel(def);
    }

    private static string VpePathLabel(string defName)
    {
        VpePathInfo info = VpeCompatibility.PathNamed(defName);
        return info == null ? Blank(defName) : info.Label;
    }

    private static string VpeAbilityLabel(string defName)
    {
        VpeAbilityInfo info = VpeCompatibility.AbilityNamed(defName);
        return info == null ? Blank(defName) : VpeAbilityLabel(info);
    }

    private static string VpeAbilityLabel(VpeAbilityInfo info)
    {
        if (info == null)
        {
            return "Unknown VPE psycast";
        }
        string level = info.Level > 0 ? " - level " + info.Level : string.Empty;
        return info.PathLabel + " - " + info.Label + level;
    }

    private static string MeditationFocusLabel(string defName)
    {
        MeditationFocusDef def = DefDatabase<MeditationFocusDef>.GetNamedSilentFail(defName);
        return def == null ? (string.IsNullOrWhiteSpace(defName) ? "Choose focus" : Blank(defName)) : PlayerFacingDefLabel(def);
    }

    private static string PsycastRoyalTitleLabel(FactionPawnRoleDraft role)
    {
        return role?.psycastTitleMode switch
        {
            PawnRolePsycastTitleMode.None => "No title",
            PawnRolePsycastTitleMode.Required => RoyalTitleLabel(role.psycastRoyalTitleDefName),
            _ => "Automatic"
        };
    }

    private static string RoyalTitleLabel(string defName)
    {
        RoyalTitleDef def = DefDatabase<RoyalTitleDef>.GetNamedSilentFail(defName);
        return def == null ? Blank(defName) : PlayerFacingDefLabel(def);
    }

    private static string RoyalTitleChoiceLabel(RoyalTitleDef title)
    {
        if (title == null)
        {
            return "Unknown title";
        }

        string label = PlayerFacingDefLabel(title);
        return title.maxPsylinkLevel > 0 ? label + " - psylink " + title.maxPsylinkLevel : label;
    }
}
