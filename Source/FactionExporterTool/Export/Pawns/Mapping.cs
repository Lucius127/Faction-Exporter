using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public static partial class FactionExportXmlWriter
{
    private static List<PawnKindExportInfo> BuildRolePawnKindExports(FactionExportDraft draft)
    {
        List<PawnKindExportInfo> exports = new List<PawnKindExportInfo>();
        HashSet<string> generatedDefNames = new HashSet<string>();
        foreach (FactionPawnRoleDraft role in draft.roles)
        {
            PawnKindDef source = DefDatabase<PawnKindDef>.GetNamedSilentFail(role.sourcePawnKindDefName);
            if (source?.race?.race == null || !source.race.race.Humanlike)
            {
                continue;
            }

            if (!TryLoadPawnKindTemplateElement(source, out XElement sourceElement))
            {
                throw new InvalidOperationException("Pawn template file not found: " + source.defName + ".");
            }

            string generatedDefName = GeneratedPawnKindDefName(draft.outputDefName, role.id);
            generatedDefName = UniqueGeneratedPawnKindDefName(generatedDefName, generatedDefNames);
            exports.Add(new PawnKindExportInfo(
                role.id,
                role.pawnType,
                source.defName,
                generatedDefName,
                sourceElement.Attribute("ParentName")?.Value,
                role.label,
                role.commonality,
                role.weaponTags,
                role.apparelTags,
                role.backstoryChildhoodCategoryNames,
                role.backstoryAdulthoodCategoryNames,
                role.backstoryCategoriesInitialized,
                role.skillRanges,
                role.forcedTraits,
                role.disallowedTraits,
                role.overrideXenotypes,
                role.allowedXenotypeDefNames,
                role.healthProfile,
                role,
                sourceElement));
        }

        AddGeneratedTraderPawnKind(draft, exports, generatedDefNames);
        return exports;
    }

    internal static bool CanExportRolePawnKindTemplate(PawnKindDef source)
    {
        return TryLoadPawnKindTemplateElement(source, out _);
    }

    internal static IReadOnlyList<string> GeneratedPawnKindDefNamesForDraft(FactionExportDraft draft)
    {
        List<string> defNames = new List<string>();
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (FactionPawnRoleDraft role in draft?.roles ?? Enumerable.Empty<FactionPawnRoleDraft>())
        {
            PawnKindDef source = DefDatabase<PawnKindDef>.GetNamedSilentFail(role?.sourcePawnKindDefName);
            if (source?.race?.race?.Humanlike != true)
            {
                continue;
            }

            defNames.Add(UniqueGeneratedPawnKindDefName(
                GeneratedPawnKindDefName(draft.outputDefName, role.id),
                seen));
        }

        if (NeedsGeneratedTraderPawnKind(draft)
            && ResolveGeneratedTraderPawnKindSource(draft)?.race?.race?.Humanlike == true)
        {
            defNames.Add(UniqueGeneratedPawnKindDefName(
                GeneratedPawnKindDefName(draft.outputDefName, GeneratedTraderRoleId),
                seen));
        }

        return defNames;
    }

    private static Dictionary<string, PawnKindExportInfo> BuildRolePawnKindRemaps(
        FactionExportDraft draft,
        IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        Dictionary<string, PawnKindExportInfo> remaps = new Dictionary<string, PawnKindExportInfo>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, PawnKindExportInfo> byRoleId = BuildRoleIdRemaps(rolePawnKinds);

        foreach (WeightedDefDraft value in PawnGroupWeightedDefs(draft?.pawnGroups))
        {
            if (value == null || string.IsNullOrWhiteSpace(value.defName) || string.IsNullOrWhiteSpace(value.roleId)
                || !byRoleId.TryGetValue(value.roleId, out PawnKindExportInfo bound)
                || remaps.ContainsKey(value.defName))
            {
                continue;
            }
            remaps.Add(value.defName, bound);
        }

        foreach (PawnKindExportInfo info in rolePawnKinds ?? Array.Empty<PawnKindExportInfo>())
        {
            if (info == null || IsGeneratedTraderPawnKind(info) || string.IsNullOrWhiteSpace(info.SourceDefName)
                || remaps.ContainsKey(info.SourceDefName))
            {
                continue;
            }
            remaps.Add(info.SourceDefName, info);
        }

        return remaps;
    }

    private static Dictionary<string, PawnKindExportInfo> BuildRoleIdRemaps(IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        Dictionary<string, PawnKindExportInfo> remaps = new Dictionary<string, PawnKindExportInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (PawnKindExportInfo info in rolePawnKinds ?? Array.Empty<PawnKindExportInfo>())
        {
            if (info == null || IsGeneratedTraderPawnKind(info) || string.IsNullOrWhiteSpace(info.RoleId)
                || remaps.ContainsKey(info.RoleId))
            {
                continue;
            }
            remaps.Add(info.RoleId, info);
        }
        return remaps;
    }

    private static Dictionary<string, PawnKindExportInfo> BuildPawnKindRemaps(FactionExportDraft draft)
    {
        Dictionary<string, PawnKindExportInfo> remaps = new Dictionary<string, PawnKindExportInfo>();
        if (!HasGearOverrides(draft))
        {
            return remaps;
        }

        foreach (string defName in CollectPawnKindDefNames(draft).Distinct())
        {
            PawnKindDef source = DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
            if (source?.race?.race == null || !source.race.race.Humanlike)
            {
                continue;
            }

            XElement sourceElement = null;
            string parentName = null;
            bool foundTemplate = TryLoadPawnKindTemplateElement(source, out sourceElement);
            if (!foundTemplate)
            {
                foundTemplate = TryResolvePawnKindParentName(source, out parentName);
            }

            if (foundTemplate)
            {
                remaps.Add(defName, new PawnKindExportInfo(
                    string.Empty,
                    string.Empty,
                    defName,
                    GeneratedPawnKindDefName(draft.outputDefName, defName),
                    sourceElement?.Attribute("ParentName")?.Value ?? parentName,
                    source.label,
                    1f,
                    draft.weaponTags,
                    draft.apparelTags,
                    draft.backstoryChildhoodCategoryNames,
                    draft.backstoryAdulthoodCategoryNames,
                    false,
                    Array.Empty<PawnRoleSkillDraft>(),
                    Array.Empty<PawnRoleTraitDraft>(),
                    Array.Empty<PawnRoleTraitDraft>(),
                    false,
                    Array.Empty<string>(),
                    PawnRoleHealthProfile.Template,
                    null,
                    sourceElement));
            }
        }

        return remaps;
    }

    private static bool HasGearOverrides(FactionExportDraft draft)
    {
        return draft.weaponTags.Any(tag => !string.IsNullOrWhiteSpace(tag))
            || draft.apparelTags.Any(tag => !string.IsNullOrWhiteSpace(tag));
    }

    private static string UniqueGeneratedPawnKindDefName(string baseName, HashSet<string> seen)
    {
        string candidate = baseName;
        int index = 2;
        while (!seen.Add(candidate))
        {
            candidate = baseName + index;
            index++;
        }

        return candidate;
    }

    private static IEnumerable<string> CollectPawnKindDefNames(FactionExportDraft draft)
    {
        if (!string.IsNullOrWhiteSpace(draft.basicMemberKindDefName))
        {
            yield return draft.basicMemberKindDefName;
        }

        foreach (PawnGroupMakerDraft group in draft.pawnGroups)
        {
            foreach (string defName in PawnKindDefNamesIn(group.options)) yield return defName;
            foreach (string defName in PawnKindDefNamesIn(group.traders)) yield return defName;
            foreach (string defName in PawnKindDefNamesIn(group.carriers)) yield return defName;
            foreach (string defName in PawnKindDefNamesIn(group.guards)) yield return defName;
        }
    }

    private static IEnumerable<string> PawnKindDefNamesIn(IEnumerable<WeightedDefDraft> values)
    {
        foreach (WeightedDefDraft value in values)
        {
            if (!string.IsNullOrWhiteSpace(value.defName))
            {
                yield return value.defName;
            }
        }
    }
}
