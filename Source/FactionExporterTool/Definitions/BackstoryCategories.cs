using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace FactionExporterTool;

internal static class BackstoryCategoryUtility
{
    private static List<BackstoryDef> cachedSource;
    private static int cachedSourceCount = -1;
    private static BackstoryDef cachedFirstSource;
    private static BackstoryDef cachedLastSource;
    private static readonly List<BackstoryDef> cachedChildhoodBackstories = new List<BackstoryDef>();
    private static readonly List<BackstoryDef> cachedAdulthoodBackstories = new List<BackstoryDef>();
    private static readonly List<string> cachedChildhoodCategories = new List<string>();
    private static readonly List<string> cachedAdulthoodCategories = new List<string>();
    private static readonly HashSet<string> cachedViolenceCapableChildhoodCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> cachedViolenceCapableAdulthoodCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    public static List<string> NormalizeForSlot(IEnumerable<string> categories, BackstorySlot slot)
    {
        Dictionary<string, string> canonical = LoadedCategoryNamesForSlot(slot)
            .GroupBy(category => category, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);

        List<string> result = new List<string>();
        foreach (string category in categories ?? Enumerable.Empty<string>())
        {
            if (!CategoryAllowedForSlot(category, slot))
            {
                continue;
            }

            if (canonical.TryGetValue(category.Trim(), out string canonicalCategory) && !result.Contains(canonicalCategory))
            {
                result.Add(canonicalCategory);
            }
        }

        return result;
    }

    public static List<string> DefaultForSlot(BackstorySlot slot)
    {
        List<string> result = NormalizeForSlot(new[] { "Outlander", "Offworld" }, slot);
        if (result.Count > 0)
        {
            return result;
        }

        return LoadedCategoryNamesForSlot(slot).Take(1).ToList();
    }

    public static IEnumerable<string> LoadedCategoryNamesForSlot(BackstorySlot slot)
    {
        EnsureCache();
        return slot == BackstorySlot.Childhood
            ? cachedChildhoodCategories
            : cachedAdulthoodCategories;
    }

    public static IEnumerable<BackstoryDef> LoadedBackstoriesForSlot(BackstorySlot slot)
    {
        EnsureCache();
        return slot == BackstorySlot.Childhood
            ? cachedChildhoodBackstories
            : cachedAdulthoodBackstories;
    }

    public static bool CategoryListHasViolenceCapableBackstory(IEnumerable<string> categories, BackstorySlot slot)
    {
        foreach (string category in categories ?? Enumerable.Empty<string>())
        {
            if (CategoryHasViolenceCapableBackstory(category, slot))
            {
                return true;
            }
        }

        return false;
    }

    public static bool CategoryHasViolenceCapableBackstory(string category, BackstorySlot slot)
    {
        if (!CategoryAllowedForSlot(category, slot))
        {
            return false;
        }

        EnsureCache();
        return (slot == BackstorySlot.Childhood
                ? cachedViolenceCapableChildhoodCategories
                : cachedViolenceCapableAdulthoodCategories)
            .Contains(category);
    }

    private static void EnsureCache()
    {
        List<BackstoryDef> source = DefDatabase<BackstoryDef>.AllDefsListForReading;
        BackstoryDef firstSource = source.Count > 0 ? source[0] : null;
        BackstoryDef lastSource = source.Count > 0 ? source[source.Count - 1] : null;
        if (ReferenceEquals(cachedSource, source)
            && cachedSourceCount == source.Count
            && ReferenceEquals(cachedFirstSource, firstSource)
            && ReferenceEquals(cachedLastSource, lastSource))
        {
            return;
        }

        cachedSource = source;
        cachedSourceCount = source.Count;
        cachedFirstSource = firstSource;
        cachedLastSource = lastSource;
        cachedChildhoodBackstories.Clear();
        cachedAdulthoodBackstories.Clear();
        cachedChildhoodCategories.Clear();
        cachedAdulthoodCategories.Clear();
        cachedViolenceCapableChildhoodCategories.Clear();
        cachedViolenceCapableAdulthoodCategories.Clear();

        HashSet<string> childhoodCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> adulthoodCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (BackstoryDef backstory in source)
        {
            if (backstory?.shuffleable != true || backstory.spawnCategories == null)
            {
                continue;
            }

            List<BackstoryDef> backstories = backstory.slot == BackstorySlot.Childhood
                ? cachedChildhoodBackstories
                : cachedAdulthoodBackstories;
            List<string> categories = backstory.slot == BackstorySlot.Childhood
                ? cachedChildhoodCategories
                : cachedAdulthoodCategories;
            HashSet<string> seenCategories = backstory.slot == BackstorySlot.Childhood
                ? childhoodCategories
                : adulthoodCategories;
            HashSet<string> violenceCapableCategories = backstory.slot == BackstorySlot.Childhood
                ? cachedViolenceCapableChildhoodCategories
                : cachedViolenceCapableAdulthoodCategories;

            backstories.Add(backstory);
            foreach (string category in backstory.spawnCategories)
            {
                if (!CategoryAllowedForSlot(category, backstory.slot))
                {
                    continue;
                }

                string normalized = category.Trim();
                if (seenCategories.Add(normalized))
                {
                    categories.Add(normalized);
                }
                if ((backstory.workDisables & WorkTags.Violent) == 0)
                {
                    violenceCapableCategories.Add(normalized);
                }
            }
        }
    }

    private static bool CategoryAllowedForSlot(string category, BackstorySlot slot)
    {
        if (string.IsNullOrWhiteSpace(category)
            || string.Equals(category, "AdultColonist", StringComparison.OrdinalIgnoreCase)
            || string.Equals(category, "AdultTribal", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return slot == BackstorySlot.Childhood
            || !IsChildOnlyCategory(category);
    }

    private static bool IsChildOnlyCategory(string category)
    {
        return string.Equals(category, "Newborn", StringComparison.OrdinalIgnoreCase)
            || string.Equals(category, "Child", StringComparison.OrdinalIgnoreCase)
            || string.Equals(category, "ChildTribal", StringComparison.OrdinalIgnoreCase)
            || string.Equals(category, "VatGrown", StringComparison.OrdinalIgnoreCase);
    }
}
