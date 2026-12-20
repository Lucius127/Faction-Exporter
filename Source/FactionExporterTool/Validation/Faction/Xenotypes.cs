using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateXenotypes(List<FactionValidationIssue> issues, FactionExportDraft draft)
    {
        if (!ModsConfig.BiotechActive) return;
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool hasInvalidChance = false;
        foreach (XenotypeChanceDraft chance in draft.xenotypeChances)
        {
            string defName = chance.xenotypeDefName?.Trim() ?? string.Empty;
            if (!IsFiniteNonNegative(chance.chance))
            {
                AddError(
                    issues,
                    "xenotype.chance.invalid",
                    FactionValidationArea.Xenotypes,
                    "Xenotype chance must be a number of 0 or higher: "
                    + (string.IsNullOrEmpty(defName) ? "unnamed row" : defName)
                    + ".");
                hasInvalidChance = true;
            }

            if (string.IsNullOrEmpty(defName))
            {
                AddError(
                    issues,
                    "xenotype.def_name.required",
                    FactionValidationArea.Xenotypes,
                    "Choose a xenotype or remove the empty row.");
                continue;
            }

            if (!seen.Add(defName))
            {
                AddError(
                    issues,
                    "xenotype.duplicate",
                    FactionValidationArea.Xenotypes,
                    "Xenotype selected twice: " + defName + ".");
            }

            if (DefDatabase<XenotypeDef>.GetNamedSilentFail(defName) == null)
            {
                AddError(
                    issues,
                    "xenotype.missing",
                    FactionValidationArea.Xenotypes,
                    "Xenotype is unavailable: " + defName + ".");
            }
        }

        if (!hasInvalidChance
            && Mathf.Abs(draft.XenotypeTotalChance - 1f) > 0.0001f)
        {
            AddError(
                issues,
                "xenotype.total.invalid",
                FactionValidationArea.Xenotypes,
                "Xenotype chances must add up to 100%.");
        }
    }

}
