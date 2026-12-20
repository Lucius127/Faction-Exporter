using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExportDraft
{
    private void SeedOfficialVanillaPawnRoles(XElement factionSource)
    {
        PawnLoadoutDraft defaultLoadout = FindOrCreateDefaultLoadout();
        HashSet<string> seen = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
        foreach (PawnGroupMakerDraft group in pawnGroups.Where(group => string.Equals(group.kindDefName, "Combat", System.StringComparison.OrdinalIgnoreCase)))
        {
            AddOfficialVanillaPawnRoles(group.options, string.Empty, defaultLoadout, seen);
        }
        foreach (PawnGroupMakerDraft group in pawnGroups.Where(group => !string.Equals(group.kindDefName, "Combat", System.StringComparison.OrdinalIgnoreCase)))
        {
            AddOfficialVanillaPawnRoles(group.options, "Civilian", defaultLoadout, seen);
        }
        foreach (PawnGroupMakerDraft group in pawnGroups)
        {
            AddOfficialVanillaPawnRoles(group.guards, "Guard", defaultLoadout, seen);
        }
        foreach (PawnGroupMakerDraft group in pawnGroups)
        {
            AddOfficialVanillaPawnRoles(group.traders, "Trader", defaultLoadout, seen);
        }
        foreach (PawnGroupMakerDraft group in pawnGroups)
        {
            AddOfficialVanillaPawnRoles(group.carriers, "Carrier", defaultLoadout, seen);
        }
        if (!string.IsNullOrWhiteSpace(basicMemberKindDefName))
        {
            AddOfficialVanillaPawnRole(basicMemberKindDefName, 1f, string.Empty, defaultLoadout, seen);
        }
        SeedOfficialVanillaFixedLeaderRoles(factionSource, defaultLoadout, seen);
    }

    internal void SeedOfficialVanillaFixedLeaderRoles()
    {
        if (fixedLeaderRoleBindings.Count > 0
            || IsBlankTemplate
            || string.IsNullOrWhiteSpace(sourceDefName)
            || !OfficialVanillaDefXml.HasFactionDef(sourceDefName))
        {
            return;
        }

        PawnLoadoutDraft defaultLoadout = FindOrCreateDefaultLoadout();
        HashSet<string> seen = new HashSet<string>(
            roles.Where(role => role != null && !string.IsNullOrWhiteSpace(role.sourcePawnKindDefName))
                .Select(role => role.sourcePawnKindDefName),
            System.StringComparer.OrdinalIgnoreCase);
        SeedOfficialVanillaFixedLeaderRoles(
            OfficialVanillaDefXml.GetFactionDef(sourceDefName),
            defaultLoadout,
            seen);
        BindUnboundFixedLeaderRoles();
    }

    private void SeedOfficialVanillaFixedLeaderRoles(
        XElement factionSource,
        PawnLoadoutDraft defaultLoadout,
        HashSet<string> seen)
    {
        foreach (XElement item in factionSource?.Element("fixedLeaderKinds")?.Elements("li") ?? Enumerable.Empty<XElement>())
        {
            string defName = item.Value?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(defName) || !OfficialVanillaDefXml.HasPawnKindDef(defName))
            {
                continue;
            }

            XElement pawnKindSource = OfficialVanillaDefXml.GetPawnKindDef(defName);
            if (!string.Equals(XmlDefName(pawnKindSource, "race"), "Human", System.StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            List<FactionPawnRoleDraft> matches = roles
                .Where(role => role != null
                    && string.Equals(role.sourcePawnKindDefName, defName, System.StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (matches.Count == 0)
            {
                AddOfficialVanillaPawnRole(defName, 1f, "Leader", defaultLoadout, seen);
                matches = roles
                    .Where(role => role != null
                        && string.Equals(role.sourcePawnKindDefName, defName, System.StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            fixedLeaderRoleBindings.Add(new FixedLeaderRoleBindingDraft(
                defName,
                matches.Count == 1 ? matches[0].id : string.Empty));
        }
    }

    private void BindUnboundFixedLeaderRoles()
    {
        foreach (FixedLeaderRoleBindingDraft binding in fixedLeaderRoleBindings.Where(binding => binding != null))
        {
            if (!string.IsNullOrWhiteSpace(binding.roleId) || string.IsNullOrWhiteSpace(binding.sourcePawnKindDefName))
            {
                continue;
            }

            List<FactionPawnRoleDraft> matches = roles
                .Where(role => role != null
                    && !string.IsNullOrWhiteSpace(role.id)
                    && string.Equals(
                        role.sourcePawnKindDefName,
                        binding.sourcePawnKindDefName,
                        System.StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (matches.Count == 1)
            {
                binding.roleId = matches[0].id;
            }
        }
    }

    private void AddOfficialVanillaPawnRoles(
        IEnumerable<WeightedDefDraft> options,
        string contextualPawnType,
        PawnLoadoutDraft defaultLoadout,
        HashSet<string> seen)
    {
        foreach (WeightedDefDraft option in options ?? Enumerable.Empty<WeightedDefDraft>())
        {
            AddOfficialVanillaPawnRole(option.defName, option.weight, contextualPawnType, defaultLoadout, seen);
        }
    }

    private void AddOfficialVanillaPawnRole(
        string defName,
        float weight,
        string contextualPawnType,
        PawnLoadoutDraft defaultLoadout,
        HashSet<string> seen)
    {
        if (string.IsNullOrWhiteSpace(defName) || !seen.Add(defName))
        {
            return;
        }

        XElement source = OfficialVanillaDefXml.GetPawnKindDef(defName);
        if (!string.Equals(XmlDefName(source, "race"), "Human", System.StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string sourceLabel = XmlString(source, "label", defName);
        bool trader = XmlValue(source, "trader", false);
        string pawnType = trader
            ? "Trader"
            : string.IsNullOrWhiteSpace(contextualPawnType)
                ? (XmlValue(source, "factionLeader", false) ? "Leader" : PawnTypeFromPawnKind(defName, sourceLabel))
                : contextualPawnType;
        FactionPawnRoleDraft role = new FactionPawnRoleDraft(
            UniqueRoleId(defName),
            string.IsNullOrWhiteSpace(sourceLabel) ? defName : sourceLabel.CapitalizeFirst(),
            pawnType,
            defName,
            defaultLoadout.id,
            weight);
        CopyXmlList(source, "weaponTags", role.weaponTags);
        CopyXmlList(source, "apparelTags", role.apparelTags);
        XElement backstoryFilters = source.Element("backstoryFiltersOverride") ?? source.Element("backstoryFilters");
        CopyXmlBackstoryCategories(backstoryFilters, role.backstoryChildhoodCategoryNames, role.backstoryAdulthoodCategoryNames);
        CopyXmlList(source, "backstoryCategories", role.backstoryChildhoodCategoryNames);
        CopyXmlList(source, "backstoryCategories", role.backstoryAdulthoodCategoryNames);
        role.backstoryCategoriesInitialized = backstoryFilters != null || source.Element("backstoryCategories") != null;
        roles.Add(role);
    }

    private IEnumerable<PawnRoleSeed> SourceFactionPawnRoleSeeds()
    {
        List<PawnRoleSeed> seeds = new List<PawnRoleSeed>();
        HashSet<string> seen = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

        foreach (PawnGroupMakerDraft group in pawnGroups.Where(group => string.Equals(group.kindDefName, "Combat", System.StringComparison.OrdinalIgnoreCase)))
        {
            AddPawnRoleSeeds(seeds, seen, group.options, string.Empty);
        }
        foreach (PawnGroupMakerDraft group in pawnGroups.Where(group => !string.Equals(group.kindDefName, "Combat", System.StringComparison.OrdinalIgnoreCase)))
        {
            AddPawnRoleSeeds(seeds, seen, group.options, "Civilian");
        }
        foreach (PawnGroupMakerDraft group in pawnGroups)
        {
            AddPawnRoleSeeds(seeds, seen, group.guards, "Guard");
        }
        foreach (PawnGroupMakerDraft group in pawnGroups)
        {
            AddPawnRoleSeeds(seeds, seen, group.traders, "Trader");
        }
        foreach (PawnGroupMakerDraft group in pawnGroups)
        {
            AddPawnRoleSeeds(seeds, seen, group.carriers, "Carrier");
        }

        if (!string.IsNullOrWhiteSpace(basicMemberKindDefName))
        {
            AddPawnRoleSeed(seeds, seen, basicMemberKindDefName, 1f, string.Empty);
        }

        return seeds;
    }

    private static void AddPawnRoleSeeds(
        List<PawnRoleSeed> seeds,
        HashSet<string> seen,
        IEnumerable<WeightedDefDraft> options,
        string contextualPawnType)
    {
        foreach (WeightedDefDraft option in options ?? Enumerable.Empty<WeightedDefDraft>())
        {
            AddPawnRoleSeed(seeds, seen, option.defName, option.weight, contextualPawnType);
        }
    }

    private static void AddPawnRoleSeed(
        List<PawnRoleSeed> seeds,
        HashSet<string> seen,
        string defName,
        float weight,
        string contextualPawnType)
    {
        if (string.IsNullOrWhiteSpace(defName) || !seen.Add(defName))
        {
            return;
        }

        PawnKindDef source = DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
        if (source?.race?.race?.Humanlike != true)
        {
            return;
        }

        string pawnType = source.trader
            ? "Trader"
            : string.IsNullOrWhiteSpace(contextualPawnType)
                ? PawnTypeFromPawnKind(defName)
                : contextualPawnType;
        seeds.Add(new PawnRoleSeed(defName, pawnType, weight));
    }

}
