using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;

internal static partial class Program
{
    private static void RunBigSmallChecks()
    {
        const string folder = @"C:\Program Files (x86)\Steam\steamapps\workshop\content\294100\2925432336\1.6\Base\Assemblies";
        if (!File.Exists(Path.Combine(folder, "BigAndSmall.dll")))
        {
            Console.WriteLine("SKIP Big and Small integration checks: its installed assembly is unavailable.");
            return;
        }
        ResolveEventHandler resolver = (_, request) =>
        {
            string name = new AssemblyName(request.Name).Name;
            if (name.StartsWith("UnityEngine")) return typeof(UnityEngine.Vector3).Assembly;
            string path = Path.Combine(folder, name + ".dll");
            return File.Exists(path) ? Assembly.LoadFrom(path) : null;
        };
        AppDomain.CurrentDomain.AssemblyResolve += resolver;
        FieldInfo biotech = AccessTools.Field(typeof(ModsConfig), "biotechActive");
        object previousBiotech = biotech.GetValue(null);
        biotech.SetValue(null, true);
        try
        {
            Assembly bigSmall = Assembly.LoadFrom(Path.Combine(folder, "BigAndSmall.dll"));
            Type cache = bigSmall.GetType("BigAndSmall.BSCache", throwOnError: true);
            object instance = Activator.CreateInstance(cache);
            Check(instance != null, "Installed Big and Small cache type loads against the current game assemblies");
            Type settings = bigSmall.GetType("BigAndSmall.BSSettings", true);
            bigSmall.GetType("BigAndSmall.BigSmallMod", true).GetField("settings").SetValue(null, Activator.CreateInstance(settings));
            Type defs = bigSmall.GetType("BigAndSmall.BSDefs", true);
            foreach (string name in new[] { "SM_BodySizeOffset", "SM_Cosmetic_BodySizeOffset", "SM_BodySizeMultiplier", "SM_Cosmetic_BodySizeMultiplier", "SM_HeadSize_Cosmetic", "BS_MaxNutritionFromSize" })
            {
                var stat = new StatDef { defName = "Preview_" + name, defaultBaseValue = name.Contains("Offset") ? 0f : 1f, minValue = -999f, maxValue = 999f };
                if (name == "BS_MaxNutritionFromSize")
                {
                    stat.workerClass = bigSmall.GetType("BigAndSmall.StatWorker_MaxNutritionFromSize", true);
                    stat.cacheable = true;
                }
                defs.GetField(name).SetValue(null, stat);
            }
            var harmony = new Harmony("FactionExporterTool.BigSmallChecks");
            try
            {
                Call(Mod.GetType("FactionExporterTool.BigSmallPreview"), "Install", harmony);
                harmony.CreateClassProcessor(Mod.GetType("FactionExporterTool.PreviewStats")).Patch();
                harmony.Patch(AccessTools.Method(typeof(PawnGenerator), nameof(PawnGenerator.GetBodyTypeFor)),
                    postfix: new HarmonyMethod(bigSmall.GetType("BigAndSmall.HarmonyPatches", true), "PawnGenerator_GetBodyTypeFor"));
                PawnKindDef source = DefDatabase<PawnKindDef>.GetNamed("GearSource");
                source.race.defName = "Preview_Human";
                source.race.race.baseBodySize = source.race.race.baseHealthScale = 1f;
                source.race.race.lifeStageAges[1].def.bodySizeFactor = 1f;
                Rand.PushState(91);
                Pawn pawn;
                try { pawn = (Pawn)Call(Mod.GetType("FactionExporterTool.MenuSample"), "Create", source, null, 91); }
                finally { Rand.PopState(); }
                Check(pawn.story.bodyType != null && Current.Game == null, "Actual Big and Small body-type postfix creates a menu preview without a game");
                Type scopeType = Mod.GetType("FactionExporterTool.MenuPreviewScope");
                IDisposable Scope(Pawn sample) => (IDisposable)Activator.CreateInstance(scopeType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { sample }, null);
                Type scaler = bigSmall.GetType("BigAndSmall.HumanoidPawnScaler", true);
                MethodInfo get = AccessTools.DeclaredMethod(scaler, "GetCache");
                object Get(Pawn sample) => get.Invoke(null, new object[] { sample, false, true, -1, false });
                object Value(object nativeCache, string name) => cache.GetField(name).GetValue(nativeCache);
                object initial;
                Type compatibility = Mod.GetType("FactionExporterTool.BigSmallPreview");
                Check((bool)Call(compatibility, "CachePrefix", new object[] { pawn, null }), "Big and Small compatibility leaves cache queries outside the preview operation untouched");
                using (Scope(pawn))
                {
                    initial = Get(pawn);
                    Check(ReferenceEquals(initial, Get(pawn)) && ReferenceEquals(Value(initial, "pawn"), pawn), "Body and render queries reuse the preview's own native cache");
                    Check(ReferenceEquals(initial, AccessTools.Method(scaler, "GetCacheUltraSpeed").Invoke(null, new object[] { pawn, false })), "Actual threaded render cache path uses the same preview snapshot");
                    Check(ReferenceEquals(Get(null), cache.GetField("defaultCache").GetValue(null)), "Unrelated null-pawn cache queries retain Big and Small's default behavior");
                    Pawn unrelated = new Pawn { def = source.race };
                    Check((bool)Call(compatibility, "CachePrefix", new object[] { unrelated, null }), "Big and Small compatibility leaves unrelated pawn caches untouched");
                    try
                    {
                        Current.Game = (Game)RuntimeHelpers.GetUninitializedObject(typeof(Game));
                        Check((bool)Call(compatibility, "CachePrefix", new object[] { pawn, null }), "Big and Small compatibility preserves normal game cache handling when a game exists");
                    }
                    finally { Current.Game = null; }
                    StatWorker nutrition = ((StatDef)defs.GetField("BS_MaxNutritionFromSize").GetValue(null)).Worker;
                    nutrition.SetCacheability(false);
                    var temporary = (Dictionary<Thing, StatCacheEntry>)AccessTools.Field(typeof(StatWorker), "temporaryStatCache").GetValue(nutrition);
                    temporary.Add(unrelated, new StatCacheEntry(1f, 0));
                    AccessTools.Method(nutrition.GetType(), "SetTemporaryStatCache").Invoke(nutrition, new object[] { pawn, 2f });
                    Check(temporary.Count == 1 && !temporary.ContainsKey(pawn), "Native nutrition cache updates neither read a game clock nor retain preview pawns");
                }

                Type extensionType = bigSmall.GetType("BigAndSmall.PawnExtension", true);
                var extension = (DefModExtension)Activator.CreateInstance(extensionType);
                Type genderBodyType = bigSmall.GetType("BigAndSmall.GenderBodyType", true);
                object bodyChoice = Activator.CreateInstance(genderBodyType);
                var customBody = new BodyTypeDef { defName = "Preview_CustomBody", bodyGraphicScale = UnityEngine.Vector2.one };
                genderBodyType.GetField("bodyType").SetValue(bodyChoice, customBody);
                genderBodyType.GetField("isDefault").SetValue(bodyChoice, true);
                ((HashSet<Gender>)genderBodyType.GetField("apparentGender").GetValue(bodyChoice)).Add(Gender.Male);
                ((HashSet<DevelopmentalStage>)genderBodyType.GetField("developmentalStage").GetValue(bodyChoice)).Add(DevelopmentalStage.Adult);
                ((IList)extensionType.GetField("bodyTypes").GetValue(extension)).Add(bodyChoice);
                foreach (string part in new[] { "body", "head" })
                {
                    object path = Activator.CreateInstance(bigSmall.GetType("BigAndSmall.AdaptivePawnPath", true));
                    path.GetType().GetField("tag").SetValue(path, "Any");
                    path.GetType().GetField("texturePath").SetValue(path, "Preview/" + part);
                    ((IList)extensionType.GetField(part + "Paths").GetValue(extension)).Add(path);
                }
                var gene = new GeneDef { defName = "Preview_BigSmallAppearance", modExtensions = new List<DefModExtension> { extension },
                    statFactors = new List<StatModifier> { new StatModifier { stat = (StatDef)defs.GetField("SM_BodySizeMultiplier").GetValue(null), value = 2f } } };
                pawn.genes.Endogenes.Add(new Gene { def = gene, pawn = pawn });
                Set(pawn.genes, "cachedGenes", null);
                using (Scope(pawn))
                {
                    Call(Mod.GetType("FactionExporterTool.BigSmallPreview"), "Refresh", pawn);
                    object updated = Get(pawn);
                    Check(ReferenceEquals(initial, updated) && pawn.story.bodyType == customBody && PawnGenerator.GetBodyTypeFor(pawn) == customBody,
                        "Native Big and Small body-type overrides survive preview refresh and the actual generator hook");
                    Check((string)Value(updated, "bodyGraphicPath") == "Preview/body" && (string)Value(updated, "headGraphicPath") == "Preview/head",
                        "Native graphics evaluation retains Big and Small body and head texture choices");
                    Check((float)Value(updated, "bodyRenderSize") > 1f && (float)Value(updated, "headRenderSize") > 1f,
                        "Native size calculation applies gene scaling to preview body and head without TickManager");
                    var rootTag = new PawnRenderNodeTagDef { defName = "Preview_Root" };
                    defs.GetField("Root").SetValue(null, rootTag);
                    PawnRenderNode root = (PawnRenderNode)RuntimeHelpers.GetUninitializedObject(typeof(PawnRenderNode));
                    AccessTools.Field(typeof(PawnRenderNode), "props").SetValue(root, new PawnRenderNodeProperties { tagDef = rootTag });
                    foreach (Type nodeType in new[] { typeof(PawnRenderNode_Body), typeof(PawnRenderNode_Head) })
                    {
                        PawnRenderNode node = (PawnRenderNode)RuntimeHelpers.GetUninitializedObject(nodeType);
                        node.parent = root;
                        object[] arguments = { UnityEngine.Vector3.one, node, new PawnDrawParms { pawn = pawn, flags = PawnRenderFlags.Portrait } };
                        AccessTools.Method(bigSmall.GetType("BigAndSmall.RenderingPatches", true), "ScaleForPatch").Invoke(null, arguments);
                        Check(((UnityEngine.Vector3)arguments[0]).x > 1f, "Actual Big and Small renderer scales the preview " + nodeType.Name);
                    }
                    pawn.genes.Endogenes.Clear();
                    Set(pawn.genes, "cachedGenes", null);
                    Call(Mod.GetType("FactionExporterTool.BigSmallPreview"), "Refresh", pawn);
                    Check((float)Value(Get(pawn), "bodyRenderSize") == 1f && Value(Get(pawn), "bodyGraphicPath") == null,
                        "Removing appearance inputs clears stale preview scaling and graphics");
                    get.Invoke(null, new object[] { pawn, true, true, 15, true });
                    AccessTools.Method(scaler, "ShedueleForceRegenerateSafe").Invoke(null, new object[] { pawn, 15 });
                }
                Type gameCache = bigSmall.GetType("BigAndSmall.BigAndSmallCache", true);
                Check(gameCache.GetField("instance").GetValue(null) == null && ((ICollection)gameCache.GetField("scheduleFullUpdate").GetValue(null)).Count == 0,
                    "Menu previews create no Big and Small game component or scheduled cache work");
                Activator.CreateInstance(gameCache, new object[] { (Game)RuntimeHelpers.GetUninitializedObject(typeof(Game)) });
                Rand.PushState(92);
                try
                {
                    Pawn second = (Pawn)Call(Mod.GetType("FactionExporterTool.MenuSample"), "Create", source, null, 92);
                    using (Scope(second))
                    {
                        Check(!ReferenceEquals(initial, Get(second)) && Current.Game == null,
                            "Preview recreation after a previous game's cache exists remains independent and works at the menu");
                        AccessTools.Method(bigSmall.GetType("BigAndSmall.BSCacheExtensions", true), "GetCachePrepatchedThreaded").Invoke(null, new object[] { second });
                    }
                    Call(Mod.GetType("FactionExporterTool.BigSmallPreview"), "Release", second);
                    Check(AccessTools.Field(bigSmall.GetType("BigAndSmall.BSCacheExtensions", true), "_placeholderCacheThreaded").GetValue(null) == cache.GetField("defaultCache").GetValue(null),
                        "Closing a preview releases Big and Small's thread-local rendering reference");
                }
                finally { Rand.PopState(); }
                Call(compatibility, "Release", pawn);
            }
            finally { harmony.UnpatchAll(harmony.Id); }
        }
        finally
        {
            biotech.SetValue(null, previousBiotech);
            AppDomain.CurrentDomain.AssemblyResolve -= resolver;
        }
    }
}
