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
    private static void AddBackstoryFilters(XElement factionDef, FactionExportDraft draft)
    {
        if (!draft.humanlikeFaction || factionDef.Element("backstoryFilters") != null)
        {
            return;
        }

        factionDef.Add(BuildBackstoryFiltersElement(
            "backstoryFilters",
            EffectiveFactionBackstoryCategories(draft, BackstorySlot.Childhood),
            EffectiveFactionBackstoryCategories(draft, BackstorySlot.Adulthood)));
    }

    internal static List<string> EffectiveFactionBackstoryCategories(FactionExportDraft draft, BackstorySlot slot)
    {
        List<string> categories = BackstoryCategoryUtility.NormalizeForSlot(
            BackstoryCategoriesForFaction(draft, slot),
            slot);
        if (categories.Count == 0)
        {
            categories.AddRange(BackstoryCategoryUtility.DefaultForSlot(slot));
        }
        return categories;
    }

    private static IEnumerable<string> BackstoryCategoriesForFaction(FactionExportDraft draft, BackstorySlot slot)
    {
        HashSet<string> seen = new HashSet<string>();
        if (draft?.roles != null)
        {
            foreach (FactionPawnRoleDraft role in draft.roles)
            {
                List<string> roleCategories = slot == BackstorySlot.Childhood
                    ? role.backstoryChildhoodCategoryNames
                    : role.backstoryAdulthoodCategoryNames;
                foreach (string category in roleCategories)
                {
                    if (!string.IsNullOrWhiteSpace(category) && seen.Add(category))
                    {
                        yield return category;
                    }
                }

                if (roleCategories.Count == 0)
                {
                    foreach (string category in role.backstoryCategoryNames)
                    {
                        if (!string.IsNullOrWhiteSpace(category) && seen.Add(category))
                        {
                            yield return category;
                        }
                    }
                }
            }
        }

        List<string> draftCategories = slot == BackstorySlot.Childhood
            ? draft?.backstoryChildhoodCategoryNames
            : draft?.backstoryAdulthoodCategoryNames;
        if (draftCategories != null)
        {
            foreach (string category in draftCategories)
            {
                if (!string.IsNullOrWhiteSpace(category) && seen.Add(category))
                {
                    yield return category;
                }
            }
        }

        if (seen.Count == 0 && draft?.backstoryCategoryNames != null)
        {
            foreach (string category in draft.backstoryCategoryNames)
            {
                if (!string.IsNullOrWhiteSpace(category) && seen.Add(category))
                {
                    yield return category;
                }
            }
        }

        if (seen.Count == 0)
        {
            yield return "Outlander";
        }
    }

    private static XElement BuildBackstoryFiltersElement(
        string elementName,
        IEnumerable<string> childhoodCategories,
        IEnumerable<string> adulthoodCategories,
        bool fillDefaultsForEmptySlots = true)
    {
        List<string> safeChildhood = BackstoryCategoryUtility.NormalizeForSlot(childhoodCategories, BackstorySlot.Childhood);
        List<string> safeAdulthood = BackstoryCategoryUtility.NormalizeForSlot(adulthoodCategories, BackstorySlot.Adulthood);
        if (fillDefaultsForEmptySlots && safeChildhood.Count == 0)
        {
            safeChildhood.AddRange(BackstoryCategoryUtility.DefaultForSlot(BackstorySlot.Childhood));
        }
        if (fillDefaultsForEmptySlots && safeAdulthood.Count == 0)
        {
            safeAdulthood.AddRange(BackstoryCategoryUtility.DefaultForSlot(BackstorySlot.Adulthood));
        }

        XElement filter = new XElement("li");
        if (safeChildhood.Count > 0)
        {
            filter.Add(new XElement("categoriesChildhood",
                safeChildhood.Select(category => BuildProviderAwareStringItem(
                    category,
                    BackstoryCategoryProviderPacks(category, BackstorySlot.Childhood)))));
        }
        if (safeAdulthood.Count > 0)
        {
            filter.Add(new XElement("categoriesAdulthood",
                safeAdulthood.Select(category => BuildProviderAwareStringItem(
                    category,
                    BackstoryCategoryProviderPacks(category, BackstorySlot.Adulthood)))));
        }

        return new XElement(
            elementName,
            new XAttribute("Inherit", "False"),
            filter);
    }

    private static void AddHighPawnCostCurve(XElement factionDef)
    {
        if (factionDef.Element("maxPawnCostPerTotalPointsCurve") != null)
        {
            return;
        }

        factionDef.Add(new XElement("maxPawnCostPerTotalPointsCurve",
            new XElement("points",
                new XElement("li", "(0, 10000)"),
                new XElement("li", "(100000, 10000)"))));
    }

}
