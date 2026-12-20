using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using FactionExporterTool;
using RimWorld;
using Verse;

internal static partial class Program
{
    private static void RunIndividualExportChecks()
    {
        CheckFactionIds();
        string mods = Path.Combine(AppContext.BaseDirectory, "Mods");
        FactionExportDraft first = new() { outputDefName = "Individual_A", label = "Waster pirates" };
        FactionExportDraft second = new() { outputDefName = "Individual_B", label = "Red Union" };
        string Root(FactionExportDraft draft) => (string)Call(Writer, "IndividualModRoot", mods, draft.outputDefName);
        string Package(FactionExportDraft draft) => (string)Call(Writer, "IndividualPackageId", draft);
        Array dependencies = Array.CreateInstance(Writer.GetNestedType("DependencyInfo", BindingFlags.NonPublic), 0);
        XDocument About(FactionExportDraft draft) => (XDocument)Call(Writer, "BuildIndividualAboutDocument", draft, dependencies, new[] { "test.provider" });
        XDocument Manifest(FactionExportDraft draft) => new(new XElement("FactionExporterToolDependencyManifest",
            new XAttribute("schemaVersion", "1"), new XAttribute("factionDefName", draft.outputDefName), new XAttribute("packageId", Package(draft)),
            new XElement("exports", new XElement("li", new XElement("defName", draft.outputDefName)))));
        void SaveFaction(FactionExportDraft draft)
        {
            Call(Writer, "ValidateIndividualExport", mods, Root(draft), draft.outputDefName, Package(draft));
            Call(Writer, "SaveExportPackage", mods, Root(draft), draft.outputDefName, About(draft), Manifest(draft),
                new XDocument(new XElement("Defs", new XElement("FactionDef", new XElement("defName", draft.outputDefName)))),
                XDocument.Parse("<Defs />"), null);
        }
        Check(Package(first) == "export.wasterpirates", "Individual package IDs use the faction label");
        XDocument about = About(first);
        Check(about.Root.Element("name").Value == first.label && about.Root.Element("packageId").Value == Package(first),
            "Individual About.xml uses the exact faction label and its own package ID");
        Check(about.Root.Element("loadAfter").Elements("li").Single().Value == "test.provider" && !about.Root.Element("loadAfter").Nodes().OfType<XText>().Any(),
            "Individual metadata retains real XML load-order entries");
        Check(about.Root.Element("supportedVersions").Elements("li").Select(item => item.Value)
            .SequenceEqual(new[] { VersionControl.CurrentVersion.ToString(2) }), "Exports declare only the running game's major/minor version");
        FieldInfo versionField = typeof(VersionControl).GetField("version", BindingFlags.Static | BindingFlags.NonPublic);
        object originalVersion = versionField.GetValue(null);
        try
        {
            versionField.SetValue(null, new Version(1, 6, 1234, 5));
            Check(About(first).Root.Element("supportedVersions").Elements("li").Single().Value == "1.6",
                "A 1.6 runtime produces a 1.6-only declaration without build or revision numbers");
        }
        finally { versionField.SetValue(null, originalVersion); }
        FactionExportDraft punctuation = new() { outputDefName = "Fallback", label = "Élite's / Pirates!" };
        Check(Package(punctuation) == "export.elitespirates", "Package IDs normalize accents, spaces and punctuation");
        punctuation.label = new string('a', 100);
        Check(Package(punctuation).Length == 60, "Package IDs respect RimWorld's maximum length");
        punctuation.label = "!!!";
        Check(Package(punctuation) == "export.fallback", "Names without package-safe letters use the faction ID");
        var siblingsBefore = Directory.EnumerateFileSystemEntries(AppContext.BaseDirectory).ToHashSet(StringComparer.OrdinalIgnoreCase);
        SaveFaction(first);
        SaveFaction(second);
        Check(siblingsBefore.SetEquals(Directory.EnumerateFileSystemEntries(AppContext.BaseDirectory)),
            "Exporting creates no work, backup, or recovery entries beside Mods");
        string malformedRoot = Path.Combine(mods, "MalformedMetadataFixture");
        string malformedAbout = Path.Combine(malformedRoot, "About", "About.xml");
        string malformedManifest = Path.Combine(malformedRoot, "About", "FactionExporterTool.Dependencies.xml");
        Directory.CreateDirectory(Path.GetDirectoryName(malformedAbout));
        try
        {
            File.WriteAllText(malformedAbout, "<ModMetaData><packageId>unfinished");
            File.WriteAllText(malformedManifest, "<unfinished");
            SaveFaction(first);
            Check(File.ReadAllText(malformedAbout) == "<ModMetaData><packageId>unfinished",
                "Malformed unrelated metadata does not block export and is left untouched");
            Check(((IEnumerable<string>)Call(Writer, "CombinedExportWarnings", mods, "GearTest")).Any(),
                "Combined-export warning scans continue past malformed unrelated metadata");
            XDocument.Parse("<ModMetaData><packageId>unrelated.fixture</packageId></ModMetaData>").Save(malformedAbout);
            SaveFaction(first);
            Check(File.ReadAllText(malformedManifest) == "<unfinished",
                "Malformed unrelated ownership manifests do not block export or get overwritten");
            XDocument.Parse("<ModMetaData><packageId>" + Package(first) + "</packageId></ModMetaData>").Save(malformedAbout);
            bool duplicateBlocked = false;
            try { SaveFaction(first); }
            catch (TargetInvocationException ex) when (ex.InnerException is InvalidOperationException) { duplicateBlocked = true; }
            Check(duplicateBlocked, "A readable duplicate package ID still blocks export even with a malformed manifest");
        }
        finally
        {
            File.Delete(malformedAbout);
            File.Delete(malformedManifest);
            Directory.Delete(Path.GetDirectoryName(malformedAbout));
            Directory.Delete(malformedRoot);
        }
        string targetAbout = Path.Combine(Root(first), "About", "About.xml");
        string targetManifest = Path.Combine(Root(first), "About", "FactionExporterTool.Dependencies.xml");
        foreach (string targetMetadata in new[] { targetAbout, targetManifest })
        {
            string before = File.ReadAllText(targetMetadata);
            try
            {
                File.WriteAllText(targetMetadata, "<damaged");
                bool damagedBlocked = false;
                try { SaveFaction(first); }
                catch (TargetInvocationException ex) when (ex.InnerException is System.Xml.XmlException) { damagedBlocked = true; }
                Check(damagedBlocked && File.ReadAllText(targetMetadata) == "<damaged",
                    "Damaged target " + Path.GetFileName(targetMetadata) + " blocks replacement and preserves files");
            }
            finally { File.WriteAllText(targetMetadata, before); }
        }
        string firstFile = Path.Combine(Root(first), "Defs", "FactionDefs", first.outputDefName + ".xml");
        string secondFile = Path.Combine(Root(second), "Defs", "FactionDefs", second.outputDefName + ".xml");
        string secondBefore = File.ReadAllText(secondFile);
        Check(Root(first) != Root(second) && File.Exists(firstFile) && File.Exists(secondFile)
            && Directory.GetFiles(Path.Combine(Root(first), "Defs", "FactionDefs")).Length == 1,
            "Two factions write separate mod folders containing only their own faction");
        string stableRoot = Root(first);
        first.label = "New Waster Name";
        SaveFaction(first);
        Check(Root(first) == stableRoot && File.ReadAllText(secondFile) == secondBefore
            && XDocument.Load(Path.Combine(stableRoot, "About", "About.xml")).Root.Element("packageId").Value == "export.newwastername",
            "Renaming updates the same faction folder without changing another export");
        first.label = second.label;
        bool collision = false;
        try { Call(Writer, "ValidateIndividualExport", mods, Root(first), first.outputDefName, Package(first)); }
        catch (TargetInvocationException ex) when (ex.InnerException is InvalidOperationException) { collision = true; }
        Check(collision && File.ReadAllText(secondFile) == secondBefore, "Duplicate package names are rejected without overwriting another faction");
        first.label = "New Waster Name";
        Check(!(bool)Call(Writer, "IsIndividualExportPackage", Root(first), second.outputDefName), "An export's ownership marker cannot authorize replacing a different faction");
        SaveFaction(first);
        Check(File.Exists(firstFile) && File.ReadAllText(secondFile) == secondBefore,
            "Updating an export writes only its own package without moving either faction");
        ModContentPack individualPack = Pack(Package(first));
        typeof(ModContentPack).GetField("rootDirInt", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(individualPack, new DirectoryInfo(Root(first)));
        FactionDef loaded = new FactionDef { defName = first.outputDefName, modContentPack = individualPack };
        Check((bool)Call(Writer, "IsGeneratedExportDef", loaded), "Loaded individual exports are recognized for re-exporting");
        CheckFactionCollisionWarnings(first, loaded);
        string legacy = Path.Combine(mods, "Faction Exports");
        string legacyBefore = File.ReadAllText(Path.Combine(legacy, "Defs", "FactionDefs", "GearTest.xml"));
        var warnings = ((IEnumerable<string>)Call(Writer, "CombinedExportWarnings", mods, "GearTest")).ToList();
        Check(warnings.Count == 1 && warnings[0].Contains("Disable") && File.ReadAllText(Path.Combine(legacy, "Defs", "FactionDefs", "GearTest.xml")) == legacyBefore,
            "Combined exports are preserved and duplicate faction risks are reported");
    }

    private static void CheckFactionIds()
    {
        string mods = Path.Combine(AppContext.BaseDirectory, "Mods");
        string blockedRoot = Path.Combine(mods, "InvalidId_" + Guid.NewGuid().ToString("N"));
        Type validator = Mod.GetType("FactionExporterTool.FactionDraftValidator");
        Type issueType = Mod.GetType("FactionExporterTool.FactionValidationIssue");
        var draft = new FactionExportDraft { templateKey = "Blank", label = "Café Guard", techLevel = TechLevel.Industrial };
        List<object> IdErrors()
        {
            var issues = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(issueType));
            Call(validator, "ValidateIdentity", issues, draft);
            return issues.Cast<object>().Where(issue => ((string)issueType.GetProperty("Code").GetValue(issue))
                .StartsWith("identity.def_name.", StringComparison.Ordinal)
                && issueType.GetProperty("Severity").GetValue(issue).ToString() == "Error").ToList();
        }
        bool Rejected(Action action, string message)
        {
            try { action(); }
            catch (TargetInvocationException ex) when (ex.InnerException is InvalidOperationException)
            { return ex.InnerException.Message == message; }
            return false;
        }
        var invalid = new List<string>
        {
            "CaféGuard", "Cafe\u0301Guard", "Guard漢", "Guard２", "Guard١", null, "", " \t\r\n",
            " Guard", "Guard ", "Guard\n", "\u00a0Guard", "Gu ard", "Guard.", "../Guard",
            "Guard/Other", "Guard\\Other", "Guard:Other", "null", "UnnamedDef",
            "CON", "con", "CoN", "PRN", "aux", "NUL"
        };
        invalid.AddRange(Enumerable.Range(1, 9).SelectMany(number => new[] { "COM" + number, "lPt" + number }));
        foreach (string id in invalid)
        {
            draft.outputDefName = id;
            List<object> errors = IdErrors();
            Check(errors.Count == 1 && draft.outputDefName == id,
                "Invalid faction ID is rejected without silently changing it: " + (id ?? "<null>"));
            string message = (string)issueType.GetProperty("Message").GetValue(errors[0]);
            Check(Rejected(() => Call(Writer, "IndividualModRoot", mods, id), message)
                && Rejected(() => Call(Writer, "SaveExportPackage", mods, blockedRoot, id,
                    XDocument.Parse("<ModMetaData />"), XDocument.Parse("<manifest />"),
                    XDocument.Parse("<Defs />"), XDocument.Parse("<Defs />"), null), message)
                && !Directory.Exists(blockedRoot),
                "The writer rejects the same invalid faction ID before creating export files");
        }
        foreach (string id in new[] { "CafeGuard", "Guard_01-A", "_", "-", "123", "Null", "unnameddef",
            "CON_Guard", "AUXGuard", "COM0", "COM10", "LPT0", "LPT10", "COM1_Guard" })
        {
            draft.outputDefName = id;
            var restored = (FactionExportDraft)Call(Store, "FromXml", Call(Store, "ToXml", draft));
            Check(IdErrors().Count == 0 && !new Def { defName = id, label = draft.label }.ConfigErrors().Any()
                && (string)Call(Writer, "IndividualModRoot", mods, id) == Path.Combine(mods, "Faction Export - " + id)
                && restored.outputDefName == id && restored.label == draft.label,
                "Valid faction IDs retain case and punctuation through validation, paths, and draft storage: " + id);
        }

        draft.outputDefName = "CafeGuard_01-A_" + Guid.NewGuid().ToString("N");
        string root = (string)Call(Writer, "IndividualModRoot", mods, draft.outputDefName);
        Check(Directory.GetParent(Path.GetFullPath(root)).FullName == Path.GetFullPath(mods),
            "The identity export fixture stays inside its existing test Mods folder");
        Array dependencies = Array.CreateInstance(Writer.GetNestedType("DependencyInfo", BindingFlags.NonPublic), 0);
        var about = (XDocument)Call(Writer, "BuildIndividualAboutDocument", draft, dependencies, Array.Empty<string>());
        var manifest = new XDocument(new XElement("FactionExporterToolDependencyManifest",
            new XAttribute("factionDefName", draft.outputDefName), new XAttribute("packageId", "export.cafeguard"),
            new XElement("exports", new XElement("li", new XElement("defName", draft.outputDefName)))));
        var faction = (XDocument)Call(Writer, "BuildFactionDefDocument", draft, null, null);
        try
        {
            Call(Writer, "SaveExportPackage", mods, root, draft.outputDefName, about, manifest,
                faction, XDocument.Parse("<Defs />"), null);
            XElement written = XDocument.Load(Path.Combine(root, "Defs", "FactionDefs", draft.outputDefName + ".xml"))
                .Root.Element("FactionDef");
            Check(written.Element("defName").Value == draft.outputDefName && written.Element("label").Value == "Café Guard"
                && XDocument.Load(Path.Combine(root, "About", "About.xml")).Root.Element("name").Value == "Café Guard",
                "Corrected IDs export unchanged while accented faction labels remain supported");
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    private static void CheckFactionCollisionWarnings(FactionExportDraft draft, FactionDef loaded)
    {
        var previousPacks = LoadedModManager.RunningModsListForReading.ToList();
        string previousLabel = draft.label;
        string previousId = draft.outputDefName;
        ModContentPack previousOwner = loaded.modContentPack;
        var bindingFields = new[] { "exportedDefName", "exportedPackageId", "exportedFolderName" }
            .Select(name => typeof(FactionExportDraft).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)).ToList();
        object[] previousBinding = bindingFields.Select(field => field.GetValue(draft)).ToArray();
        var issueType = Mod.GetType("FactionExporterTool.FactionValidationIssue");
        List<object> Collisions()
        {
            var issues = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(issueType));
            Call(Mod.GetType("FactionExporterTool.FactionDraftValidator"), "ValidateIdentity", issues, draft);
            return issues.Cast<object>().Where(issue => (string)issueType.GetProperty("Code").GetValue(issue)
                == "identity.def_name.collision").ToList();
        }
        try
        {
            LoadedModManager.RunningModsListForReading.Clear();
            Set(loaded.modContentPack, "defs", new List<Def> { loaded });
            LoadedModManager.RunningModsListForReading.Add(loaded.modContentPack);
            DefDatabase<FactionDef>.Add(loaded);
            Call(Writer, "BindDraftToExport", draft, Call(Writer, "ReadExport", loaded.modContentPack.RootDir));
            Check(Collisions().Count == 0, "Updating the same owned export folder has no faction collision warning");
            draft.label = "Renamed faction";
            Check(Collisions().Count == 0, "Changing the label still updates the same export without a collision warning");

            ModContentPack workshop = Pack("export.workshopfixture");
            Set(workshop, "rootDirInt", new DirectoryInfo(Path.Combine(AppContext.BaseDirectory, "Workshop", "294100", "CollisionFixture")));
            var duplicate = new FactionDef { defName = loaded.defName, modContentPack = workshop };
            Set(workshop, "defs", new List<Def> { duplicate });
            LoadedModManager.RunningModsListForReading.Add(workshop);
            List<object> warnings = Collisions();
            Check(warnings.Count == 1 && issueType.GetProperty("Severity").GetValue(warnings[0]).ToString() == "Warning"
                && ((string)issueType.GetProperty("Message").GetValue(warnings[0])).Contains(workshop.Name)
                && ((string)issueType.GetProperty("Message").GetValue(warnings[0])).Contains(loaded.defName),
                "A Workshop faction collision warns with its ID and owning mod even when the database points to the local update");
            Array warningArray = Array.CreateInstance(issueType, warnings.Count);
            warnings.ToArray().CopyTo(warningArray, 0);
            Type resultType = Mod.GetType("FactionExporterTool.FactionValidationResult");
            object result = Activator.CreateInstance(resultType, new object[] { warningArray });
            Check((bool)resultType.GetProperty("CanExport").GetValue(result), "A duplicate faction warning alone does not disable export");
            Set(workshop, "packageIdInt", "test.ordinaryfaction");
            Check(Collisions().Count == 1, "Duplicate faction warnings also cover mods not created by the exporter");
            Set(workshop, "packageIdInt", loaded.modContentPack.PackageId);
            Check(Collisions().Count == 1, "Matching package IDs do not exempt a different export folder");
            draft.outputDefName = "UnusedCollisionFixture";
            Check(Collisions().Count == 0, "A unique faction ID clears the warning");
            draft.outputDefName = previousId;
            LoadedModManager.RunningModsListForReading.Clear();
            string manifest = Path.Combine(loaded.modContentPack.RootDir, "About", "FactionExporterTool.Dependencies.xml");
            string original = File.ReadAllText(manifest);
            try
            {
                XDocument changed = XDocument.Parse(original);
                changed.Root.SetAttributeValue("factionDefName", "UnrelatedOwner");
                changed.Save(manifest);
                Check(Collisions().Count == 1, "A folder with mismatched export ownership is not treated as an update");
            }
            finally { File.WriteAllText(manifest, original); }
            Check(Collisions().Count == 0, "The loaded definition fallback also recognizes the same owned export");
            loaded.modContentPack = workshop;
            Check(Collisions().Count == 1, "The loaded definition fallback warns for another mod");
        }
        finally
        {
            Call(typeof(DefDatabase<FactionDef>), "Remove", loaded);
            loaded.modContentPack = previousOwner;
            LoadedModManager.RunningModsListForReading.Clear();
            LoadedModManager.RunningModsListForReading.AddRange(previousPacks);
            draft.label = previousLabel;
            draft.outputDefName = previousId;
            for (int i = 0; i < bindingFields.Count; i++) bindingFields[i].SetValue(draft, previousBinding[i]);
        }
    }

    private static void CheckDlcAndPercentages()
    {
        var draft = FactionExportDraft.CreateBlank();
        draft.outputDefName = "PercentFixture";
        draft.label = "Percent fixture";
        foreach (string name in new[] { "Baseliner", "MissingXeno1", "MissingXeno2" })
            draft.xenotypeChances.Add(new XenotypeChanceDraft(name, 1f / 3f));
        draft.NormalizeXenotypeChances();
        Check(draft.xenotypeChances.Select(entry => entry.chanceBuffer).SequenceEqual(new[] { "34", "33", "33" })
            && Math.Abs(draft.XenotypeTotalChance - 1f) < 0.0001f, "Equal xenotype weights balance to stable whole percentages totaling 100");
        draft.NormalizeXenotypeChances();
        Check(draft.xenotypeChances[0].chance == .34f, "Balancing again preserves the distribution");
        var validator = Mod.GetType("FactionExporterTool.FactionDraftValidator");
        var issueType = Mod.GetType("FactionExporterTool.FactionValidationIssue");
        var issues = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(issueType));
        draft.allowedMemeDefNames.Add("MissingMeme");
        draft.disallowedPreceptDefNames.Add("MissingPrecept");
        draft.styleCategoryDefNames.Add("MissingStyle");
        var ideology = typeof(ModsConfig).GetField("ideologyActive", BindingFlags.Static | BindingFlags.NonPublic);
        var biotech = typeof(ModsConfig).GetField("biotechActive", BindingFlags.Static | BindingFlags.NonPublic);
        var previousIdeology = ideology.GetValue(null);
        var previousBiotech = biotech.GetValue(null);
        try
        {
            ideology.SetValue(null, false);
            biotech.SetValue(null, false);
            Call(validator, "ValidateCulture", issues, draft);
            Call(validator, "ValidateXenotypes", issues, draft);
            Check(issues.Count == 0, "Dormant DLC selections do not block validation");
            var doc = (XDocument)Call(Writer, "BuildFactionDefDocument", draft, null, null);
            string[] fields = { "allowedMemes", "disallowedPrecepts", "styles", "xenotypeSet" };
            Check(fields.All(field => !doc.Descendants(field).Any())
                && draft.disallowedPreceptDefNames.Contains("MissingPrecept") && draft.xenotypeChances.Count == 3,
                "Faction XML omits inactive DLC selections and preserves them in the draft");
            var pawn = XElement.Parse("<PawnKindDef><useFactionXenotypes>false</useFactionXenotypes><xenotypeSet><xenotypeChances><Baseliner>1</Baseliner></xenotypeChances></xenotypeSet></PawnKindDef>");
            Call(Writer, "SetPawnKindXenotypeBehavior", pawn, draft, ExportInfo(Role()));
            Check(!pawn.Elements().Any(), "Combat pawn export without Biotech emits no Baseliner reference");
            ideology.SetValue(null, true);
            biotech.SetValue(null, true);
            Call(validator, "ValidateCulture", issues, draft);
            Call(validator, "ValidateXenotypes", issues, draft);
            var codes = issues.Cast<object>().Select(i => (string)issueType.GetProperty("Code").GetValue(i)).ToList();
            Check(codes.Contains("culture.disallowed_precept.missing") && codes.Contains("xenotype.missing"),
                "Re-enabling DLC restores validation of saved selections");

            var editorType = typeof(FactionExporterWindow);
            var editor = RuntimeHelpers.GetUninitializedObject(editorType);
            Set(editor, "draft", draft);
            var binding = BindingFlags.Instance | BindingFlags.NonPublic;
            var validate = editorType.GetMethod("CurrentValidation", binding);
            var select = editorType.GetMethod("SelectDraftSection", binding);
            object full = Enum.Parse(validate.GetParameters()[0].ParameterType, "Full");
            void Visit(string tab) => select.Invoke(editor, new[] { Enum.Parse(select.GetParameters()[0].ParameterType, tab) });
            bool HasTotalError()
            {
                object result = validate.Invoke(editor, new[] { full });
                var errors = (IEnumerable)result.GetType().GetProperty("Errors").GetValue(result);
                return errors.Cast<object>().Any(i => (string)issueType.GetProperty("Code").GetValue(i) == "xenotype.total.invalid");
            }
            draft.xenotypeChances[0].chance = 0f;
            Visit("Export");
            Check(HasTotalError(), "Export caches the initial invalid percentage total");
            Visit("Xenotypes");
            draft.NormalizeXenotypeChances();
            Visit("Export");
            Check(!HasTotalError(), "Returning to Export revalidates the balanced draft without a GUI.changed signal");
        }
        finally
        {
            ideology.SetValue(null, previousIdeology);
            biotech.SetValue(null, previousBiotech);
        }
    }

    private static void RunWasterStructureChecks()
    {
        var previousPacks = LoadedModManager.RunningModsListForReading.ToList();
        FieldInfo ideologyFlag = typeof(ModsConfig).GetField("ideologyActive", BindingFlags.Static | BindingFlags.NonPublic);
        object previousIdeology = ideologyFlag.GetValue(null);
        try
        {
            ideologyFlag.SetValue(null, true);
            LoadedModManager.RunningModsListForReading.Clear();
            foreach (string name in new[] { "Core", "Ideology", "Biotech" })
            {
                ModContentPack pack = Pack(name == "Core" ? "ludeon.rimworld" : "ludeon.rimworld." + name.ToLowerInvariant());
                typeof(ModContentPack).GetField("official", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pack, true);
                string root = Path.Combine(@"C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Data", name);
                typeof(ModContentPack).GetField("rootDirInt", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pack, new DirectoryInfo(root));
                pack.foldersToLoadDescendingOrder = new List<string> { root };
                LoadedModManager.RunningModsListForReading.Add(pack);
            }
            MemeDef structure = (MemeDef)RuntimeHelpers.GetUninitializedObject(typeof(MemeDef));
            structure.defName = "Structure_Ideological";
            structure.category = MemeCategory.Structure;
            structure.randomizationSelectionWeightFactor = 1f;
            DefDatabase<MemeDef>.Add(structure);
            MemeDef pain = (MemeDef)RuntimeHelpers.GetUninitializedObject(typeof(MemeDef));
            pain.defName = "PainIsVirtue";
            pain.label = "Pain is virtue";
            pain.category = MemeCategory.Normal;
            DefDatabase<MemeDef>.Add(pain);
            FactionExportDraft draft = new() { templateKey = "PirateWaster", sourceDefName = "PirateWaster" };
            draft.allowedMemeDefNames.Add("PainIsVirtue");
            XElement template = (XElement)Call(Writer, "PristineFactionTemplateElement", draft);
            Check(template.Element("allowedMemes").Elements().Single().Value == "PainIsVirtue"
                && template.Element("structureMemeWeights").Element("Structure_Ideological").Value == "1",
                "Real Waster pirates XML inherits a weighted structure outside its allowed memes");
            Check(((IEnumerable<MemeDef>)Call(Writer, "TemplateStructureMemes", draft)).Contains(structure),
                "Structure eligibility recognizes the actual inherited Waster structure");
            Type issueType = Mod.GetType("FactionExporterTool.FactionValidationIssue");
            IList issues = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(issueType));
            void ValidateCulture()
            {
                issues.Clear();
                Call(Mod.GetType("FactionExporterTool.FactionDraftValidator"), "ValidateCulture", issues, draft);
            }
            ValidateCulture();
            Check(issues.Count == 0, "Waster pirates no longer receive the false no-structure export blocker");
            Call(Writer, "RemoveAuthoredFactionElements", template, false);
            Check(template.Element("structureMemeWeights").Element("Structure_Ideological").Value == "1",
                "Export rewriting preserves the inherited structure weights used by validation");
            structure.randomizationSelectionWeightFactor = 0f;
            Check(!((IEnumerable<MemeDef>)Call(Writer, "TemplateStructureMemes", draft)).Any(),
                "Zero-weight structures cannot satisfy structure validation");
            ValidateCulture();
            Check(issues.Cast<object>().Any(issue => (string)issueType.GetProperty("Code").GetValue(issue) == "culture.structure.none_selectable"),
                "A genuinely unavailable structure still blocks export");
            structure.randomizationSelectionWeightFactor = 1f;
            draft.templateKey = "Blank";
            Check(!((IEnumerable<MemeDef>)Call(Writer, "TemplateStructureMemes", draft)).Any(),
                "Blank factions do not gain an unrelated template structure");
            CheckDlcAndPercentages();
        }
        finally
        {
            ideologyFlag.SetValue(null, previousIdeology);
            LoadedModManager.RunningModsListForReading.Clear();
            LoadedModManager.RunningModsListForReading.AddRange(previousPacks);
        }
    }
}
