using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateRoleTraits(
        List<FactionValidationIssue> issues,
        FactionPawnRoleDraft role,
        string label)
    {
        ValidateTraitRows(issues, role, role.forcedTraits, label + ": required trait", "forcedTraits");
        ValidateTraitRows(issues, role, role.disallowedTraits, label + ": blocked trait", "disallowedTraits");

        List<TraitChoice> forced = EffectiveForcedTraits(role);
        foreach (IGrouping<TraitDef, TraitChoice> group in forced
                     .Where(choice => choice.Def != null)
                     .GroupBy(choice => choice.Def))
        {
            if (group.Select(choice => choice.Degree).Distinct().Count() > 1)
            {
                AddRoleError(
                    issues,
                    "pawn.trait.forced_multiple_degrees",
                    role,
                    label + ": several levels of the same trait are required: " + DefLabel(group.Key) + ".",
                    "forcedTraits");
            }
        }
    }

    private static void ValidateTraitRows(
        List<FactionValidationIssue> issues,
        FactionPawnRoleDraft role,
        IEnumerable<PawnRoleTraitDraft> traits,
        string label,
        string field)
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (PawnRoleTraitDraft trait in traits)
        {
            string defName = trait.traitDefName?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(defName))
            {
                AddRoleError(issues, "pawn.trait.required", role, label + " selection is empty.", field);
                continue;
            }

            string key = defName + "#" + trait.degree;
            if (!seen.Add(key))
            {
                AddRoleError(
                    issues,
                    "pawn.trait.duplicate",
                    role,
                    "Duplicate " + label + ": " + defName + " level " + trait.degree + ".",
                    field);
            }

            TraitDef def = DefDatabase<TraitDef>.GetNamedSilentFail(defName);
            if (def == null)
            {
                AddRoleError(
                    issues,
                    "pawn.trait.missing",
                    role,
                    label + " is unavailable: " + defName + ".",
                    field);
            }
            else if (def.degreeDatas != null
                     && def.degreeDatas.Count > 0
                     && def.degreeDatas.All(data => data.degree != trait.degree))
            {
                AddRoleError(
                    issues,
                    "pawn.trait.degree",
                    role,
                    label + " " + defName + " has no level " + trait.degree + ".",
                    field);
            }
        }
    }
}
