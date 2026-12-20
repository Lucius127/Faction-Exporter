using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExportDraft
{
    public static FactionExportDraft FromTechPreset(FactionTechPreset preset)
    {
        preset ??= FactionTechPreset.All.First();
        FactionExportDraft draft = new FactionExportDraft
        {
            templateKey = string.Empty,
            techPresetKey = preset.Key,
            sourceDefName = string.Empty,
            sourcePackageId = string.Empty,
            outputDefName = "Custom_" + PresetDefNameStem(preset) + "Faction",
            label = "new faction",
            description = "A custom faction exported with Faction exporter tool.",
            categoryTag = "FactionExports",
            factionIconPath = "World/WorldObjects/Expanding/Town",
            techLevel = preset.TechLevel,
            hidden = false,
            humanlikeFaction = true,
            canMakeRandomly = true,
            relationMode = FactionRelationMode.Neutral,
            canSiege = false,
            canStageAttacks = false,
            requiredCountAtGameStart = 0,
            startingCountAtWorldCreation = 1,
            maxConfigurableAtWorldCreation = 9999,
            settlementGenerationWeight = 1f
        };

        draft.factionIconColors.Add(Color.white);
        SeedBackstoryCategories(draft.backstoryChildhoodCategoryNames, draft.backstoryAdulthoodCategoryNames, preset);
        SeedDefaultXenotype(draft);
        SeedPresetCulture(draft, preset);
        SeedPresetTraders(draft, preset);
        foreach (string pawnType in preset.StarterPawnTypes)
        {
            PawnTypeDefinition definition = FactionTechPreset.PawnTypesForPreset(preset.Key)
                .FirstOrDefault(type => string.Equals(type.Label, pawnType, System.StringComparison.OrdinalIgnoreCase));
            if (definition != null)
            {
                FactionPawnRoleDraft role = draft.AddPawnType(definition);
                role.commonality = StarterWeightFor(pawnType);
                role.SyncBuffer();
            }
        }

        draft.basicMemberKindDefName = draft.roles.FirstOrDefault()?.sourcePawnKindDefName ?? string.Empty;
        draft.EnsureGameplayDrafts();
        return draft;
    }

    private static string PresetDefNameStem(FactionTechPreset preset)
    {
        IEnumerable<string> parts = (preset?.Label ?? "Faction")
            .Split(new[] { ' ', '-', '_' }, System.StringSplitOptions.RemoveEmptyEntries)
            .Select(part => new string(part.Where(char.IsLetterOrDigit).ToArray()))
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .Select(part => char.ToUpperInvariant(part[0]) + (part.Length > 1 ? part.Substring(1) : string.Empty));

        string stem = string.Concat(parts);
        return string.IsNullOrWhiteSpace(stem) ? "Faction" : stem;
    }

    private static void SeedDefaultXenotype(FactionExportDraft draft)
    {
        if (DefDatabase<XenotypeDef>.GetNamedSilentFail("Baseliner") != null)
        {
            draft.xenotypeChances.Add(new XenotypeChanceDraft("Baseliner", 1f));
        }
    }

    private static void SeedPresetCulture(FactionExportDraft draft, FactionTechPreset preset)
    {
        string[] cultures = preset.Key switch
        {
            "Neolithic" => new[] { "Corunan", "Astropolitan" },
            "Medieval" => new[] { "Corunan", "Astropolitan" },
            "Ultra" => new[] { "Sophian", "Rustican", "Astropolitan" },
            _ => new[] { "Rustican", "Astropolitan" }
        };

        foreach (string culture in cultures)
        {
            if (TryAddLoadedDef<CultureDef>(draft.allowedCultureDefNames, culture))
            {
                break;
            }
        }
    }

    private static void SeedPresetTraders(FactionExportDraft draft, FactionTechPreset preset)
    {
        switch (preset.Key)
        {
            case "Neolithic":
            case "Medieval":
                TryAddLoadedDef<TraderKindDef>(draft.baseTraderKindDefNames, "Base_Neolithic_Standard");
                TryAddLoadedDef<TraderKindDef>(draft.caravanTraderKindDefNames, "Caravan_Neolithic_BulkGoods");
                TryAddLoadedDef<TraderKindDef>(draft.caravanTraderKindDefNames, "Caravan_Neolithic_WarMerchant");
                TryAddLoadedDef<TraderKindDef>(draft.visitorTraderKindDefNames, "Visitor_Neolithic_Standard");
                break;
            case "Ultra":
                TryAddLoadedDef<TraderKindDef>(draft.baseTraderKindDefNames, "Base_Empire_Standard");
                TryAddLoadedDef<TraderKindDef>(draft.caravanTraderKindDefNames, "Caravan_Empire");
                TryAddLoadedDef<TraderKindDef>(draft.orbitalTraderKindDefNames, "Orbital_Empire");
                TryAddLoadedDef<TraderKindDef>(draft.baseTraderKindDefNames, "Base_Outlander_Standard");
                TryAddLoadedDef<TraderKindDef>(draft.orbitalTraderKindDefNames, "Orbital_Exotic");
                break;
            default:
                TryAddLoadedDef<TraderKindDef>(draft.baseTraderKindDefNames, "Base_Outlander_Standard");
                TryAddLoadedDef<TraderKindDef>(draft.caravanTraderKindDefNames, "Caravan_Outlander_BulkGoods");
                TryAddLoadedDef<TraderKindDef>(draft.caravanTraderKindDefNames, "Caravan_Outlander_CombatSupplier");
                TryAddLoadedDef<TraderKindDef>(draft.caravanTraderKindDefNames, "Caravan_Outlander_Exotic");
                TryAddLoadedDef<TraderKindDef>(draft.visitorTraderKindDefNames, "Visitor_Outlander_Standard");
                TryAddLoadedDef<TraderKindDef>(draft.orbitalTraderKindDefNames, "Orbital_BulkGoods");
                TryAddLoadedDef<TraderKindDef>(draft.orbitalTraderKindDefNames, "Orbital_CombatSupplier");
                TryAddLoadedDef<TraderKindDef>(draft.orbitalTraderKindDefNames, "Orbital_Exotic");
                break;
        }
    }

    private static void SeedBackstoryCategories(List<string> childhoodTarget, List<string> adulthoodTarget, FactionDef source)
    {
        if ((childhoodTarget != null && childhoodTarget.Count > 0) || (adulthoodTarget != null && adulthoodTarget.Count > 0))
        {
            return;
        }

        if (source?.backstoryFilters != null)
        {
            foreach (BackstoryCategoryFilter filter in source.backstoryFilters)
            {
                AddUniqueRange(childhoodTarget, filter.categoriesChildhood);
                AddUniqueRange(adulthoodTarget, filter.categoriesAdulthood);
                AddUniqueRange(childhoodTarget, filter.categories);
                AddUniqueRange(adulthoodTarget, filter.categories);
            }
        }
    }

    private static void SeedBackstoryCategories(List<string> childhoodTarget, List<string> adulthoodTarget, FactionTechPreset preset)
    {
        if ((childhoodTarget != null && childhoodTarget.Count > 0) || (adulthoodTarget != null && adulthoodTarget.Count > 0))
        {
            return;
        }

        List<string> fallback = new List<string>();
        switch (preset?.Key)
        {
            case "Neolithic":
            case "Medieval":
                AddUnique(fallback, "Tribal");
                break;
            case "Ultra":
                AddUnique(fallback, "ImperialCommon");
                break;
            default:
                AddUnique(fallback, "Outlander");
                AddUnique(fallback, "Offworld");
                break;
        }

        AddUniqueRange(childhoodTarget, fallback);
        AddUniqueRange(adulthoodTarget, fallback);
    }

    private static void AddUniqueRange(List<string> target, IEnumerable<string> values)
    {
        if (target == null || values == null)
        {
            return;
        }

        foreach (string value in values)
        {
            AddUnique(target, value);
        }
    }

    private static void AddUnique(List<string> target, string value)
    {
        if (!string.IsNullOrWhiteSpace(value)
            && !target.Any(existing => string.Equals(existing, value, System.StringComparison.OrdinalIgnoreCase)))
        {
            target.Add(value);
        }
    }

    private static bool TryAddLoadedDef<T>(List<string> target, string defName) where T : Def
    {
        if (string.IsNullOrWhiteSpace(defName)
            || target.Any(existing => string.Equals(existing, defName, System.StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (DefDatabase<T>.GetNamedSilentFail(defName) == null)
        {
            return false;
        }

        target.Add(defName);
        return true;
    }

    private static float StarterWeightFor(string pawnType)
    {
        return pawnType switch
        {
            "Civilian" => 20f,
            "Worker" => 15f,
            "Leader" => 2f,
            "Elite" => 3f,
            _ => 10f
        };
    }

}
