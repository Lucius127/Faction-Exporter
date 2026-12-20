using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExportDraft
{
    public PawnLoadoutDraft FindOrCreateDefaultLoadout()
    {
        PawnLoadoutDraft loadout = loadouts.FirstOrDefault(item => item.id == "default") ?? loadouts.FirstOrDefault();
        if (loadout == null)
        {
            loadout = new PawnLoadoutDraft("default", "Default loadout");
            loadouts.Add(loadout);
        }
        if (string.IsNullOrWhiteSpace(loadout.label))
        {
            loadout.label = "Default loadout";
        }
        return loadout;
    }

    public PawnLoadoutDraft LoadoutById(string id)
    {
        return loadouts.FirstOrDefault(loadout => loadout.id == id) ?? FindOrCreateDefaultLoadout();
    }

    public void EnsureGameplayDrafts()
    {
        if (techLevel != TechLevel.Undefined || !IsBlankTemplate)
        {
            techPresetKey = TechPresetKeyForLevel(techLevel);
        }
        NormalizeCultureConflicts();
        FactionTechPreset preset = FactionTechPreset.Get(techPresetKey);
        if (!pawnRolesInitialized)
        {
            if (!IsBlankTemplate)
            {
                SeedInitialPawnRoles(preset);
            }
            pawnRolesInitialized = true;
        }

        foreach (FactionPawnRoleDraft role in roles)
        {
            if (string.IsNullOrWhiteSpace(role.id))
            {
                role.id = UniqueRoleId(role.sourcePawnKindDefName);
            }
            if (string.IsNullOrWhiteSpace(role.sourcePawnKindDefName))
            {
                PawnTypeDefinition definition = FactionTechPreset.PawnTypesForPreset(techPresetKey)
                    .FirstOrDefault(type => string.Equals(type.Label, role.pawnType, System.StringComparison.OrdinalIgnoreCase));
                if (definition != null)
                {
                    role.sourcePawnKindDefName = definition.ResolveSourceDefName(techPresetKey);
                }
            }
        }

        BindUnboundPawnGroupRowsToRoles();
        BindUnboundFixedLeaderRoles();

        EnsureFactionBackstoryCategories();
        foreach (FactionPawnRoleDraft role in roles)
        {
            EnsureRoleBackstoryCategories(role);
        }
    }

    private void SeedInitialPawnRoles(FactionTechPreset preset)
    {
        if (roles.Count > 0)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(sourceDefName))
        {
            SeedSourceFactionPawnRoles();
            return;
        }

        if (preset != null)
        {
            foreach (string pawnType in preset.StarterPawnTypes)
            {
                PawnTypeDefinition definition = FactionTechPreset.PawnTypesForPreset(preset.Key)
                    .FirstOrDefault(type => string.Equals(type.Label, pawnType, System.StringComparison.OrdinalIgnoreCase));
                if (definition != null)
                {
                    FactionPawnRoleDraft role = AddPawnType(definition);
                    role.commonality = StarterWeightFor(pawnType);
                    role.SyncBuffer();
                }
            }
            return;
        }

    }

    private void SeedSourceFactionPawnRoles()
    {
        PawnLoadoutDraft defaultLoadout = FindOrCreateDefaultLoadout();
        foreach (PawnRoleSeed seed in SourceFactionPawnRoleSeeds())
        {
            FactionPawnRoleDraft role = new FactionPawnRoleDraft(
                UniqueRoleId(seed.DefName),
                RoleLabelFromPawnKind(seed.DefName),
                seed.PawnType,
                seed.DefName,
                defaultLoadout.id,
                seed.Weight);
            PawnKindDef source = DefDatabase<PawnKindDef>.GetNamedSilentFail(seed.DefName);
            AddUniqueRange(role.weaponTags, source?.weaponTags);
            AddUniqueRange(role.apparelTags, source?.apparelTags);
            roles.Add(role);
        }

        PawnKindDef basicMemberKind = DefDatabase<PawnKindDef>.GetNamedSilentFail(basicMemberKindDefName);
        if (roles.Count == 0
            && basicMemberKind != null)
        {
            roles.Add(new FactionPawnRoleDraft(
                UniqueRoleId(basicMemberKindDefName),
                RoleLabelFromPawnKind(basicMemberKindDefName),
                PawnTypeFromPawnKind(basicMemberKindDefName),
                basicMemberKindDefName,
                defaultLoadout.id,
                1f));
        }
    }

    private void BindUnboundPawnGroupRowsToRoles()
    {
        Dictionary<string, List<FactionPawnRoleDraft>> rolesByOriginalDefName = roles
            .Where(role => role != null
                && !string.IsNullOrWhiteSpace(role.id)
                && !string.IsNullOrWhiteSpace(role.sourcePawnKindDefName))
            .GroupBy(role => role.sourcePawnKindDefName, System.StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.ToList(), System.StringComparer.OrdinalIgnoreCase);

        foreach (WeightedDefDraft value in PawnGroupRows())
        {
            if (value == null || !string.IsNullOrWhiteSpace(value.roleId)
                || string.IsNullOrWhiteSpace(value.defName)
                || !rolesByOriginalDefName.TryGetValue(value.defName, out List<FactionPawnRoleDraft> matches)
                || matches.Count != 1)
            {
                continue;
            }

            PawnKindDef source = DefDatabase<PawnKindDef>.GetNamedSilentFail(value.defName);
            bool knownHumanlike = source?.race?.race?.Humanlike == true;
            if (!knownHumanlike && VanillaTemplateSourceDefNames.Values.Contains(sourceDefName, System.StringComparer.OrdinalIgnoreCase))
            {
                XElement sourceXml = OfficialVanillaDefXml.GetPawnKindDef(value.defName);
                knownHumanlike = string.Equals(XmlDefName(sourceXml, "race"), "Human", System.StringComparison.OrdinalIgnoreCase);
            }
            if (knownHumanlike)
            {
                value.roleId = matches[0].id;
            }
        }
    }

    private IEnumerable<WeightedDefDraft> PawnGroupRows()
    {
        foreach (PawnGroupMakerDraft group in pawnGroups.Where(group => group != null))
        {
            foreach (WeightedDefDraft value in group.options) yield return value;
            foreach (WeightedDefDraft value in group.traders) yield return value;
            foreach (WeightedDefDraft value in group.carriers) yield return value;
            foreach (WeightedDefDraft value in group.guards) yield return value;
        }
    }

    internal void SetRoleCommonality(FactionPawnRoleDraft role, float commonality)
    {
        role.commonality = commonality;
        BindUnboundPawnGroupRowsToRoles();
        foreach (WeightedDefDraft value in PawnGroupRows())
        {
            if (value != null && !string.IsNullOrWhiteSpace(role.id)
                && string.Equals(value.roleId, role.id, System.StringComparison.OrdinalIgnoreCase))
            {
                value.weight = commonality;
                value.SyncBuffer();
            }
        }
    }

}
