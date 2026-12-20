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
    private void ShowPsycastProfileMenu(FactionPawnRoleDraft role)
    {
        List<FloatMenuOption> options = Enum.GetValues(typeof(PawnRolePsycastProfile))
            .Cast<PawnRolePsycastProfile>()
            .Select(profile => new FloatMenuOption(PsycastProfileLabel(profile), delegate
            {
                InvalidateValidation();
                role.psycastProfile = profile;
                if (profile != PawnRolePsycastProfile.Custom)
                {
                    role.psycastPsylinkLevel = PsycastLevelForProfile(profile);
                    role.psycastPsylinkLevelBuffer = role.psycastPsylinkLevel.ToString();
                }
            }))
            .ToList();
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private void ShowAddPsycastPathMenu(FactionPawnRoleDraft role)
    {
        int maxLevel = Math.Max(1, RolePsycastLevel(role));
        HashSet<string> selected = new HashSet<string>(role.psycastPathCategoryDefNames.Where(value => !string.IsNullOrWhiteSpace(value)), StringComparer.OrdinalIgnoreCase);
        List<AbilityCategoryDef> choices = DefDatabase<AbilityCategoryDef>.AllDefsListForReading
            .Where(def => def != null && !selected.Contains(def.defName) && PsycastPathHasAbilities(def, maxLevel))
            .OrderBy(def => def.displayOrder)
            .ThenBy(PlayerFacingDefLabel)
            .ToList();
        ShowGroupedDefMenu(
            "Choose psycast path",
            choices,
            PlayerFacingDefLabel,
            def => string.Empty,
            def => role.psycastPathCategoryDefNames.Add(def.defName),
            "No psycast paths available");
    }

    private void ShowAddPsycastAbilityMenu(FactionPawnRoleDraft role)
    {
        int maxLevel = Math.Max(0, RolePsycastLevel(role));
        HashSet<string> selected = new HashSet<string>(
            role.psycastAbilityDefNames.Where(value => !string.IsNullOrWhiteSpace(value)),
            StringComparer.OrdinalIgnoreCase);
        List<AbilityDef> choices = DefDatabase<AbilityDef>.AllDefsListForReading
            .Where(def => def != null
                && def.IsPsycast
                && def.level <= maxLevel
                && (role.psycastPathCategoryDefNames.Count == 0 || role.psycastPathCategoryDefNames.Contains(def.category?.defName))
                && !selected.Contains(def.defName))
            .OrderBy(def => def.category?.displayOrder ?? int.MaxValue)
            .ThenBy(def => def.level)
            .ThenBy(PlayerFacingDefLabel)
            .ToList();
        ShowGroupedDefMenu(
            "Choose psycast",
            choices,
            PsycastAbilityLabel,
            def => def.category == null ? string.Empty : PlayerFacingDefLabel(def.category),
            def => role.psycastAbilityDefNames.Add(def.defName),
            maxLevel <= 0 ? "Choose a psylink level first" : "No additional psycasts are available");
    }

    private void ShowPsycastTitleMenu(FactionPawnRoleDraft role)
    {
        int psylinkLevel = RolePsycastLevel(role);
        List<FloatMenuOption> options = new List<FloatMenuOption>
        {
            new FloatMenuOption("Automatic", delegate
            {
                InvalidateValidation();
                role.psycastTitleMode = PawnRolePsycastTitleMode.Automatic;
                role.psycastRoyalTitleDefName = string.Empty;
            }),
            new FloatMenuOption("No title", delegate
            {
                InvalidateValidation();
                role.psycastTitleMode = PawnRolePsycastTitleMode.None;
                role.psycastRoyalTitleDefName = string.Empty;
            })
        };

        foreach (RoyalTitleDef title in RoyalTitlesForDraft()
            .Where(title => psylinkLevel <= 0 || title.maxPsylinkLevel >= psylinkLevel)
            .OrderBy(title => title.seniority))
        {
            options.Add(new FloatMenuOption(RoyalTitleChoiceLabel(title), delegate
            {
                InvalidateValidation();
                role.psycastTitleMode = PawnRolePsycastTitleMode.Required;
                role.psycastRoyalTitleDefName = title.defName;
            }));
        }

        Find.WindowStack.Add(new FloatMenu(options));
    }
}
