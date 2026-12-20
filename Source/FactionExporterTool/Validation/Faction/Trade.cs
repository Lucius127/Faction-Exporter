using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateTrade(List<FactionValidationIssue> issues, FactionExportDraft draft)
    {
        ValidateCustomStocks(issues, draft);
        AddMissingDefIssues<TraderKindDef>(
            issues,
            draft.baseTraderKindDefNames,
            "trade.base",
            FactionValidationArea.Trade,
            "Base trader");
        AddMissingDefIssues<TraderKindDef>(
            issues,
            draft.caravanTraderKindDefNames,
            "trade.caravan",
            FactionValidationArea.Trade,
            "Caravan trader");
        AddMissingDefIssues<TraderKindDef>(
            issues,
            draft.visitorTraderKindDefNames,
            "trade.visitor",
            FactionValidationArea.Trade,
            "Visitor trader");
        AddMissingDefIssues<TraderKindDef>(
            issues,
            draft.orbitalTraderKindDefNames,
            "trade.orbital",
            FactionValidationArea.Trade,
            "Orbital trader");
        AddMissingDefIssues<PawnKindDef>(
            issues,
            draft.caravanAnimalGuardPawnKindDefNames,
            "trade.animal_guard",
            FactionValidationArea.Trade,
            "Caravan animal guard");
        AddMissingDefIssues<PawnKindDef>(
            issues,
            draft.caravanCarrierPawnKindDefNames,
            "trade.carrier",
            FactionValidationArea.Trade,
            "Caravan carrier");

        HashSet<string> roleIds = new HashSet<string>(
            draft.roles
                .Where(role => role != null && !string.IsNullOrWhiteSpace(role.id))
                .Select(role => role.id.Trim()),
            StringComparer.OrdinalIgnoreCase);
        foreach (string guardRoleId in draft.caravanGuardRoleIds)
        {
            string value = guardRoleId?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(value))
            {
                AddError(
                    issues,
                    "trade.guard_role.blank",
                    FactionValidationArea.Trade,
                    "Choose a caravan guard or remove the empty row.");
            }
            else if (!roleIds.Contains(value))
            {
                AddError(
                    issues,
                    "trade.guard_role.missing",
                    FactionValidationArea.Trade,
                    "Caravan guard was deleted: " + value + ".");
            }
        }

        for (int i = 0; i < draft.pawnGroups.Count; i++)
        {
            PawnGroupMakerDraft group = draft.pawnGroups[i];
            string label = "Pawn group " + (i + 1);
            if (group == null)
            {
                AddError(
                    issues,
                    "trade.pawn_group.missing",
                    FactionValidationArea.Trade,
                    label + " is missing.");
                continue;
            }

            AddMissingDefIssue<PawnGroupKindDef>(
                issues,
                group.kindDefName,
                "trade.pawn_group.kind",
                FactionValidationArea.Trade,
                label + " kind");
            ValidateWeightedDefs<PawnKindDef>(issues, group.options, roleIds, draft.roles, "trade.pawn_group.option", label + " option");
            ValidateWeightedDefs<PawnKindDef>(issues, group.traders, roleIds, draft.roles, "trade.pawn_group.trader", label + " trader");
            ValidateWeightedDefs<PawnKindDef>(issues, group.carriers, roleIds, draft.roles, "trade.pawn_group.carrier", label + " carrier");
            ValidateWeightedDefs<PawnKindDef>(issues, group.guards, roleIds, draft.roles, "trade.pawn_group.guard", label + " guard");
            if (!IsFiniteNonNegative(group.commonality) || !IsFiniteNonNegative(group.maxTotalPoints))
            {
                AddError(
                    issues,
                    "trade.pawn_group.number.invalid",
                    FactionValidationArea.Trade,
                    label + ": weights and point limits must be numbers of 0 or higher.");
            }
        }
    }

}
