using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateRoleXenotypes(
        List<FactionValidationIssue> issues,
        FactionExportDraft draft,
        FactionPawnRoleDraft role,
        string label)
    {
        if (!ModsConfig.BiotechActive) return;
        PawnXenotypeRules rules = FactionExportXmlWriter.RoleXenotypeRules(draft, role);
        if (rules.PreserveTemplate)
            foreach (XenotypeChanceDraft chance in rules.Chances)
                if (DefDatabase<XenotypeDef>.GetNamedSilentFail(chance.xenotypeDefName) == null)
                    AddRoleError(issues, "pawn.xenotype.template_missing", role,
                        label + ": template xenotype is unavailable: " + chance.xenotypeDefName + ".", "sourcePawnKindDefName");
        if (!role.overrideXenotypes) return;

        HashSet<string> factionChoices = new HashSet<string>(
            PositiveFactionXenotypeDefNames(draft),
            StringComparer.OrdinalIgnoreCase);
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool hasAny = false;
        foreach (string value in role.allowedXenotypeDefNames)
        {
            string defName = value?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(defName))
            {
                AddRoleError(
                    issues,
                    "pawn.xenotype.required",
                    role,
                    label + ": choose a xenotype or remove the empty row.",
                    "allowedXenotypeDefNames");
                continue;
            }

            hasAny = true;
            if (!seen.Add(defName))
            {
                AddRoleError(
                    issues,
                    "pawn.xenotype.duplicate",
                    role,
                    "Duplicate " + label + " allowed xenotype: " + defName + ".",
                    "allowedXenotypeDefNames");
            }
            XenotypeDef xenotype = DefDatabase<XenotypeDef>.GetNamedSilentFail(defName);
            if (xenotype == null)
            {
                AddRoleError(
                    issues,
                    "pawn.xenotype.missing",
                    role,
                    label + ": xenotype is unavailable: " + defName + ".",
                    "allowedXenotypeDefNames");
            }
            else if (IsCombatRole(role) && !xenotype.canGenerateAsCombatant)
            {
                AddRoleError(
                    issues,
                    "pawn.xenotype.not_combat_capable",
                    role,
                    label + ": xenotype cannot fight: " + defName + ".",
                    "allowedXenotypeDefNames");
            }
            if (!factionChoices.Contains(defName))
            {
                AddRoleError(
                    issues,
                    "pawn.xenotype.not_in_faction",
                    role,
                    label + ": xenotype has no chance in the faction's xenotype list: " + defName + ".",
                    "allowedXenotypeDefNames");
            }
        }

        if (!hasAny)
        {
            AddRoleError(
                issues,
                "pawn.xenotype.none",
                role,
                label + ": choose at least one allowed xenotype.",
                "allowedXenotypeDefNames");
        }
    }
}
