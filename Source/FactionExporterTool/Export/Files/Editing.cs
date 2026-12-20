using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace FactionExporterTool;

internal sealed class ExportedFaction
{
    internal ExportedFaction(string modRoot, string defName, string label, string packageId, string draftId)
    {
        ModRoot = modRoot;
        DefName = defName;
        Label = label;
        PackageId = packageId;
        DraftId = draftId;
    }

    internal string ModRoot { get; }
    internal string DefName { get; }
    internal string Label { get; }
    internal string PackageId { get; }
    internal string DraftId { get; }
    internal string DisplayLabel => Label + " - " + DefName;
}

public static partial class FactionExportXmlWriter
{
    internal static bool IsExportFolderName(string name) => !string.IsNullOrWhiteSpace(name)
        && name != "." && name != ".." && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
        && Path.GetFileName(name) == name;

    private static ExportedFaction ReadExport(string modRoot)
    {
        if (!IsIndividualExportPackage(modRoot)) return null;
        XElement manifest = XDocument.Load(Path.Combine(modRoot, "About", DependencyManifestFileName)).Root;
        XElement about = XDocument.Load(Path.Combine(modRoot, "About", "About.xml")).Root;
        return new ExportedFaction(modRoot, manifest.Attribute("factionDefName").Value,
            about.Element("name")?.Value ?? manifest.Attribute("factionDefName").Value,
            manifest.Attribute("packageId").Value, manifest.Attribute("draftId")?.Value ?? string.Empty);
    }

    internal static List<ExportedFaction> ListEditableExports()
    {
        string modsRoot = GetModsRoot();
        if (!Directory.Exists(modsRoot)) return new List<ExportedFaction>();
        return Directory.EnumerateDirectories(modsRoot)
            .Select(root => ReadPackageScan(root, () => ReadExport(root)))
            .Where(export => export != null).OrderBy(export => export.Label, StringComparer.OrdinalIgnoreCase).ToList();
    }

    internal static List<SavedDraftInfo> DraftsForExport(ExportedFaction export)
    {
        return FactionDraftFileStore.ListDrafts().Where(info => info.OutputDefName == export.DefName
            && (string.IsNullOrEmpty(export.DraftId) || info.DraftId == export.DraftId)).ToList();
    }

    internal static void BindDraftToExport(FactionExportDraft draft, ExportedFaction export)
    {
        string modsRoot = Path.GetFullPath(GetModsRoot()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!string.Equals(Directory.GetParent(Path.GetFullPath(export.ModRoot))?.FullName, modsRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Only local exports in the Mods folder can be edited.");
        RejectLinkedExportPath(export.ModRoot);
        ExportedFaction current = ReadExport(export.ModRoot);
        if (current == null || current.DefName != export.DefName || current.PackageId != export.PackageId
            || current.DraftId != export.DraftId)
            throw new InvalidOperationException("This export has changed. Choose it again from Edit exported faction.");
        if (draft.outputDefName != export.DefName || !string.IsNullOrEmpty(export.DraftId) && draft.draftId != export.DraftId)
            throw new InvalidOperationException("This saved draft does not belong to the selected export.");
        draft.exportedDefName = export.DefName;
        draft.exportedPackageId = export.PackageId;
        draft.exportedFolderName = Path.GetFileName(export.ModRoot);
    }

    private static string ExportRootForDraft(string modsRoot, FactionExportDraft draft)
    {
        if (!draft.IsExportUpdate)
        {
            string newRoot = IndividualModRoot(modsRoot, draft.outputDefName);
            if (Directory.Exists(newRoot) || File.Exists(newRoot))
                throw new InvalidOperationException("An export already uses this faction ID. Use Edit exported faction to update it, or choose a different faction ID.");
            return newRoot;
        }
        if (!IsExportFolderName(draft.exportedFolderName) || draft.outputDefName != draft.exportedDefName
            || draft.exportedPackageId?.StartsWith("export.", StringComparison.OrdinalIgnoreCase) != true)
            throw new InvalidOperationException("The saved export link is invalid. Open the faction through Edit exported faction.");
        string root = Path.Combine(modsRoot, draft.exportedFolderName);
        if (Directory.Exists(root))
        {
            RejectLinkedExportPath(root);
            ExportedFaction current = ReadExport(root);
            if (current == null || current.DefName != draft.exportedDefName || current.PackageId != draft.exportedPackageId
                || !string.IsNullOrEmpty(current.DraftId) && current.DraftId != draft.draftId)
                throw new InvalidOperationException("This folder belongs to a different export or draft. Open the faction through Edit exported faction.");
        }
        return root;
    }

    private static void SaveEditableExport(string modsRoot, string modRoot, FactionExportDraft draft,
        XDocument about, XDocument manifest, XDocument faction, XDocument pawns, XDocument gear)
    {
        string previousDef = draft.exportedDefName;
        string previousPackage = draft.exportedPackageId;
        string previousFolder = draft.exportedFolderName;
        draft.exportedDefName = draft.outputDefName;
        draft.exportedPackageId = about.Root.Element("packageId").Value;
        draft.exportedFolderName = Path.GetFileName(modRoot);
        bool saved = false;
        try
        {
            FactionDraftFileStore.Save(draft);
            saved = true;
        }
        finally
        {
            if (!saved)
            {
                draft.exportedDefName = previousDef;
                draft.exportedPackageId = previousPackage;
                draft.exportedFolderName = previousFolder;
            }
        }
        manifest.Root.SetAttributeValue("draftId", draft.draftId);
        SaveExportPackage(modsRoot, modRoot, draft.outputDefName, about, manifest, faction, pawns, gear);
    }
}
