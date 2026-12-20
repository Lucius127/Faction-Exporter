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
    private static List<DependencyInfo> ReadDependencyElements(
        XElement container,
        bool requireValidationState)
    {
        return (container?.Elements("li") ?? Enumerable.Empty<XElement>())
            .Select(item => ReadDependencyElement(item, requireValidationState))
            .Where(dependency => !string.IsNullOrWhiteSpace(dependency.PackageId))
            .ToList();
    }

    private static DependencyInfo ReadDependencyElement(
        XElement item,
        bool requireValidationState)
    {
        string packageId = item?.Element("packageId")?.Value?.Trim();
        if (string.IsNullOrWhiteSpace(packageId))
        {
            if (requireValidationState)
            {
                throw new InvalidOperationException(
                    "Export dependency file contains a mod without an ID.");
            }

            return default;
        }

        string displayName = item.Element("displayName")?.Value?.Trim();
        string steamWorkshopUrl = item.Element("steamWorkshopUrl")?.Value?.Trim();
        string downloadUrl = item.Element("downloadUrl")?.Value?.Trim();
        IEnumerable<string> alternativePackageIds = ReadTextList(item.Element("alternativePackageIds"));
        XElement validationElement = item.Element("requiresDownloadLocationValidation");
        if (requireValidationState && validationElement == null)
        {
            throw new InvalidOperationException(
                "Dependency record for '" + packageId
                + "' is missing its download-link setting.");
        }

        bool requiresDownloadLocationValidation;
        if (validationElement == null)
        {
            requiresDownloadLocationValidation = !packageId.StartsWith(
                "ludeon.",
                StringComparison.OrdinalIgnoreCase);
        }
        else if (!bool.TryParse(
                     validationElement.Value.Trim(),
                     out requiresDownloadLocationValidation))
        {
            throw new InvalidOperationException(
                "Dependency record for '" + packageId
                + "' has an invalid download-link setting.");
        }

        return new DependencyInfo(
            packageId.ToLowerInvariant(),
            string.IsNullOrWhiteSpace(displayName) ? packageId : displayName,
            steamWorkshopUrl,
            downloadUrl,
            alternativePackageIds,
            requiresDownloadLocationValidation);
    }

    private static List<string> ReadLoadAfterElements(XElement container)
    {
        return ReadTextList(container)
            .Where(IsOwnedLoadAfterPackageId)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static IEnumerable<string> ReadTextList(XElement container)
    {
        return (container?.Elements("li") ?? Enumerable.Empty<XElement>())
            .Select(element => element.Value?.Trim())
            .Where(value => !string.IsNullOrWhiteSpace(value));
    }

    private static bool IsOwnedLoadAfterPackageId(string packageId)
    {
        return !string.IsNullOrWhiteSpace(packageId)
            && !string.Equals(packageId, ExportModPackageId, StringComparison.OrdinalIgnoreCase);
    }

    private static List<DependencyInfo> MergeDependencies(IEnumerable<DependencyInfo> existing, IEnumerable<DependencyInfo> added)
    {
        Dictionary<string, DependencyInfo> merged = new Dictionary<string, DependencyInfo>();
        foreach (DependencyInfo dependency in existing.Concat(added))
        {
            if (string.IsNullOrWhiteSpace(dependency.PackageId))
            {
                continue;
            }

            string packageId = dependency.PackageId.ToLowerInvariant();
            if (packageId == ExportModPackageId)
            {
                continue;
            }

            if (merged.TryGetValue(packageId, out DependencyInfo existingDependency))
            {
                merged[packageId] = new DependencyInfo(
                    packageId,
                    string.IsNullOrWhiteSpace(existingDependency.DisplayName)
                        ? dependency.DisplayName
                        : existingDependency.DisplayName,
                    PreferredDownloadUrl(
                        existingDependency.SteamWorkshopUrl,
                        dependency.SteamWorkshopUrl,
                        true),
                    PreferredDownloadUrl(
                        existingDependency.DownloadUrl,
                        dependency.DownloadUrl,
                        false),
                    existingDependency.AlternativePackageIds.Concat(dependency.AlternativePackageIds),
                    existingDependency.RequiresDownloadLocationValidation
                        || dependency.RequiresDownloadLocationValidation);
            }
            else
            {
                merged.Add(packageId, new DependencyInfo(
                    packageId,
                    dependency.DisplayName,
                    dependency.SteamWorkshopUrl,
                    dependency.DownloadUrl,
                    dependency.AlternativePackageIds,
                    dependency.RequiresDownloadLocationValidation));
            }
        }

        return merged.Values.OrderBy(dependency => dependency.PackageId).ToList();
    }
}
