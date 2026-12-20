using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateRoleWeaponXenotypes(
        List<FactionValidationIssue> issues,
        FactionExportDraft draft,
        FactionPawnRoleDraft role,
        PawnKindDef source,
        string label)
    {
        if (!ModsConfig.BiotechActive || source?.race?.race?.Humanlike != true) return;
        List<ThingDef> weapons = role.exactWeapon
            ? PawnGearUtility.WeaponNames(role).Select(DefDatabase<ThingDef>.GetNamedSilentFail)
                .Where(PawnGearUtility.IsWieldableWeapon).ToList()
            : DefDatabase<ThingDef>.AllDefsListForReading.Where(def => def != null
                && def.equipmentType == EquipmentType.Primary && def.generateCommonality > 0f
                && def.generateAllowChance > 0f && def.weaponTags?.Any(role.weaponTags.Contains) == true).ToList();
        if (weapons.Count == 0) return;

        foreach (XenotypeDef xenotype in PossibleRoleXenotypes(draft, role))
        {
            if (xenotype.forbiddenWeaponClasses.NullOrEmpty()
                || !weapons.All(weapon => weapon.weaponClasses?.Any(xenotype.forbiddenWeaponClasses.Contains) == true)) continue;
            AddRoleWarning(issues, "pawn.weapon.xenotype_unarmed", role,
                label + ": " + DefLabel(xenotype) + " pawns may spawn unarmed. Their xenotype forbids "
                + (role.exactWeapon ? "all selected weapons" : "all weapons in the selected groups")
                + " as starting equipment.", role.exactWeapon ? "weapon" : "weaponTags");
        }
    }

    private static void ValidateRoleTagProviders(
        List<FactionValidationIssue> issues,
        FactionPawnRoleDraft role,
        string label)
    {
        EnsureTagProviderIndex();
        List<string> weaponTags = (role.exactWeapon ? Enumerable.Empty<string>() : role.weaponTags)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        foreach (string tag in weaponTags)
        {
            if (!WeaponTagProviderPackageIds.ContainsKey(tag))
            {
                AddRoleWarning(
                    issues,
                    "pawn.weapon_tag.empty",
                    role,
                    label + ": no available weapons match group " + tag + ".",
                    "weaponTags");
            }
        }

        foreach (string tag in (role.exactApparel ? Enumerable.Empty<string>() : role.apparelTags).Where(value => !string.IsNullOrWhiteSpace(value)).Distinct(StringComparer.Ordinal))
        {
            if (!ApparelTagProviders.Contains(tag))
            {
                AddRoleWarning(
                    issues,
                    "pawn.apparel_tag.empty",
                    role,
                    label + ": no available clothing matches group " + tag + ".",
                    "apparelTags");
            }
        }
    }

    private static void EnsureTagProviderIndex()
    {
        int defCount = DefDatabase<ThingDef>.DefCount;
        if (indexedThingDefCount == defCount)
        {
            return;
        }

        WeaponTagProviderPackageIds.Clear();
        ApparelTagProviders.Clear();
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def?.IsWeapon == true
                && def.equipmentType == EquipmentType.Primary
                && def.weaponTags != null)
            {
                string packageId = def.modContentPack?.PackageId ?? string.Empty;
                foreach (string tag in def.weaponTags.Where(value => !string.IsNullOrWhiteSpace(value)))
                {
                    if (!WeaponTagProviderPackageIds.TryGetValue(tag, out HashSet<string> providerPackageIds))
                    {
                        providerPackageIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        WeaponTagProviderPackageIds.Add(tag, providerPackageIds);
                    }
                    providerPackageIds.Add(packageId);
                }
            }

            if (def?.IsApparel == true && def.apparel?.tags != null)
            {
                foreach (string tag in def.apparel.tags.Where(value => !string.IsNullOrWhiteSpace(value)))
                {
                    ApparelTagProviders.Add(tag);
                }
            }
        }
        indexedThingDefCount = defCount;
    }

}
