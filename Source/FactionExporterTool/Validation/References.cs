using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void AddMissingDefIssues<T>(
        List<FactionValidationIssue> issues,
        IEnumerable<string> defNames,
        string code,
        FactionValidationArea area,
        string label)
        where T : Def
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string defName in defNames ?? Enumerable.Empty<string>())
        {
            string trimmed = defName?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(trimmed))
            {
                continue;
            }
            if (!seen.Add(trimmed))
            {
                continue;
            }
            if (DefDatabase<T>.GetNamedSilentFail(trimmed) == null)
            {
                AddError(issues, code + ".missing", area, label + " is unavailable: " + trimmed + ".");
            }
        }
    }

    private static void AddMissingDefIssue<T>(
        List<FactionValidationIssue> issues,
        string defName,
        string code,
        FactionValidationArea area,
        string label)
        where T : Def
    {
        string trimmed = defName?.Trim() ?? string.Empty;
        if (!string.IsNullOrEmpty(trimmed) && DefDatabase<T>.GetNamedSilentFail(trimmed) == null)
        {
            AddError(issues, code, area, label + " is unavailable: " + trimmed + ".");
        }
    }

    private static void ValidateWeightedDefs<T>(
        List<FactionValidationIssue> issues,
        IEnumerable<WeightedDefDraft> values,
        IReadOnlyCollection<string> roleIds,
        IReadOnlyCollection<FactionPawnRoleDraft> roles,
        string code,
        string label)
        where T : Def
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (WeightedDefDraft value in values ?? Enumerable.Empty<WeightedDefDraft>())
        {
            string defName = value?.defName?.Trim() ?? string.Empty;
            string roleId = value?.roleId?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(defName))
            {
                AddError(issues, code + ".blank", FactionValidationArea.Trade, label + " selection is empty.");
                continue;
            }
            string identity = string.IsNullOrEmpty(roleId) ? "def:" + defName : "role:" + roleId;
            if (!seen.Add(identity))
            {
                AddError(
                    issues,
                    code + ".duplicate",
                    FactionValidationArea.Trade,
                    "Duplicate " + label + ": " + (string.IsNullOrEmpty(roleId) ? defName : roleId) + ".");
            }
            if (!string.IsNullOrEmpty(roleId))
            {
                if (roleIds == null || !roleIds.Contains(roleId, StringComparer.OrdinalIgnoreCase))
                {
                    AddError(
                        issues,
                        code + ".role_missing",
                        FactionValidationArea.Trade,
                        label + " refers to a deleted pawn type: " + roleId + ".");
                }
            }
            else if (DefDatabase<T>.GetNamedSilentFail(defName) == null)
            {
                AddError(issues, code + ".missing", FactionValidationArea.Trade, label + " is unavailable: " + defName + ".");
            }
            else if (typeof(T) == typeof(PawnKindDef)
                && (roles ?? Array.Empty<FactionPawnRoleDraft>())
                    .Count(role => string.Equals(role?.sourcePawnKindDefName, defName, StringComparison.OrdinalIgnoreCase)) > 1)
            {
                AddError(
                    issues,
                    code + ".role_ambiguous",
                    FactionValidationArea.Trade,
                    label + " matches several pawn types. Choose which one to use: " + defName + ".");
            }
            if (!IsFiniteNonNegative(value.weight))
            {
                AddError(issues, code + ".weight", FactionValidationArea.Trade, label + " weight must be a number of 0 or higher: " + defName + ".");
            }
        }
    }

}
