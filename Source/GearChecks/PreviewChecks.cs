using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using Verse;

internal static partial class Program
{
    private static void RunPreviewChecks(Pawn pawn)
    {
        Type sample = Mod.GetType("FactionExporterTool.MenuSample");
        Apparel apparel = pawn.apparel.WornApparel.Single();
        List<string> oldPaths = apparel.def.apparel.wornGraphicPaths;
        try
        {
            apparel.def.apparel.wornGraphicPaths = new List<string> { "Preview/First", "Preview/Second", "Preview/Third" };
            Check(apparel.thingIDNumber > 0 && apparel.def.apparel.wornGraphicPaths.Contains(apparel.WornGraphicPath),
                "Native multi-texture apparel selects a valid path without a game");
        }
        finally { apparel.def.apparel.wornGraphicPaths = oldPaths; }

        ThingDef labelDef = Item("PreviewLabelWeapon");
        labelDef.useHitPoints = true;
        labelDef.comps.Add(new CompProperties { compClass = typeof(CompQuality) });
        Thing labelThing = (Thing)Call(sample, "MakeGear", new FactionExporterTool.PawnGearDraft { thingDefName = labelDef.defName, quality = QualityCategory.Excellent }, QualityCategory.Normal);
        Check((string)Call(sample, "GearLabel", labelThing) == (GenLabel.ThingLabel(labelDef, null) + " (" + QualityCategory.Excellent.GetLabel() + ")").CapitalizeFirst(),
            "Menu weapon label includes quality without reading hit-point stats or a game clock");
        Thing weapon = pawn.equipment.Primary;
        LoadedLanguage oldLanguage = LanguageDatabase.activeLanguage;
        try
        {
            var language = (LoadedLanguage)RuntimeHelpers.GetUninitializedObject(typeof(LoadedLanguage));
            language.info = new LanguageInfo { languageWorkerClass = typeof(LanguageWorker_English) };
            language.keyedReplacements = new Dictionary<string, LoadedLanguage.KeyedReplacement>();
            Set(language, "dataIsLoaded", true);
            language.keyedReplacements.Add("ThingMadeOfStuffLabel", new LoadedLanguage.KeyedReplacement { key = "ThingMadeOfStuffLabel", value = "{0} {1}" });
            LanguageDatabase.activeLanguage = language;
            string label = (string)Call(sample, "GearLabel", weapon);
            Check(label == GenLabel.ThingLabel(weapon.def, weapon.Stuff).CapitalizeFirst() && label.Contains(weapon.def.label),
                "Menu weapon label retains the material-specific native label");
        }
        finally { LanguageDatabase.activeLanguage = oldLanguage; }

        Type scopeType = Mod.GetType("FactionExporterTool.MenuPreviewScope");
        IDisposable Scope(Thing thing) => (IDisposable)Activator.CreateInstance(scopeType, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { thing }, null);
        bool Contains(Thing thing) => (bool)Call(scopeType, "Contains", thing);
        var harmony = new Harmony("FactionExporterTool.PreviewChecks");
        harmony.CreateClassProcessor(Mod.GetType("FactionExporterTool.PreviewStats")).Patch();
        var worker = new PreviewStatWorker();
        worker.InitSetStat(new StatDef { defName = "PreviewStat", immutable = false, cacheable = false });
        try
        {
            Check(!Contains(pawn), "Menu stat compatibility is inactive outside a preview operation");
            using (Scope(pawn))
            {
                Check(Contains(pawn) && Contains(weapon) && Contains(apparel) && !Contains(labelThing),
                    "Menu stat compatibility covers only the preview pawn and its held gear");
                Check(worker.GetValue(pawn) == 13f && worker.LastThing == pawn && worker.LastPostProcess,
                    "Patched native Thing stat API evaluates a preview pawn without TickManager");
                Check(worker.GetValue(apparel, false) == 7f && worker.LastThing == apparel && !worker.LastPostProcess,
                    "Preview apparel stat calculation preserves the requested post-processing flag");
                worker.BaseValue = 20f;
                Check(worker.GetValue(weapon) == 26f && worker.LastThing == weapon,
                    "Preview gear stats are freshly calculated rather than cached across edits");
                using (Scope(labelThing))
                    Check(Contains(labelThing) && !Contains(pawn), "Nested gear creation narrows the active preview scope");
                Check(Contains(pawn) && !Contains(labelThing), "Nested preview operations restore the outer scope");
                try
                {
                    using (Scope(labelThing)) throw new PreviewCheckException();
                }
                catch (PreviewCheckException) { }
                Check(Contains(pawn) && !Contains(labelThing), "Preview scope restores after an operation throws");
                try
                {
                    Current.Game = (Game)RuntimeHelpers.GetUninitializedObject(typeof(Game));
                    Check(!Contains(pawn) && !Contains(apparel), "Preview compatibility is disabled when a game exists");
                }
                finally { Current.Game = null; }
            }
            Check(!Contains(pawn) && Current.Game == null, "Finishing a preview leaves no active compatibility scope or fake game");
            bool nativeClockRequired = false;
            try { worker.GetValue(labelThing); }
            catch (NullReferenceException) { nativeClockRequired = true; }
            Check(nativeClockRequired, "Unrelated stat queries retain the native game-clock requirement");
        }
        finally { harmony.UnpatchAll(harmony.Id); }
    }

    private sealed class PreviewCheckException : Exception { }

    private sealed class PreviewStatWorker : StatWorker
    {
        internal Thing LastThing;
        internal bool LastPostProcess;
        internal float BaseValue = 7f;
        public override float GetValueUnfinalized(StatRequest req, bool applyPostProcess = true)
        {
            LastThing = req.Thing;
            LastPostProcess = applyPostProcess;
            return BaseValue;
        }
        public override void FinalizeValue(StatRequest req, ref float val, bool applyPostProcess)
        {
            if (applyPostProcess) val += 6f;
        }
    }
}
