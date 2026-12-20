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
    private static List<DependencyInfo> GatherDependencies(
        FactionExportDraft draft,
        IReadOnlyList<PawnKindExportInfo> pawnKindsToExport,
        XDocument factionDefDocument,
        XDocument pawnKindDefsDocument)
    {
        Dictionary<string, DependencyInfo> dependencies = new Dictionary<string, DependencyInfo>();

        void AddPack(ModContentPack pack)
        {
            DependencyInfo dependency = DependencyInfoForPack(pack);
            if (string.IsNullOrWhiteSpace(dependency.PackageId))
            {
                return;
            }

            string packageId = dependency.PackageId;
            if (IsIgnoredOptionalProviderPackage(packageId))
            {
                return;
            }

            if (!dependencies.ContainsKey(packageId))
            {
                dependencies.Add(packageId, dependency);
            }
        }

        AddFactionIconDependency(draft, FactionDefElementValue(factionDefDocument, "factionIconPath"), AddPack);
        if (RequiresOrbit(factionDefDocument.Root.Element("FactionDef")))
            dependencies["ludeon.rimworld.odyssey"] = new DependencyInfo("ludeon.rimworld.odyssey", "RimWorld - Odyssey");
        AddSettlementTextureDependency(draft, FactionDefElementValue(factionDefDocument, "settlementTexturePath"), AddPack);
        AddDefPack<RulePackDef>(FactionDefElementValue(factionDefDocument, "factionNameMaker"), AddPack);
        AddDefPack<RulePackDef>(FactionDefElementValue(factionDefDocument, "settlementNameMaker"), AddPack);
        AddDefPacks<PawnKindDef>(pawnKindsToExport.Select(info => info.SourceDefName), AddPack);
        AddDefPacks<ThingDef>(draft.customTraderStocks.SelectMany(stock => stock.items).Select(item => item.thingDefName), AddPack);
        AddDefPacks<ThingDef>(pawnKindsToExport.Where(info => info.ExactWeapon)
            .SelectMany(info => info.WeaponDefNames.Concat(new[] { info.Weapon.stuffDefName })), AddPack);
        AddDefPacks<ThingDef>(pawnKindsToExport.Where(info => info.ExactApparel).SelectMany(info => info.Apparel)
            .SelectMany(gear => new[] { gear.thingDefName, gear.stuffDefName }), AddPack);
        AddDefPacks<PawnGroupKindDef>(PawnGroupKindReferencesInFactionDocument(factionDefDocument), AddPack);
        AddDefPacks<SkillDef>(pawnKindsToExport.SelectMany(info => info.SkillRanges).Select(skill => skill.skillDefName), AddPack);
        AddDefPacks<TraitDef>(pawnKindsToExport.SelectMany(info => info.ForcedTraits).Select(trait => trait.traitDefName), AddPack);
        AddDefPacks<TraitDef>(pawnKindsToExport.SelectMany(info => info.DisallowedTraits).Select(trait => trait.traitDefName), AddPack);
        AddDefPacks<ThingDef>(
            pawnKindsToExport
                .Where(info => info.HealthProfile == PawnRoleHealthProfile.Custom)
                .SelectMany(info => info.AugmentRequiredThingDefNames),
            AddPack);
        AddDefPacks<AbilityCategoryDef>(
            pawnKindsToExport
                .Where(info => PsycastLevel(info) > 0)
                .SelectMany(info => info.PsycastPathCategoryDefNames),
            AddPack);
        AddDefPacks<AbilityDef>(DefValuesInPawnKindDocument(pawnKindDefsDocument, "abilities"), AddPack);
        AddDefPacks<ThingDef>(DefValuesInPawnKindDocument(pawnKindDefsDocument, "techHediffsRequired"), AddPack);
        AddDefPacks<RoyalTitleDef>(ElementValuesInPawnKindDocument(pawnKindDefsDocument, "titleRequired", "minTitleRequired"), AddPack);
        return dependencies.Values.OrderBy(dependency => dependency.PackageId).ToList();
    }

    private static DependencyInfo DependencyInfoForPack(ModContentPack pack)
    {
        string packageId = CanonicalPackageId(pack);
        if (string.IsNullOrWhiteSpace(packageId))
        {
            return default;
        }

        string steamWorkshopUrl = SteamWorkshopUrlFor(pack);
        string metadataUrl = pack.ModMetaData?.Url;
        if (string.IsNullOrWhiteSpace(steamWorkshopUrl)
            && IsReliableSteamWorkshopUrl(metadataUrl)
            && Uri.TryCreate(metadataUrl, UriKind.Absolute, out Uri metadataUri)
            && string.Equals(metadataUri.Scheme, "steam", StringComparison.OrdinalIgnoreCase))
        {
            steamWorkshopUrl = metadataUrl;
        }

        string downloadUrl = string.IsNullOrWhiteSpace(steamWorkshopUrl)
            ? metadataUrl
            : null;
        return new DependencyInfo(
            packageId,
            pack.Name,
            steamWorkshopUrl,
            downloadUrl,
            requiresDownloadLocationValidation: !packageId.StartsWith(
                "ludeon.",
                StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(steamWorkshopUrl));
    }

    private static List<DependencyInfo> LocalOnlyLoadAfterDependencies(
        IEnumerable<string> packageIds)
    {
        Dictionary<string, ModContentPack> runningMods = LoadedModManager.RunningModsListForReading
            .Where(pack => !string.IsNullOrWhiteSpace(CanonicalPackageId(pack)))
            .GroupBy(CanonicalPackageId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        List<DependencyInfo> result = new List<DependencyInfo>();
        foreach (string packageId in (packageIds ?? Enumerable.Empty<string>())
                     .Where(IsOwnedLoadAfterPackageId)
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            string canonicalPackageId = packageId.Trim().ToLowerInvariant();
            if (!runningMods.TryGetValue(canonicalPackageId, out ModContentPack pack))
            {
                continue;
            }

            DependencyInfo dependency = DependencyInfoForPack(pack);
            if (IsLocalOnlyDependency(dependency))
            {
                result.Add(dependency);
            }
        }

        return result;
    }

    private static string FactionDefElementValue(XDocument document, string elementName)
    {
        return document?.Root?.Element("FactionDef")?.Element(elementName)?.Value?.Trim();
    }

    private static IEnumerable<string> MayRequirePackageIds(params XDocument[] documents)
    {
        return (documents ?? Array.Empty<XDocument>())
            .Where(document => document?.Root != null)
            .SelectMany(document => document.Root.DescendantsAndSelf())
            .SelectMany(element => new[]
            {
                element.Attribute("MayRequire")?.Value,
                element.Attribute("MayRequireAnyOf")?.Value
            })
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .SelectMany(value => value.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            .Select(value => value.Trim())
            .Where(value => !string.IsNullOrWhiteSpace(value));
    }

    private static IEnumerable<string> PawnGroupKindReferencesInFactionDocument(XDocument document)
    {
        return (document?.Root?.Element("FactionDef")?.Element("pawnGroupMakers")?.Elements("li")
                ?? Enumerable.Empty<XElement>())
            .Select(group => group.Element("kindDef")?.Value?.Trim())
            .Where(value => !string.IsNullOrWhiteSpace(value));
    }

    private static IEnumerable<string> DefValuesInPawnKindDocument(XDocument document, string listName)
    {
        return (document?.Root?.Elements("PawnKindDef") ?? Enumerable.Empty<XElement>())
            .SelectMany(def => def.Element(listName)?.Elements("li") ?? Enumerable.Empty<XElement>())
            .Select(element => element.Value?.Trim())
            .Where(value => !string.IsNullOrWhiteSpace(value));
    }

    private static IEnumerable<string> ElementValuesInPawnKindDocument(XDocument document, params string[] elementNames)
    {
        HashSet<string> names = new HashSet<string>(elementNames ?? Array.Empty<string>(), StringComparer.Ordinal);
        return (document?.Root?.Elements("PawnKindDef") ?? Enumerable.Empty<XElement>())
            .SelectMany(def => def.Elements().Where(element => names.Contains(element.Name.LocalName)))
            .Select(element => element.Value?.Trim())
            .Where(value => !string.IsNullOrWhiteSpace(value));
    }

}
