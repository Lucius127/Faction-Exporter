using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExportDraft
{
    private IEnumerable<string> BackstoryCategoriesForRole(FactionPawnRoleDraft role, BackstorySlot slot)
    {
        string source = role?.sourcePawnKindDefName ?? string.Empty;
        if (ContainsAny(source, "Empire_Royal", "Praetor", "Bestower", "Noble"))
        {
            yield return "ImperialRoyal";
            yield break;
        }
        if (ContainsAny(source, "Empire_Fighter", "Janissary", "Trooper", "Cataphract"))
        {
            yield return "ImperialCommon";
            if (slot == BackstorySlot.Adulthood)
            {
                yield return "ImperialFighter";
            }
            yield break;
        }
        if (ContainsAny(source, "Tribal_Hunter") && slot == BackstorySlot.Adulthood)
        {
            yield return "TribalHunter";
            yield break;
        }
        if (ContainsAny(source, "Tribal_Miner") && slot == BackstorySlot.Adulthood)
        {
            yield return "TribalMiner";
            yield break;
        }
        if (ContainsAny(source, "Tribal_Farmer") && slot == BackstorySlot.Adulthood)
        {
            yield return "TribalFarmer";
            yield break;
        }
        if (ContainsAny(source, "Tribal_Logger") && slot == BackstorySlot.Adulthood)
        {
            yield return "TribalLogger";
            yield break;
        }
        if (ContainsAny(source, "Tribal_"))
        {
            yield return "Tribal";
            yield break;
        }
        if (slot == BackstorySlot.Adulthood && ContainsAny(source, "Hunter"))
        {
            yield return "Hunter";
            yield break;
        }
        if (slot == BackstorySlot.Adulthood && ContainsAny(source, "Miner"))
        {
            yield return "Miner";
            yield break;
        }
        if (slot == BackstorySlot.Adulthood && ContainsAny(source, "Farmer"))
        {
            yield return "Farmer";
            yield break;
        }
        if (slot == BackstorySlot.Adulthood && ContainsAny(source, "Logger"))
        {
            yield return "Logger";
            yield break;
        }
        if (ContainsAny(source, "Pirate"))
        {
            yield return "Pirate";
            yield break;
        }
        List<string> factionCategories = slot == BackstorySlot.Childhood
            ? backstoryChildhoodCategoryNames
            : backstoryAdulthoodCategoryNames;
        if (factionCategories.Count > 0)
        {
            foreach (string category in factionCategories)
            {
                yield return category;
            }
            yield break;
        }

        yield return "Outlander";
    }

    private void EnsureFactionBackstoryCategories()
    {
        MigrateBackstoryCategories(backstoryCategoryNames, backstoryChildhoodCategoryNames, backstoryAdulthoodCategoryNames);
        NormalizeBackstoryCategoryList(backstoryChildhoodCategoryNames, BackstorySlot.Childhood);
        NormalizeBackstoryCategoryList(backstoryAdulthoodCategoryNames, BackstorySlot.Adulthood);
    }

    private void EnsureRoleBackstoryCategories(FactionPawnRoleDraft role)
    {
        if (role == null)
        {
            return;
        }

        MigrateBackstoryCategories(role.backstoryCategoryNames, role.backstoryChildhoodCategoryNames, role.backstoryAdulthoodCategoryNames);
        if (role.backstoryCategoryNames.Count > 0
            || role.backstoryChildhoodCategoryNames.Count > 0
            || role.backstoryAdulthoodCategoryNames.Count > 0)
        {
            role.backstoryCategoriesInitialized = true;
        }
        if (!role.backstoryCategoriesInitialized
            && role.backstoryChildhoodCategoryNames.Count == 0
            && role.backstoryAdulthoodCategoryNames.Count == 0
            && string.IsNullOrWhiteSpace(sourceDefName))
        {
            role.backstoryChildhoodCategoryNames.AddRange(BackstoryCategoriesForRole(role, BackstorySlot.Childhood));
            role.backstoryAdulthoodCategoryNames.AddRange(BackstoryCategoriesForRole(role, BackstorySlot.Adulthood));
            role.backstoryCategoriesInitialized = true;
        }
        NormalizeBackstoryCategoryList(role.backstoryChildhoodCategoryNames, BackstorySlot.Childhood);
        NormalizeBackstoryCategoryList(role.backstoryAdulthoodCategoryNames, BackstorySlot.Adulthood);
    }

    private static void MigrateBackstoryCategories(List<string> legacy, List<string> childhood, List<string> adulthood)
    {
        if ((childhood == null || childhood.Count == 0)
            && (adulthood == null || adulthood.Count == 0)
            && legacy != null
            && legacy.Count > 0)
        {
            AddUniqueRange(childhood, legacy);
            AddUniqueRange(adulthood, legacy);
        }
    }

    private static void NormalizeBackstoryCategoryList(List<string> categories, BackstorySlot slot)
    {
        if (categories == null)
        {
            return;
        }

        List<string> normalized = BackstoryCategoryUtility.NormalizeForSlot(categories, slot);
        categories.Clear();
        categories.AddRange(normalized);
    }

}
