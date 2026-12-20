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
    private static void AddGeneratedTraderPawnKind(FactionExportDraft draft, List<PawnKindExportInfo> exports, HashSet<string> generatedDefNames)
    {
        if (!NeedsGeneratedTraderPawnKind(draft))
        {
            return;
        }

        PawnKindDef source = ResolveTraderPawnKindSource(draft, exports);
        if (source?.race?.race == null || !source.race.race.Humanlike)
        {
            throw new InvalidOperationException(
                "No humanlike trader pawn template is available.");
        }

        XElement sourceElement = null;
        string parentName = null;
        bool foundTemplate = TryLoadPawnKindTemplateElement(source, out sourceElement);
        if (!foundTemplate)
        {
            foundTemplate = TryResolvePawnKindParentName(source, out parentName);
        }
        if (!foundTemplate)
        {
            throw new InvalidOperationException(
                "Caravan trader template file not found: " + source.defName + ".");
        }

        string generatedDefName = UniqueGeneratedPawnKindDefName(
            GeneratedPawnKindDefName(draft.outputDefName, GeneratedTraderRoleId),
            generatedDefNames);
        exports.Add(new PawnKindExportInfo(
            GeneratedTraderRoleId,
            GeneratedTraderRoleId,
            source.defName,
            generatedDefName,
            sourceElement?.Attribute("ParentName")?.Value ?? parentName,
            "trader",
            1f,
            TraderWeaponTagsFor(draft, exports),
            TraderApparelTagsFor(draft, exports),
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
            sourceElement,
            isGeneratedTrader: true));
    }

    internal static bool NeedsGeneratedTraderPawnKind(FactionExportDraft draft)
    {
        return draft?.HasCaravanStock == true
            && !RoleSuppliesTraderMembership(draft);
    }

    private static bool RoleSuppliesTraderMembership(FactionExportDraft draft)
    {
        List<FactionPawnRoleDraft> roles = (draft?.roles ?? Enumerable.Empty<FactionPawnRoleDraft>())
            .Where(role => role != null && !string.IsNullOrWhiteSpace(role.id))
            .ToList();
        if (roles.Any(role => string.Equals(role.pawnType, "Trader", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        HashSet<string> roleIds = new HashSet<string>(roles.Select(role => role.id), StringComparer.OrdinalIgnoreCase);
        HashSet<string> uniqueRoleSources = new HashSet<string>(
            roles.GroupBy(role => role.sourcePawnKindDefName ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .Where(group => !string.IsNullOrWhiteSpace(group.Key) && group.Count() == 1)
                .Select(group => group.Key),
            StringComparer.OrdinalIgnoreCase);
        return (draft?.pawnGroups ?? Enumerable.Empty<PawnGroupMakerDraft>())
            .Where(group => group != null)
            .SelectMany(group => group.traders)
            .Any(value => value != null
                && ((!string.IsNullOrWhiteSpace(value.roleId) && roleIds.Contains(value.roleId))
                    || (string.IsNullOrWhiteSpace(value.roleId) && uniqueRoleSources.Contains(value.defName ?? string.Empty))));
    }

    private static PawnKindDef ResolveTraderPawnKindSource(FactionExportDraft draft, IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        return ResolveTraderPawnKindSource(
            draft,
            (rolePawnKinds ?? Array.Empty<PawnKindExportInfo>())
                .Select(info => DefDatabase<PawnKindDef>.GetNamedSilentFail(info.SourceDefName))
                .Where(source => source != null));
    }

    internal static PawnKindDef ResolveGeneratedTraderPawnKindSource(FactionExportDraft draft)
    {
        return ResolveTraderPawnKindSource(
            draft,
            (draft?.roles ?? Enumerable.Empty<FactionPawnRoleDraft>())
                .Where(role => role != null)
                .Select(role => DefDatabase<PawnKindDef>.GetNamedSilentFail(role.sourcePawnKindDefName))
                .Where(source => source != null));
    }

    internal static bool CanExportGeneratedTraderPawnKindTemplate(PawnKindDef source)
    {
        return TryLoadPawnKindTemplateElement(source, out _)
            || TryResolvePawnKindParentName(source, out _);
    }

    private static PawnKindDef ResolveTraderPawnKindSource(
        FactionExportDraft draft,
        IEnumerable<PawnKindDef> rolePawnKinds)
    {
        PawnKindDef sourceFactionTrader = TraderPawnKindFromFaction(DefDatabase<FactionDef>.GetNamedSilentFail(draft?.sourceDefName))
            ?? TraderPawnKindFromFaction(DefDatabase<FactionDef>.GetNamedSilentFail(draft?.outputDefName));
        if (sourceFactionTrader != null)
        {
            return sourceFactionTrader;
        }

        foreach (PawnGroupMaker group in SourceTraderGroupsForPawnKinds(rolePawnKinds))
        {
            PawnKindDef source = FirstHumanlikeTraderPawnKind(group.traders);
            if (source != null)
            {
                return source;
            }
        }

        foreach (string fallback in TraderPawnKindFallbacksFor(draft))
        {
            PawnKindDef source = DefDatabase<PawnKindDef>.GetNamedSilentFail(fallback);
            if (source?.race?.race?.Humanlike == true && source.trader)
            {
                return source;
            }
        }

        return null;
    }

    private static PawnKindDef TraderPawnKindFromFaction(FactionDef faction)
    {
        foreach (PawnGroupMaker group in faction?.pawnGroupMakers ?? Enumerable.Empty<PawnGroupMaker>())
        {
            if (group?.kindDef?.defName != "Trader")
            {
                continue;
            }

            PawnKindDef source = FirstHumanlikeTraderPawnKind(group.traders);
            if (source != null)
            {
                return source;
            }
        }

        return null;
    }

    private static PawnKindDef FirstHumanlikeTraderPawnKind(IEnumerable<PawnGenOption> options)
    {
        return (options ?? Enumerable.Empty<PawnGenOption>())
            .Select(option => option?.kind)
            .FirstOrDefault(def => def?.race?.race?.Humanlike == true && def.trader);
    }

    private static IEnumerable<string> TraderPawnKindFallbacksFor(FactionExportDraft draft)
    {
        if (draft?.techLevel == TechLevel.Neolithic || draft?.techLevel == TechLevel.Medieval)
        {
            yield return "Tribal_Trader";
            yield return "Town_Trader";
        }
        else
        {
            yield return "Town_Trader";
            yield return "Tribal_Trader";
        }

        yield return "Empire_Common_Trader";
        yield return "Town_Trader_Pig";
    }

    private static IReadOnlyList<string> TraderWeaponTagsFor(FactionExportDraft draft, IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        return TraderTagsFor(draft?.weaponTags, rolePawnKinds, info => info.WeaponTags);
    }

    private static IReadOnlyList<string> TraderApparelTagsFor(FactionExportDraft draft, IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        return TraderTagsFor(draft?.apparelTags, rolePawnKinds, info => info.ApparelTags);
    }

    private static IReadOnlyList<string> TraderTagsFor(
        IEnumerable<string> factionTags,
        IReadOnlyList<PawnKindExportInfo> rolePawnKinds,
        Func<PawnKindExportInfo, IReadOnlyList<string>> selector)
    {
        List<string> source = CleanTagList(factionTags);
        if (source.Count > 0)
        {
            return source;
        }

        PawnKindExportInfo peaceful = (rolePawnKinds ?? Array.Empty<PawnKindExportInfo>())
            .FirstOrDefault(info => !IsCombatRolePawnKind(info) && selector(info).Count > 0);
        if (peaceful != null)
        {
            return selector(peaceful).ToList();
        }

        PawnKindExportInfo any = (rolePawnKinds ?? Array.Empty<PawnKindExportInfo>())
            .FirstOrDefault(info => selector(info).Count > 0);
        return any == null ? Array.Empty<string>() : selector(any).ToList();
    }

    private static List<string> CleanTagList(IEnumerable<string> values)
    {
        return (values ?? Enumerable.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
