using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using FactionExporterTool;
using RimWorld;
using Verse;

internal static partial class Program
{
    private static void RunXenotypeChecks()
    {
        var oldPacks = LoadedModManager.RunningModsListForReading.ToList();
        FieldInfo biotech = typeof(ModsConfig).GetField("biotechActive", BindingFlags.Static | BindingFlags.NonPublic);
        FieldInfo ideology = typeof(ModsConfig).GetField("ideologyActive", BindingFlags.Static | BindingFlags.NonPublic);
        FieldInfo installedBiotech = typeof(ModLister).GetField("biotechInstalled", BindingFlags.Static | BindingFlags.NonPublic);
        object oldBiotech = biotech.GetValue(null), oldIdeology = ideology.GetValue(null);
        object oldInstalledBiotech = installedBiotech.GetValue(null);
        var addedXenotypes = new List<XenotypeDef>();
        var addedKinds = new List<PawnKindDef>();
        MemeDef fixtureMeme = null;
        XenotypeDef Xeno(string name, bool combat = true)
        {
            XenotypeDef existing = DefDatabase<XenotypeDef>.GetNamedSilentFail(name);
            if (existing != null) return existing;
            var value = new XenotypeDef { defName = name, label = name, canGenerateAsCombatant = combat, genes = new List<GeneDef>() };
            DefDatabase<XenotypeDef>.Add(value);
            addedXenotypes.Add(value);
            return value;
        }
        XenotypeDef baseline = Xeno("Baseliner"), sanguophage = Xeno("Sanguophage"), fighter = Xeno("PolicyFighter"), peaceful = Xeno("PolicyPeaceful", false);
        XenotypeDef previousBaseline = XenotypeDefOf.Baseliner;
        XenotypeDefOf.Baseliner = baseline;
        var oldGenes = sanguophage.genes;
        var fixtureGene = new GeneDef { defName = "PolicyViolentRestriction", disabledWorkTags = WorkTags.Violent };
        sanguophage.genes = new List<GeneDef> { fixtureGene };
        string coreRoot = Path.Combine(AppContext.BaseDirectory, "Mods", "Core");
        string xmlPath = Path.Combine(coreRoot, "Defs", "XenotypePolicyFixture.xml");
        if (File.Exists(xmlPath)) throw new InvalidOperationException("Xenotype fixture path is already occupied.");
        Directory.CreateDirectory(Path.GetDirectoryName(xmlPath));
        XDocument.Parse("<Defs><PawnKindDef Name='PolicyParent' Abstract='True'><useFactionXenotypes>false</useFactionXenotypes><xenotypeSet><xenotypeChances><Sanguophage>999</Sanguophage><PolicyMissing MayRequire='absent.policyfixture'>1</PolicyMissing></xenotypeChances></xenotypeSet></PawnKindDef><PawnKindDef ParentName='PolicyParent'><defName>PolicyInherited</defName><race>Human</race></PawnKindDef><PawnKindDef><defName>PolicyMixed</defName><race>Human</race><useFactionXenotypes>true</useFactionXenotypes><xenotypeSet><xenotypeChances><Sanguophage>0.4</Sanguophage></xenotypeChances></xenotypeSet></PawnKindDef><PawnKindDef><defName>PolicyRemoved</defName><race>Human</race><useFactionXenotypes>false</useFactionXenotypes><xenotypeSet><xenotypeChances><PolicyMissing>0.5</PolicyMissing></xenotypeChances></xenotypeSet></PawnKindDef></Defs>").Save(xmlPath);
        try
        {
            biotech.SetValue(null, true);
            installedBiotech.SetValue(null, true);
            ideology.SetValue(null, false);
            LoadedModManager.RunningModsListForReading.Clear();
            ModContentPack core = null, bio = null;
            foreach (string name in new[] { "Core", "Biotech" })
            {
                ModContentPack pack = Pack(name == "Core" ? "ludeon.rimworld" : "ludeon.rimworld.biotech");
                string root = Path.Combine(@"C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Data", name);
                Set(pack, "official", true);
                Set(pack, "rootDirInt", new DirectoryInfo(root));
                pack.foldersToLoadDescendingOrder = name == "Core" ? new List<string> { coreRoot, root } : new List<string> { root };
                LoadedModManager.RunningModsListForReading.Add(pack);
                if (name == "Core") core = pack; else bio = pack;
            }
            PawnKindDef Kind(string name, ModContentPack pack)
            {
                var value = new PawnKindDef { defName = name, label = name, race = DefDatabase<PawnKindDef>.GetNamed("GearSource").race,
                    modContentPack = pack, fixedGender = Gender.Male };
                DefDatabase<PawnKindDef>.Add(value);
                addedKinds.Add(value);
                return value;
            }
            Kind("Sanguophage", bio);
            Kind("PolicyInherited", core);
            Kind("PolicyMixed", core);
            Kind("PolicyRemoved", core);
            RunWeaponXenotypeChecks();
            var draft = new FactionExportDraft { templateKey = "Blank", outputDefName = "PolicyFaction", pawnRolesInitialized = true };
            draft.xenotypeChances.Add(new XenotypeChanceDraft("Baseliner", 1f));
            var role = new FactionPawnRoleDraft("policy", "Policy", "Guard", "Sanguophage", "", 1f);
            draft.roles.Add(role);
            Type validator = Mod.GetType("FactionExporterTool.FactionDraftValidator");
            Type editorType = typeof(FactionExporterWindow).GetNestedType("PawnKindEditorWindow", BindingFlags.NonPublic);
            object editor = RuntimeHelpers.GetUninitializedObject(editorType);
            Set(editor, "faction", draft);
            Set(editor, "role", role);
            MethodInfo previewChoice = editorType.GetMethod("PreviewXenotypeName", BindingFlags.Instance | BindingFlags.NonPublic);
            string Preview(int seed)
            {
                Set(editor, "previewSeed", seed);
                return (string)previewChoice.Invoke(editor, null);
            }
            List<XenotypeChanceDraft> Chances() => ((IEnumerable<XenotypeChanceDraft>)Call(Writer, "EffectiveRoleXenotypeChances", draft, role)).ToList();
            List<XenotypeDef> Possible() => (List<XenotypeDef>)Call(validator, "PossibleRoleXenotypes", draft, role);
            object InfoForRole() => role.sourcePawnKindDefName == "GearSource" ? ExportInfo(role)
                : ((IEnumerable)Call(Writer, "BuildRolePawnKindExports", draft)).Cast<object>().First();
            XElement ExportRules()
            {
                object info = InfoForRole();
                XElement result = new XElement((XElement)Info.GetProperty("SourceElement").GetValue(info));
                Call(Writer, "SetPawnKindXenotypeBehavior", result, draft, info);
                return result;
            }
            XenotypeSet SetFor(IEnumerable<XenotypeChanceDraft> choices)
            {
                var set = new XenotypeSet();
                Set(set, "xenotypeChances", choices.Select(choice => new XenotypeChance(DefDatabase<XenotypeDef>.GetNamed(choice.xenotypeDefName), choice.chance)).ToList());
                return set;
            }
            void MatchesNative(string label)
            {
                XElement xml = ExportRules();
                var kind = new PawnKindDef { useFactionXenotypes = xml.Element("useFactionXenotypes") == null || bool.Parse(xml.Element("useFactionXenotypes").Value) };
                var choices = xml.Element("xenotypeSet")?.Element("xenotypeChances")?.Elements()
                    .Select(node => new XenotypeChanceDraft(node.Name.LocalName, float.Parse(node.Value, System.Globalization.CultureInfo.InvariantCulture)))
                    ?? Enumerable.Empty<XenotypeChanceDraft>();
                kind.xenotypeSet = SetFor(choices);
                var faction = new FactionDef { xenotypeSet = SetFor(draft.xenotypeChances) };
                Faction factionInstance = null;
                if ((bool)ideology.GetValue(null))
                {
                    factionInstance = (Faction)RuntimeHelpers.GetUninitializedObject(typeof(Faction));
                    factionInstance.def = faction;
                    factionInstance.ideos = (FactionIdeosTracker)RuntimeHelpers.GetUninitializedObject(typeof(FactionIdeosTracker));
                    var ideo = (Ideo)RuntimeHelpers.GetUninitializedObject(typeof(Ideo));
                    ideo.memes = draft.requiredMemeDefNames.Select(name => DefDatabase<MemeDef>.GetNamed(name)).ToList();
                    Set(factionInstance.ideos, "primaryIdeo", ideo);
                }
                Dictionary<XenotypeDef, float> native = PawnGenerator.XenotypesAvailableFor(kind, faction, factionInstance).ToDictionary(item => item.Key, item => item.Value);
                if (FactionTechPreset.IsCombatPawnType(role.pawnType))
                    foreach (XenotypeDef def in native.Keys.Where(def => !def.canGenerateAsCombatant).ToList()) native.Remove(def);
                if (!native.Any()) native.Add(baseline, 1f);
                double total = native.Sum(item => (double)item.Value);
                var effective = Chances();
                Check(effective.Count == native.Count && effective.All(choice => native.TryGetValue(DefDatabase<XenotypeDef>.GetNamed(choice.xenotypeDefName), out float weight)
                    && Math.Abs(choice.chance - weight / total) < 0.00001), label);
            }

            Check(ExportRules().Element("useFactionXenotypes").Value == "false" && ExportRules().Descendants("Sanguophage").Single().Value == "999",
                "Official Sanguophage export retains its native xenotype policy");
            Check(Chances().Single().xenotypeDefName == "Sanguophage" && Preview(1) == "Sanguophage",
                "A Sanguophage template previews its own xenotype despite a Baseliner faction pool");
            Check(Possible().SequenceEqual(new[] { sanguophage })
                && ((List<XenotypeDef>)Call(validator, "VpePossibleRoleXenotypes", draft, role)).SequenceEqual(new[] { sanguophage }),
                "Feasibility and psycast eligibility use the preserved template pool");
            var options = ((IEnumerable)Call(validator, "EffectiveXenotypeOptions", draft, role, 24f, 24f)).Cast<object>().ToList();
            Check(options.Count == 1 && ((WorkTags)options[0].GetType().GetProperty("DisabledTags").GetValue(options[0]) & WorkTags.Violent) != 0,
                "Feasibility checks the actual template xenotype's gene restrictions");
            MatchesNative("The shared Sanguophage pool agrees with the installed game's selector");
            role.sourcePawnKindDefName = "PolicyInherited";
            Check(Chances().Single().xenotypeDefName == "Sanguophage" && !ExportRules().Descendants("PolicyMissing").Any(),
                "Inherited official xenotype pools respect inactive optional providers");
            MatchesNative("Inherited template selection agrees with native XML rules");

            role.overrideXenotypes = true;
            role.allowedXenotypeDefNames.Add("Baseliner");
            Check(Preview(2) == "Baseliner" && Possible().SequenceEqual(new[] { baseline }),
                "An explicit pawnkind override replaces the template pool consistently");
            MatchesNative("Explicit overrides agree with the native exported pool");
            role.overrideXenotypes = false;
            role.allowedXenotypeDefNames.Clear();
            role.pawnType = "Villager";
            role.sourcePawnKindDefName = "GearSource";
            draft.xenotypeChances.Clear();
            draft.xenotypeChances.Add(new XenotypeChanceDraft("PolicyFighter", .75f));
            draft.xenotypeChances.Add(new XenotypeChanceDraft("Baseliner", .25f));
            Check(ExportRules().Element("useFactionXenotypes").Value == "true" && Possible().ToHashSet().SetEquals(new[] { fighter, baseline }),
                "Faction-based pawnkinds share their faction pool with preview and validation");
            MatchesNative("Faction-based selection agrees with native rules and implicit Baseliner chance");
            int fighterCount = Enumerable.Range(0, 400).Count(seed => Preview(seed) == "PolicyFighter");
            Check(fighterCount > 260 && fighterCount < 340 && Preview(8) == Preview(8),
                "Preview samples follow xenotype weights and remain stable for one seed");
            Rand.PushState(731);
            float expected;
            try { expected = Rand.Value; }
            finally { Rand.PopState(); }
            Rand.PushState(731);
            try { _ = Preview(42); Check(Rand.Value == expected, "Resolving a preview xenotype leaves the game random state unchanged"); }
            finally { Rand.PopState(); }

            draft.xenotypeChances.Clear();
            draft.xenotypeChances.Add(new XenotypeChanceDraft("PolicyFighter", .1f));
            draft.xenotypeChances.Add(new XenotypeChanceDraft("Sanguophage", .9f));
            Check(Chances().All(chance => chance.xenotypeDefName != "Baseliner"),
                "Native float rounding does not introduce an extra Baseliner choice in a full pool");
            MatchesNative("A complete percentage pool agrees with native Baseliner remainder calculation");
            role.sourcePawnKindDefName = "PolicyMixed";
            draft.xenotypeChances.Clear();
            draft.xenotypeChances.Add(new XenotypeChanceDraft("PolicyFighter", .5f));
            draft.xenotypeChances.Add(new XenotypeChanceDraft("Baseliner", .5f));
            Check(Chances().Count == 3 && Math.Abs(Chances().Single(choice => choice.xenotypeDefName == "Baseliner").chance - .1f) < .00001f,
                "Template and faction pools combine before calculating the Baseliner remainder");
            MatchesNative("A mixed faction/template pool agrees with the installed game's additive rules");

            role.sourcePawnKindDefName = "GearSource";
            role.pawnType = "Guard";
            draft.xenotypeChances.Clear();
            draft.xenotypeChances.Add(new XenotypeChanceDraft("PolicyPeaceful", .8f));
            draft.xenotypeChances.Add(new XenotypeChanceDraft("Baseliner", .2f));
            Check(Chances().Single().xenotypeDefName == "Baseliner" && Preview(4) == "Baseliner" && Possible().SequenceEqual(new[] { baseline }),
                "Combat previews use the combat-capable pool written by the exporter");
            MatchesNative("Combat filtering agrees with the native exported selection");

            ideology.SetValue(null, true);
            fixtureMeme = new MemeDef { defName = "PolicyMeme", label = "Policy meme", category = MemeCategory.Normal,
                randomizationSelectionWeightFactor = 1f, xenotypeSet = SetFor(new[] { new XenotypeChanceDraft("PolicyFighter", .25f) }) };
            DefDatabase<MemeDef>.Add(fixtureMeme);
            draft.requiredMemeDefNames.Add(fixtureMeme.defName);
            draft.xenotypeChances.Clear();
            draft.xenotypeChances.Add(new XenotypeChanceDraft("Baseliner", 1f));
            role.sourcePawnKindDefName = "Sanguophage";
            Check(Chances().Select(chance => chance.xenotypeDefName).ToHashSet().SetEquals(new[] { "Sanguophage", "PolicyFighter" })
                && Possible().ToHashSet().SetEquals(new[] { sanguophage, fighter }),
                "Required ideology additions are considered even when a template does not use faction xenotypes");
            MatchesNative("Preserved templates plus required ideology agree with native selection");
            role.overrideXenotypes = true;
            role.allowedXenotypeDefNames.Add("Baseliner");
            Check(Math.Abs(Chances().Single(chance => chance.xenotypeDefName == "PolicyFighter").chance - .25f) < .00001f,
                "Pawnkind overrides still account for native ideology additions");
            MatchesNative("Overridden pawnkind pools plus ideology agree with native selection");
            draft.requiredMemeDefNames.Clear();
            draft.allowedMemeDefNames.Add(fixtureMeme.defName);
            Check(Possible().ToHashSet().SetEquals(new[] { fighter, baseline }),
                "Feasibility also includes xenotypes from eligible future ideology choices");
            ideology.SetValue(null, false);
            Check(Chances().Single().xenotypeDefName == "Baseliner" && Possible().SequenceEqual(new[] { baseline }),
                "Disabled Ideology leaves saved ideology choices dormant");
            role.overrideXenotypes = false;
            role.allowedXenotypeDefNames.Clear();

            role.sourcePawnKindDefName = "PolicyRemoved";
            var issueType = Mod.GetType("FactionExporterTool.FactionValidationIssue");
            var issues = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(issueType));
            Call(validator, "ValidateRoleXenotypes", issues, draft, role, "Policy");
            Check(issues.Cast<object>().Any(issue => (string)issueType.GetProperty("Code").GetValue(issue) == "pawn.xenotype.template_missing"),
                "A removed xenotype in a preserved template blocks export with a specific error");

            role.sourcePawnKindDefName = "Sanguophage";
            var sample = (Pawn)Call(Mod.GetType("FactionExporterTool.MenuSample"), "Create", DefDatabase<PawnKindDef>.GetNamed("Sanguophage"), sanguophage, 971);
            Check(Current.Game == null && sample.genes.Xenotype == sanguophage && sample.genes.Endogenes.Any(gene => gene.def == fixtureGene)
                && sample.ageTracker.CurLifeStageIndex == 1 && !sample.Spawned,
                "The resolved xenotype works with the existing detached menu sample initialization");
            Call(Mod.GetType("FactionExporterTool.MenuSample"), "ClearGear", sample);
            Call(Mod.GetType("FactionExporterTool.BigSmallPreview"), "Release", sample);
            biotech.SetValue(null, false);
            Check(Chances().Count == 0 && Preview(3) == null && Possible().Count == 0,
                "Preview and xenotype validation remain dormant without Biotech");
        }
        finally
        {
            sanguophage.genes = oldGenes;
            XenotypeDefOf.Baseliner = previousBaseline;
            foreach (PawnKindDef kind in addedKinds) Call(typeof(DefDatabase<PawnKindDef>), "Remove", kind);
            if (fixtureMeme != null) Call(typeof(DefDatabase<MemeDef>), "Remove", fixtureMeme);
            foreach (XenotypeDef xeno in addedXenotypes) Call(typeof(DefDatabase<XenotypeDef>), "Remove", xeno);
            biotech.SetValue(null, oldBiotech);
            installedBiotech.SetValue(null, oldInstalledBiotech);
            ideology.SetValue(null, oldIdeology);
            LoadedModManager.RunningModsListForReading.Clear();
            LoadedModManager.RunningModsListForReading.AddRange(oldPacks);
            File.Delete(xmlPath);
        }
    }
}
