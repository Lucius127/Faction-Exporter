using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using FactionExporterTool;
using RimWorld;
using Verse;

internal static partial class Program
{
    private static void RunEditExportChecks()
    {
        string mods = Path.Combine(AppContext.BaseDirectory, "Mods");
        string id = "EditingFixture_" + Guid.NewGuid().ToString("N");
        var draft = new FactionExportDraft { templateKey = "Blank", outputDefName = id, label = "Editing " + id,
            description = "Original description", pawnRolesInitialized = true, techLevel = TechLevel.Industrial };
        draft.roles.Add(Role());
        draft.roles[0].alternateWeaponDefNames.Add("GearTest_Alternate");
        draft.roles[0].forcedTraits.Add(new PawnRoleTraitDraft("EditingTrait", 1));
        string Data(FactionExportDraft value, string field) => (string)typeof(FactionExportDraft)
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(value);
        bool Updating(FactionExportDraft value) => (bool)typeof(FactionExportDraft)
            .GetProperty("IsExportUpdate", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(value);
        string Root(FactionExportDraft value) => (string)Call(Writer, "ExportRootForDraft", mods, value);
        string Package(FactionExportDraft value) => (string)Call(Writer, "IndividualPackageId", value);
        object Read(string path) => Call(Writer, "ReadExport", path);
        List<object> Matches(object export) => ((IEnumerable)Call(Writer, "DraftsForExport", export)).Cast<object>().ToList();
        bool Fails(Action action)
        {
            try { action(); }
            catch (TargetInvocationException ex) when (ex.InnerException is InvalidOperationException || ex.InnerException is IOException) { return true; }
            return false;
        }
        Array dependencies = Array.CreateInstance(Writer.GetNestedType("DependencyInfo", BindingFlags.NonPublic), 0);
        var draftsToRemove = new HashSet<string>();
        var rootsToRemove = new HashSet<string>();
        void SaveExport(FactionExportDraft value, string path)
        {
            var about = (XDocument)Call(Writer, "BuildIndividualAboutDocument", value, dependencies, Array.Empty<string>());
            var manifest = new XDocument(new XElement("FactionExporterToolDependencyManifest",
                new XAttribute("schemaVersion", "1"), new XAttribute("factionDefName", value.outputDefName),
                new XAttribute("packageId", Package(value)), new XElement("exports",
                    new XElement("li", new XElement("defName", value.outputDefName)))));
            Call(Writer, "SaveEditableExport", mods, path, value, about, manifest,
                new XDocument(new XElement("Defs", new XElement("FactionDef", new XElement("defName", value.outputDefName),
                    new XElement("description", value.description)))), XDocument.Parse("<Defs />"), null);
            draftsToRemove.Add(Data(value, "savedDraftPath"));
        }
        string root = Root(draft);
        rootsToRemove.Add(root);
        try
        {
            Check(!Updating(draft), "A new draft starts in create mode");
            SaveExport(draft, root);
            string saved = Data(draft, "savedDraftPath");
            string manifestPath = Path.Combine(root, "About", "FactionExporterTool.Dependencies.xml");
            string package = Package(draft);
            Check(Updating(draft) && saved.StartsWith(Path.Combine(GenFilePaths.SaveDataFolderPath, "FactionExporterTool", "Drafts") + Path.DirectorySeparatorChar)
                && !saved.StartsWith(mods + Path.DirectorySeparatorChar), "Exporting saves its complete editing draft in user data");
            Check(XDocument.Load(manifestPath).Root.Attribute("draftId").Value == draft.draftId,
                "The export manifest links to the saved editing draft");
            var loaded = (FactionExportDraft)Call(Store, "Load", saved);
            Check(XNode.DeepEquals(Call(Store, "ToXml", loaded) as XElement, Call(Store, "ToXml", draft) as XElement),
                "Reopening retains all saved settings including equipment and character data");
            XElement oldDraft = new XElement((XElement)Call(Store, "ToXml", loaded));
            oldDraft.SetAttributeValue("version", "11");
            foreach (string field in new[] { "exportedDefName", "exportedPackageId", "exportedFolderName" }) oldDraft.Element(field).Remove();
            var oldLoaded = (FactionExportDraft)Call(Store, "FromXml", oldDraft);
            Check(!Updating(oldLoaded) && oldLoaded.draftId == loaded.draftId && oldLoaded.roles.Count == loaded.roles.Count,
                "Version 11 drafts retain their settings and identity without inventing an export link");
            Check(Updating(loaded) && Root(loaded) == root && Package(loaded) == package,
                "The update destination and identity survive closing and loading a draft");
            object export = Read(root);
            Check(((IEnumerable)Call(Writer, "ListEditableExports")).Cast<object>()
                .Any(value => (string)value.GetType().GetProperty("DefName", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(value) == id),
                "The edit menu discovers an export without requiring it to be enabled");
            Check(Matches(export).Count == 1, "A linked export selects its saved editing draft");
            Call(Writer, "BindDraftToExport", loaded, export);
            string beforeDraft = File.ReadAllText(saved);
            loaded.label = "Renamed " + id;
            loaded.description = "Updated description";
            SaveExport(loaded, Root(loaded));
            Check(Root(loaded) == root && Package(loaded) == package
                && XDocument.Load(Path.Combine(root, "About", "About.xml")).Root.Element("packageId").Value == package,
                "Updating a label preserves the existing package ID and mod folder");
            Check(Data(loaded, "savedDraftPath") == saved && File.ReadAllText(saved) != beforeDraft
                && XDocument.Load(Path.Combine(root, "Defs", "FactionDefs", id + ".xml")).Descendants("description").Single().Value == "Updated description",
                "Updating saves the edited settings and rewrites the same faction");

            FactionExportDraft unrelated = (FactionExportDraft)Call(Store, "FromXml", Call(Store, "ToXml", loaded));
            unrelated.draftId = Guid.NewGuid().ToString("N");
            foreach (string field in new[] { "exportedDefName", "exportedPackageId", "exportedFolderName" }) Set(unrelated, field, null);
            string unrelatedSaved = (string)Call(Store, "Save", unrelated);
            draftsToRemove.Add(unrelatedSaved);
            Check(Matches(Read(root)).Count == 1, "Another draft using the same faction ID cannot replace the explicit editing link");
            Check(Fails(() => Call(Writer, "BindDraftToExport", unrelated, Read(root))),
                "An export linked to one draft rejects a different draft");
            Check(Fails(() => Root(unrelated)), "A separate draft cannot silently overwrite an existing export");

            string held = saved + ".held";
            File.Move(saved, held);
            try { Check(Matches(Read(root)).Count == 0, "A missing linked draft is reported instead of substituting another same-ID draft"); }
            finally { File.Move(held, saved); }
            XDocument modernManifest = XDocument.Load(manifestPath);
            XDocument legacyManifest = new XDocument(modernManifest);
            legacyManifest.Root.Attribute("draftId").Remove();
            legacyManifest.Save(manifestPath);
            Check(Matches(Read(root)).Count == 2, "Older exports expose multiple matching original drafts for player selection");
            File.Delete(unrelatedSaved);
            Check(Matches(Read(root)).Count == 1, "An older export finds its single matching saved draft");
            Call(Writer, "BindDraftToExport", loaded, Read(root));
            SaveExport(loaded, root);
            Check(XDocument.Load(manifestPath).Root.Attribute("draftId").Value == loaded.draftId,
                "Updating an older export establishes its explicit draft link");

            loaded.outputDefName = id + "Changed";
            var issueType = Mod.GetType("FactionExporterTool.FactionValidationIssue");
            var issues = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(issueType));
            Call(Mod.GetType("FactionExporterTool.FactionDraftValidator"), "ValidateIdentity", issues, loaded);
            Check(issues.Cast<object>().Any(issue => (string)issueType.GetProperty("Code").GetValue(issue) == "identity.export.id_changed")
                && Fails(() => Root(loaded)), "Changing an update's faction ID is rejected before writing");
            loaded.outputDefName = id;
            string folder = Data(loaded, "exportedFolderName");
            Set(loaded, "exportedFolderName", "..\\Outside");
            Check(Fails(() => Root(loaded)), "A damaged export link cannot redirect updates outside its mod folder");
            Set(loaded, "exportedFolderName", folder);

            var copy = (FactionExportDraft)typeof(FactionExportDraft).GetMethod("CreateCopy", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(loaded, null);
            Check(!Updating(copy) && string.IsNullOrEmpty(copy.outputDefName) && Data(copy, "savedDraftPath") == null && copy.draftId != loaded.draftId,
                "Create a copy clears the update link and requires a new faction ID");
            Check(copy.roles.Single().alternateWeaponDefNames.SequenceEqual(loaded.roles.Single().alternateWeaponDefNames)
                && copy.roles.Single().forcedTraits.Single().traitDefName == "EditingTrait", "Copies retain complete editable pawn settings");
            copy.roles[0].label = "Changed in copy";
            Check(loaded.roles[0].label != copy.roles[0].label, "Editing a copied pawn does not mutate the original draft");
            copy.outputDefName = id;
            Check(Fails(() => Root(copy)), "A copy cannot use its original faction ID to overwrite the original export");
            copy.outputDefName = id + "Copy";
            string copyRoot = Root(copy);
            rootsToRemove.Add(copyRoot);
            string originalBeforeCopy = File.ReadAllText(manifestPath);
            string originalDraftBeforeCopy = File.ReadAllText(saved);
            SaveExport(copy, copyRoot);
            Check(copyRoot != root && Data(copy, "savedDraftPath") != saved
                && File.ReadAllText(manifestPath) == originalBeforeCopy && File.ReadAllText(saved) == originalDraftBeforeCopy,
                "Exporting a copy preserves the original export and saved draft");

            string moved = Path.Combine(mods, "Renamed " + id);
            rootsToRemove.Add(moved);
            Directory.Move(root, moved);
            Call(Writer, "BindDraftToExport", loaded, Read(moved));
            SaveExport(loaded, Root(loaded));
            Check(Root(loaded) == moved && !Directory.Exists(root) && Package(loaded) == package,
                "Editing a manually renamed local export updates the selected folder");
            string movedManifest = Path.Combine(moved, "About", "FactionExporterTool.Dependencies.xml");
            XDocument changedOwner = XDocument.Load(movedManifest);
            changedOwner.Root.SetAttributeValue("draftId", Guid.NewGuid().ToString("N"));
            changedOwner.Save(movedManifest);
            Check(Fails(() => Root(loaded)), "A changed export ownership link blocks a stale update");

            var editor = RuntimeHelpers.GetUninitializedObject(typeof(FactionExporterWindow));
            typeof(FactionExporterWindow).GetMethod("OpenDraft", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(editor, new object[] { copy });
            Check(ReferenceEquals(typeof(FactionExporterWindow).GetField("draft", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(editor), copy),
                "Opening an editable export uses the restored draft directly instead of rebuilding a template");
            CheckFailedEditingSave(mods, dependencies);
        }
        finally
        {
            string fixtureRoot = Path.GetFullPath(AppContext.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            foreach (string file in draftsToRemove)
            {
                if (!Path.GetFullPath(file).StartsWith(fixtureRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Draft fixture escaped test output.");
                if (File.Exists(file)) File.Delete(file);
            }
            foreach (string path in rootsToRemove)
            {
                if (!Path.GetFullPath(path).StartsWith(fixtureRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Export fixture escaped test output.");
                if (Directory.Exists(path)) Directory.Delete(path, true);
            }
        }
    }

    private static void CheckFailedEditingSave(string mods, Array dependencies)
    {
        FieldInfo userData = typeof(GenFilePaths).GetField("saveDataPath", BindingFlags.Static | BindingFlags.NonPublic);
        object previousData = userData.GetValue(null);
        string blocked = Path.Combine(AppContext.BaseDirectory, "BlockedEditingData.fixture");
        File.WriteAllText(blocked, "Keep this file");
        var draft = new FactionExportDraft { outputDefName = "FailedEditingFixture", label = "Failed editing fixture", pawnRolesInitialized = true };
        string root = Path.Combine(mods, "Faction Export - " + draft.outputDefName);
        try
        {
            userData.SetValue(null, blocked);
            var about = (XDocument)Call(Writer, "BuildIndividualAboutDocument", draft, dependencies, Array.Empty<string>());
            bool failed = false;
            try { Call(Writer, "SaveEditableExport", mods, root, draft, about, XDocument.Parse("<Manifest />"), XDocument.Parse("<Defs />"), XDocument.Parse("<Defs />"), null); }
            catch (TargetInvocationException ex) when (ex.InnerException is IOException) { failed = true; }
            Check(failed && !Directory.Exists(root) && (string)typeof(FactionExportDraft).GetField("exportedFolderName", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(draft) == null,
                "An unavailable user data folder stops export and leaves the draft in create mode");
        }
        finally
        {
            userData.SetValue(null, previousData);
            File.Delete(blocked);
        }
    }
}
