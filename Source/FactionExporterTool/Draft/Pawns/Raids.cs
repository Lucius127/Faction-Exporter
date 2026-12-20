using System;
using System.Linq;

namespace FactionExporterTool;

public sealed partial class FactionExportDraft
{
    public bool customizeRaidRoster;
    public bool raidRosterInitialized;

    internal void SetCustomRaidRoster(bool enabled)
    {
        EnsureGameplayDrafts();
        if (enabled && !raidRosterInitialized)
        {
            foreach (FactionPawnRoleDraft role in roles)
            {
                role.raidAllowed = FactionTechPreset.IsCombatPawnType(role.pawnType) && UsesRoleInAutomaticRaids(role);
                role.raidWeight = role.commonality;
                role.raidWeightBuffer = role.raidWeight.ToString("0.###");
            }
            raidRosterInitialized = true;
        }
        customizeRaidRoster = enabled;
    }

    private bool UsesRoleInAutomaticRaids(FactionPawnRoleDraft role)
    {
        if (pawnGroups.Count == 0 || role.IsFactionLeader) return true;
        bool uniqueSource = roles.Count(other => string.Equals(other.sourcePawnKindDefName, role.sourcePawnKindDefName, StringComparison.OrdinalIgnoreCase)) == 1;
        bool Matches(WeightedDefDraft entry) => entry != null &&
            (!string.IsNullOrWhiteSpace(entry.roleId)
                ? string.Equals(entry.roleId, role.id, StringComparison.OrdinalIgnoreCase)
                : uniqueSource && string.Equals(entry.defName, role.sourcePawnKindDefName, StringComparison.OrdinalIgnoreCase));
        if (pawnGroups.Any(group => group != null && group.kindDefName == "Combat" && group.options.Any(Matches))) return true;
        return !PawnGroupRows().Any(Matches);
    }
}
