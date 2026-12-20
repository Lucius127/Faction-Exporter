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

internal static partial class FactionDraftFileStore
{
    private static XDocument BuildDocument(FactionExportDraft draft)
    {
        XElement root = new XElement("FactionExportDraft",
            new XAttribute("version", CurrentDraftVersion.ToString(CultureInfo.InvariantCulture)),
            Element("draftId", draft.draftId),
            Element("exportedDefName", draft.exportedDefName),
            Element("exportedPackageId", draft.exportedPackageId),
            Element("exportedFolderName", draft.exportedFolderName),
            Element("templateKey", draft.templateKey),
            Element("techPresetKey", draft.techPresetKey),
            Element("sourceDefName", draft.sourceDefName),
            Element("sourcePackageId", draft.sourcePackageId),
            Element("outputDefName", draft.outputDefName),
            Element("label", draft.label),
            Element("description", draft.description),
            Element("categoryTag", draft.categoryTag),
            Element("factionIconPath", draft.factionIconPath),
            Element("techLevel", draft.techLevel.ToString()),
            Element("hidden", draft.hidden),
            Element("humanlikeFaction", draft.humanlikeFaction),
            Element("canMakeRandomly", draft.canMakeRandomly),
            Element("relationMode", draft.relationMode.ToString()),
            Element("settlementLocation", draft.settlementLocation.ToString()),
            Element("arrivalLocation", draft.arrivalLocation.ToString()),
            Element("neutralArrivalLocation", draft.neutralArrivalLocation.ToString()),
            Element("customizeRaidRoster", draft.customizeRaidRoster),
            Element("raidRosterInitialized", draft.raidRosterInitialized),
            Element("canSiege", draft.canSiege),
            Element("canStageAttacks", draft.canStageAttacks),
            Element("requiredCountAtGameStart", draft.requiredCountAtGameStart),
            Element("startingCountAtWorldCreation", draft.startingCountAtWorldCreation),
            Element("maxConfigurableAtWorldCreation", draft.maxConfigurableAtWorldCreation),
            Element("settlementGenerationWeight", Number(draft.settlementGenerationWeight)),
            Element("basicMemberKindDefName", draft.basicMemberKindDefName),
            Element("pawnRolesInitialized", draft.pawnRolesInitialized));

        root.Add(ColorList("factionIconColors", draft.factionIconColors));
        root.Add(ColorList("apparelColor", draft.apparelColor.HasValue ? new[] { draft.apparelColor.Value } : Array.Empty<Color>()));
        root.Add(ColorList("alternateApparelColors", draft.alternateApparelColors));
        root.Add(Element("useApparelColors", draft.useApparelColors));
        root.Add(StringList("backstoryCategoryNames", MergedBackstoryCategories(
            draft.backstoryChildhoodCategoryNames,
            draft.backstoryAdulthoodCategoryNames)));
        root.Add(StringList("backstoryChildhoodCategoryNames", draft.backstoryChildhoodCategoryNames));
        root.Add(StringList("backstoryAdulthoodCategoryNames", draft.backstoryAdulthoodCategoryNames));
        root.Add(XenotypeList("xenotypeChances", draft.xenotypeChances));
        root.Add(PawnGroupList("pawnGroups", draft.pawnGroups));
        root.Add(StringList("caravanTraderKindDefNames", draft.caravanTraderKindDefNames));
        root.Add(StringList("caravanGuardRoleIds", draft.caravanGuardRoleIds));
        root.Add(StringList("caravanAnimalGuardPawnKindDefNames", draft.caravanAnimalGuardPawnKindDefNames));
        root.Add(StringList("caravanCarrierPawnKindDefNames", draft.caravanCarrierPawnKindDefNames));
        root.Add(StringList("visitorTraderKindDefNames", draft.visitorTraderKindDefNames));
        root.Add(StringList("baseTraderKindDefNames", draft.baseTraderKindDefNames));
        root.Add(StringList("orbitalTraderKindDefNames", draft.orbitalTraderKindDefNames));
        root.Add(CustomStockList(draft));
        root.Add(StringList("weaponTags", draft.weaponTags));
        root.Add(StringList("apparelTags", draft.apparelTags));
        root.Add(RoleList("roles", draft.roles));
        root.Add(FixedLeaderRoleBindingList("fixedLeaderRoleBindings", draft.fixedLeaderRoleBindings));
        root.Add(LoadoutList("loadouts", draft.loadouts));
        root.Add(StringList("allowedCultureDefNames", draft.allowedCultureDefNames));
        root.Add(StringList("requiredMemeDefNames", draft.requiredMemeDefNames));
        root.Add(StringList("allowedMemeDefNames", draft.allowedMemeDefNames));
        root.Add(StringList("disallowedMemeDefNames", draft.disallowedMemeDefNames));
        root.Add(StringList("styleCategoryDefNames", draft.styleCategoryDefNames));
        root.Add(StringList("disallowedPreceptDefNames", draft.disallowedPreceptDefNames));
        root.Add(StringList("disallowedRaidStrategyDefNames", draft.disallowedRaidStrategyDefNames));

        return new XDocument(new XDeclaration("1.0", "utf-8", null), root);
    }

    private static XElement Element(string name, object value)
    {
        return new XElement(name, value ?? string.Empty);
    }

    private static XElement StringList(string name, IEnumerable<string> values)
    {
        return new XElement(name,
            (values ?? Enumerable.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => new XElement("li", value)));
    }

    private static IEnumerable<string> MergedBackstoryCategories(params IEnumerable<string>[] lists)
    {
        return (lists ?? Array.Empty<IEnumerable<string>>())
            .Where(list => list != null)
            .SelectMany(list => list)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    private static XElement ColorList(string name, IEnumerable<Color> values)
    {
        return new XElement(name,
            (values ?? Enumerable.Empty<Color>())
            .Select(color => new XElement("li",
                new XAttribute("r", Number(color.r)),
                new XAttribute("g", Number(color.g)),
                new XAttribute("b", Number(color.b)),
                new XAttribute("a", Number(color.a)))));
    }

    private static XElement XenotypeList(string name, IEnumerable<XenotypeChanceDraft> values)
    {
        return new XElement(name,
            (values ?? Enumerable.Empty<XenotypeChanceDraft>())
            .Where(value => !string.IsNullOrWhiteSpace(value.xenotypeDefName))
            .Select(value => new XElement("li",
                Element("xenotypeDefName", value.xenotypeDefName),
                Element("chance", Number(value.chance)))));
    }

    private static XElement RoleList(string name, IEnumerable<FactionPawnRoleDraft> values)
    {
        return new XElement(name,
            (values ?? Enumerable.Empty<FactionPawnRoleDraft>())
            .Select(role => new XElement("li",
                Element("id", role.id),
                Element("label", role.label),
                Element("pawnType", role.pawnType),
                Element("sourcePawnKindDefName", role.sourcePawnKindDefName),
                Element("loadoutId", role.loadoutId),
                Element("commonality", Number(role.commonality)),
                Element("raidAllowed", role.raidAllowed),
                Element("raidWeight", Number(role.raidWeight)),
                StringList("weaponTags", role.weaponTags),
                StringList("apparelTags", role.apparelTags),
                Element("exactWeapon", role.exactWeapon),
                Element("exactApparel", role.exactApparel),
                GearElement("weapon", role.weapon),
                StringList("alternateWeaponDefNames", role.alternateWeaponDefNames),
                new XElement("apparel", role.apparel.Select(gear => GearElement("li", gear))),
                StringList("backstoryCategoryNames", MergedBackstoryCategories(
                    role.backstoryChildhoodCategoryNames,
                    role.backstoryAdulthoodCategoryNames)),
                StringList("backstoryChildhoodCategoryNames", role.backstoryChildhoodCategoryNames),
                StringList("backstoryAdulthoodCategoryNames", role.backstoryAdulthoodCategoryNames),
                Element("backstoryCategoriesInitialized", role.backstoryCategoriesInitialized),
                SkillList("skillRanges", role.skillRanges),
                TraitList("forcedTraits", role.forcedTraits),
                TraitList("disallowedTraits", role.disallowedTraits),
                Element("overrideXenotypes", role.overrideXenotypes),
                StringList("allowedXenotypeDefNames", role.allowedXenotypeDefNames),
                Element("healthProfile", role.healthProfile.ToString()),
                Element("augmentChance", Number(role.augmentChance)),
                Element("augmentMoneyMin", Number(role.augmentMoneyMin)),
                Element("augmentMoneyMax", Number(role.augmentMoneyMax)),
                Element("augmentMaxAmount", role.augmentMaxAmount),
                StringList("augmentRequiredThingDefNames", role.augmentRequiredThingDefNames),
                StringList("augmentAllowedTags", role.augmentAllowedTags),
                StringList("augmentDisallowedTags", role.augmentDisallowedTags),
                Element("psycastProfile", role.psycastProfile.ToString()),
                Element("psycastPsylinkLevel", role.psycastPsylinkLevel),
                StringList("psycastAbilityDefNames", role.psycastAbilityDefNames),
                StringList("psycastPathCategoryDefNames", role.psycastPathCategoryDefNames),
                Element("psycastTitleMode", role.psycastTitleMode.ToString()),
                Element("psycastRoyalTitleDefName", role.psycastRoyalTitleDefName),
                Element("vpePsycastsEnabled", role.vpePsycastsEnabled),
                Element("vpePsylinkLevel", role.vpePsylinkLevel),
                StringList("vpePathDefNames", role.vpePathDefNames),
                StringList("vpeAbilityDefNames", role.vpeAbilityDefNames),
                Element("meditationFocusDefName", role.meditationFocusDefName))));
    }

    private static XElement FixedLeaderRoleBindingList(
        string name,
        IEnumerable<FixedLeaderRoleBindingDraft> values)
    {
        return new XElement(
            name,
            (values ?? Enumerable.Empty<FixedLeaderRoleBindingDraft>())
                .Where(value => value != null)
                .Select(value => new XElement(
                    "li",
                    Element("sourcePawnKindDefName", value.sourcePawnKindDefName),
                    Element("roleId", value.roleId))));
    }

    private static XElement SkillList(string name, IEnumerable<PawnRoleSkillDraft> values)
    {
        return new XElement(name,
            (values ?? Enumerable.Empty<PawnRoleSkillDraft>())
            .Where(value => !string.IsNullOrWhiteSpace(value.skillDefName))
            .Select(value => new XElement("li",
                Element("skillDefName", value.skillDefName),
                Element("min", value.min),
                Element("max", value.max))));
    }

    private static XElement TraitList(string name, IEnumerable<PawnRoleTraitDraft> values)
    {
        return new XElement(name,
            (values ?? Enumerable.Empty<PawnRoleTraitDraft>())
            .Where(value => !string.IsNullOrWhiteSpace(value.traitDefName))
            .Select(value => new XElement("li",
                Element("traitDefName", value.traitDefName),
                Element("degree", value.degree))));
    }

    private static XElement LoadoutList(string name, IEnumerable<PawnLoadoutDraft> values)
    {
        return new XElement(name,
            (values ?? Enumerable.Empty<PawnLoadoutDraft>())
            .Select(loadout => new XElement("li",
                Element("id", loadout.id),
                Element("label", loadout.label),
                StringList("weaponTags", loadout.weaponTags),
                StringList("apparelTags", loadout.apparelTags))));
    }

    private static XElement PawnGroupList(string name, IEnumerable<PawnGroupMakerDraft> values)
    {
        return new XElement(name,
            (values ?? Enumerable.Empty<PawnGroupMakerDraft>())
            .Select(group => new XElement("li",
                Element("kindDefName", group.kindDefName),
                Element("commonality", Number(group.commonality)),
                Element("maxTotalPoints", Number(group.maxTotalPoints)),
                StringList("disallowedStrategyDefNames", group.disallowedStrategyDefNames),
                WeightedList("options", group.options),
                WeightedList("traders", group.traders),
                WeightedList("carriers", group.carriers),
                WeightedList("guards", group.guards))));
    }

    private static XElement WeightedList(string name, IEnumerable<WeightedDefDraft> values)
    {
        return new XElement(name,
            (values ?? Enumerable.Empty<WeightedDefDraft>())
            .Where(value => !string.IsNullOrWhiteSpace(value.defName))
            .Select(value => new XElement("li",
                Element("defName", value.defName),
                Element("weight", Number(value.weight)),
                string.IsNullOrWhiteSpace(value.roleId)
                    ? null
                    : Element("roleId", value.roleId))));
    }

}
