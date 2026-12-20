using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using Verse;

namespace FactionExporterTool;

public static partial class FactionExportXmlWriter
{
    internal static string IndividualPackageId(FactionExportDraft draft)
    {
        if (draft.IsExportUpdate) return draft.exportedPackageId;
        string Slug(string value) => new string((value ?? string.Empty).Normalize(NormalizationForm.FormD)
            .ToLowerInvariant().Where(c => c >= 'a' && c <= 'z' || c >= '0' && c <= '9').Take(53).ToArray());
        string name = Slug(draft.label);
        if (name.Length == 0) name = Slug(draft.outputDefName);
        if (name.Length == 0) throw new InvalidOperationException("Enter a faction name or ID containing letters A–Z or numbers.");
        return "export." + name;
    }

    private static string IndividualModRoot(string modsRoot, string outputDefName)
    {
        string error = FactionDraftValidator.FactionIdError(outputDefName);
        if (error != null) throw new InvalidOperationException(error);
        return Path.Combine(modsRoot, "Faction Export - " + outputDefName);
    }

    internal static bool IsUpdatingFactionExport(ModContentPack pack, FactionExportDraft draft)
    {
        if (!draft.IsExportUpdate || string.IsNullOrWhiteSpace(pack?.RootDir)
            || !string.Equals(draft.outputDefName, draft.exportedDefName, StringComparison.Ordinal)
            || !IsExportFolderName(draft.exportedFolderName)) return false;
        string target = Path.Combine(GetModsRoot(), draft.exportedFolderName);
        return string.Equals(Path.GetFullPath(pack.RootDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                Path.GetFullPath(target).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), StringComparison.OrdinalIgnoreCase)
            && ReadPackageScan(pack.RootDir, () => IsIndividualExportPackage(pack.RootDir, draft.exportedDefName));
    }

    private static bool IsIndividualExportPackage(string modRoot, string outputDefName = null)
    {
        string path = Path.Combine(modRoot, "About", DependencyManifestFileName);
        if (!File.Exists(path)) return false;
        XElement manifest = XDocument.Load(path).Root;
        string owner = manifest?.Attribute("factionDefName")?.Value;
        string packageId = manifest?.Attribute("packageId")?.Value;
        return manifest?.Name.LocalName == DependencyManifestRootName && !string.IsNullOrWhiteSpace(owner)
            && (outputDefName == null || string.Equals(owner, outputDefName, StringComparison.Ordinal))
            && packageId?.StartsWith("export.", StringComparison.Ordinal) == true
            && string.Equals(ExportPackageIdAt(modRoot), packageId, StringComparison.OrdinalIgnoreCase)
            && manifest.Element("exports")?.Elements("li").Select(item => item.Element("defName")?.Value).SequenceEqual(new[] { owner }) == true;
    }

    private static void ValidateIndividualExport(string modsRoot, string modRoot, string outputDefName, string packageId)
    {
        if (Directory.Exists(modRoot) || File.Exists(modRoot)) RejectLinkedExportPath(modRoot);
        if (File.Exists(modRoot) || Directory.Exists(modRoot) && !IsIndividualExportPackage(modRoot, outputDefName))
            throw new InvalidOperationException("This folder is not an individual export of this faction and cannot be replaced: " + modRoot + ".");
        foreach (ModContentPack pack in LoadedModManager.RunningModsListForReading)
            if (string.Equals(CanonicalPackageId(pack), packageId, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(Path.GetFullPath(pack.RootDir), Path.GetFullPath(modRoot), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("An enabled mod already uses package ID '" + packageId + "': " + pack.Name + ". Choose a different faction name.");
        if (!Directory.Exists(modsRoot)) return;
        foreach (string other in Directory.EnumerateDirectories(modsRoot))
        {
            if (string.Equals(Path.GetFullPath(other), Path.GetFullPath(modRoot), StringComparison.OrdinalIgnoreCase)) continue;
            if (string.Equals(ReadPackageScan(other, () => ExportPackageIdAt(other)), packageId, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Another mod already uses package ID '" + packageId + "': " + other + ". Choose a different faction name.");
            if (ReadPackageScan(other, () => IsIndividualExportPackage(other, outputDefName)))
                throw new InvalidOperationException("This faction already has an individual export in another folder: " + other + ". Restore its original folder before exporting again.");
        }
    }

    private static IEnumerable<string> CombinedExportWarnings(string modsRoot, string outputDefName)
    {
        if (!Directory.Exists(modsRoot)) yield break;
        foreach (string root in Directory.EnumerateDirectories(modsRoot))
        {
            if (!string.Equals(ReadPackageScan(root, () => ExportPackageIdAt(root)), ExportModPackageId, StringComparison.OrdinalIgnoreCase)) continue;
            string defs = Path.Combine(root, "Defs");
            if (Directory.Exists(defs) && ExportXmlFiles(defs)
                .Any(path => ReadPackageScan(root, () => XDocument.Load(path).Root?.Elements("FactionDef").Any(def => def.Element("defName")?.Value == outputDefName) == true)))
                yield return "This faction is also in the combined mod at " + root + ". Disable that mod before enabling this individual export to avoid duplicate factions. Re-export its other factions individually if you want to keep using them.";
        }
    }
}
