using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml;
using System.Xml.Linq;
using FactionExporterTool;
using RimWorld;
using Verse;

internal static partial class Program
{
    private static int checks;
    private static Assembly Mod => typeof(FactionExportDraft).Assembly;
    private static Type Writer => typeof(FactionExportXmlWriter);
    private static Type Store => Mod.GetType("FactionExporterTool.FactionDraftFileStore");
    private static Type Info => Writer.GetNestedType("PawnKindExportInfo", BindingFlags.NonPublic);
    private static object Call(Type type, string name, params object[] args) => type.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static).Invoke(null, args);

    private static void Main()
    {
        AppDomain.CurrentDomain.AssemblyResolve += (_, request) =>
        {
            string path = Path.Combine(@"C:\Program Files (x86)\Steam\steamapps\common\RimWorld", new AssemblyName(request.Name).Name + ".dll");
            return File.Exists(path) ? Assembly.LoadFrom(path) : null;
        };
        FieldInfo prefsData = typeof(Prefs).GetField("data", BindingFlags.Static | BindingFlags.NonPublic);
        prefsData.SetValue(null, Activator.CreateInstance(prefsData.FieldType));
        typeof(GenFilePaths).GetField("saveDataPath", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, AppContext.BaseDirectory);
        string modsRoot = Path.Combine(AppContext.BaseDirectory, "Mods");
        Directory.CreateDirectory(modsRoot);
        string coreAbout = Path.Combine(modsRoot, "Core", "About");
        Directory.CreateDirectory(coreAbout);
        XDocument.Parse("<ModMetaData><name>Core fixture</name><packageId>ludeon.rimworld</packageId><supportedVersions><li>1.7</li></supportedVersions></ModMetaData>").Save(Path.Combine(coreAbout, "About.xml"));
        typeof(GenFilePaths).GetField("modsFolderPath", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, modsRoot);
        typeof(GenFilePaths).GetField("officialModsFolderPath", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, modsRoot);
        Run();
        RunEditorChecks();
        RunPsycastChecks();
        RunMenuChecks();
        RunPaletteChecks();
        RunCaravanChecks();
        RunIndividualExportChecks();
        RunEditExportChecks();
        RunExportFileChecks();
        RunDependencyChecks();
        RunWasterStructureChecks();
        RunXenotypeChecks();
        RunFacialChecks();
        RunBigSmallChecks();
        RunSmokeChecks();
        Console.WriteLine($"{checks} gear creator regression checks passed.");
    }

    private static void Check(bool result, string label)
    {
        if (!result) throw new InvalidOperationException(label);
        checks++;
        Console.WriteLine("PASS " + label);
    }

    private static FactionPawnRoleDraft Role() => new("guard", "Guard", "Guard", "GearSource", "", 1f);

    private static object ExportInfo(FactionPawnRoleDraft role, string name = "GearTest_Guard") => Info.GetConstructors()[0].Invoke(new object[]
    {
        role.id, role.pawnType, role.sourcePawnKindDefName, name, null, role.label, role.commonality,
        role.weaponTags, role.apparelTags, null, null, false, null, null, null, false, null,
        role.healthProfile, role, new XElement("PawnKindDef", new XElement("weaponTags", new XElement("li", "Original")),
            new XElement("apparelRequired", new XElement("li", "OriginalApparel")), new XElement("forceNormalGearQuality", "true")), false
    });

    private static Array Infos(params object[] values)
    {
        Array result = Array.CreateInstance(Info, values.Length);
        for (int i = 0; i < values.Length; i++) result.SetValue(values[i], i);
        return result;
    }

    private static XElement GearXml(FactionPawnRoleDraft role)
    {
        XElement result = XElement.Parse("<PawnKindDef><weaponTags><li>Original</li></weaponTags><apparelRequired><li>OriginalApparel</li></apparelRequired><forceNormalGearQuality>true</forceNormalGearQuality></PawnKindDef>");
        Call(Writer, "ApplyExactGear", result, ExportInfo(role));
        return result;
    }

    private static ThingDef Item(string name, bool apparel = false, bool material = false)
    {
        ThingDef def = (ThingDef)RuntimeHelpers.GetUninitializedObject(typeof(ThingDef));
        def.defName = name;
        def.label = name;
        def.category = ThingCategory.Item;
        def.thingClass = apparel ? typeof(Apparel) : typeof(ThingWithComps);
        def.equipmentType = apparel ? EquipmentType.None : EquipmentType.Primary;
        def.generateCommonality = 1f;
        def.generateAllowChance = 1f;
        def.comps = new List<CompProperties>();
        if (!apparel && !material) def.comps.Add(new CompProperties { compClass = typeof(CompEquippable) });
        def.tools = new List<Tool> { new Tool() };
        if (apparel) def.apparel = new ApparelProperties
        {
            layers = new List<ApparelLayerDef> { new ApparelLayerDef { defName = "TestShell", label = "Shell" } },
            bodyPartGroups = new List<BodyPartGroupDef>(), developmentalStageFilter = DevelopmentalStage.Adult
        };
        if (material) def.stuffProps = new StuffProperties { allowedInStuffGeneration = true, commonality = 1f, categories = new List<StuffCategoryDef>() };
        DefDatabase<ThingDef>.Add(def);
        return def;
    }

    private static List<string> Problems(FactionPawnRoleDraft role, PawnKindDef source) => ((IEnumerable<string>)Call(Mod.GetType("FactionExporterTool.PawnGearUtility"), "Problems", role, source)).ToList();

    private static ModContentPack Pack(string id)
    {
        ModContentPack pack = (ModContentPack)RuntimeHelpers.GetUninitializedObject(typeof(ModContentPack));
        typeof(ModContentPack).GetField("packageIdInt", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pack, id);
        typeof(ModContentPack).GetField("nameInt", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pack, id);
        typeof(ModContentPack).GetField("defs", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pack, new List<Def>());
        typeof(ModContentPack).GetField("rootDirInt", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(pack, new DirectoryInfo(Path.Combine(AppContext.BaseDirectory, "Mods")));
        return pack;
    }

    private static void Run()
    {
        ThingDef weapon = Item("GearTest_Weapon");
        ThingDef shirt = Item("GearTest_Shirt", apparel: true);
        ThingDef steel = Item("GearTest_Steel", material: true);
        StuffCategoryDef metal = new StuffCategoryDef { defName = "GearTest_Metal", label = "Metal" };
        steel.stuffProps.categories.Add(metal);
        shirt.stuffCategories = new List<StuffCategoryDef> { metal };
        weapon.stuffCategories = new List<StuffCategoryDef> { metal };
        BodyPartGroupDef torso = new BodyPartGroupDef { defName = "GearTest_Torso", label = "Torso" };
        shirt.apparel.bodyPartGroups.Add(torso);
        ApparelProperties.ResetStaticData();
        BodyDef body = new BodyDef { defName = "GearTest_Body" };
        body.AllParts.Add(new BodyPartRecord { groups = new List<BodyPartGroupDef> { torso } });
        DefDatabase<BodyDef>.Add(body);
        ThingDef race = (ThingDef)RuntimeHelpers.GetUninitializedObject(typeof(ThingDef));
        race.race = new RaceProperties { body = body, intelligence = Intelligence.Humanlike };
        typeof(RaceProperties).GetField("fleshType", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(race.race, new FleshTypeDef { isOrganic = true });
        PawnKindDef source = new PawnKindDef { defName = "GearSource", race = race };
        DefDatabase<PawnKindDef>.Add(source);
        FactionPawnRoleDraft role = Role();
        role.exactWeapon = role.exactApparel = true;
        role.weapon = new PawnGearDraft { thingDefName = weapon.defName, stuffDefName = steel.defName, quality = QualityCategory.Masterwork };
        role.apparel.Add(new PawnGearDraft { thingDefName = shirt.defName, stuffDefName = steel.defName, quality = QualityCategory.Good });
        role.weaponTags.Add("OriginalWeaponGroup");
        role.apparelTags.Add("OriginalClothingGroup");
        FactionExportDraft draft = new FactionExportDraft { templateKey = "Blank", outputDefName = "GearTest", pawnRolesInitialized = true };
        draft.roles.Add(role);

        XElement saved = (XElement)Call(Store, "ToXml", draft);
        FactionExportDraft restored = (FactionExportDraft)Call(Store, "FromXml", saved);
        FactionPawnRoleDraft restoredRole = restored.roles.Single();
        Check(saved.Attribute("version").Value == "12", "New equipment drafts use schema version 12");
        Check(restoredRole.exactWeapon && restoredRole.exactApparel, "Save/load retains independent equipment modes");
        Check(restoredRole.weapon.thingDefName == weapon.defName && restoredRole.weapon.stuffDefName == steel.defName && restoredRole.weapon.quality == QualityCategory.Masterwork, "Save/load retains weapon, material, and quality");
        Check(restoredRole.apparel.Single().thingDefName == shirt.defName && restoredRole.apparel.Single().quality == QualityCategory.Good, "Save/load retains selected apparel");
        Check(restoredRole.weaponTags.SequenceEqual(role.weaponTags) && restoredRole.apparelTags.SequenceEqual(role.apparelTags), "Exact mode preserves group choices for switching back");
        XElement old = new XElement(saved);
        old.SetAttributeValue("version", "8");
        old.Element("roles").Elements("li").Elements().Where(element => new[] { "exactWeapon", "exactApparel", "weapon", "apparel" }.Contains(element.Name.LocalName)).Remove();
        restored = (FactionExportDraft)Call(Store, "FromXml", old);
        Check(!restored.roles.Single().exactWeapon && !restored.roles.Single().exactApparel && restored.roles.Single().apparel.Count == 0, "Version 8 drafts keep group-based behavior without invented gear");

        XElement xml = GearXml(role);
        Check(xml.Element("weaponTags").Elements("li").Single().Value == "GearTest_Guard_ExactWeapon" && xml.Element("weaponTags").Attribute("Inherit").Value == "False", "Exact weapon replaces inherited weapon groups with one unique tag");
        Check(xml.Element("weaponStuffOverride").Value == steel.defName && xml.Element("forceWeaponQuality").Value == "Masterwork", "XML exports exact weapon material and quality");
        Check(xml.Element("apparelRequired").Elements("li").Single().Value == shirt.defName && xml.Element("apparelMoney").Value == "0~0", "XML replaces inherited apparel and disables random clothing budget");
        Check(xml.Element("specificApparelRequirements").Element("li").Element("stuff").Value == steel.defName && xml.Element("specificApparelRequirements").Element("li").Element("quality").Value == "Good", "XML exports apparel material and quality as structured entries");
        Check(xml.Element("forceNormalGearQuality").Value == "false", "Chosen quality overrides a source that forces normal gear");
        Check(!xml.Descendants().Attributes().Any(attribute => attribute.Name == "MayRequire"), "Selected equipment uses dependencies instead of optional XML entries");
        XmlDocument requirementXml = new XmlDocument(); requirementXml.LoadXml(xml.Element("specificApparelRequirements").Element("li").ToString());
        SpecificApparelRequirement requirement = DirectXmlToObject.ObjectFromXml<SpecificApparelRequirement>(requirementXml.DocumentElement, false);
        DirectXmlCrossRefLoader.ResolveAllWantedCrossReferences(FailMode.LogErrors);
        Check(requirement.ApparelDef == shirt && requirement.Stuff == steel && requirement.Quality == QualityCategory.Good, "Vanilla parses and resolves the generated apparel requirement");
        Check(XNode.DeepEquals(xml, GearXml(role)), "Repeated XML generation is deterministic");
        object snapshot = ExportInfo(role);
        role.weapon.thingDefName = "ChangedLater";
        Check(((PawnGearDraft)Info.GetProperty("Weapon").GetValue(snapshot)).thingDefName == weapon.defName, "Export snapshot does not retain mutable draft gear");
        role.weapon.thingDefName = weapon.defName;
        role.exactWeapon = role.exactApparel = false;
        XElement groupXml = GearXml(role);
        Check(groupXml.Element("weaponTags").Element("li").Value == "Original" && groupXml.Element("apparelRequired").Element("li").Value == "OriginalApparel", "Switching off exact mode preserves the original XML path");
        role.exactWeapon = role.exactApparel = true;

        XDocument patch = (XDocument)Call(Writer, "BuildGearPatchDocument", Infos(ExportInfo(role), ExportInfo(role, "GearTest_Second")));
        XmlDocument patchXml = new XmlDocument(); patchXml.LoadXml(patch.ToString());
        PatchOperation operation = DirectXmlToObject.ObjectFromXml<PatchOperation>(patchXml.DocumentElement.FirstChild, false);
        XmlDocument defs = new XmlDocument(); defs.LoadXml("<Defs><ThingDef><defName>GearTest_Weapon</defName></ThingDef><ThingDef><defName>Unrelated</defName><weaponTags><li>Existing</li></weaponTags></ThingDef></Defs>");
        Check(operation.Apply(defs), "Vanilla applies the generated gear PatchOperation sequence");
        Check(defs.SelectNodes("Defs/ThingDef[defName='GearTest_Weapon']/weaponTags/li").Count == 2, "One missing weaponTags container receives both role-specific tags");
        Check(defs.SelectSingleNode("Defs/ThingDef[defName='Unrelated']/weaponTags/li").InnerText == "Existing", "Weapon patch leaves unrelated definitions unchanged");
        Check((XDocument)Call(Writer, "BuildGearPatchDocument", Infos()) == null, "No gear patch is written without exact weapons");

        Check(Problems(role, source).Count == 0, "Compatible exact equipment passes validation");
        Type gearUtility = Mod.GetType("FactionExporterTool.PawnGearUtility");
        Check((bool)Call(gearUtility, "IsWieldableWeapon", weapon), "Normal equippable weapons are offered in the picker");
        weapon.destroyOnDrop = true;
        Check(!(bool)Call(gearUtility, "IsWieldableWeapon", weapon) && Problems(role, source).Any(), "Built-in weapons are excluded and diagnosed in saved drafts");
        weapon.destroyOnDrop = false;
        weapon.equipmentType = EquipmentType.None;
        Check(!(bool)Call(gearUtility, "IsWieldableWeapon", weapon), "Non-primary weapons are excluded");
        weapon.equipmentType = EquipmentType.Primary;
        weapon.comps.Clear();
        Check(!(bool)Call(gearUtility, "IsWieldableWeapon", weapon), "Weapons without an equippable component are excluded");
        weapon.comps.Add(new CompProperties { compClass = typeof(CompEquippable) });
        role.apparel.Add(role.apparel[0].Copy());
        Check(Problems(role, source).Any(message => message.Contains("cannot be worn with")), "Overlapping apparel blocks export");
        role.apparel.RemoveAt(1);
        role.weapon.stuffDefName = "MissingMaterial";
        Check(Problems(role, source).Any(message => message.Contains("material")), "Removed material is diagnosed");
        role.weapon.stuffDefName = steel.defName;
        role.weapon.thingDefName = "MissingWeapon";
        Check(Problems(role, source).Any(message => message.Contains("unavailable")), "Removed weapon is diagnosed");
        role.weapon.thingDefName = weapon.defName;
        source.pawnGroupDevelopmentStage = DevelopmentalStage.Child;
        Check(Problems(role, source).Any(message => message.Contains("life stage")), "Adult-only apparel is rejected for child pawns");
        source.pawnGroupDevelopmentStage = DevelopmentalStage.Adult;
        weapon.generateAllowChance = 0.5f;
        Check(Problems(role, source).Any(message => message.Contains("reliably")), "Probabilistic weapon generation cannot masquerade as exact equipment");
        weapon.generateAllowChance = 1f;
        role.weapon = new PawnGearDraft(); role.apparel.Clear();
        xml = GearXml(role);
        Check(!xml.Element("weaponTags").HasElements && !xml.Element("apparelRequired").HasElements, "Explicit empty selections export unarmed and no selected apparel");
        Check(xml.Element("weaponStuffOverride").Attribute("IsNull").Value == "True" && xml.Element("forceWeaponQuality").Attribute("IsNull").Value == "True", "Empty and automatic gear reset inherited material and quality overrides");

        weapon.modContentPack = Pack("geartest.weapons");
        shirt.modContentPack = Pack("geartest.apparel");
        steel.modContentPack = Pack("geartest.materials");
        role.weapon = new PawnGearDraft { thingDefName = weapon.defName, stuffDefName = steel.defName };
        role.apparel.Add(new PawnGearDraft { thingDefName = shirt.defName, stuffDefName = steel.defName });
        IEnumerable dependencies = (IEnumerable)Call(Writer, "GatherDependencies", draft, Infos(ExportInfo(role)),
            XDocument.Parse("<Defs><FactionDef /></Defs>"), XDocument.Parse("<Defs />"));
        string[] providerIds = dependencies.Cast<object>().Select(dependency => (string)dependency.GetType().GetProperty("PackageId").GetValue(dependency)).ToArray();
        Check(providerIds.Contains("geartest.weapons"), "Selected weapon contributes its provider dependency");
        Check(providerIds.Contains("geartest.apparel"), "Selected apparel contributes its provider dependency");
        Check(providerIds.Contains("geartest.materials"), "Selected material contributes its separate provider dependency");
        ModContentPack core = Pack("ludeon.rimworld");
        typeof(ModContentPack).GetField("official", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(core, true);
        core.foldersToLoadDescendingOrder = new List<string> { Path.Combine(AppContext.BaseDirectory, "Mods", "Core") };
        LoadedModManager.RunningModsListForReading.Add(core);
        XElement complete = (XElement)Call(Writer, "BuildPawnKindDefElement", draft, ExportInfo(role), null);
        Check(complete.Element("weaponTags").Element("li").Value.EndsWith("_ExactWeapon") && complete.Element("apparelRequired").Element("li").Value == shirt.defName, "Complete pawn export includes exact gear after template and other overrides");

        string exportRoot = Path.Combine(AppContext.BaseDirectory, "Mods", "Faction Exports");
        XDocument about = XDocument.Parse("<ModMetaData><name>Gear export fixture</name><packageId>factionexports.generated</packageId></ModMetaData>");
        XDocument manifest = XDocument.Parse("<FactionExporterToolDependencyManifest schemaVersion='1' />");
        XDocument factionDoc = XDocument.Parse("<Defs><FactionDef><defName>GearTest</defName></FactionDef></Defs>");
        XDocument pawnDoc = new XDocument(new XElement("Defs", complete));
        XDocument gearPatch = (XDocument)Call(Writer, "BuildGearPatchDocument", Infos(ExportInfo(role)));
        Call(Writer, "SaveExportPackage", Path.Combine(AppContext.BaseDirectory, "Mods"), exportRoot, "GearTest", about, manifest, factionDoc, pawnDoc, gearPatch);
        string patchPath = Path.Combine(exportRoot, "Patches", "GearTest_Gear.xml");
        Check(XNode.DeepEquals(XDocument.Load(patchPath), gearPatch), "Export writes the exact weapon patch inside its package");
        string retainedPath = Path.Combine(exportRoot, "Patches", "OtherFaction_Gear.xml");
        XDocument.Parse("<Patch />").Save(retainedPath);
        Call(Writer, "SaveExportPackage", Path.Combine(AppContext.BaseDirectory, "Mods"), exportRoot, "GearTest", about, manifest, factionDoc, pawnDoc, null);
        Check(!File.Exists(patchPath) && File.Exists(retainedPath), "Re-export without exact weapons removes only this faction's old gear patch");
    }
}
