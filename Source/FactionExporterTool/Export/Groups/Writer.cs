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
    private static void AddPawnGroupMakersIfAny(
        XElement factionDef,
        FactionExportDraft draft,
        IReadOnlyDictionary<string, PawnKindExportInfo> pawnKindRemaps,
        IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        List<PawnGroupMakerDraft> source = (draft?.pawnGroups ?? Enumerable.Empty<PawnGroupMakerDraft>())
            .Where(group => group != null && !string.IsNullOrWhiteSpace(group.kindDefName))
            .Select(ClonePawnGroupMaker)
            .ToList();

        if (source.Count == 0)
        {
            return;
        }

        Dictionary<string, PawnKindExportInfo> rolePawnKindRemaps = BuildRoleIdRemaps(rolePawnKinds);
        AddUnassignedRolePawnKindsToGroups(source, draft, pawnKindRemaps, rolePawnKindRemaps, rolePawnKinds);
        ApplyCaravanSelections(source, draft, rolePawnKinds);

        XElement groupList = new XElement("pawnGroupMakers");
        foreach (PawnGroupMakerDraft group in source)
        {
            XElement item = new XElement("li",
                new XElement("kindDef", group.kindDefName),
                new XElement("commonality", Number(group.commonality)));

            if (group.maxTotalPoints > 0f && group.maxTotalPoints < 9999999f)
            {
                item.Add(new XElement("maxTotalPoints", Number(group.maxTotalPoints)));
            }

            AddOptionalDefListIfAny<RaidStrategyDef>(item, "disallowedStrategies", group.disallowedStrategyDefNames);
            AddWeightedListIfAny(item, "options", group.options, pawnKindRemaps, rolePawnKindRemaps);
            AddWeightedListIfAny(item, "traders", group.traders, pawnKindRemaps, rolePawnKindRemaps);
            AddWeightedListIfAny(item, "carriers", group.carriers, pawnKindRemaps, rolePawnKindRemaps);
            AddWeightedListIfAny(item, "guards", group.guards, pawnKindRemaps, rolePawnKindRemaps);
            groupList.Add(item);
        }

        ApplyRaidRoster(groupList, draft, rolePawnKinds);
        factionDef.Add(groupList);
    }

    private static PawnGroupMakerDraft ClonePawnGroupMaker(PawnGroupMakerDraft source)
    {
        PawnGroupMakerDraft clone = new PawnGroupMakerDraft
        {
            kindDefName = source.kindDefName,
            commonality = source.commonality,
            maxTotalPoints = source.maxTotalPoints
        };
        clone.disallowedStrategyDefNames.AddRange(source.disallowedStrategyDefNames);
        CloneWeightedDefs(source.options, clone.options);
        CloneWeightedDefs(source.traders, clone.traders);
        CloneWeightedDefs(source.carriers, clone.carriers);
        CloneWeightedDefs(source.guards, clone.guards);
        return clone;
    }

    private static void CloneWeightedDefs(IEnumerable<WeightedDefDraft> source, List<WeightedDefDraft> target)
    {
        target.AddRange((source ?? Enumerable.Empty<WeightedDefDraft>())
            .Where(value => value != null)
            .Select(value => new WeightedDefDraft(value.defName, value.weight, value.roleId)));
    }

    private static PawnGroupMakerDraft FindOrAddPawnGroup(List<PawnGroupMakerDraft> groups, string kindDefName)
    {
        PawnGroupMakerDraft existing = groups.FirstOrDefault(group =>
            string.Equals(group.kindDefName, kindDefName, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            return existing;
        }

        PawnGroupMakerDraft created = new PawnGroupMakerDraft
        {
            kindDefName = kindDefName,
            commonality = 100f,
            maxTotalPoints = 9999999f
        };
        groups.Add(created);
        return created;
    }

    private static void AddRolePawnKind(List<WeightedDefDraft> target, PawnKindExportInfo info)
    {
        if (target == null || info == null || string.IsNullOrWhiteSpace(info.RoleId)
            || target.Any(value => string.Equals(value?.roleId, info.RoleId, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        target.Add(new WeightedDefDraft(
            info.SourceDefName,
            info.Commonality <= 0f ? 1f : info.Commonality,
            info.RoleId));
    }

    private static void AddRolePawnGroupMakersIfAny(XElement factionDef, IEnumerable<PawnGroupMakerDraft> groups, IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        List<PawnGroupMakerDraft> source = groups
            .Where(group => !string.IsNullOrWhiteSpace(group.kindDefName))
            .ToList();

        if (source.Count == 0)
        {
            source.Add(new PawnGroupMakerDraft
            {
                kindDefName = "Combat",
                commonality = 100f,
                maxTotalPoints = 9999999f
            });
        }

        bool wroteCombatRoles = false;
        XElement groupList = new XElement("pawnGroupMakers");
        foreach (PawnGroupMakerDraft group in source)
        {
            XElement item = new XElement("li",
                new XElement("kindDef", group.kindDefName),
                new XElement("commonality", Number(group.commonality <= 0f ? 1f : group.commonality)));

            if (group.maxTotalPoints > 0f && group.maxTotalPoints < 999999f)
            {
                item.Add(new XElement("maxTotalPoints", Number(group.maxTotalPoints)));
            }

            AddOptionalDefListIfAny<RaidStrategyDef>(item, "disallowedStrategies", group.disallowedStrategyDefNames);
            if (group.kindDefName == "Combat")
            {
                item.Add(new XElement("options", rolePawnKinds.Select(info => new XElement(info.GeneratedDefName, Number(info.Commonality <= 0f ? 1f : info.Commonality)))));
                wroteCombatRoles = true;
            }
            else
            {
                AddWeightedListIfAny(item, "options", group.options);
            }
            AddWeightedListIfAny(item, "traders", group.traders);
            AddWeightedListIfAny(item, "carriers", group.carriers);
            AddWeightedListIfAny(item, "guards", group.guards);
            groupList.Add(item);
        }

        if (!wroteCombatRoles)
        {
            groupList.Add(new XElement("li",
                new XElement("kindDef", "Combat"),
                new XElement("commonality", "100"),
                new XElement("options", rolePawnKinds.Select(info => new XElement(info.GeneratedDefName, Number(info.Commonality <= 0f ? 1f : info.Commonality))))));
        }

        factionDef.Add(groupList);
    }
}
