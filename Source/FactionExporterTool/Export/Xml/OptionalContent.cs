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
    private static void AddProviderAwareStringListIfAny(
        XElement parent,
        string elementName,
        IEnumerable<string> values,
        Func<string, IEnumerable<ModContentPack>> providerPacks,
        bool inherit = true,
        bool includeEmpty = false)
    {
        List<string> source = (values ?? Enumerable.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (source.Count == 0 && !includeEmpty)
        {
            return;
        }

        XElement list = new XElement(
            elementName,
            source.Select(value => BuildProviderAwareStringItem(value, providerPacks(value))));
        if (!inherit)
        {
            list.Add(new XAttribute("Inherit", "False"));
        }
        parent.Add(list);
    }

    private static XElement BuildProviderAwareStringItem(
        string value,
        IEnumerable<ModContentPack> providerPacks)
    {
        XElement item = new XElement("li", value);
        List<string> packageIds = ProviderPackageIds(providerPacks);
        if (packageIds.Contains(CoreModPackageId, StringComparer.OrdinalIgnoreCase))
        {
            return item;
        }

        List<string> optionalPackageIds = packageIds
            .Where(packageId => !IsIgnoredOptionalProviderPackage(packageId))
            .OrderBy(packageId => packageId, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (optionalPackageIds.Count == 1)
        {
            item.Add(new XAttribute("MayRequire", optionalPackageIds[0]));
        }
        else if (optionalPackageIds.Count > 1)
        {
            item.Add(new XAttribute("MayRequireAnyOf", string.Join(",", optionalPackageIds)));
        }
        return item;
    }

    private static List<string> ProviderPackageIds(IEnumerable<ModContentPack> providerPacks)
    {
        return (providerPacks ?? Enumerable.Empty<ModContentPack>())
            .Select(CanonicalPackageId)
            .Where(packageId => !string.IsNullOrWhiteSpace(packageId))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string CanonicalPackageId(ModContentPack pack)
    {
        string packageId = pack?.ModMetaData?.PackageIdNonUnique;
        if (string.IsNullOrWhiteSpace(packageId))
        {
            packageId = pack?.PackageId;
        }
        packageId = packageId?.Trim().ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(packageId)
            && packageId.EndsWith(ModMetaData.SteamModPostfix, StringComparison.OrdinalIgnoreCase))
        {
            packageId = packageId.Substring(0, packageId.Length - ModMetaData.SteamModPostfix.Length);
        }
        return packageId;
    }

    private static bool IsIgnoredOptionalProviderPackage(string packageId)
    {
        return string.IsNullOrWhiteSpace(packageId)
            || string.Equals(packageId, CoreModPackageId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(packageId, ToolModPackageId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(packageId, ExportModPackageId, StringComparison.OrdinalIgnoreCase);
    }

    private static IEnumerable<ModContentPack> BackstoryCategoryProviderPacks(
        string category,
        BackstorySlot slot)
    {
        if (string.IsNullOrWhiteSpace(category))
        {
            return Enumerable.Empty<ModContentPack>();
        }
        return DefDatabase<BackstoryDef>.AllDefsListForReading
            .Where(def => def != null
                && def.shuffleable
                && def.slot == slot
                && def.spawnCategories != null
                && def.spawnCategories.Contains(category))
            .Select(def => def.modContentPack);
    }

    private static IEnumerable<ModContentPack> WeaponTagProviderPacks(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
        {
            return Enumerable.Empty<ModContentPack>();
        }
        return DefDatabase<ThingDef>.AllDefsListForReading
            .Where(def => def != null
                && def.equipmentType == EquipmentType.Primary
                && def.IsWeapon
                && def.weaponTags != null
                && def.weaponTags.Contains(tag))
            .Select(def => def.modContentPack);
    }

    private static IEnumerable<ModContentPack> ApparelTagProviderPacks(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
        {
            return Enumerable.Empty<ModContentPack>();
        }
        return DefDatabase<ThingDef>.AllDefsListForReading
            .Where(def => def?.IsApparel == true
                && def.apparel?.tags != null
                && def.apparel.tags.Contains(tag))
            .Select(def => def.modContentPack);
    }

    private static IEnumerable<ModContentPack> TechHediffTagProviderPacks(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
        {
            return Enumerable.Empty<ModContentPack>();
        }
        return DefDatabase<ThingDef>.AllDefsListForReading
            .Where(def => def != null
                && def.isTechHediff
                && def.techHediffsTags != null
                && def.techHediffsTags.Contains(tag))
            .Select(def => def.modContentPack);
    }

    private static void AddOptionalDefListIfAny<T>(XElement parent, string elementName, IEnumerable<string> values) where T : Def
    {
        List<string> source = (values ?? Enumerable.Empty<string>())
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (source.Count == 0)
        {
            return;
        }

        XElement list = new XElement(elementName);
        foreach (string value in source)
        {
            XElement item = new XElement("li", value);
            T def = DefDatabase<T>.GetNamedSilentFail(value);
            string packageId = CanonicalPackageId(def?.modContentPack);
            if (!IsIgnoredOptionalProviderPackage(packageId))
            {
                item.Add(new XAttribute("MayRequire", packageId));
            }
            list.Add(item);
        }
        parent.Add(list);
    }
}
