using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExportDraft
{
    public static FactionExportDraft CreateBlank()
    {
        return new FactionExportDraft
        {
            templateKey = BlankTemplateKey,
            techPresetKey = string.Empty,
            sourceDefName = string.Empty,
            sourcePackageId = string.Empty,
            outputDefName = string.Empty,
            label = string.Empty,
            description = string.Empty,
            categoryTag = string.Empty,
            factionIconPath = string.Empty,
            techLevel = TechLevel.Undefined,
            hidden = false,
            humanlikeFaction = false,
            canMakeRandomly = false,
            relationMode = FactionRelationMode.Unspecified,
            canSiege = false,
            canStageAttacks = false,
            requiredCountAtGameStart = 0,
            startingCountAtWorldCreation = 0,
            maxConfigurableAtWorldCreation = 0,
            settlementGenerationWeight = 0f,
            basicMemberKindDefName = string.Empty,
            pawnRolesInitialized = true
        };
    }

    public static FactionExportDraft FromVanillaTemplate(string templateKey)
    {
        if (string.Equals(templateKey, BlankTemplateKey, System.StringComparison.OrdinalIgnoreCase))
        {
            return CreateBlank();
        }

        string normalizedKey = NormalizeVanillaTemplateKey(templateKey);
        string expectedDefName = VanillaTemplateSourceDefNames[normalizedKey];
        XElement source = OfficialVanillaDefXml.GetFactionDef(expectedDefName);
        string resolvedDefName = XmlDefName(source, "defName");
        if (!string.Equals(resolvedDefName, expectedDefName, System.StringComparison.Ordinal))
        {
            throw new System.InvalidOperationException("The game faction template loaded as " + resolvedDefName + " instead of " + expectedDefName + ".");
        }

        return FromOfficialVanillaTemplate(source, normalizedKey);
    }

    public static string SourceDefNameForVanillaTemplate(string templateKey)
    {
        if (string.Equals(templateKey, BlankTemplateKey, System.StringComparison.OrdinalIgnoreCase))
        {
            return string.Empty;
        }

        return VanillaTemplateSourceDefNames[NormalizeVanillaTemplateKey(templateKey)];
    }

    public void NormalizeXenotypeChances()
    {
        if (xenotypeChances.Count == 0)
        {
            return;
        }

        foreach (XenotypeChanceDraft chance in xenotypeChances)
        {
            if (float.IsNaN(chance.chance) || float.IsInfinity(chance.chance) || chance.chance < 0f)
            {
                chance.chance = 0f;
            }
        }

        double total = xenotypeChances.Sum(entry => (double)entry.chance);
        if (total <= 0)
        {
            foreach (XenotypeChanceDraft chance in xenotypeChances)
            {
                chance.chance = 0f;
            }

            XenotypeChanceDraft fallback = xenotypeChances.FirstOrDefault(chance => chance.xenotypeDefName == "Baseliner")
                ?? xenotypeChances.First();
            fallback.chance = 1f;
        }
        else
        {
            // Allocate the remaining percentage points in stable draft order for equal remainders.
            double[] shares = xenotypeChances.Select(entry => 100d * entry.chance / total).ToArray();
            int[] percents = shares.Select(share => (int)System.Math.Floor(share)).ToArray();
            foreach (int index in Enumerable.Range(0, shares.Length)
                .OrderByDescending(i => shares[i] - percents[i]).Take(100 - percents.Sum()))
                percents[index]++;
            for (int i = 0; i < percents.Length; i++)
                xenotypeChances[i].chance = percents[i] / 100f;
        }

        foreach (XenotypeChanceDraft chance in xenotypeChances)
        {
            chance.SyncBuffer();
        }
    }

#pragma warning disable 0618
    public static FactionExportDraft FromTemplate(FactionDef source)
    {
        return FromTemplate(source, TemplateKeyForSourceDefName(source?.defName));
    }

    private static FactionExportDraft FromTemplate(FactionDef source, string templateKey)
    {
        FactionExportDraft draft = new FactionExportDraft
        {
            templateKey = templateKey ?? string.Empty,
            techPresetKey = TechPresetKeyForLevel(source?.techLevel ?? TechLevel.Industrial),
            sourceDefName = source?.defName ?? string.Empty,
            sourcePackageId = source?.modContentPack?.PackageId ?? string.Empty,
            outputDefName = "Custom_" + (source?.defName ?? "Faction"),
            label = string.IsNullOrWhiteSpace(source?.label) ? "new faction" : source.label,
            description = source?.description ?? string.Empty,
            categoryTag = source?.categoryTag ?? string.Empty,
            factionIconPath = source?.factionIconPath ?? string.Empty,
            techLevel = source?.techLevel ?? TechLevel.Undefined,
            hidden = source?.hidden ?? false,
            humanlikeFaction = source?.humanlikeFaction ?? true,
            canMakeRandomly = source?.canMakeRandomly ?? false,
            relationMode = RelationModeFor(source),
            canSiege = source?.canSiege ?? false,
            canStageAttacks = source?.canStageAttacks ?? false,
            requiredCountAtGameStart = source?.requiredCountAtGameStart ?? 0,
            startingCountAtWorldCreation = source?.startingCountAtWorldCreation ?? 1,
            maxConfigurableAtWorldCreation = source?.maxConfigurableAtWorldCreation ?? -1,
            settlementGenerationWeight = source?.settlementGenerationWeight ?? 0f,
            basicMemberKindDefName = source?.basicMemberKind?.defName ?? string.Empty
        };

        CopyColors(source?.colorSpectrum, draft.factionIconColors);
        SeedBackstoryCategories(draft.backstoryChildhoodCategoryNames, draft.backstoryAdulthoodCategoryNames, source);
        draft.xenotypeChances.AddRange(PlayerFacingXenotypeChances(source));

        if (source?.pawnGroupMakers != null)
        {
            draft.pawnGroups.AddRange(source.pawnGroupMakers.Select(PawnGroupMakerDraft.FromSource));
        }

        CopyDefNames(source?.caravanTraderKinds, draft.caravanTraderKindDefNames);
        CopyDefNames(source?.visitorTraderKinds, draft.visitorTraderKindDefNames);
        CopyDefNames(source?.baseTraderKinds, draft.baseTraderKindDefNames);
        CopyDefNames(source?.orbitalTraderKinds, draft.orbitalTraderKindDefNames);
        CopyDefNames(source?.allowedCultures, draft.allowedCultureDefNames);
        CopyDefNames(source?.requiredMemes, draft.requiredMemeDefNames);
        CopyDefNames(source?.allowedMemes, draft.allowedMemeDefNames);
        CopyDefNames(source?.disallowedMemes, draft.disallowedMemeDefNames);
        CopyDefNames(source?.styles, draft.styleCategoryDefNames);
        CopyDefNames(source?.disallowedPrecepts, draft.disallowedPreceptDefNames);
        CopyDefNames(source?.disallowedRaidStrategies, draft.disallowedRaidStrategyDefNames);
        draft.EnsureGameplayDrafts();
        draft.SeedOfficialVanillaFixedLeaderRoles();
        draft.EnsureGameplayDrafts();
        return draft;
    }

    private static FactionExportDraft FromOfficialVanillaTemplate(XElement source, string templateKey)
    {
        string sourceDefName = XmlDefName(source, "defName");
        TechLevel sourceTechLevel = XmlValue(source, "techLevel", TechLevel.Undefined);
        FactionExportDraft draft = new FactionExportDraft
        {
            templateKey = templateKey,
            techPresetKey = TechPresetKeyForLevel(sourceTechLevel),
            sourceDefName = sourceDefName,
            sourcePackageId = VanillaTemplateSourcePackageIds[templateKey],
            outputDefName = "Custom_" + sourceDefName,
            label = XmlString(source, "label", "new faction"),
            description = XmlString(source, "description", string.Empty),
            categoryTag = XmlString(source, "categoryTag", string.Empty),
            factionIconPath = XmlString(source, "factionIconPath", string.Empty),
            techLevel = sourceTechLevel,
            hidden = XmlValue(source, "hidden", false),
            humanlikeFaction = XmlValue(source, "humanlikeFaction", true),
            canMakeRandomly = XmlValue(source, "canMakeRandomly", false),
            relationMode = RelationModeFor(source),
            canSiege = XmlValue(source, "canSiege", false),
            canStageAttacks = XmlValue(source, "canStageAttacks", false),
            requiredCountAtGameStart = XmlValue(source, "requiredCountAtGameStart", 0),
            startingCountAtWorldCreation = XmlValue(source, "startingCountAtWorldCreation", 1),
            maxConfigurableAtWorldCreation = XmlValue(source, "maxConfigurableAtWorldCreation", -1),
            settlementGenerationWeight = XmlValue(source, "settlementGenerationWeight", 0f),
            basicMemberKindDefName = XmlDefName(source, "basicMemberKind")
        };

        CopyXmlColors(source, "colorSpectrum", draft.factionIconColors);
        CopyXmlBackstoryCategories(
            source.Element("backstoryFilters"),
            draft.backstoryChildhoodCategoryNames,
            draft.backstoryAdulthoodCategoryNames);
        CopyXmlList(source, "backstoryCategories", draft.backstoryChildhoodCategoryNames);
        CopyXmlList(source, "backstoryCategories", draft.backstoryAdulthoodCategoryNames);
        draft.xenotypeChances.AddRange(PlayerFacingXenotypeChances(source));
        CopyXmlPawnGroups(source, draft.pawnGroups);
        CopyXmlList(source, "caravanTraderKinds", draft.caravanTraderKindDefNames);
        CopyXmlList(source, "visitorTraderKinds", draft.visitorTraderKindDefNames);
        CopyXmlList(source, "baseTraderKinds", draft.baseTraderKindDefNames);
        CopyXmlList(source, "orbitalTraderKinds", draft.orbitalTraderKindDefNames);
        CopyXmlList(source, "allowedCultures", draft.allowedCultureDefNames);
        CopyXmlList(source, "requiredMemes", draft.requiredMemeDefNames);
        CopyXmlList(source, "allowedMemes", draft.allowedMemeDefNames);
        CopyXmlList(source, "disallowedMemes", draft.disallowedMemeDefNames);
        CopyXmlList(source, "styles", draft.styleCategoryDefNames);
        CopyXmlList(source, "disallowedPrecepts", draft.disallowedPreceptDefNames);
        CopyXmlList(source, "disallowedRaidStrategies", draft.disallowedRaidStrategyDefNames);
        draft.SeedOfficialVanillaPawnRoles(source);
        draft.pawnRolesInitialized = true;
        draft.EnsureGameplayDrafts();
        return draft;
    }

    private static string NormalizeVanillaTemplateKey(string templateKey)
    {
        string normalized = VanillaTemplateSourceDefNames.Keys
            .FirstOrDefault(key => string.Equals(key, templateKey, System.StringComparison.OrdinalIgnoreCase));
        if (normalized == null)
        {
            throw new System.ArgumentException("Unknown vanilla faction template: " + (templateKey ?? string.Empty) + ".", nameof(templateKey));
        }

        return normalized;
    }

    internal static string TemplateKeyForSourceDefName(string sourceDefName)
    {
        return VanillaTemplateSourceDefNames
            .FirstOrDefault(pair => string.Equals(pair.Value, sourceDefName, System.StringComparison.OrdinalIgnoreCase))
            .Key ?? string.Empty;
    }

    private static string TechPresetKeyForLevel(TechLevel techLevel)
    {
        return techLevel switch
        {
            TechLevel.Animal or TechLevel.Neolithic => "Neolithic",
            TechLevel.Medieval => "Medieval",
            TechLevel.Spacer => "Spacer",
            TechLevel.Ultra or TechLevel.Archotech => "Ultra",
            _ => "Industrial"
        };
    }

    private static FactionRelationMode RelationModeFor(FactionDef source)
    {
        if (source?.permanentEnemy == true)
        {
            return FactionRelationMode.PermanentEnemy;
        }
        if (source?.naturalEnemy == true)
        {
            return FactionRelationMode.Hostile;
        }
        return source == null ? FactionRelationMode.Unspecified : FactionRelationMode.Neutral;
    }

    private static FactionRelationMode RelationModeFor(XElement source)
    {
        if (XmlValue(source, "permanentEnemy", false))
        {
            return FactionRelationMode.PermanentEnemy;
        }
        if (XmlValue(source, "naturalEnemy", false))
        {
            return FactionRelationMode.Hostile;
        }
        return FactionRelationMode.Neutral;
    }

}
