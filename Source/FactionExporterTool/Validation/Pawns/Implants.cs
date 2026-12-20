using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateRoleHealth(
        List<FactionValidationIssue> issues,
        FactionPawnRoleDraft role,
        string label)
    {
        if (role.healthProfile != PawnRoleHealthProfile.Custom)
        {
            return;
        }

        if (!IsFiniteNonNegative(role.augmentChance) || role.augmentChance > 1f)
        {
            AddRoleError(
                issues,
                "pawn.health.chance",
                role,
                label + ": implant chance must be 0%–100%.",
                "augmentChance");
        }
        if (!IsFiniteNonNegative(role.augmentMoneyMin)
            || !IsFiniteNonNegative(role.augmentMoneyMax)
            || role.augmentMoneyMin > role.augmentMoneyMax)
        {
            AddRoleError(
                issues,
                "pawn.health.money",
                role,
                label + ": implant budget must be 0 or higher, with minimum no higher than maximum.",
                "augmentMoney");
        }
        if (role.augmentMaxAmount < 0)
        {
            AddRoleError(
                issues,
                "pawn.health.max_amount",
                role,
                label + ": maximum implants must be 0 or higher.",
                "augmentMaxAmount");
        }

        foreach (string defName in role.augmentRequiredThingDefNames)
        {
            string value = defName?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(value))
            {
                AddRoleError(
                    issues,
                    "pawn.health.required_augment.blank",
                    role,
                    label + ": choose a required implant or remove the empty row.",
                    "augmentRequiredThingDefNames");
            }
            else if (DefDatabase<ThingDef>.GetNamedSilentFail(value) == null)
            {
                AddRoleError(
                    issues,
                    "pawn.health.required_augment.missing",
                    role,
                    label + ": required implant is unavailable: " + value + ".",
                    "augmentRequiredThingDefNames");
            }
        }

        HashSet<string> allowed = DefNameSet(role.augmentAllowedTags);
        foreach (string tag in role.augmentDisallowedTags.Where(value => !string.IsNullOrWhiteSpace(value)))
        {
            if (allowed.Contains(tag.Trim()))
            {
                AddRoleError(
                    issues,
                    "pawn.health.tag_conflict",
                    role,
                    label + ": implant group is both allowed and blocked: " + tag.Trim() + ".",
                    "augmentAllowedTags");
            }
        }

        foreach (string tag in allowed)
        {
            bool hasProvider = DefDatabase<ThingDef>.AllDefsListForReading.Any(
                def => def?.techHediffsTags != null && def.techHediffsTags.Contains(tag));
            if (!hasProvider)
            {
                AddRoleWarning(
                    issues,
                    "pawn.health.tag_empty",
                    role,
                    label + ": no available implants match group " + tag + ".",
                    "augmentAllowedTags");
            }
        }
    }
}
