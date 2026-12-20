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

internal static partial class FactionDraftFileStore
{
    private const int CurrentDraftVersion = 12;
    private const int OldestSupportedDraftVersion = 1;
    private const string DataFolderName = "FactionExporterTool";
    private const string DraftFolderName = "Drafts";
    private const string LegacyExportModFolderName = "Faction Exports";

    public static string Save(FactionExportDraft draft)
    {
        if (draft == null)
        {
            throw new ArgumentNullException(nameof(draft));
        }

        draft.EnsureGameplayDrafts();
        string root = DraftsRoot(create: true);
        string path = ExistingDraftPathInRoot(draft.savedDraftPath, root)
            ?? NewDraftPath(draft, root);
        SaveDocument(BuildDocument(draft), path);
        draft.savedDraftPath = path;
        return path;
    }

    public static FactionExportDraft Load(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("draft file path is missing");
        }

        string fullPath = System.IO.Path.GetFullPath(path);
        XDocument document = XDocument.Load(fullPath);
        FactionExportDraft draft = FromXml(document.Root);
        draft.savedDraftPath = fullPath;
        return draft;
    }

    internal static XElement ToXml(FactionExportDraft draft)
    {
        if (draft == null)
        {
            throw new ArgumentNullException(nameof(draft));
        }

        draft.EnsureGameplayDrafts();
        return new XElement(BuildDocument(draft).Root);
    }

    internal static FactionExportDraft FromXml(XElement root)
    {
        if (root == null)
        {
            throw new InvalidOperationException("draft file is empty");
        }

        if (!string.Equals(root.Name.LocalName, "FactionExportDraft", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("file is not a faction draft");
        }
        int version = DraftVersion(root);
        bool hasFixedLeaderRoleBindings = root.Element("fixedLeaderRoleBindings") != null;

        FactionExportDraft draft = new FactionExportDraft
        {
            draftId = DraftId(root, version),
            exportedDefName = Text(root, "exportedDefName"),
            exportedPackageId = Text(root, "exportedPackageId"),
            exportedFolderName = Text(root, "exportedFolderName"),
            templateKey = Text(root, "templateKey"),
            techPresetKey = Text(root, "techPresetKey"),
            sourceDefName = Text(root, "sourceDefName"),
            sourcePackageId = Text(root, "sourcePackageId"),
            outputDefName = Text(root, "outputDefName"),
            label = Text(root, "label"),
            description = Text(root, "description"),
            categoryTag = Text(root, "categoryTag"),
            factionIconPath = Text(root, "factionIconPath"),
            techLevel = EnumValue(root, "techLevel", TechLevel.Industrial),
            hidden = Bool(root, "hidden"),
            humanlikeFaction = Bool(root, "humanlikeFaction", true),
            canMakeRandomly = Bool(root, "canMakeRandomly"),
            relationMode = EnumValue(root, "relationMode", FactionRelationMode.Unspecified),
            settlementLocation = EnumValue(root, "settlementLocation", FactionSettlementLocation.Template),
            arrivalLocation = EnumValue(root, "arrivalLocation", FactionArrivalLocation.Template),
            neutralArrivalLocation = EnumValue(root, "neutralArrivalLocation", FactionArrivalLocation.Template),
            customizeRaidRoster = Bool(root, "customizeRaidRoster"),
            raidRosterInitialized = Bool(root, "raidRosterInitialized"),
            canSiege = Bool(root, "canSiege"),
            canStageAttacks = Bool(root, "canStageAttacks"),
            requiredCountAtGameStart = Int(root, "requiredCountAtGameStart"),
            startingCountAtWorldCreation = Int(root, "startingCountAtWorldCreation", 1),
            maxConfigurableAtWorldCreation = Int(root, "maxConfigurableAtWorldCreation", 9999),
            settlementGenerationWeight = Float(root, "settlementGenerationWeight", 1f),
            basicMemberKindDefName = Text(root, "basicMemberKindDefName"),
            pawnRolesInitialized = Bool(root, "pawnRolesInitialized")
        };

        if (string.IsNullOrWhiteSpace(draft.templateKey))
        {
            draft.templateKey = FactionExportDraft.TemplateKeyForSourceDefName(draft.sourceDefName);
        }
        if (string.IsNullOrWhiteSpace(draft.sourcePackageId) && !string.IsNullOrWhiteSpace(draft.sourceDefName))
        {
            draft.sourcePackageId = DefDatabase<FactionDef>.GetNamedSilentFail(draft.sourceDefName)?.modContentPack?.PackageId ?? string.Empty;
        }
        if (draft.relationMode == FactionRelationMode.Unspecified && !draft.IsBlankTemplate)
        {
            FactionDef sourceFaction = DefDatabase<FactionDef>.GetNamedSilentFail(draft.sourceDefName);
            draft.relationMode = sourceFaction?.permanentEnemy == true
                ? FactionRelationMode.PermanentEnemy
                : sourceFaction?.naturalEnemy == true
                    ? FactionRelationMode.Hostile
                    : FactionRelationMode.Neutral;
            draft.canSiege = sourceFaction?.canSiege ?? draft.canSiege;
            draft.canStageAttacks = sourceFaction?.canStageAttacks ?? draft.canStageAttacks;
        }

        ReadColors(root.Element("factionIconColors"), draft.factionIconColors);
        List<Color> apparelColors = new List<Color>();
        ReadColors(root.Element("apparelColor"), apparelColors);
        draft.apparelColor = apparelColors.Count > 0 ? apparelColors[0] : null;
        ReadColors(root.Element("alternateApparelColors"), draft.alternateApparelColors);
        draft.useApparelColors = Bool(root, "useApparelColors", true);
        if (version <= 10 && draft.apparelColor == Color.white) draft.useApparelColors = false;
        ReadStringList(root, "backstoryCategoryNames", draft.backstoryCategoryNames);
        ReadStringList(root, "backstoryChildhoodCategoryNames", draft.backstoryChildhoodCategoryNames);
        ReadStringList(root, "backstoryAdulthoodCategoryNames", draft.backstoryAdulthoodCategoryNames);
        ReadStringList(root, "caravanTraderKindDefNames", draft.caravanTraderKindDefNames);
        ReadStringList(root, "caravanGuardRoleIds", draft.caravanGuardRoleIds);
        ReadStringList(root, "caravanAnimalGuardPawnKindDefNames", draft.caravanAnimalGuardPawnKindDefNames);
        ReadStringList(root, "caravanCarrierPawnKindDefNames", draft.caravanCarrierPawnKindDefNames);
        ReadStringList(root, "visitorTraderKindDefNames", draft.visitorTraderKindDefNames);
        ReadStringList(root, "baseTraderKindDefNames", draft.baseTraderKindDefNames);
        ReadStringList(root, "orbitalTraderKindDefNames", draft.orbitalTraderKindDefNames);
        ReadCustomStocks(root.Element("customTraderStocks"), draft);
        ReadStringList(root, "weaponTags", draft.weaponTags);
        ReadStringList(root, "apparelTags", draft.apparelTags);
        ReadStringList(root, "allowedCultureDefNames", draft.allowedCultureDefNames);
        ReadStringList(root, "requiredMemeDefNames", draft.requiredMemeDefNames);
        ReadStringList(root, "allowedMemeDefNames", draft.allowedMemeDefNames);
        ReadStringList(root, "disallowedMemeDefNames", draft.disallowedMemeDefNames);
        ReadStringList(root, "styleCategoryDefNames", draft.styleCategoryDefNames);
        ReadStringList(root, "disallowedPreceptDefNames", draft.disallowedPreceptDefNames);
        ReadStringList(root, "disallowedRaidStrategyDefNames", draft.disallowedRaidStrategyDefNames);
        ReadXenotypes(root.Element("xenotypeChances"), draft.xenotypeChances);
        ReadLoadouts(root.Element("loadouts"), draft.loadouts);
        ReadRoles(root.Element("roles"), draft.roles);
        ReadFixedLeaderRoleBindings(root.Element("fixedLeaderRoleBindings"), draft.fixedLeaderRoleBindings);
        ReadPawnGroups(root.Element("pawnGroups"), draft.pawnGroups);

        draft.EnsureGameplayDrafts();
        if (!hasFixedLeaderRoleBindings)
        {
            draft.SeedOfficialVanillaFixedLeaderRoles();
            draft.EnsureGameplayDrafts();
        }
        return draft;
    }

    public static List<SavedDraftInfo> ListDrafts()
    {
        List<SavedDraftInfo> result = new List<SavedDraftInfo>();
        HashSet<string> seenFileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        AddDraftsFrom(DraftsRoot(create: false), result, seenFileNames);
        foreach (string legacyRoot in LegacyDraftRoots())
        {
            AddDraftsFrom(legacyRoot, result, seenFileNames);
        }
        return result
            .OrderBy(info => info.DisplayLabel)
            .ToList();
    }

    private static void AddDraftsFrom(string root, List<SavedDraftInfo> result, HashSet<string> seenFileNames)
    {
        if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
        {
            return;
        }

        foreach (string file in Directory.GetFiles(root, "*.xml").OrderBy(file => file))
        {
            string fileName = System.IO.Path.GetFileName(file);
            if (!seenFileNames.Add(fileName))
            {
                continue;
            }

            try
            {
                XElement rootElement = XDocument.Load(file).Root;
                result.Add(new SavedDraftInfo(
                    file,
                    Text(rootElement, "label"),
                    Text(rootElement, "outputDefName"),
                    Text(rootElement, "draftId")));
            }
            catch (Exception ex)
            {
                Log.Warning("[FactionExporterTool] Could not read draft " + file + ": " + ex.Message);
            }
        }
    }

    private static string DraftsRoot(bool create)
    {
        string draftsRoot = System.IO.Path.Combine(GenFilePaths.SaveDataFolderPath, DataFolderName, DraftFolderName);
        if (create)
        {
            Directory.CreateDirectory(draftsRoot);
        }

        return draftsRoot;
    }

    private static IEnumerable<string> LegacyDraftRoots()
    {
        HashSet<string> seenRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string modsRoot = GenFilePaths.ModsFolderPath;
        if (!string.IsNullOrWhiteSpace(modsRoot))
        {
            string correctedRoot = System.IO.Path.Combine(modsRoot, LegacyExportModFolderName, DraftFolderName);
            if (seenRoots.Add(System.IO.Path.GetFullPath(correctedRoot)))
            {
                yield return correctedRoot;
            }
        }

        string exporterRoot = FactionExporterToolMod.Instance?.Content?.RootDir;
        string oldModsRoot = string.IsNullOrWhiteSpace(exporterRoot)
            ? null
            : Directory.GetParent(exporterRoot)?.FullName;
        if (!string.IsNullOrWhiteSpace(oldModsRoot))
        {
            string oldRoot = System.IO.Path.Combine(oldModsRoot, LegacyExportModFolderName, DraftFolderName);
            if (seenRoots.Add(System.IO.Path.GetFullPath(oldRoot)))
            {
                yield return oldRoot;
            }
        }
    }

}
