using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExportDraft
{
    public void NormalizeCultureConflicts()
    {
        NormalizeDefNameList(allowedCultureDefNames);
        NormalizeDefNameList(requiredMemeDefNames);
        NormalizeDefNameList(allowedMemeDefNames);
        NormalizeDefNameList(disallowedMemeDefNames);
        NormalizeDefNameList(styleCategoryDefNames);
        NormalizeDefNameList(disallowedPreceptDefNames);
        NormalizeDefNameList(disallowedRaidStrategyDefNames);

        HashSet<string> required = new HashSet<string>(
            requiredMemeDefNames
                .Select(value => value?.Trim())
                .Where(value => !string.IsNullOrWhiteSpace(value)),
            System.StringComparer.OrdinalIgnoreCase);
        disallowedMemeDefNames.RemoveAll(value => required.Contains(value?.Trim() ?? string.Empty));
    }

    private static void NormalizeDefNameList(List<string> values)
    {
        if (values == null || values.Count == 0)
        {
            return;
        }

        HashSet<string> seen = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
        List<string> normalized = new List<string>();
        foreach (string value in values)
        {
            string trimmed = value?.Trim();
            if (!string.IsNullOrWhiteSpace(trimmed) && seen.Add(trimmed))
            {
                normalized.Add(trimmed);
            }
        }

        values.Clear();
        values.AddRange(normalized);
    }

    public FactionPawnRoleDraft AddPawnType(string pawnType, string label, string sourcePawnKindDefName)
    {
        pawnRolesInitialized = true;
        humanlikeFaction = true;
        FactionPawnRoleDraft role = new FactionPawnRoleDraft(
            UniqueRoleId(string.IsNullOrWhiteSpace(label) ? sourcePawnKindDefName : label),
            string.IsNullOrWhiteSpace(label) ? RoleLabelFromPawnKind(sourcePawnKindDefName) : label,
            string.IsNullOrWhiteSpace(pawnType) ? PawnTypeFromPawnKind(sourcePawnKindDefName) : pawnType,
            sourcePawnKindDefName,
            string.Empty,
            1f);
        role.backstoryChildhoodCategoryNames.AddRange(BackstoryCategoriesForRole(role, BackstorySlot.Childhood));
        role.backstoryAdulthoodCategoryNames.AddRange(BackstoryCategoriesForRole(role, BackstorySlot.Adulthood));
        role.backstoryCategoriesInitialized = true;
        roles.Add(role);
        return role;
    }

    public FactionPawnRoleDraft AddPawnType(PawnTypeDefinition definition)
    {
        pawnRolesInitialized = true;
        humanlikeFaction = true;
        FactionPawnRoleDraft role = new FactionPawnRoleDraft(
            UniqueRoleId(definition?.Label ?? "PawnType"),
            definition?.Label ?? "New pawn type",
            definition?.Label ?? "Civilian",
            definition?.ResolveSourceDefName(techPresetKey) ?? string.Empty,
            string.Empty,
            1f);
        FactionTechPreset.ApplySuggestedGear(role, techPresetKey);
        role.backstoryChildhoodCategoryNames.AddRange(BackstoryCategoriesForRole(role, BackstorySlot.Childhood));
        role.backstoryAdulthoodCategoryNames.AddRange(BackstoryCategoriesForRole(role, BackstorySlot.Adulthood));
        role.backstoryCategoriesInitialized = true;
        roles.Add(role);
        return role;
    }

    public void ApplyPawnTypeDefinition(FactionPawnRoleDraft role, PawnTypeDefinition definition)
    {
        if (role == null || definition == null)
        {
            return;
        }

        role.pawnType = definition.Label;
        if (!role.IsFactionLeader)
        {
            fixedLeaderRoleBindings.RemoveAll(binding => System.String.Equals(binding?.roleId, role.id, System.StringComparison.OrdinalIgnoreCase));
        }
        role.sourcePawnKindDefName = definition.ResolveSourceDefName(techPresetKey);
        if (string.IsNullOrWhiteSpace(role.label) || role.label == "New pawn type")
        {
            role.label = definition.Label;
        }

        role.weaponTags.Clear();
        role.apparelTags.Clear();
        FactionTechPreset.ApplySuggestedGear(role, techPresetKey);
        if (!role.backstoryCategoriesInitialized
            && role.backstoryChildhoodCategoryNames.Count == 0
            && role.backstoryAdulthoodCategoryNames.Count == 0
            && string.IsNullOrWhiteSpace(sourceDefName))
        {
            role.backstoryChildhoodCategoryNames.AddRange(BackstoryCategoriesForRole(role, BackstorySlot.Childhood));
            role.backstoryAdulthoodCategoryNames.AddRange(BackstoryCategoriesForRole(role, BackstorySlot.Adulthood));
            role.backstoryCategoriesInitialized = true;
        }
        role.SyncBuffer();
    }

}
