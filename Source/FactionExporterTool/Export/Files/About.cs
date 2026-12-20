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
    private static XDocument BuildIndividualAboutDocument(FactionExportDraft draft,
        IReadOnlyList<DependencyInfo> dependencies, IReadOnlyList<string> loadAfter)
    {
        XDocument document = BuildAboutDocument(dependencies, loadAfter);
        document.Root.Element("name").Value = draft.label;
        document.Root.Element("packageId").Value = IndividualPackageId(draft);
        return document;
    }

    private static XDocument BuildAboutDocument(
        IReadOnlyList<DependencyInfo> dependencies,
        IReadOnlyList<string> loadAfter)
    {
        XElement root = new XElement("ModMetaData",
            new XElement("name", ExportModName),
            new XElement("author", AuthorName),
            new XElement("packageId", ExportModPackageId),
            new XElement("supportedVersions",
                new XElement("li", VersionControl.CurrentVersion.ToString(2))),
            new XElement("description", DescriptionFor()));

        if (dependencies.Count > 0)
        {
            root.Add(new XElement("modDependencies",
                dependencies.Select(BuildAboutDependencyElement)));
        }

        List<string> preservedLoadAfter = (loadAfter ?? Array.Empty<string>())
            .Where(packageId => !string.IsNullOrWhiteSpace(packageId))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (preservedLoadAfter.Count > 0)
        {
            root.Add(new XElement("loadAfter",
                preservedLoadAfter.Select(packageId => new XElement("li", packageId))));
        }

        return new XDocument(new XDeclaration("1.0", "utf-8", null), root);
    }

    private static XElement BuildAboutDependencyElement(DependencyInfo dependency)
    {
        XElement item = BuildDependencyElement(dependency, includeValidationState: false);
        XElement downloadUrl = item.Element("downloadUrl");
        if (dependency.RequiresDownloadLocationValidation
            && downloadUrl != null
            && !IsReliableDownloadUrl(downloadUrl.Value))
        {
            downloadUrl.Remove();
        }

        XElement steamWorkshopUrl = item.Element("steamWorkshopUrl");
        if (dependency.RequiresDownloadLocationValidation
            && steamWorkshopUrl != null
            && !IsReliableSteamWorkshopUrl(steamWorkshopUrl.Value))
        {
            steamWorkshopUrl.Remove();
        }

        return item;
    }

    private static XElement BuildDependencyElement(
        DependencyInfo dependency,
        bool includeValidationState)
    {
        XElement item = new XElement("li",
            new XElement("packageId", dependency.PackageId),
            new XElement("displayName", dependency.DisplayName));
        if (dependency.AlternativePackageIds.Count > 0)
        {
            item.Add(new XElement("alternativePackageIds",
                dependency.AlternativePackageIds
                    .OrderBy(packageId => packageId, StringComparer.OrdinalIgnoreCase)
                    .Select(packageId => new XElement("li", packageId))));
        }

        AddTextIfPresent(item, "downloadUrl", dependency.DownloadUrl);
        AddTextIfPresent(item, "steamWorkshopUrl", dependency.SteamWorkshopUrl);
        if (includeValidationState)
        {
            item.Add(new XElement(
                "requiresDownloadLocationValidation",
                dependency.RequiresDownloadLocationValidation ? "true" : "false"));
        }

        return item;
    }

    private static string DescriptionFor()
    {
        return "Custom factions made with Faction exporter tool. Restart RimWorld after exporting changes.";
    }

    internal static bool IsGeneratedExportFactionDef(FactionDef factionDef)
    {
        return IsGeneratedExportDef(factionDef);
    }

    internal static bool IsGeneratedExportDef(Def def)
    {
        return string.Equals(def?.modContentPack?.PackageId, ExportModPackageId, StringComparison.OrdinalIgnoreCase)
            || def?.modContentPack?.PackageId?.StartsWith("export.", StringComparison.OrdinalIgnoreCase) == true
            && IsIndividualExportPackage(def.modContentPack.RootDir);
    }

}
