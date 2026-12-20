using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateRolePsycasts(
        List<FactionValidationIssue> issues,
        FactionExportDraft draft,
        FactionPawnRoleDraft role,
        string label)
    {
        if (role.psycastProfile == PawnRolePsycastProfile.Template
            || role.psycastProfile == PawnRolePsycastProfile.None)
        {
            return;
        }

        int level = role.psycastProfile == PawnRolePsycastProfile.Custom
            ? role.psycastPsylinkLevel
            : (int)role.psycastProfile - (int)PawnRolePsycastProfile.Psylink1 + 1;
        if (level < 0 || level > 6)
        {
            AddRoleError(
                issues,
                "pawn.psycast.level",
                role,
                label + ": psylink level must be 0–6.",
                "psycastPsylinkLevel");
        }

        HashSet<string> seenAbilities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string rawAbilityDefName in role.psycastAbilityDefNames)
        {
            string abilityDefName = rawAbilityDefName?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(abilityDefName))
            {
                AddRoleError(issues, "pawn.psycast.ability.blank", role, label + ": choose a psycast or remove the empty row.", "psycastAbilityDefNames");
                continue;
            }
            if (!seenAbilities.Add(abilityDefName))
            {
                AddRoleError(issues, "pawn.psycast.ability.duplicate", role, label + ": psycast selected twice: " + abilityDefName + ".", "psycastAbilityDefNames");
                continue;
            }
            AbilityDef ability = DefDatabase<AbilityDef>.GetNamedSilentFail(abilityDefName);
            if (ability == null)
            {
                AddRoleError(issues, "pawn.psycast.ability.missing", role, label + ": psycast is unavailable: " + abilityDefName + ".", "psycastAbilityDefNames");
            }
            else if (!ability.IsPsycast)
            {
                AddRoleError(issues, "pawn.psycast.ability.not_psycast", role, label + ": ability is not a Royalty psycast: " + abilityDefName + ".", "psycastAbilityDefNames");
            }
            else if (ability.level > level)
            {
                AddRoleError(issues, "pawn.psycast.ability.level", role, label + ": " + DefLabel(ability) + " requires level " + ability.level + "; selected psylink level is " + level + ".", "psycastAbilityDefNames");
            }
            else if (role.psycastPathCategoryDefNames.Count > 0 && !role.psycastPathCategoryDefNames.Contains(ability.category?.defName))
                AddRoleError(issues, "pawn.psycast.ability.path", role, label + ": " + DefLabel(ability) + " is outside the selected psycast paths.", "psycastAbilityDefNames");
        }

        if (role.psycastAbilityDefNames.Count > 0)
        {
            return;
        }

        foreach (string defName in role.psycastPathCategoryDefNames)
        {
            string value = defName?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(value))
            {
                AddRoleError(
                    issues,
                    "pawn.psycast.path.blank",
                    role,
                    label + ": choose a psycast path or remove the empty row.",
                    "psycastPathCategoryDefNames");
            }
            else if (DefDatabase<AbilityCategoryDef>.GetNamedSilentFail(value) == null)
            {
                AddRoleError(
                    issues,
                    "pawn.psycast.path.missing",
                    role,
                    label + ": psycast path is unavailable: " + value + ".",
                    "psycastPathCategoryDefNames");
            }
            else if (seenAbilities.Count == 0
                && !DefDatabase<AbilityDef>.AllDefsListForReading.Any(def => def != null && def.IsPsycast && def.category?.defName == value && def.level <= level))
            {
                AddRoleError(issues, "pawn.psycast.path.empty", role, label + ": no psycasts in this path at psylink level " + level + ": " + value + ".", "psycastPathCategoryDefNames");
            }
        }
    }

}
