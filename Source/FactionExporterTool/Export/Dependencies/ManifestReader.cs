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
    private static ExistingAboutData ReadExistingAboutData(string aboutPath)
    {
        ExistingAboutData result = new ExistingAboutData();
        if (!File.Exists(aboutPath))
        {
            return result;
        }

        XDocument document = XDocument.Load(aboutPath);
        foreach (XElement item in document.Root?.Element("modDependencies")?.Elements("li") ?? Enumerable.Empty<XElement>())
        {
            DependencyInfo dependency = ReadDependencyElement(
                item,
                requireValidationState: false);
            if (!string.IsNullOrWhiteSpace(dependency.PackageId))
            {
                result.Dependencies.Add(dependency);
            }
        }

        foreach (XElement item in document.Root?.Element("loadAfter")?.Elements("li") ?? Enumerable.Empty<XElement>())
        {
            string packageId = item.Value?.Trim();
            if (!string.IsNullOrWhiteSpace(packageId))
            {
                result.LoadAfter.Add(packageId);
            }
        }

        return result;
    }

    private static DependencyManifestData ReadDependencyManifest(
        string manifestPath,
        ExistingAboutData existingAbout,
        string factionDefsDir,
        string currentOutputDefName)
    {
        HashSet<string> existingFactionDefNames = ExistingFactionDefNames(factionDefsDir);
        DependencyManifestData result = File.Exists(manifestPath)
            ? ParseDependencyManifest(XDocument.Load(manifestPath), manifestPath)
            : CreateLegacyDependencyManifest(existingAbout, existingFactionDefNames);

        foreach (string defName in result.Exports.Keys.ToList())
        {
            if (!string.Equals(defName, currentOutputDefName, StringComparison.OrdinalIgnoreCase)
                && !existingFactionDefNames.Contains(defName))
            {
                result.Exports.Remove(defName);
            }
        }

        result.LegacyOwners.RemoveWhere(defName =>
            !string.Equals(defName, currentOutputDefName, StringComparison.OrdinalIgnoreCase)
            && !existingFactionDefNames.Contains(defName));
        result.ClearLegacyIfUnowned();
        return result;
    }

    private static DependencyManifestData CreateLegacyDependencyManifest(
        ExistingAboutData existingAbout,
        IEnumerable<string> existingFactionDefNames)
    {
        DependencyManifestData result = new DependencyManifestData();
        result.LegacyOwners.UnionWith(existingFactionDefNames ?? Enumerable.Empty<string>());
        if (result.LegacyOwners.Count > 0)
        {
            result.LegacyDependencies.AddRange(existingAbout?.Dependencies ?? Enumerable.Empty<DependencyInfo>());
            result.LegacyLoadAfter.AddRange(existingAbout?.LoadAfter ?? Enumerable.Empty<string>());
        }

        return result;
    }

    private static HashSet<string> ExistingFactionDefNames(string factionDefsDir)
    {
        if (!Directory.Exists(factionDefsDir))
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        return new HashSet<string>(
            Directory.EnumerateFiles(factionDefsDir, "*.xml", SearchOption.TopDirectoryOnly)
                .Select(Path.GetFileNameWithoutExtension)
                .Where(defName => !string.IsNullOrWhiteSpace(defName)),
            StringComparer.OrdinalIgnoreCase);
    }

    private static DependencyManifestData ParseDependencyManifest(
        XDocument document,
        string manifestPath)
    {
        XElement root = document?.Root;
        if (root == null || root.Name.LocalName != DependencyManifestRootName)
        {
            throw new InvalidOperationException(
                "Export dependency file is invalid: " + manifestPath + ".");
        }

        string schemaVersion = root.Attribute("schemaVersion")?.Value?.Trim();
        if (!string.Equals(schemaVersion, DependencyManifestSchemaVersion, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Export dependency file has unsupported version '"
                + (string.IsNullOrWhiteSpace(schemaVersion) ? "(missing)" : schemaVersion)
                + "': " + manifestPath + ".");
        }

        DependencyManifestData result = new DependencyManifestData();
        foreach (XElement item in root.Element("exports")?.Elements("li") ?? Enumerable.Empty<XElement>())
        {
            string defName = item.Element("defName")?.Value?.Trim();
            if (string.IsNullOrWhiteSpace(defName))
            {
                throw new InvalidOperationException(
                    "Export dependency file contains a faction without an ID: "
                    + manifestPath + ".");
            }

            if (result.Exports.ContainsKey(defName))
            {
                throw new InvalidOperationException(
                    "Export dependency file repeats faction '"
                    + defName + "': " + manifestPath + ".");
            }

            result.Exports.Add(defName, new ExportDependencyData(
                defName,
                ReadDependencyElements(item.Element("dependencies"), requireValidationState: true),
                ReadLoadAfterElements(item.Element("loadAfter"))));
        }

        XElement legacy = root.Element("legacy");
        if (legacy != null)
        {
            result.LegacyOwners.UnionWith(ReadTextList(legacy.Element("pendingFactionDefNames")));
            result.LegacyDependencies.AddRange(ReadDependencyElements(
                legacy.Element("dependencies"),
                requireValidationState: true));
            result.LegacyLoadAfter.AddRange(ReadLoadAfterElements(legacy.Element("loadAfter")));
        }

        result.ClearLegacyIfUnowned();
        return result;
    }
}
