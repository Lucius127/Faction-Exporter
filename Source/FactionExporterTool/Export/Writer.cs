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
    private const string AuthorName = "Lucius";
    private const string ExportModFolderName = "Faction Exports";
    private const string ExportModName = "Faction Exports";
    private const string GeneratedTraderRoleId = "Trader";
    private const string DependencyManifestFileName = "FactionExporterTool.Dependencies.xml";
    private const string DependencyManifestRootName = "FactionExporterToolDependencyManifest";
    private const string DependencyManifestSchemaVersion = "1";
    private const string CoreModPackageId = "ludeon.rimworld";
    private const string ToolModPackageId = "lucius.factionexporter";
    internal const string ExportModPackageId = "factionexports.generated";
    private static readonly Dictionary<ModContentPack, ModDefXmlIndex> ActiveDefXmlIndexes = new Dictionary<ModContentPack, ModDefXmlIndex>();

    public static FactionExportResult Export(FactionExportDraft draft)
    {
        if (draft == null)
        {
            throw new ArgumentNullException(nameof(draft));
        }

        draft.NormalizeCultureConflicts();
        draft.EnsureGameplayDrafts();
        FactionValidationResult validation = FactionDraftValidator.EnsureCanExport(draft);
        List<PawnKindExportInfo> rolePawnKinds = BuildRolePawnKindExports(draft);

        string modsRoot = GetModsRoot();
        string packageId = IndividualPackageId(draft);
        string modRoot = ExportRootForDraft(modsRoot, draft);
        string aboutDir = Path.Combine(modRoot, "About");
        string defsDir = Path.Combine(modRoot, "Defs");
        string factionDefsDir = Path.Combine(defsDir, "FactionDefs");
        string pawnKindDefsDir = Path.Combine(defsDir, "PawnKindDefs");

        string aboutPath = Path.Combine(aboutDir, "About.xml");
        string factionDefPath = Path.Combine(factionDefsDir, draft.outputDefName + ".xml");
        string pawnKindDefPath = Path.Combine(pawnKindDefsDir, draft.outputDefName + "_PawnKinds.xml");
        Dictionary<string, PawnKindExportInfo> pawnKindRemaps = rolePawnKinds.Count > 0
            ? BuildRolePawnKindRemaps(draft, rolePawnKinds)
            : BuildPawnKindRemaps(draft);
        List<PawnKindExportInfo> pawnKindsToExport = rolePawnKinds.Count > 0
            ? rolePawnKinds
            : pawnKindRemaps.Values.ToList();
        ValidateIndividualExport(modsRoot, modRoot, draft.outputDefName, packageId);
        ValidateGeneratedPawnKindCollisions(pawnKindsToExport, defsDir, pawnKindDefPath);
        ValidateCustomTraderFileCollisions(draft, defsDir, factionDefPath);
        if (Directory.Exists(modsRoot))
            foreach (string other in Directory.EnumerateDirectories(modsRoot).Where(path =>
                !string.Equals(Path.GetFullPath(path), Path.GetFullPath(modRoot), StringComparison.OrdinalIgnoreCase)
                && ReadPackageScan(path, () => IsIndividualExportPackage(path))))
            {
                ValidateGeneratedPawnKindCollisions(pawnKindsToExport, Path.Combine(other, "Defs"), pawnKindDefPath);
                ValidateCustomTraderFileCollisions(draft, Path.Combine(other, "Defs"), factionDefPath);
            }

        XDocument factionDefDocument = BuildFactionDefDocument(draft, pawnKindRemaps, rolePawnKinds);
        XDocument pawnKindDefsDocument = BuildPawnKindDefsDocument(draft, pawnKindsToExport);
        string previousPackageId = ExportPackageIdAt(modRoot);
        DependencyManifestData dependencyManifest = new DependencyManifestData();
        List<DependencyInfo> currentDependencies = RequireContentProviders(GatherDependencies(
            draft,
            pawnKindsToExport,
            factionDefDocument,
            pawnKindDefsDocument), factionDefDocument, pawnKindDefsDocument)
            .Where(dependency => !string.Equals(dependency.PackageId, packageId, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(dependency.PackageId, previousPackageId, StringComparison.OrdinalIgnoreCase)).ToList();
        List<string> currentLoadAfter = currentDependencies
            .Select(dependency => dependency.PackageId)
            .Concat(MayRequirePackageIds(factionDefDocument, pawnKindDefsDocument))
            .Where(IsOwnedLoadAfterPackageId)
            .Where(id => !string.Equals(id, packageId, StringComparison.OrdinalIgnoreCase) && !string.Equals(id, previousPackageId, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(packageId => packageId, StringComparer.OrdinalIgnoreCase)
            .ToList();
        dependencyManifest.Exports[draft.outputDefName] = new ExportDependencyData(
            draft.outputDefName,
            currentDependencies,
            currentLoadAfter);
        List<DependencyInfo> dependencies = currentDependencies;
        List<DependencyInfo> localOnlyDependencies = dependencies
            .Where(IsLocalOnlyDependency)
            .ToList();
        List<string> loadAfter = currentLoadAfter;
        XDocument aboutDocument = BuildIndividualAboutDocument(draft, dependencies, loadAfter);
        XDocument dependencyManifestDocument = BuildDependencyManifestDocument(dependencyManifest);
        dependencyManifestDocument.Root.SetAttributeValue("factionDefName", draft.outputDefName);
        dependencyManifestDocument.Root.SetAttributeValue("packageId", packageId);
        List<DependencyInfo> warningDependencies = MergeDependencies(
                localOnlyDependencies,
                LocalOnlyLoadAfterDependencies(loadAfter))
            .Where(IsLocalOnlyDependency)
            .ToList();
        List<string> warnings = validation.Warnings
            .Select(issue => issue.Message)
            .Concat(warningDependencies.Select(LocalDependencyWarning))
            .Concat(CombinedExportWarnings(modsRoot, draft.outputDefName))
            .ToList();

        SaveEditableExport(
            modsRoot,
            modRoot,
            draft,
            aboutDocument,
            dependencyManifestDocument,
            factionDefDocument,
            pawnKindDefsDocument,
            BuildGearPatchDocument(pawnKindsToExport));

        return new FactionExportResult(modRoot, aboutPath, factionDefPath, warnings);
    }

    private static string GetModsRoot()
    {
        string modsRoot = GenFilePaths.ModsFolderPath;
        if (string.IsNullOrWhiteSpace(modsRoot))
        {
            throw new InvalidOperationException("RimWorld Mods folder not found");
        }

        return modsRoot;
    }

}
