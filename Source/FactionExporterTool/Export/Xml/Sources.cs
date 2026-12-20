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
    private static bool TryLoadPawnKindElement(PawnKindDef source, out XElement pawnKindElement)
    {
        pawnKindElement = null;
        foreach (XElement element in PawnKindXmlElementsFor(source, "resolving pawn type template"))
        {
            pawnKindElement = new XElement(element);
            return true;
        }

        return false;
    }

    private static bool TryLoadPawnKindTemplateElement(PawnKindDef source, out XElement pawnKindElement)
    {
        if (source?.modContentPack?.IsOfficialMod == true
            && OfficialVanillaDefXml.HasPawnKindDef(source.defName))
        {
            pawnKindElement = OfficialVanillaDefXml.GetPawnKindDef(source.defName);
            return true;
        }

        return TryLoadPawnKindElement(source, out pawnKindElement);
    }

    private static bool TryResolvePawnKindParentName(PawnKindDef source, out string parentName)
    {
        parentName = null;
        foreach (XElement element in PawnKindXmlElementsFor(source, "resolving pawn kind parent"))
        {
            string name = element.Attribute("Name")?.Value?.Trim();
            if (!string.IsNullOrWhiteSpace(name))
            {
                parentName = name;
                return true;
            }

            return false;
        }

        return false;
    }

    private static XElement SourceFactionDefChildElement(string sourceDefName, string childElementName)
    {
        if (string.IsNullOrWhiteSpace(sourceDefName) || string.IsNullOrWhiteSpace(childElementName))
        {
            return null;
        }

        FactionDef source = DefDatabase<FactionDef>.GetNamedSilentFail(sourceDefName);
        if (source == null)
        {
            return null;
        }

        foreach (XElement element in FactionDefXmlElementsFor(source, "copying faction " + childElementName))
        {
            XElement child = element.Element(childElementName);
            if (child != null)
            {
                return new XElement(child);
            }
        }

        return null;
    }

    private static IEnumerable<XElement> FactionDefXmlElementsFor(FactionDef source, string context)
    {
        return DefXmlElementsFor(source?.modContentPack, "FactionDef", source?.defName, context);
    }

    private static IEnumerable<XElement> PawnKindXmlElementsFor(PawnKindDef source, string context)
    {
        return DefXmlElementsFor(source?.modContentPack, "PawnKindDef", source?.defName, context);
    }

    private static IEnumerable<XElement> DefXmlElementsFor(
        ModContentPack contentPack,
        string defElementName,
        string defName,
        string context)
    {
        if (contentPack == null || string.IsNullOrWhiteSpace(defName))
        {
            yield break;
        }

        if (!ActiveDefXmlIndexes.TryGetValue(contentPack, out ModDefXmlIndex index))
        {
            index = new ModDefXmlIndex(ActiveDefXmlFiles(contentPack));
            ActiveDefXmlIndexes.Add(contentPack, index);
        }

        XElement element = index.Get(defElementName, defName, context);
        if (element != null)
        {
            yield return element;
        }
    }

    private static IEnumerable<string> ActiveDefXmlFiles(ModContentPack contentPack)
    {
        List<string> activeFolders = contentPack.foldersToLoadDescendingOrder?
            .Where(folder => !string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
            .ToList()
            ?? new List<string>();
        if (activeFolders.Count == 0
            && !string.IsNullOrWhiteSpace(contentPack.RootDir)
            && Directory.Exists(contentPack.RootDir))
        {
            activeFolders.Add(contentPack.RootDir);
        }

        HashSet<string> selectedRelativePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string folder in activeFolders)
        {
            string defsDir = Path.Combine(folder, "Defs");
            if (!Directory.Exists(defsDir))
            {
                continue;
            }

            string normalizedFolder = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            foreach (string file in Directory.EnumerateFiles(defsDir, "*.xml", SearchOption.AllDirectories).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
            {
                string fileName = Path.GetFileName(file);
                if (fileName.StartsWith(".", StringComparison.Ordinal))
                {
                    continue;
                }

                string fullPath = Path.GetFullPath(file);
                string relativePath = fullPath.Substring(normalizedFolder.Length)
                    .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (selectedRelativePaths.Add(relativePath))
                {
                    yield return fullPath;
                }
            }
        }
    }

}
