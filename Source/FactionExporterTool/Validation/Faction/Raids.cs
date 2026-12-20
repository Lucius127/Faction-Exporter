using System.Collections.Generic;
using System.Linq;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateRaidRoster(List<FactionValidationIssue> issues, FactionExportDraft draft)
    {
        if (!draft.customizeRaidRoster) return;
        List<PawnKindDef> sources = new List<PawnKindDef>();
        int selected = 0;
        foreach (FactionPawnRoleDraft role in draft.roles.Where(role => role != null && role.raidAllowed))
        {
            if (!FactionTechPreset.IsCombatPawnType(role.pawnType))
                AddError(issues, "behavior.raid_roster.type", FactionValidationArea.Behavior, role.label + ": choose a combat pawn type in Pawn types or remove it from the raid roster.");
            if (!IsFiniteNonNegative(role.raidWeight))
                AddError(issues, "behavior.raid_roster.weight", FactionValidationArea.Behavior, role.label + ": raid weight must be a finite number of 0 or more.");
            if (role.raidWeight <= 0f || !IsFiniteNonNegative(role.raidWeight)) continue;
            selected++;
            PawnKindDef source = DefDatabase<PawnKindDef>.GetNamedSilentFail(role.sourcePawnKindDefName);
            if (source != null) sources.Add(source);
        }
        if (selected == 0)
            AddError(issues, "behavior.raid_roster.empty", FactionValidationArea.Behavior, "Allow at least one raid pawn with a weight greater than 0, or turn off the custom raid roster.");
        else if (sources.Count > 0 && !sources.Any(CanUsePawnGroupOptionWhenChildRaidersAreDisabled))
            AddError(issues, "behavior.raid_roster.age", FactionValidationArea.Behavior, "The selected raid roster has no eligible pawns when child raiders are disabled.");
    }
}
