using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml;
using System.Xml.Linq;
using FactionExporterTool;
using RimWorld;
using UnityEngine;
using Verse;

internal static partial class Program
{
    private static void RunPsycastChecks()
    {
        AbilityCategoryDef selected = new AbilityCategoryDef { defName = "GearTest_SelectedPath" };
        AbilityCategoryDef other = new AbilityCategoryDef { defName = "GearTest_OtherPath" };
        DefDatabase<AbilityCategoryDef>.Add(selected);
        DefDatabase<AbilityCategoryDef>.Add(other);
        AbilityDef ability = (AbilityDef)RuntimeHelpers.GetUninitializedObject(typeof(AbilityDef));
        ability.defName = "GearTest_Psycast";
        ability.label = "Test psycast";
        ability.abilityClass = typeof(Psycast);
        ability.category = selected;
        ability.level = 1;
        DefDatabase<AbilityDef>.Add(ability);
        FactionPawnRoleDraft role = Role();
        role.psycastProfile = PawnRolePsycastProfile.Custom;
        role.psycastPsylinkLevel = 2;
        role.psycastPathCategoryDefNames.Add(selected.defName);
        role.psycastAbilityDefNames.Add(ability.defName);
        Type issueType = Mod.GetType("FactionExporterTool.FactionValidationIssue");
        IList issues = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(issueType));
        void Validate()
        {
            issues.Clear();
            Call(Mod.GetType("FactionExporterTool.FactionDraftValidator"), "ValidateRolePsycasts", issues, new FactionExportDraft(), role, "Test pawn");
        }
        Validate();
        Check(issues.Count == 0, "Selected psycasts within a selected path pass validation");
        role.psycastPathCategoryDefNames[0] = other.defName;
        Validate();
        Check(issues.Cast<object>().Any(issue => (string)issueType.GetProperty("Code").GetValue(issue) == "pawn.psycast.ability.path"),
            "Changing paths diagnoses retained abilities from a different path");
        role.psycastPathCategoryDefNames.Clear();
        Validate();
        Check(issues.Count == 0, "Standalone Royalty ability selections remain supported without a path filter");
    }

    private static void RunEditorChecks()
    {
        Type gearUtility = Mod.GetType("FactionExporterTool.PawnGearUtility");
        FactionPawnRoleDraft role = Role();
        role.exactWeapon = true;
        role.weapon = new PawnGearDraft { thingDefName = "GearTest_Weapon", quality = QualityCategory.Excellent };
        ThingDef alternate = Item("GearTest_Alternate");
        alternate.modContentPack = Pack("geartest.alternate");
        role.alternateWeaponDefNames.Add(alternate.defName);
        FactionExportDraft draft = new FactionExportDraft { templateKey = "Blank", outputDefName = "PoolTest", pawnRolesInitialized = true,
            apparelColor = new Color(0.2f, 0.4f, 0.7f) };
        draft.roles.Add(role);
        XElement saved = (XElement)Call(Store, "ToXml", draft);
        FactionExportDraft restored = (FactionExportDraft)Call(Store, "FromXml", saved);
        Check(restored.roles.Single().alternateWeaponDefNames.SequenceEqual(role.alternateWeaponDefNames)
            && restored.roles.Single().weapon.quality == QualityCategory.Excellent, "Draft round-trip retains weapon alternatives and shared quality");
        Check(restored.apparelColor == draft.apparelColor, "Draft round-trip retains faction apparel color");
        XElement legacy = new XElement(saved);
        legacy.SetAttributeValue("version", "9");
        legacy.Element("apparelColor").Remove();
        legacy.Element("roles").Elements("li").Elements("alternateWeaponDefNames").Remove();
        FactionExportDraft legacyDraft = (FactionExportDraft)Call(Store, "FromXml", legacy);
        Check(legacyDraft.apparelColor == null && legacyDraft.roles.Single().alternateWeaponDefNames.Count == 0
            && legacyDraft.roles.Single().weapon.thingDefName == role.weapon.thingDefName, "Version 9 keeps its original single weapon and inherited apparel color");

        object snapshot = ExportInfo(role);
        role.alternateWeaponDefNames.Clear();
        Check(((IReadOnlyList<string>)Info.GetProperty("WeaponDefNames").GetValue(snapshot)).Count == 2,
            "Export snapshots retain weapon pools independently of later edits");
        role.alternateWeaponDefNames.Add(alternate.defName);
        XDocument patch = (XDocument)Call(Writer, "BuildGearPatchDocument", Infos(ExportInfo(role)));
        XmlDocument patchXml = new XmlDocument(); patchXml.LoadXml(patch.ToString());
        PatchOperation operation = DirectXmlToObject.ObjectFromXml<PatchOperation>(patchXml.DocumentElement.FirstChild, false);
        XmlDocument defs = new XmlDocument();
        defs.LoadXml("<Defs><ThingDef><defName>GearTest_Weapon</defName></ThingDef><ThingDef><defName>GearTest_Alternate</defName><weaponTags><li>Original</li></weaponTags></ThingDef></Defs>");
        Check(operation.Apply(defs), "Native patch operations accept a multi-weapon pool");
        string poolTag = GearXml(role).Element("weaponTags").Element("li").Value;
        Check(defs.SelectNodes("Defs/ThingDef/weaponTags/li[text()='" + poolTag + "']").Count == 2
            && defs.SelectSingleNode("Defs/ThingDef[defName='GearTest_Alternate']/weaponTags/li").InnerText == "Original",
            "All alternatives receive the pool tag while existing weapon tags survive");
        Check(Problems(role, DefDatabase<PawnKindDef>.GetNamed("GearSource")).Count == 0, "Mixed material and fixed-material weapons allow Automatic material");
        role.weapon.stuffDefName = "GearTest_Steel";
        Check(Problems(role, DefDatabase<PawnKindDef>.GetNamed("GearSource")).Any(problem => problem.Contains("does not use a material")),
            "A shared material cannot silently exclude an incompatible weapon from the pool");
        Check(!((IEnumerable<ThingDef>)Call(gearUtility, "WeaponMaterials", role)).Any(), "Material choices exclude materials that cannot serve every selected weapon");
        role.weapon.stuffDefName = string.Empty;
        role.alternateWeaponDefNames.Add("RemovedAlternative");
        Check(Problems(role, DefDatabase<PawnKindDef>.GetNamed("GearSource")).Any(problem => problem.Contains("RemovedAlternative")),
            "Missing alternative weapons are reported before export");
        role.alternateWeaponDefNames.Remove("RemovedAlternative");
        IEnumerable dependencies = (IEnumerable)Call(Writer, "GatherDependencies", draft, Infos(ExportInfo(role)),
            XDocument.Parse("<Defs><FactionDef /></Defs>"), XDocument.Parse("<Defs />"));
        Check(dependencies.Cast<object>().Any(value => (string)value.GetType().GetProperty("PackageId").GetValue(value) == "geartest.alternate"),
            "Alternative weapons contribute their provider dependencies");
        Call(gearUtility, "ToggleWeapon", role, "GearTest_Weapon");
        Check(role.weapon.thingDefName == alternate.defName && role.alternateWeaponDefNames.Count == 0
            && role.weapon.quality == QualityCategory.Excellent, "Removing the first weapon promotes an alternative without losing shared settings");
        Call(gearUtility, "ToggleWeapon", role, alternate.defName);
        Check(!GearXml(role).Element("weaponTags").HasElements, "Removing the last pool weapon exports an unarmed pawn");

        XElement colored = XElement.Parse("<PawnKindDef><apparelColor>(1, 0, 0)</apparelColor><specificApparelRequirements><li><color>(0, 1, 0)</color><colorGenerator Class='ColorGenerator_Single'><color>(0, 0, 1)</color></colorGenerator><quality>Good</quality></li></specificApparelRequirements></PawnKindDef>");
        Call(Writer, "ApplyApparelColor", colored, draft);
        Check(colored.Element("apparelColor").Value == "(1, 1, 1)"
            && !colored.Descendants("color").Any() && colored.Descendants("colorGenerator").Single().Attribute("Class").Value == "ColorGenerator_Options"
            && colored.Descendants("quality").Single().Value == "Good", "Clothing palette replaces source dyes while preserving other apparel requirements");
        XmlDocument colorXml = new XmlDocument(); colorXml.LoadXml(colored.ToString());
        PawnKindDef colorKind = DirectXmlToObject.ObjectFromXml<PawnKindDef>(colorXml.DocumentElement, false);
        Check(colorKind.specificApparelRequirements.Last().GetColor() == draft.apparelColor, "Native XML parser reads a single-color palette");
        draft.apparelColor = null;
        XElement unchanged = new XElement(colored);
        Call(Writer, "ApplyApparelColor", colored, draft);
        Check(XNode.DeepEquals(unchanged, colored), "Disabled faction color preserves source clothing colors");

        role.healthProfile = PawnRoleHealthProfile.Custom;
        role.augmentChance = 0f;
        role.augmentRequiredThingDefNames.AddRange(new[] { "GearTest_Implant", "GearTest_Implant" });
        ThingDef implant = Item("GearTest_Implant");
        implant.isTechHediff = true;
        implant.modContentPack = Pack("geartest.implants");
        XElement health = new XElement("PawnKindDef");
        Call(Writer, "AddHealthProfileOverrideIfNeeded", health, ExportInfo(role));
        Check(health.Element("techHediffsRequired").Elements("li").Count() == 2 && health.Element("techHediffsChance").Value == "0",
            "Specific bionics preserve requested quantities with optional implants disabled");
        restored = (FactionExportDraft)Call(Store, "FromXml", Call(Store, "ToXml", draft));
        Check(restored.roles.Single().augmentRequiredThingDefNames.Count == 2 && restored.roles.Single().augmentChance == 0f,
            "Specific bionics and quantities survive draft save/load");
        dependencies = (IEnumerable)Call(Writer, "GatherDependencies", draft, Infos(ExportInfo(role)),
            XDocument.Parse("<Defs><FactionDef /></Defs>"), new XDocument(new XElement("Defs", health)));
        Check(dependencies.Cast<object>().Any(value => (string)value.GetType().GetProperty("PackageId").GetValue(value) == "geartest.implants"),
            "Specific bionics contribute their provider dependency");

        Type sizing = Mod.GetType("FactionExporterTool.WindowSizing");
        Rect constrained = (Rect)Call(sizing, "Constrain", new Rect(1200f, 700f, 150f, 150f), new Vector2(940f, 560f), new Vector2(1440f, 900f));
        Check(constrained.width == 940f && constrained.height == 560f && constrained.xMax <= 1440f && constrained.yMax <= 900f,
            "Collapsed or edge-dragged windows recover to usable size within the screen");
        constrained = (Rect)Call(sizing, "Constrain", new Rect(500f, 500f, 150f, 150f), new Vector2(1000f, 560f), new Vector2(800f, 480f));
        Check(constrained.width == 780f && constrained.height == 460f && constrained.x >= 0 && constrained.y >= 0,
            "Minimum window sizes adapt to smaller screens");
        Window window = (Window)RuntimeHelpers.GetUninitializedObject(typeof(FactionExporterWindow));
        Call(sizing, "Configure", window, 940f, 560f);
        WindowResizer resizer = (WindowResizer)typeof(Window).GetField("resizer", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window);
        Check(resizer.minWindowSize == new Vector2(940f, 560f), "Native resize control receives the exporter minimum");

        FactionDef faction = new FactionDef { defName = "RegularHumanFaction", humanlikeFaction = true };
        Check((bool)Call(typeof(FactionExporterWindow), "IsFactionTemplate", faction), "Ordinary humanlike faction templates remain available");
        faction.hidden = true;
        Check(!(bool)Call(typeof(FactionExporterWindow), "IsFactionTemplate", faction), "Hidden specialty factions are excluded from templates");
        faction.hidden = false; faction.isPlayer = true;
        Check(!(bool)Call(typeof(FactionExporterWindow), "IsFactionTemplate", faction), "Player scenario factions are excluded from templates");
        faction.isPlayer = false; faction.humanlikeFaction = false;
        Check(!(bool)Call(typeof(FactionExporterWindow), "IsFactionTemplate", faction), "Nonhuman factions are excluded from templates");
        faction.humanlikeFaction = true;
        ThingDef animal = (ThingDef)RuntimeHelpers.GetUninitializedObject(typeof(ThingDef));
        animal.race = new RaceProperties { intelligence = Intelligence.Animal };
        faction.basicMemberKind = new PawnKindDef { race = animal };
        Check(!(bool)Call(typeof(FactionExporterWindow), "IsFactionTemplate", faction), "A nonhuman basic member cannot bypass humanlike template filtering");
    }
}
