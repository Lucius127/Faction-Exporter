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
    private static void AddUnassignedRolePawnKindsToGroups(
        List<PawnGroupMakerDraft> groups,
        FactionExportDraft draft,
        IReadOnlyDictionary<string, PawnKindExportInfo> pawnKindRemaps,
        IReadOnlyDictionary<string, PawnKindExportInfo> rolePawnKindRemaps,
        IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        List<PawnKindExportInfo> standardRolePawnKinds = (rolePawnKinds ?? Array.Empty<PawnKindExportInfo>())
            .Where(info => info != null && !IsGeneratedTraderPawnKind(info))
            .ToList();
        if (standardRolePawnKinds.Count == 0)
        {
            return;
        }

        HashSet<string> assignedRoleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (WeightedDefDraft value in PawnGroupWeightedDefs(groups))
        {
            PawnKindExportInfo assigned = PawnKindExportFor(value, pawnKindRemaps, rolePawnKindRemaps);
            if (assigned != null && !string.IsNullOrWhiteSpace(assigned.RoleId))
            {
                assignedRoleIds.Add(assigned.RoleId);
            }
        }

        List<PawnKindExportInfo> unassigned = standardRolePawnKinds
            .Where(info => !assignedRoleIds.Contains(info.RoleId) || IsLeaderRolePawnKind(info))
            .ToList();
        if (unassigned.Count == 0)
        {
            return;
        }

        foreach (PawnKindExportInfo info in unassigned)
        {
            if (assignedRoleIds.Contains(info.RoleId))
            {
                PawnGroupMakerDraft combatGroup = FindOrAddPawnGroup(groups, "Combat");
                if (!combatGroup.options.Any(value => string.Equals(
                        PawnKindExportFor(value, pawnKindRemaps, rolePawnKindRemaps)?.RoleId,
                        info.RoleId,
                        StringComparison.OrdinalIgnoreCase)))
                {
                    AddRolePawnKind(combatGroup.options, info);
                }
                continue;
            }

            if (IsTraderRolePawnKind(info))
            {
                PawnGroupMakerDraft traderGroup = FindOrAddPawnGroup(groups, "Trader");
                AddRolePawnKind(traderGroup.traders, info);
                PopulateNewTraderGroupSupportIfNeeded(traderGroup, draft, standardRolePawnKinds);
                continue;
            }

            if (IsCombatRolePawnKind(info))
            {
                AddRolePawnKind(FindOrAddPawnGroup(groups, "Combat").options, info);
                PawnGroupMakerDraft traderGroup = groups.FirstOrDefault(group =>
                    string.Equals(group.kindDefName, "Trader", StringComparison.OrdinalIgnoreCase));
                if (traderGroup != null && ShouldAddRoleAsCaravanGuard(draft, info.RoleId))
                {
                    AddRolePawnKind(traderGroup.guards, info);
                }
            }
            else
            {
                AddRolePawnKind(FindOrAddPawnGroup(groups, "Peaceful").options, info);
            }

            AddRolePawnKind(FindOrAddPawnGroup(groups, "Settlement").options, info);
        }
    }

    private static IEnumerable<WeightedDefDraft> PawnGroupWeightedDefs(IEnumerable<PawnGroupMakerDraft> groups)
    {
        foreach (PawnGroupMakerDraft group in groups ?? Enumerable.Empty<PawnGroupMakerDraft>())
        {
            foreach (WeightedDefDraft value in group.options) yield return value;
            foreach (WeightedDefDraft value in group.traders) yield return value;
            foreach (WeightedDefDraft value in group.carriers) yield return value;
            foreach (WeightedDefDraft value in group.guards) yield return value;
        }
    }

    private static void ApplyCaravanSelections(
        List<PawnGroupMakerDraft> groups,
        FactionExportDraft draft,
        IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        List<PawnKindExportInfo> editableRoles = (rolePawnKinds ?? Array.Empty<PawnKindExportInfo>())
            .Where(info => info != null && !IsGeneratedTraderPawnKind(info))
            .ToList();
        List<PawnGroupMakerDraft> traderGroups = groups
            .Where(group => string.Equals(group.kindDefName, "Trader", StringComparison.OrdinalIgnoreCase))
            .ToList();
        PawnKindExportInfo generatedTrader = (rolePawnKinds ?? Array.Empty<PawnKindExportInfo>())
            .FirstOrDefault(IsGeneratedTraderPawnKind);
        if (generatedTrader != null && !traderGroups.Any(group => group.traders.Count > 0))
        {
            PawnGroupMakerDraft traderGroup = FindOrAddPawnGroup(groups, "Trader");
            traderGroup.traders.Add(new WeightedDefDraft(
                generatedTrader.GeneratedDefName,
                generatedTrader.Commonality <= 0f ? 1f : generatedTrader.Commonality));
            PopulateNewTraderGroupSupportIfNeeded(traderGroup, draft, editableRoles);
            if (!traderGroups.Contains(traderGroup))
            {
                traderGroups.Add(traderGroup);
            }
        }

        bool overrideCarriers = draft.caravanCarrierPawnKindDefNames.Any(value => !string.IsNullOrWhiteSpace(value));
        bool overrideGuards = draft.caravanGuardRoleIds.Any(value => !string.IsNullOrWhiteSpace(value))
            || draft.caravanAnimalGuardPawnKindDefNames.Any(value => !string.IsNullOrWhiteSpace(value));
        List<KeyValuePair<string, float>> carriers = overrideCarriers
            ? CarrierPawnKindOptionsFor(draft, rolePawnKinds)
            : null;
        foreach (PawnGroupMakerDraft group in traderGroups)
        {
            if (overrideCarriers)
            {
                group.carriers.Clear();
                group.carriers.AddRange(carriers.Select(option => new WeightedDefDraft(option.Key, option.Value)));
            }
            if (overrideGuards)
            {
                group.guards.Clear();
                PopulateTraderGuards(group, draft, editableRoles);
            }
        }
    }

    private static PawnKindExportInfo PawnKindExportFor(
        WeightedDefDraft value,
        IReadOnlyDictionary<string, PawnKindExportInfo> pawnKindRemaps,
        IReadOnlyDictionary<string, PawnKindExportInfo> rolePawnKindRemaps)
    {
        if (value == null)
        {
            return null;
        }
        if (!string.IsNullOrWhiteSpace(value.roleId))
        {
            return rolePawnKindRemaps != null && rolePawnKindRemaps.TryGetValue(value.roleId, out PawnKindExportInfo bound)
                ? bound
                : null;
        }
        return pawnKindRemaps != null
               && !string.IsNullOrWhiteSpace(value.defName)
               && pawnKindRemaps.TryGetValue(value.defName, out PawnKindExportInfo remapped)
            ? remapped
            : null;
    }

    private static bool IsTraderRolePawnKind(PawnKindExportInfo info)
    {
        return info != null
            && (string.Equals(info.PawnType, "Trader", StringComparison.OrdinalIgnoreCase)
                || DefDatabase<PawnKindDef>.GetNamedSilentFail(info.SourceDefName)?.trader == true);
    }

    private static bool ShouldAddRoleAsCaravanGuard(FactionExportDraft draft, string roleId)
    {
        List<string> selectedRoleIds = (draft?.caravanGuardRoleIds ?? Enumerable.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToList();
        return selectedRoleIds.Count == 0
            || selectedRoleIds.Contains(roleId, StringComparer.OrdinalIgnoreCase);
    }

    private static void PopulateNewTraderGroupSupportIfNeeded(
        PawnGroupMakerDraft traderGroup,
        FactionExportDraft draft,
        IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        if (traderGroup.carriers.Count == 0)
        {
            foreach (KeyValuePair<string, float> carrier in CarrierPawnKindOptionsFor(draft, rolePawnKinds))
            {
                traderGroup.carriers.Add(new WeightedDefDraft(carrier.Key, carrier.Value));
            }
        }
        if (traderGroup.guards.Count == 0)
        {
            PopulateTraderGuards(traderGroup, draft, rolePawnKinds);
        }
    }

    private static void PopulateTraderGuards(
        PawnGroupMakerDraft traderGroup,
        FactionExportDraft draft,
        IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        List<PawnKindExportInfo> combat = rolePawnKinds.Where(IsCombatRolePawnKind).ToList();
        foreach (PawnKindExportInfo guard in SelectedCaravanGuards(draft, combat, rolePawnKinds))
        {
            AddRolePawnKind(traderGroup.guards, guard);
        }
        foreach (KeyValuePair<string, float> animal in GuardPawnKindOptionsFor(draft, Array.Empty<PawnKindExportInfo>()))
        {
            traderGroup.guards.Add(new WeightedDefDraft(animal.Key, animal.Value));
        }
    }
}
