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
    private static void ReadStringList(XElement root, string name, List<string> target)
    {
        target.AddRange(root?.Element(name)?.Elements("li")
            .Select(element => element.Value?.Trim())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            ?? Enumerable.Empty<string>());
    }

    private static void ReadColors(XElement list, List<Color> target)
    {
        if (list == null)
        {
            return;
        }

        foreach (XElement item in list.Elements("li"))
        {
            target.Add(new Color(
                AttributeFloat(item, "r", 1f),
                AttributeFloat(item, "g", 1f),
                AttributeFloat(item, "b", 1f),
                AttributeFloat(item, "a", 1f)));
        }
    }

    private static void ReadXenotypes(XElement list, List<XenotypeChanceDraft> target)
    {
        foreach (XElement item in list?.Elements("li") ?? Enumerable.Empty<XElement>())
        {
            string defName = Text(item, "xenotypeDefName");
            if (!string.IsNullOrWhiteSpace(defName))
            {
                target.Add(new XenotypeChanceDraft(defName, Float(item, "chance")));
            }
        }
    }

    private static void ReadRoles(XElement list, List<FactionPawnRoleDraft> target)
    {
        foreach (XElement item in list?.Elements("li") ?? Enumerable.Empty<XElement>())
        {
            FactionPawnRoleDraft role = new FactionPawnRoleDraft(
                Text(item, "id"),
                Text(item, "label"),
                Text(item, "pawnType"),
                Text(item, "sourcePawnKindDefName"),
                Text(item, "loadoutId"),
                Float(item, "commonality", 10f));
            role.raidAllowed = Bool(item, "raidAllowed");
            role.raidWeight = Float(item, "raidWeight", role.commonality);
            ReadStringList(item, "weaponTags", role.weaponTags);
            ReadStringList(item, "apparelTags", role.apparelTags);
            role.exactWeapon = Bool(item, "exactWeapon");
            role.exactApparel = Bool(item, "exactApparel");
            role.weapon = ReadGear(item.Element("weapon"));
            ReadStringList(item, "alternateWeaponDefNames", role.alternateWeaponDefNames);
            role.apparel.AddRange((item.Element("apparel")?.Elements("li") ?? Enumerable.Empty<XElement>()).Select(ReadGear));
            ReadStringList(item, "backstoryCategoryNames", role.backstoryCategoryNames);
            ReadStringList(item, "backstoryChildhoodCategoryNames", role.backstoryChildhoodCategoryNames);
            ReadStringList(item, "backstoryAdulthoodCategoryNames", role.backstoryAdulthoodCategoryNames);
            role.backstoryCategoriesInitialized = item.Element("backstoryCategoriesInitialized") != null
                ? Bool(item, "backstoryCategoriesInitialized")
                : item.Element("backstoryCategoryNames") != null
                    || item.Element("backstoryChildhoodCategoryNames") != null
                    || item.Element("backstoryAdulthoodCategoryNames") != null;
            ReadSkills(item.Element("skillRanges"), role.skillRanges);
            ReadTraits(item.Element("forcedTraits"), role.forcedTraits);
            ReadTraits(item.Element("disallowedTraits"), role.disallowedTraits);
            role.overrideXenotypes = Bool(item, "overrideXenotypes");
            ReadStringList(item, "allowedXenotypeDefNames", role.allowedXenotypeDefNames);
            role.healthProfile = EnumValue(item, "healthProfile", PawnRoleHealthProfile.Template);
            role.augmentChance = Float(item, "augmentChance", 0.15f);
            role.augmentMoneyMin = Float(item, "augmentMoneyMin", 600f);
            role.augmentMoneyMax = Float(item, "augmentMoneyMax", 1500f);
            role.augmentMaxAmount = Int(item, "augmentMaxAmount", 1);
            ReadStringList(item, "augmentRequiredThingDefNames", role.augmentRequiredThingDefNames);
            ReadStringList(item, "augmentAllowedTags", role.augmentAllowedTags);
            ReadStringList(item, "augmentDisallowedTags", role.augmentDisallowedTags);
            role.psycastProfile = EnumValue(item, "psycastProfile", PawnRolePsycastProfile.Template);
            role.psycastPsylinkLevel = Int(item, "psycastPsylinkLevel");
            ReadStringList(item, "psycastAbilityDefNames", role.psycastAbilityDefNames);
            ReadStringList(item, "psycastPathCategoryDefNames", role.psycastPathCategoryDefNames);
            role.psycastTitleMode = EnumValue(item, "psycastTitleMode", PawnRolePsycastTitleMode.Automatic);
            role.psycastRoyalTitleDefName = Text(item, "psycastRoyalTitleDefName");
            role.vpePsycastsEnabled = Bool(item, "vpePsycastsEnabled");
            role.vpePsylinkLevel = Int(item, "vpePsylinkLevel", 1);
            ReadStringList(item, "vpePathDefNames", role.vpePathDefNames);
            ReadStringList(item, "vpeAbilityDefNames", role.vpeAbilityDefNames);
            role.meditationFocusDefName = Text(item, "meditationFocusDefName");
            EquipmentTagSelections.Normalize(role);
            role.SyncBuffer();
            target.Add(role);
        }
    }

    private static void ReadFixedLeaderRoleBindings(
        XElement list,
        List<FixedLeaderRoleBindingDraft> target)
    {
        foreach (XElement item in list?.Elements("li") ?? Enumerable.Empty<XElement>())
        {
            target.Add(new FixedLeaderRoleBindingDraft(
                Text(item, "sourcePawnKindDefName"),
                Text(item, "roleId")));
        }
    }

    private static void ReadSkills(XElement list, List<PawnRoleSkillDraft> target)
    {
        foreach (XElement item in list?.Elements("li") ?? Enumerable.Empty<XElement>())
        {
            string defName = Text(item, "skillDefName");
            if (!string.IsNullOrWhiteSpace(defName))
            {
                target.Add(new PawnRoleSkillDraft(defName, Int(item, "min"), Int(item, "max")));
            }
        }
    }

    private static void ReadTraits(XElement list, List<PawnRoleTraitDraft> target)
    {
        foreach (XElement item in list?.Elements("li") ?? Enumerable.Empty<XElement>())
        {
            string defName = Text(item, "traitDefName");
            if (!string.IsNullOrWhiteSpace(defName))
            {
                target.Add(new PawnRoleTraitDraft(defName, Int(item, "degree")));
            }
        }
    }

    private static void ReadLoadouts(XElement list, List<PawnLoadoutDraft> target)
    {
        foreach (XElement item in list?.Elements("li") ?? Enumerable.Empty<XElement>())
        {
            PawnLoadoutDraft loadout = new PawnLoadoutDraft(Text(item, "id"), Text(item, "label"));
            ReadStringList(item, "weaponTags", loadout.weaponTags);
            ReadStringList(item, "apparelTags", loadout.apparelTags);
            target.Add(loadout);
        }
    }

    private static void ReadPawnGroups(XElement list, List<PawnGroupMakerDraft> target)
    {
        foreach (XElement item in list?.Elements("li") ?? Enumerable.Empty<XElement>())
        {
            PawnGroupMakerDraft group = new PawnGroupMakerDraft
            {
                kindDefName = Text(item, "kindDefName"),
                commonality = Float(item, "commonality", 100f),
                maxTotalPoints = Float(item, "maxTotalPoints", 9999999f)
            };
            ReadStringList(item, "disallowedStrategyDefNames", group.disallowedStrategyDefNames);
            ReadWeightedList(item.Element("options"), group.options);
            ReadWeightedList(item.Element("traders"), group.traders);
            ReadWeightedList(item.Element("carriers"), group.carriers);
            ReadWeightedList(item.Element("guards"), group.guards);
            group.SyncBuffers();
            target.Add(group);
        }
    }

    private static void ReadWeightedList(XElement list, List<WeightedDefDraft> target)
    {
        foreach (XElement item in list?.Elements("li") ?? Enumerable.Empty<XElement>())
        {
            string defName = Text(item, "defName");
            if (!string.IsNullOrWhiteSpace(defName))
            {
                target.Add(new WeightedDefDraft(
                    defName,
                    Float(item, "weight", 1f),
                    Text(item, "roleId")));
            }
        }
    }

    private static string Text(XElement root, string name)
    {
        return root?.Element(name)?.Value ?? string.Empty;
    }

    private static int Int(XElement root, string name, int fallback = 0)
    {
        return int.TryParse(Text(root, name), NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)
            ? value
            : fallback;
    }

    private static float Float(XElement root, string name, float fallback = 0f)
    {
        return float.TryParse(Text(root, name), NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
            ? value
            : fallback;
    }

    private static float AttributeFloat(XElement root, string name, float fallback)
    {
        return float.TryParse(root?.Attribute(name)?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
            ? value
            : fallback;
    }

    private static bool Bool(XElement root, string name, bool fallback = false)
    {
        return bool.TryParse(Text(root, name), out bool value) ? value : fallback;
    }

    private static T EnumValue<T>(XElement root, string name, T fallback) where T : struct
    {
        return Enum.TryParse(Text(root, name), true, out T value) ? value : fallback;
    }

    private static string Number(float value)
    {
        return value.ToString("R", CultureInfo.InvariantCulture);
    }

}
