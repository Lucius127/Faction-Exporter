using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using FactionExporterTool;
using RimWorld;
using Verse;

internal static partial class Program
{
    private static void RunWeaponXenotypeChecks()
    {
        string data = @"C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Data";
        XElement pigskinXml = XDocument.Load(Path.Combine(data, "Biotech", "Defs", "GeneDefs", "XenotypeDefs.xml"))
            .Root.Elements("XenotypeDef").Single(node => (string)node.Element("defName") == "Pigskin");
        XElement sniperXml = XDocument.Load(Path.Combine(data, "Core", "Defs", "ThingDefs_Misc", "Weapons", "RangedIndustrial.xml"))
            .Root.Elements("ThingDef").Single(node => (string)node.Element("defName") == "Gun_SniperRifle");
        var classes = new Dictionary<string, WeaponClassDef>();
        WeaponClassDef Class(string name)
        {
            if (!classes.TryGetValue(name, out WeaponClassDef value))
                classes.Add(name, value = new WeaponClassDef { defName = name, label = name });
            return value;
        }
        var pigskin = new XenotypeDef { defName = "WeaponWarningPigskin", label = (string)pigskinXml.Element("label"),
            genes = new List<GeneDef>(), canGenerateAsCombatant = true,
            forbiddenWeaponClasses = pigskinXml.Element("forbiddenWeaponClasses").Elements("li").Select(node => Class(node.Value)).ToList() };
        DefDatabase<XenotypeDef>.Add(pigskin);
        ThingDef sniper = Item("WeaponWarningSniper"), alternative = Item("WeaponWarningAlternative");
        sniper.label = "sniper rifle";
        sniper.weaponClasses = sniperXml.Element("weaponClasses").Elements("li").Select(node => Class(node.Value)).ToList();
        sniper.weaponTags = new List<string> { "WeaponWarningGroup" };
        alternative.weaponTags = new List<string> { "WeaponWarningOther" };
        var role = Role();
        role.label = "Pigskin guard";
        role.exactWeapon = true;
        role.weapon.thingDefName = sniper.defName;
        var draft = new FactionExportDraft { templateKey = "Blank", outputDefName = "WeaponWarningFaction", pawnRolesInitialized = true };
        draft.roles.Add(role);
        draft.xenotypeChances.Add(new XenotypeChanceDraft(pigskin.defName, 1f));
        Type validator = Mod.GetType("FactionExporterTool.FactionDraftValidator");
        Type issueType = Mod.GetType("FactionExporterTool.FactionValidationIssue");
        Type resultType = Mod.GetType("FactionExporterTool.FactionValidationResult");
        Type editorType = typeof(FactionExporterWindow);
        BindingFlags binding = BindingFlags.Instance | BindingFlags.NonPublic;
        object owner = RuntimeHelpers.GetUninitializedObject(editorType);
        Set(owner, "draft", draft);
        MethodInfo validateEditor = editorType.GetMethod("CurrentValidation", binding);
        object editorScope = Enum.Parse(validateEditor.GetParameters()[0].ParameterType, "Editor");
        object fullScope = Enum.Parse(validateEditor.GetParameters()[0].ParameterType, "Full");
        string Property(object issue, string name) => issueType.GetProperty(name).GetValue(issue)?.ToString();
        List<object> Warnings(object result) => ((IEnumerable)resultType.GetProperty("Issues").GetValue(result)).Cast<object>()
            .Where(issue => Property(issue, "Code") == "pawn.weapon.xenotype_unarmed").ToList();
        IList Issues()
        {
            var issues = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(issueType));
            Call(validator, "ValidateRoleWeaponXenotypes", issues, draft, role,
                DefDatabase<PawnKindDef>.GetNamedSilentFail(role.sourcePawnKindDefName), role.label);
            return issues;
        }
        FieldInfo biotech = typeof(ModsConfig).GetField("biotechActive", BindingFlags.Static | BindingFlags.NonPublic);
        FieldInfo ideology = typeof(ModsConfig).GetField("ideologyActive", BindingFlags.Static | BindingFlags.NonPublic);
        object oldBiotech = biotech.GetValue(null), oldIdeology = ideology.GetValue(null);
        XenotypeDef inherited = DefDatabase<XenotypeDef>.GetNamed("Sanguophage");
        var oldForbidden = inherited.forbiddenWeaponClasses;
        MemeDef meme = null;
        try
        {
            Pawn pawn = (Pawn)RuntimeHelpers.GetUninitializedObject(typeof(Pawn));
            pawn.genes = new Pawn_GeneTracker(pawn);
            Set(pawn.genes, "xenotype", pigskin);
            Check((float)Call(typeof(PawnWeaponGenerator), "GetWeaponCommonalityFromXenotype", pawn, new ThingStuffPair { thing = sniper }) == 0f
                && (float)Call(typeof(PawnWeaponGenerator), "GetWeaponCommonalityFromXenotype", pawn, new ThingStuffPair { thing = alternative }) == 1f,
                "Installed Pigskin and sniper definitions reproduce the native starting-weapon exclusion");

            var warnings = Warnings(validateEditor.Invoke(owner, new[] { editorScope }));
            Check(warnings.Count == 1 && Property(warnings[0], "Severity") == "Warning"
                && Property(warnings[0], "RoleId") == role.id && Property(warnings[0], "Field") == "weapon"
                && Property(warnings[0], "Message").Contains(role.label)
                && Property(warnings[0], "Message").Contains("pigskin pawns may spawn unarmed"),
                "The pawn editor identifies the affected role and xenotype with an unarmed warning");
            Check(Warnings(validateEditor.Invoke(owner, new[] { fullScope })).Count == 1,
                "Full export validation includes the same starting-weapon warning");
            object warningResult = Activator.CreateInstance(resultType, new object[] { Issues() });
            Check((bool)resultType.GetProperty("CanExport").GetValue(warningResult),
                "The xenotype starting-weapon warning does not disable export");

            Type pawnEditorType = editorType.GetNestedType("PawnKindEditorWindow", BindingFlags.NonPublic);
            object pawnEditor = RuntimeHelpers.GetUninitializedObject(pawnEditorType);
            Set(pawnEditor, "owner", owner);
            Set(pawnEditor, "faction", draft);
            Set(pawnEditor, "role", role);
            MethodInfo changed = pawnEditorType.GetMethod("Changed", binding);
            changed.Invoke(pawnEditor, new object[] { (Action)(() => role.alternateWeaponDefNames.Add(alternative.defName)) });
            Check(Warnings(validateEditor.Invoke(owner, new[] { editorScope })).Count == 0,
                "Adding a compatible alternative through the gear callback clears the cached warning");
            changed.Invoke(pawnEditor, new object[] { (Action)(() => role.alternateWeaponDefNames.Clear()) });
            Check(Warnings(validateEditor.Invoke(owner, new[] { editorScope })).Count == 1,
                "Removing the compatible alternative restores the warning");

            draft.xenotypeChances[0].chance = .5f;
            draft.xenotypeChances.Add(new XenotypeChanceDraft("Baseliner", .5f));
            Check(Issues().Count == 1, "Mixed xenotype pools warn only for the restricted xenotype");
            draft.xenotypeChances[0].chance = 0f;
            draft.xenotypeChances[1].chance = 1f;
            Check(Issues().Count == 0, "Zero-chance xenotypes do not produce starting-weapon warnings");
            draft.xenotypeChances[0].chance = 1f;
            draft.xenotypeChances.RemoveAt(1);
            role.overrideXenotypes = true;
            role.allowedXenotypeDefNames.Add("Baseliner");
            Check(Issues().Count == 0, "A compatible pawnkind override supersedes a restricted faction pool");

            var set = new XenotypeSet();
            Set(set, "xenotypeChances", new List<XenotypeChance> { new XenotypeChance(pigskin, .5f) });
            meme = new MemeDef { defName = "WeaponWarningMeme", category = MemeCategory.Normal,
                randomizationSelectionWeightFactor = 1f, xenotypeSet = set };
            DefDatabase<MemeDef>.Add(meme);
            draft.allowedMemeDefNames.Add(meme.defName);
            ideology.SetValue(null, true);
            Check(Issues().Count == 1, "Possible ideology xenotypes also receive the starting-weapon warning");
            ideology.SetValue(null, false);
            Check(Issues().Count == 0, "Dormant ideology choices do not produce weapon warnings");
            role.overrideXenotypes = false;
            role.allowedXenotypeDefNames.Clear();

            role.exactWeapon = false;
            role.weaponTags.Add("WeaponWarningGroup");
            Check(Issues().Count == 1 && Property(Issues()[0], "Field") == "weaponTags",
                "Weapon groups warn when every matching weapon is excluded by the xenotype");
            alternative.weaponTags.Add("WeaponWarningGroup");
            Check(Issues().Count == 0, "A compatible group weapon avoids the unarmed warning");
            alternative.generateAllowChance = 0f;
            Check(Issues().Count == 1, "A group weapon that cannot generate does not hide the warning");
            alternative.generateAllowChance = 1f;
            role.weaponTags.Clear();
            Check(Issues().Count == 0, "An intentionally empty weapon group selection is not a xenotype conflict");
            role.exactWeapon = true;
            role.weapon.thingDefName = string.Empty;
            Check(Issues().Count == 0, "An intentionally unarmed exact loadout has no xenotype warning");
            role.weapon.thingDefName = "WeaponWarningRemoved";
            Check(Issues().Count == 0, "Missing weapon definitions are left to the existing missing-equipment error");
            role.weapon.thingDefName = sniper.defName;

            draft.xenotypeChances.Clear();
            draft.xenotypeChances.Add(new XenotypeChanceDraft("Baseliner", 1f));
            role.sourcePawnKindDefName = "PolicyInherited";
            inherited.forbiddenWeaponClasses = pigskin.forbiddenWeaponClasses;
            Check(Issues().Count == 1 && Property(Issues()[0], "Message").Contains("Sanguophage pawns"),
                "Inherited official pawnkind xenotypes are checked even with a compatible faction pool");
            biotech.SetValue(null, false);
            Check(Issues().Count == 0, "The starting-weapon warning is inactive without Biotech");
        }
        finally
        {
            inherited.forbiddenWeaponClasses = oldForbidden;
            biotech.SetValue(null, oldBiotech);
            ideology.SetValue(null, oldIdeology);
            if (meme != null) Call(typeof(DefDatabase<MemeDef>), "Remove", meme);
            Call(typeof(DefDatabase<ThingDef>), "Remove", sniper);
            Call(typeof(DefDatabase<ThingDef>), "Remove", alternative);
            Call(typeof(DefDatabase<XenotypeDef>), "Remove", pigskin);
        }
    }
}
