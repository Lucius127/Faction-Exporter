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
    private static XDocument BuildDependencyManifestDocument(DependencyManifestData manifest)
    {
        XElement root = new XElement(
            DependencyManifestRootName,
            new XAttribute("schemaVersion", DependencyManifestSchemaVersion));
        root.Add(new XElement(
            "exports",
            manifest.Exports.Values
                .OrderBy(export => export.DefName, StringComparer.OrdinalIgnoreCase)
                .Select(BuildExportDependencyElement)));

        if (manifest.LegacyOwners.Count > 0)
        {
            root.Add(new XElement(
                "legacy",
                new XElement(
                    "pendingFactionDefNames",
                    manifest.LegacyOwners
                        .OrderBy(defName => defName, StringComparer.OrdinalIgnoreCase)
                        .Select(defName => new XElement("li", defName))),
                BuildDependencyListElement("dependencies", manifest.LegacyDependencies),
                BuildLoadAfterElement("loadAfter", manifest.LegacyLoadAfter)));
        }

        return new XDocument(new XDeclaration("1.0", "utf-8", null), root);
    }

    private static XElement BuildExportDependencyElement(ExportDependencyData export)
    {
        return new XElement(
            "li",
            new XElement("defName", export.DefName),
            BuildDependencyListElement("dependencies", export.Dependencies),
            BuildLoadAfterElement("loadAfter", export.LoadAfter));
    }

    private static XElement BuildDependencyListElement(
        string elementName,
        IEnumerable<DependencyInfo> dependencies)
    {
        return new XElement(
            elementName,
            MergeDependencies(
                    Enumerable.Empty<DependencyInfo>(),
                    dependencies ?? Enumerable.Empty<DependencyInfo>())
                .Select(dependency => BuildDependencyElement(
                    dependency,
                    includeValidationState: true)));
    }

    private static XElement BuildLoadAfterElement(
        string elementName,
        IEnumerable<string> packageIds)
    {
        return new XElement(
            elementName,
            (packageIds ?? Enumerable.Empty<string>())
                .Where(IsOwnedLoadAfterPackageId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(packageId => packageId, StringComparer.OrdinalIgnoreCase)
                .Select(packageId => new XElement("li", packageId)));
    }
}
