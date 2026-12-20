using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateFixedLeaderBindings(
        List<FactionValidationIssue> issues,
        FactionExportDraft draft)
    {
        Dictionary<string, List<FactionPawnRoleDraft>> rolesById = draft.roles
            .Where(role => role != null && !string.IsNullOrWhiteSpace(role.id))
            .GroupBy(role => role.id.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.OrdinalIgnoreCase);
        Dictionary<string, List<FactionPawnRoleDraft>> rolesBySource = draft.roles
            .Where(role => role != null && !string.IsNullOrWhiteSpace(role.sourcePawnKindDefName))
            .GroupBy(role => role.sourcePawnKindDefName.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < draft.fixedLeaderRoleBindings.Count; i++)
        {
            FixedLeaderRoleBindingDraft binding = draft.fixedLeaderRoleBindings[i];
            string sourceDefName = binding?.sourcePawnKindDefName?.Trim() ?? string.Empty;
            string label = "Fixed leader " + (i + 1)
                + (string.IsNullOrWhiteSpace(sourceDefName) ? string.Empty : " (" + sourceDefName + ")");
            string roleId = binding?.roleId?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(roleId))
            {
                int sourceMatches = rolesBySource.TryGetValue(sourceDefName, out List<FactionPawnRoleDraft> matches)
                    ? matches.Count
                    : 0;
                AddError(
                    issues,
                    sourceMatches > 1 ? "pawn.fixed_leader.binding_ambiguous" : "pawn.fixed_leader.binding_missing",
                    FactionValidationArea.PawnTypes,
                    sourceMatches > 1
                        ? label + " matches several pawn types. Choose one leader."
                        : label + " has no assigned pawn type.");
                continue;
            }

            if (!rolesById.TryGetValue(roleId, out List<FactionPawnRoleDraft> roleMatches) || roleMatches.Count == 0)
            {
                AddError(
                    issues,
                    "pawn.fixed_leader.binding_missing",
                    FactionValidationArea.PawnTypes,
                    label + " refers to a deleted pawn type: " + roleId + ".");
            }
            else if (roleMatches.Count > 1)
            {
                AddError(
                    issues,
                    "pawn.fixed_leader.binding_ambiguous",
                    FactionValidationArea.PawnTypes,
                    label + " refers to a repeated pawn ID: " + roleId + ".");
            }
        }
    }
}
