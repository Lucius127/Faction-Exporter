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
    internal static XElement BuildGeneratedPawnGroupMakersElement(FactionExportDraft draft, IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        if (rolePawnKinds == null || rolePawnKinds.Count == 0)
        {
            return null;
        }

        List<PawnKindExportInfo> editableRolePawnKinds = rolePawnKinds
            .Where(info => !IsGeneratedTraderPawnKind(info))
            .ToList();
        List<PawnKindExportInfo> standardRolePawnKinds = editableRolePawnKinds
            .Where(info => !IsTraderRolePawnKind(info))
            .ToList();

        XElement groupList = new XElement("pawnGroupMakers");
        List<PawnKindExportInfo> combat = standardRolePawnKinds
            .Where(IsCombatRolePawnKind)
            .ToList();
        List<PawnKindExportInfo> peaceful = standardRolePawnKinds
            .Where(info => !IsCombatRolePawnKind(info))
            .ToList();

        AddGeneratedPawnGroup(groupList, "Combat", combat);
        AddGeneratedPawnGroup(groupList, "Peaceful", peaceful.Count > 0 ? peaceful : standardRolePawnKinds);
        AddGeneratedTraderGroup(groupList, draft, rolePawnKinds, SelectedCaravanGuards(draft, combat, editableRolePawnKinds));
        AddGeneratedPawnGroup(groupList, "Settlement", standardRolePawnKinds);
        ApplyRaidRoster(groupList, draft, rolePawnKinds);
        return groupList.HasElements ? groupList : null;
    }

    internal static bool IsCombatRolePawnKind(PawnKindExportInfo info)
    {
        return info != null && FactionTechPreset.IsCombatPawnType(info.PawnType);
    }

    private static bool IsLeaderRolePawnKind(PawnKindExportInfo info)
    {
        return string.Equals(info?.PawnType, "Leader", StringComparison.OrdinalIgnoreCase);
    }

    internal static bool IsGeneratedTraderPawnKind(PawnKindExportInfo info)
    {
        return info?.IsGeneratedTrader == true;
    }

    private static void AddGeneratedPawnGroupMakers(XElement factionDef, FactionExportDraft draft, IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        XElement groupList = BuildGeneratedPawnGroupMakersElement(draft, rolePawnKinds);
        if (groupList != null)
        {
            factionDef.Add(groupList);
        }
    }

    private static void AddGeneratedPawnGroup(XElement groupList, string groupKindDefName, IReadOnlyList<PawnKindExportInfo> pawnKinds)
    {
        if (pawnKinds == null || pawnKinds.Count == 0 || DefDatabase<PawnGroupKindDef>.GetNamedSilentFail(groupKindDefName) == null)
        {
            return;
        }

        groupList.Add(new XElement("li",
            new XElement("kindDef", groupKindDefName),
            new XElement("commonality", "100"),
            new XElement("maxTotalPoints", "9999999"),
            new XElement("options", pawnKinds.Select(info => new XElement(info.GeneratedDefName, Number(info.Commonality <= 0f ? 1f : info.Commonality))))));
    }

    private static void AddGeneratedTraderGroup(XElement groupList, FactionExportDraft draft, IReadOnlyList<PawnKindExportInfo> rolePawnKinds, IReadOnlyList<PawnKindExportInfo> guards)
    {
        if (DefDatabase<PawnGroupKindDef>.GetNamedSilentFail("Trader") == null)
        {
            return;
        }

        List<KeyValuePair<string, float>> traders = EditableTraderPawnKindOptionsFor(rolePawnKinds);
        if (traders.Count == 0)
        {
            traders = GeneratedTraderPawnKindOptionsFor(rolePawnKinds);
        }
        if (traders.Count == 0)
        {
            traders = TraderPawnKindOptionsFor(rolePawnKinds);
        }
        List<KeyValuePair<string, float>> carriers = CarrierPawnKindOptionsFor(draft, rolePawnKinds);
        if (traders.Count == 0 || carriers.Count == 0)
        {
            return;
        }

        XElement group = new XElement("li",
            new XElement("kindDef", "Trader"),
            new XElement("commonality", "100"),
            new XElement("traders", traders.Select(PawnKindWeightElement)),
            new XElement("carriers", carriers.Select(PawnKindWeightElement)));
        List<KeyValuePair<string, float>> guardOptions = GuardPawnKindOptionsFor(draft, guards);
        if (guardOptions.Count > 0)
        {
            group.Add(new XElement("guards", guardOptions.Select(PawnKindWeightElement)));
        }

        groupList.Add(group);
    }

    private static List<KeyValuePair<string, float>> GeneratedTraderPawnKindOptionsFor(IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        return (rolePawnKinds ?? Array.Empty<PawnKindExportInfo>())
            .Where(IsGeneratedTraderPawnKind)
            .Select(info => new KeyValuePair<string, float>(info.GeneratedDefName, info.Commonality <= 0f ? 1f : info.Commonality))
            .ToList();
    }

    private static List<KeyValuePair<string, float>> EditableTraderPawnKindOptionsFor(IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        return (rolePawnKinds ?? Array.Empty<PawnKindExportInfo>())
            .Where(info => !IsGeneratedTraderPawnKind(info) && IsTraderRolePawnKind(info))
            .Select(info => new KeyValuePair<string, float>(
                info.GeneratedDefName,
                info.Commonality <= 0f ? 1f : info.Commonality))
            .ToList();
    }

    private static List<PawnKindExportInfo> SelectedCaravanGuards(
        FactionExportDraft draft,
        IReadOnlyList<PawnKindExportInfo> automaticGuards,
        IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        HashSet<string> selectedRoleIds = new HashSet<string>(
            draft?.caravanGuardRoleIds ?? Enumerable.Empty<string>(),
            StringComparer.OrdinalIgnoreCase);
        bool hasAnimalGuardOverride = (draft?.caravanAnimalGuardPawnKindDefNames ?? Enumerable.Empty<string>())
            .Any(defName => !string.IsNullOrWhiteSpace(defName));
        if (selectedRoleIds.Count == 0)
        {
            return hasAnimalGuardOverride ? new List<PawnKindExportInfo>() : (automaticGuards?.ToList() ?? new List<PawnKindExportInfo>());
        }

        List<PawnKindExportInfo> selected = (rolePawnKinds ?? Array.Empty<PawnKindExportInfo>())
            .Where(info => selectedRoleIds.Contains(info.RoleId) && IsCombatRolePawnKind(info))
            .ToList();
        return selected;
    }

    private static List<KeyValuePair<string, float>> GuardPawnKindOptionsFor(FactionExportDraft draft, IReadOnlyList<PawnKindExportInfo> roleGuards)
    {
        List<KeyValuePair<string, float>> result = new List<KeyValuePair<string, float>>();
        foreach (PawnKindExportInfo info in roleGuards ?? Array.Empty<PawnKindExportInfo>())
        {
            AddPawnKindOption(result, info.GeneratedDefName, info.Commonality <= 0f ? 1f : info.Commonality);
        }

        foreach (string defName in draft?.caravanAnimalGuardPawnKindDefNames ?? Enumerable.Empty<string>())
        {
            AddFallbackPawnKindOption(result, defName, IsAnimalGuardPawnKind);
        }

        return result;
    }

    private static List<KeyValuePair<string, float>> TraderPawnKindOptionsFor(IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        List<KeyValuePair<string, float>> result = new List<KeyValuePair<string, float>>();
        foreach (PawnGroupMaker group in SourceTraderGroupsFor(rolePawnKinds))
        {
            AddPawnKindOptions(result, group.traders, def => def.trader);
        }

        AddFallbackPawnKindOption(result, "Town_Trader", def => def.trader);
        AddFallbackPawnKindOption(result, "Tribal_Trader", def => def.trader);
        AddFallbackPawnKindOption(result, "Empire_Common_Trader", def => def.trader);
        AddFallbackPawnKindOption(result, "Town_Trader_Pig", def => def.trader);
        return result;
    }

    private static List<KeyValuePair<string, float>> CarrierPawnKindOptionsFor(FactionExportDraft draft, IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        List<KeyValuePair<string, float>> result = new List<KeyValuePair<string, float>>();
        foreach (string defName in draft?.caravanCarrierPawnKindDefNames ?? Enumerable.Empty<string>())
        {
            AddFallbackPawnKindOption(result, defName, IsPackAnimalPawnKind);
        }
        if (draft?.caravanCarrierPawnKindDefNames.Any(defName => !string.IsNullOrWhiteSpace(defName)) == true)
        {
            return result;
        }

        foreach (PawnGroupMaker group in SourceTraderGroupsFor(rolePawnKinds))
        {
            AddPawnKindOptions(result, group.carriers, IsPackAnimalPawnKind);
        }

        AddFallbackPawnKindOption(result, "Muffalo", IsPackAnimalPawnKind);
        AddFallbackPawnKindOption(result, "Dromedary", IsPackAnimalPawnKind);
        AddFallbackPawnKindOption(result, "Alpaca", IsPackAnimalPawnKind);
        AddFallbackPawnKindOption(result, "Horse", IsPackAnimalPawnKind);
        return result;
    }

    private static IEnumerable<PawnGroupMaker> SourceTraderGroupsFor(IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        return SourceTraderGroupsForPawnKinds(
            (rolePawnKinds ?? Array.Empty<PawnKindExportInfo>())
                .Select(info => DefDatabase<PawnKindDef>.GetNamedSilentFail(info.SourceDefName))
                .Where(source => source != null));
    }

    private static IEnumerable<PawnGroupMaker> SourceTraderGroupsForPawnKinds(IEnumerable<PawnKindDef> pawnKinds)
    {
        HashSet<string> seenFactionDefs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (PawnKindDef source in pawnKinds ?? Enumerable.Empty<PawnKindDef>())
        {
            FactionDef factionDef = source?.defaultFactionDef;
            if (factionDef?.pawnGroupMakers == null || !seenFactionDefs.Add(factionDef.defName))
            {
                continue;
            }

            foreach (PawnGroupMaker group in factionDef.pawnGroupMakers)
            {
                if (group?.kindDef?.defName == "Trader")
                {
                    yield return group;
                }
            }
        }
    }

    private static void AddPawnKindOptions(List<KeyValuePair<string, float>> target, IEnumerable<PawnGenOption> options, Func<PawnKindDef, bool> predicate)
    {
        foreach (PawnGenOption option in options ?? Enumerable.Empty<PawnGenOption>())
        {
            AddPawnKindOption(target, option.kind, option.selectionWeight, predicate);
        }
    }

    private static void AddFallbackPawnKindOption(List<KeyValuePair<string, float>> target, string defName, Func<PawnKindDef, bool> predicate)
    {
        PawnKindDef def = DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
        AddPawnKindOption(target, def, 1f, predicate);
    }

    private static void AddPawnKindOption(List<KeyValuePair<string, float>> target, string defName, float weight)
    {
        if (string.IsNullOrWhiteSpace(defName) || target.Any(option => option.Key == defName))
        {
            return;
        }

        target.Add(new KeyValuePair<string, float>(defName, weight <= 0f ? 1f : weight));
    }

    private static void AddPawnKindOption(List<KeyValuePair<string, float>> target, PawnKindDef def, float weight, Func<PawnKindDef, bool> predicate)
    {
        if (def == null || predicate == null || !predicate(def) || target.Any(option => option.Key == def.defName))
        {
            return;
        }

        target.Add(new KeyValuePair<string, float>(def.defName, weight <= 0f ? 1f : weight));
    }

    private static bool IsPackAnimalPawnKind(PawnKindDef def)
    {
        return def?.race?.race?.packAnimal == true;
    }

    private static bool IsAnimalGuardPawnKind(PawnKindDef def)
    {
        return def?.RaceProps?.Animal == true
            && !def.RaceProps.Dryad
            && !def.RaceProps.neverIncludeInQuests
            && (def.RaceProps.predator || def.combatPower >= 100f);
    }

}
