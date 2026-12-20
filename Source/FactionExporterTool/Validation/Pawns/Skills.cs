using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateRoleSkills(
        List<FactionValidationIssue> issues,
        FactionPawnRoleDraft role,
        string label)
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (PawnRoleSkillDraft skill in role.skillRanges)
        {
            string defName = skill.skillDefName?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(defName))
            {
                AddRoleError(issues, "pawn.skill.required", role, label + ": choose a skill or remove the empty row.", "skillRanges");
                continue;
            }
            if (!seen.Add(defName))
            {
                AddRoleError(
                    issues,
                    "pawn.skill.duplicate",
                    role,
                    "Duplicate " + label + " skill: " + defName + ".",
                    "skillRanges");
            }
            if (DefDatabase<SkillDef>.GetNamedSilentFail(defName) == null)
            {
                AddRoleError(
                    issues,
                    "pawn.skill.missing",
                    role,
                    label + ": skill is unavailable: " + defName + ".",
                    "skillRanges");
            }
            if (skill.min < 0 || skill.max > 20 || skill.min > skill.max)
            {
                AddRoleError(
                    issues,
                    "pawn.skill.range",
                    role,
                    label + " skill range for " + defName + " must be 0–20, with minimum no higher than maximum.",
                    "skillRanges");
            }
        }
    }
}
