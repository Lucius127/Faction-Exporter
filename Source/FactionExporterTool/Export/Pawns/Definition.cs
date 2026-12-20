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
    private static XElement BuildPawnKindDefElement(FactionExportDraft draft, PawnKindExportInfo pawnKind, string defaultFactionDefName = null)
    {
        XElement pawnKindDef = pawnKind.SourceElement != null
            ? new XElement(pawnKind.SourceElement)
            : new XElement("PawnKindDef", new XAttribute("ParentName", pawnKind.ParentName ?? string.Empty));

        pawnKindDef.Attribute("Name")?.Remove();
        pawnKindDef.Attribute("Abstract")?.Remove();
        SetElementValue(pawnKindDef, "defName", pawnKind.GeneratedDefName);
        SetElementValue(pawnKindDef, "label", string.IsNullOrWhiteSpace(pawnKind.Label) ? pawnKind.GeneratedDefName : pawnKind.Label);
        pawnKindDef.Element("labelPlural")?.Remove();
        SetElementValue(pawnKindDef, "defaultFactionDef", string.IsNullOrWhiteSpace(defaultFactionDefName) ? draft.outputDefName : defaultFactionDefName);
        SetElementValue(pawnKindDef, "factionLeader", IsLeaderRolePawnKind(pawnKind) ? "true" : "false");
        if (IsCombatRolePawnKind(pawnKind))
        {
            AddRequiredWorkTag(pawnKindDef, "Violent");
            SetElementValue(pawnKindDef, "isFighter", "true");
        }
        if (string.Equals(pawnKind.PawnType, "Trader", StringComparison.OrdinalIgnoreCase) || pawnKind.IsGeneratedTrader)
            SetElementValue(pawnKindDef, "trader", "true");
        if (pawnKind.IsGeneratedTrader)
        {
            SetElementValue(pawnKindDef, "isFighter", "false");
            pawnKindDef.Elements("apparelRequired").Remove();
            pawnKindDef.Add(new XElement("apparelRequired", new XAttribute("Inherit", "False")));
        }

        bool authoredGear = pawnKind.IsGeneratedTrader
            || !OfficialVanillaDefXml.HasPawnKindDef(pawnKind.SourceDefName)
            || !SourceGearMatches(pawnKindDef, pawnKind);
        if (authoredGear)
        {
            pawnKindDef.Elements("weaponTags").Remove();
            pawnKindDef.Elements("apparelTags").Remove();
            pawnKindDef.Elements("weaponMoney").Remove();
            pawnKindDef.Elements("apparelMoney").Remove();
        }
        bool preserveSourceBackstories = !pawnKind.IsGeneratedTrader
            && OfficialVanillaDefXml.HasPawnKindDef(pawnKind.SourceDefName)
            && BackstoryFiltersMatch(
                pawnKindDef.Element("backstoryFiltersOverride"),
                pawnKind.BackstoryChildhoodCategories,
                pawnKind.BackstoryAdulthoodCategories);
        if (!preserveSourceBackstories)
        {
            pawnKindDef.Elements("backstoryFiltersOverride").Remove();
        }
        pawnKindDef.Elements("defaultFactionType").Remove();
        if (!preserveSourceBackstories
            && (pawnKind.BackstoryOverrideExplicit
            || pawnKind.BackstoryChildhoodCategories.Count > 0
            || pawnKind.BackstoryAdulthoodCategories.Count > 0))
        {
            pawnKindDef.Add(BuildBackstoryFiltersElement(
                "backstoryFiltersOverride",
                pawnKind.BackstoryChildhoodCategories,
                pawnKind.BackstoryAdulthoodCategories,
                fillDefaultsForEmptySlots: false));
        }
        else if (!preserveSourceBackstories && pawnKind.IsGeneratedTrader)
        {
            pawnKindDef.Add(new XElement(
                "backstoryFiltersOverride",
                new XAttribute("Inherit", "False")));
        }
        if (authoredGear)
        {
            AddProviderAwareStringListIfAny(
                pawnKindDef,
                "weaponTags",
                pawnKind.WeaponTags,
                WeaponTagProviderPacks,
                inherit: false,
                includeEmpty: true);
            AddProviderAwareStringListIfAny(
                pawnKindDef,
                "apparelTags",
                pawnKind.ApparelTags,
                ApparelTagProviderPacks,
                inherit: false,
                includeEmpty: true);
            if (pawnKind.WeaponTags.Count > 0)
            {
                pawnKindDef.Add(new XElement("weaponMoney", "999999~999999"));
            }
            if (pawnKind.ApparelTags.Count > 0)
            {
                pawnKindDef.Add(new XElement("apparelMoney", "999999~999999"));
            }
        }

        AddSkillsOverrideIfAny(pawnKindDef, pawnKind.SkillRanges);
        AddTraitOverridesIfAny(pawnKindDef, pawnKind.ForcedTraits, pawnKind.DisallowedTraits);
        SetPawnKindXenotypeBehavior(pawnKindDef, draft, pawnKind);
        AddHealthProfileOverrideIfNeeded(pawnKindDef, pawnKind);
        AddPsycastOverrideIfNeeded(pawnKindDef, draft, pawnKind);
        AddVpePsycastOverrideIfNeeded(pawnKindDef, pawnKind);
        ApplyExactGear(pawnKindDef, pawnKind);
        ApplyApparelColor(pawnKindDef, draft);

        return pawnKindDef;
    }

    private static bool SourceFactionBackstoriesMatchDraft(XElement source, FactionExportDraft draft)
    {
        XElement filters = source?.Element("backstoryFilters");
        XElement legacyCategories = source?.Element("backstoryCategories");
        if (filters == null && legacyCategories == null)
        {
            return false;
        }

        List<string> childhood = BackstoryCategoriesIn(filters, BackstorySlot.Childhood);
        List<string> adulthood = BackstoryCategoriesIn(filters, BackstorySlot.Adulthood);
        foreach (string category in XmlListValues(legacyCategories))
        {
            childhood.Add(category);
            adulthood.Add(category);
        }

        return SameBackstoryCategories(childhood, draft?.backstoryChildhoodCategoryNames, BackstorySlot.Childhood)
            && SameBackstoryCategories(adulthood, draft?.backstoryAdulthoodCategoryNames, BackstorySlot.Adulthood);
    }

    private static bool BackstoryFiltersMatch(
        XElement filters,
        IEnumerable<string> childhoodCategories,
        IEnumerable<string> adulthoodCategories)
    {
        return filters != null
            && SameBackstoryCategories(
                BackstoryCategoriesIn(filters, BackstorySlot.Childhood),
                childhoodCategories,
                BackstorySlot.Childhood)
            && SameBackstoryCategories(
                BackstoryCategoriesIn(filters, BackstorySlot.Adulthood),
                adulthoodCategories,
                BackstorySlot.Adulthood);
    }

    private static List<string> BackstoryCategoriesIn(XElement filters, BackstorySlot slot)
    {
        List<string> categories = new List<string>();
        foreach (XElement filter in filters?.Elements("li") ?? Enumerable.Empty<XElement>())
        {
            categories.AddRange(XmlListValues(filter.Element("categories")));
            categories.AddRange(XmlListValues(filter.Element(
                slot == BackstorySlot.Childhood ? "categoriesChildhood" : "categoriesAdulthood")));
        }
        return categories;
    }

    private static IEnumerable<string> XmlListValues(XElement list)
    {
        return list?.Elements()
            .Select(element => element.Value?.Trim())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            ?? Enumerable.Empty<string>();
    }

    private static bool SameBackstoryCategories(
        IEnumerable<string> left,
        IEnumerable<string> right,
        BackstorySlot slot)
    {
        HashSet<string> leftSet = new HashSet<string>(
            BackstoryCategoryUtility.NormalizeForSlot(left, slot),
            StringComparer.OrdinalIgnoreCase);
        HashSet<string> rightSet = new HashSet<string>(
            BackstoryCategoryUtility.NormalizeForSlot(right, slot),
            StringComparer.OrdinalIgnoreCase);
        return leftSet.SetEquals(rightSet);
    }

    private static bool SourceGearMatches(XElement source, PawnKindExportInfo pawnKind)
    {
        return XmlListValues(source, "weaponTags").SequenceEqual(pawnKind.WeaponTags, StringComparer.OrdinalIgnoreCase)
            && XmlListValues(source, "apparelTags").SequenceEqual(pawnKind.ApparelTags, StringComparer.OrdinalIgnoreCase);
    }

    private static List<string> XmlListValues(XElement source, string elementName)
    {
        return source?.Element(elementName)?.Elements("li")
            .Select(element => element.Value?.Trim())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .ToList()
            ?? new List<string>();
    }

    private static void AddSkillsOverrideIfAny(XElement pawnKindDef, IReadOnlyList<PawnRoleSkillDraft> skills)
    {
        List<PawnRoleSkillDraft> source = (skills ?? Array.Empty<PawnRoleSkillDraft>())
            .Where(skill => !string.IsNullOrWhiteSpace(skill.skillDefName))
            .ToList();
        if (source.Count == 0)
        {
            return;
        }

        pawnKindDef.Elements("skills").Remove();
        pawnKindDef.Add(new XElement(
            "skills",
            new XAttribute("Inherit", "False"),
            source.Select(skill => new XElement("li",
                new XElement("skill", skill.skillDefName),
                new XElement("range", ClampSkillLevel(skill.min) + "~" + ClampSkillLevel(Math.Max(skill.min, skill.max)))))));
    }

    private static void AddTraitOverridesIfAny(XElement pawnKindDef, IReadOnlyList<PawnRoleTraitDraft> forcedTraits, IReadOnlyList<PawnRoleTraitDraft> disallowedTraits)
    {
        List<PawnRoleTraitDraft> forced = (forcedTraits ?? Array.Empty<PawnRoleTraitDraft>())
            .Where(trait => !string.IsNullOrWhiteSpace(trait.traitDefName))
            .ToList();
        if (forced.Count > 0)
        {
            pawnKindDef.Elements("forcedTraits").Remove();
            pawnKindDef.Add(new XElement(
                "forcedTraits",
                new XAttribute("Inherit", "False"),
                forced.Select(trait => new XElement(trait.traitDefName, trait.degree))));
        }

        List<PawnRoleTraitDraft> disallowed = (disallowedTraits ?? Array.Empty<PawnRoleTraitDraft>())
            .Where(trait => !string.IsNullOrWhiteSpace(trait.traitDefName))
            .ToList();
        if (disallowed.Count == 0)
        {
            return;
        }

        pawnKindDef.Elements("disallowedTraits").Remove();
        pawnKindDef.Elements("disallowedTraitsWithDegree").Remove();

        List<PawnRoleTraitDraft> degreeSpecific = disallowed.Where(UsesDegreeSpecificTraitRule).ToList();
        List<PawnRoleTraitDraft> plain = disallowed.Except(degreeSpecific).ToList();
        AddListIfAny(
            pawnKindDef,
            "disallowedTraits",
            plain.Select(trait => trait.traitDefName),
            inherit: false,
            includeEmpty: true);
        pawnKindDef.Add(new XElement(
            "disallowedTraitsWithDegree",
            new XAttribute("Inherit", "False"),
            degreeSpecific.Select(trait => new XElement(trait.traitDefName, trait.degree))));
    }

    private static bool UsesDegreeSpecificTraitRule(PawnRoleTraitDraft trait)
    {
        TraitDef def = DefDatabase<TraitDef>.GetNamedSilentFail(trait.traitDefName);
        return def?.degreeDatas != null && def.degreeDatas.Count > 1;
    }

    private static int ClampSkillLevel(int value)
    {
        return Math.Max(0, Math.Min(20, value));
    }

}
