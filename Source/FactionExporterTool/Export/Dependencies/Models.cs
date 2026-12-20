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
    private sealed class DependencyManifestData
    {
        public Dictionary<string, ExportDependencyData> Exports { get; }
            = new Dictionary<string, ExportDependencyData>(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> LegacyOwners { get; }
            = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public List<DependencyInfo> LegacyDependencies { get; }
            = new List<DependencyInfo>();
        public List<string> LegacyLoadAfter { get; }
            = new List<string>();

        public void RemoveLegacyOwner(string defName)
        {
            if (!string.IsNullOrWhiteSpace(defName))
            {
                LegacyOwners.Remove(defName);
            }

            ClearLegacyIfUnowned();
        }

        public void ClearLegacyIfUnowned()
        {
            if (LegacyOwners.Count != 0)
            {
                return;
            }

            LegacyDependencies.Clear();
            LegacyLoadAfter.Clear();
        }
    }

    private sealed class ExportDependencyData
    {
        public ExportDependencyData(
            string defName,
            IEnumerable<DependencyInfo> dependencies,
            IEnumerable<string> loadAfter)
        {
            DefName = defName;
            Dependencies = MergeDependencies(
                Enumerable.Empty<DependencyInfo>(),
                dependencies ?? Enumerable.Empty<DependencyInfo>());
            LoadAfter = (loadAfter ?? Enumerable.Empty<string>())
                .Where(IsOwnedLoadAfterPackageId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(packageId => packageId, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public string DefName { get; }
        public IReadOnlyList<DependencyInfo> Dependencies { get; }
        public IReadOnlyList<string> LoadAfter { get; }
    }

    private sealed class ExistingAboutData
    {
        public List<DependencyInfo> Dependencies { get; } = new List<DependencyInfo>();
        public List<string> LoadAfter { get; } = new List<string>();
    }

    private readonly struct DependencyInfo
    {
        public DependencyInfo(
            string packageId,
            string displayName,
            string steamWorkshopUrl = null,
            string downloadUrl = null,
            IEnumerable<string> alternativePackageIds = null,
            bool requiresDownloadLocationValidation = false)
        {
            PackageId = packageId;
            DisplayName = displayName;
            SteamWorkshopUrl = steamWorkshopUrl;
            DownloadUrl = downloadUrl;
            AlternativePackageIds = (alternativePackageIds ?? Enumerable.Empty<string>())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            RequiresDownloadLocationValidation = requiresDownloadLocationValidation;
        }

        public string PackageId { get; }
        public string DisplayName { get; }
        public string SteamWorkshopUrl { get; }
        public string DownloadUrl { get; }
        public IReadOnlyList<string> AlternativePackageIds { get; }
        public bool RequiresDownloadLocationValidation { get; }
    }
}
