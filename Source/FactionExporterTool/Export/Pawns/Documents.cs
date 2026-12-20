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
    internal static List<PawnKindExportInfo> BuildRolePawnKindExportsForRuntime(FactionExportDraft draft, string generatedDefNameStem)
    {
        if (draft == null)
        {
            throw new ArgumentNullException(nameof(draft));
        }

        string originalOutputDefName = draft.outputDefName;
        try
        {
            draft.outputDefName = string.IsNullOrWhiteSpace(generatedDefNameStem)
                ? originalOutputDefName
                : generatedDefNameStem;
            draft.EnsureGameplayDrafts();
            return BuildRolePawnKindExports(draft);
        }
        finally
        {
            draft.outputDefName = originalOutputDefName;
        }
    }

    internal static XDocument BuildPawnKindDefsDocumentForRuntime(FactionExportDraft draft, IEnumerable<PawnKindExportInfo> pawnKinds, string defaultFactionDefName)
    {
        return BuildPawnKindDefsDocument(draft, pawnKinds, defaultFactionDefName);
    }

    private static XDocument BuildPawnKindDefsDocument(FactionExportDraft draft, IEnumerable<PawnKindExportInfo> pawnKinds, string defaultFactionDefName = null)
    {
        XElement root = new XElement("Defs");
        foreach (PawnKindExportInfo pawnKind in pawnKinds.OrderBy(info => info.GeneratedDefName))
        {
            root.Add(BuildPawnKindDefElement(draft, pawnKind, defaultFactionDefName));
        }

        return new XDocument(new XDeclaration("1.0", "utf-8", null), root);
    }

    private static void ValidateGeneratedPawnKindCollisions(
        IEnumerable<PawnKindExportInfo> pawnKinds,
        string ownedDefsDir,
        string currentFactionPawnKindPath)
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (PawnKindExportInfo pawnKind in pawnKinds ?? Enumerable.Empty<PawnKindExportInfo>())
        {
            if (string.IsNullOrWhiteSpace(pawnKind.GeneratedDefName))
            {
                throw new InvalidOperationException("Exported pawn ID is missing.");
            }

            if (!seen.Add(pawnKind.GeneratedDefName))
            {
                throw new InvalidOperationException("Exported pawn ID is repeated: " + pawnKind.GeneratedDefName + ".");
            }

            PawnKindDef loaded = DefDatabase<PawnKindDef>.GetNamedSilentFail(pawnKind.GeneratedDefName);
            if (loaded != null && !IsGeneratedExportDef(loaded))
            {
                throw new InvalidOperationException("Exported pawn ID is already in use: " + pawnKind.GeneratedDefName + ".");
            }
        }

        if (seen.Count == 0 || !Directory.Exists(ownedDefsDir))
        {
            return;
        }

        string currentFullPath = Path.GetFullPath(currentFactionPawnKindPath);
        foreach (string file in ExportXmlFiles(ownedDefsDir))
        {
            if (string.Equals(Path.GetFullPath(file), currentFullPath, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            XDocument document = XDocument.Load(file);
            foreach (XElement element in document.Root?.Elements("PawnKindDef") ?? Enumerable.Empty<XElement>())
            {
                string defName = element.Element("defName")?.Value?.Trim();
                if (string.IsNullOrWhiteSpace(defName) || !seen.Contains(defName))
                {
                    continue;
                }

                throw new InvalidOperationException(
                    "Exported pawn ID '" + defName
                    + "' already belongs to another faction: " + file + ".");
            }
        }
    }

}
