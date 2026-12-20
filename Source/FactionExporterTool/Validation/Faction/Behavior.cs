using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateBehavior(List<FactionValidationIssue> issues, FactionExportDraft draft)
    {
        ValidateRaidRoster(issues, draft);
        ValidateLayers(issues, draft);
        if (!Enum.IsDefined(typeof(FactionRelationMode), draft.relationMode)
            || draft.relationMode == FactionRelationMode.Unspecified)
        {
            AddError(
                issues,
                "behavior.relation.required",
                FactionValidationArea.Behavior,
                "Choose a starting relation: Neutral, Hostile, or Permanent enemy.");
        }

        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string rawValue in draft.disallowedRaidStrategyDefNames ?? new List<string>())
        {
            string defName = rawValue?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(defName))
            {
                AddError(issues, "behavior.raid_strategy.blank", FactionValidationArea.Behavior, "Choose a raid type or remove the empty row.");
                continue;
            }
            RaidStrategyDef strategy = DefDatabase<RaidStrategyDef>.GetNamedSilentFail(defName);
            string name = strategy == null ? defName : DefLabel(strategy);
            if (!seen.Add(defName))
            {
                AddError(issues, "behavior.raid_strategy.duplicate", FactionValidationArea.Behavior, "Raid type selected twice: " + name + ".");
                continue;
            }

            if (strategy == null)
            {
                AddError(issues, "behavior.raid_strategy.missing", FactionValidationArea.Behavior, "Raid type unavailable: " + name + ".");
                continue;
            }
            if (strategy.workerClass == null || !typeof(RaidStrategyWorker).IsAssignableFrom(strategy.workerClass))
            {
                AddError(issues, "behavior.raid_strategy.worker", FactionValidationArea.Behavior, "Raid type cannot run: " + name + ".");
            }
            if (string.Equals(defName, "ImmediateAttack", StringComparison.OrdinalIgnoreCase))
            {
                AddError(issues, "behavior.raid_strategy.fallback_blocked", FactionValidationArea.Behavior, "Immediate attack cannot be blocked. RimWorld uses it when no other raid strategy works.");
            }
            if (string.Equals(defName, "ImmediateAttackFriendly", StringComparison.OrdinalIgnoreCase))
            {
                AddError(issues, "behavior.raid_strategy.friendly", FactionValidationArea.Behavior, "Allied reinforcements cannot be blocked as enemy raids.");
            }
            if (string.Equals(defName, "EmergeFromWater", StringComparison.OrdinalIgnoreCase)
                || string.Equals(defName, "PsychicRitualSiege", StringComparison.OrdinalIgnoreCase)
                || string.Equals(defName, "ShamblerAssault", StringComparison.OrdinalIgnoreCase))
            {
                AddError(issues, "behavior.raid_strategy.incident_only", FactionValidationArea.Behavior, name + " is a special incident, not a normal raid type.");
            }
        }
        if (draft.relationMode == FactionRelationMode.PermanentEnemy
            && (draft.baseTraderKindDefNames.Count > 0
                || draft.caravanTraderKindDefNames.Count > 0
                || draft.visitorTraderKindDefNames.Count > 0
                || draft.orbitalTraderKindDefNames.Count > 0
                || draft.customTraderStocks.Count > 0))
        {
            AddWarning(issues, "behavior.permanent_enemy.trade", FactionValidationArea.Behavior, "Faction cannot produce traders: Permanently hostile.");
        }
    }

}
