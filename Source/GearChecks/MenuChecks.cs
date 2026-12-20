using System.Reflection;
using System.Runtime.CompilerServices;
using FactionExporterTool;
using RimWorld;
using Verse;

internal static partial class Program
{
    private static void RunMenuChecks()
    {
        Type sample = Mod.GetType("FactionExporterTool.MenuSample");
        PawnKindDef source = DefDatabase<PawnKindDef>.GetNamed("GearSource");
        source.race.thingClass = typeof(Pawn);
        source.race.category = ThingCategory.Pawn;
        source.race.comps = new List<CompProperties>();
        source.race.race.lifeStageAges = new List<LifeStageAge>
        {
            new LifeStageAge { minAge = 0f, def = new LifeStageDef { defName = "GearTest_Child", developmentalStage = DevelopmentalStage.Child, workerClass = typeof(PreviewLifeStageWorker) } },
            new LifeStageAge { minAge = 13f, def = new LifeStageDef { defName = "GearTest_Adult", developmentalStage = DevelopmentalStage.Adult, workerClass = typeof(PreviewLifeStageWorker) } }
        };
        source.fixedGender = Gender.Male;
        DefDatabase<PawnCapacityDef>.Add(new PawnCapacityDef { defName = "GearTest_Capacity" });
        BodyTypeDefOf.Male = new BodyTypeDef { defName = "GearTest_Male" };
        BodyTypeDefOf.Female = new BodyTypeDef { defName = "GearTest_Female" };
        BodyTypeDefOf.Thin = new BodyTypeDef { defName = "GearTest_Thin" };
        HeadTypeDef head = new HeadTypeDef { defName = "GearTest_Head", gender = Gender.Male };
        DefDatabase<HeadTypeDef>.Add(head);
        HairDef hair = new HairDef { defName = "GearTest_Hair", styleGender = StyleGender.Any };
        DefDatabase<HairDef>.Add(hair);
        Check(Current.Game == null && Find.World == null, "Menu preview checks run without a game or world");
        Pawn pawn;
        Rand.PushState(1234);
        try { pawn = (Pawn)Call(sample, "Create", source, null, 1234); }
        finally { Rand.PopState(); }
        Check(Current.Game == null && Find.World == null && !pawn.Spawned && pawn.Faction == null, "Menu sample creates no game, map pawn, or faction member");
        Check(pawn.DevelopmentalStage.Adult() && pawn.ageTracker.AgeBiologicalYears == 24 && pawn.story.headType == head
            && pawn.story.hairDef == hair && pawn.story.bodyType != null, "Menu sample has adult age and native portrait appearance data");
        Check(pawn.ageTracker.CurLifeStageIndex == 1 && pawn.ageTracker.CurLifeStage == source.race.race.lifeStageAges[1].def,
            "Adult menu previews initialize their life stage without running gameplay transition callbacks");
        Check(pawn.thingIDNumber >= 0 && pawn.health != null && pawn.apparel != null && pawn.equipment != null, "Menu sample has valid display IDs and trackers without requesting game IDs");
        object drawParms = Call(Mod.GetType("FactionExporterTool.MenuPortrait"), "DrawParms", pawn, Rot4.South);
        Check(((PawnDrawParms)drawParms).pawn == pawn && ((PawnDrawParms)drawParms).posture == PawnPosture.Standing,
            "Menu portrait prepares native draw parameters without the game's damage-flash timer");
        source.pawnGroupDevelopmentStage = DevelopmentalStage.Child;
        Rand.PushState(1234);
        try
        {
            Pawn child = (Pawn)Call(sample, "Create", source, null, 1234);
            Check(child.DevelopmentalStage.Child(), "Menu sample uses the selected source's life stage");
            Check(child.ageTracker.CurLifeStageIndex == 0 && child.ageTracker.CurLifeStage == source.race.race.lifeStageAges[0].def,
                "Child menu previews initialize their own life stage without gameplay callbacks");
        }
        finally { Rand.PopState(); }
        source.pawnGroupDevelopmentStage = DevelopmentalStage.Adult;
        Rand.PushState(4321);
        try
        {
            Pawn next = (Pawn)Call(sample, "Create", source, null, 4321);
            Check(next != pawn && next.DevelopmentalStage.Adult() && next.ageTracker.CurLifeStageIndex == 1 && Current.Game == null,
                "Repeated preview creation returns to the correct adult stage without a game");
        }
        finally { Rand.PopState(); }
        Pawn ordinary = new Pawn { def = source.race, kindDef = source };
        ordinary.ageTracker = new Pawn_AgeTracker(ordinary) { lockedLifeStageIndex = 1 };
        bool transitionCalled = false;
        try { _ = ordinary.ageTracker.CurLifeStage; }
        catch (PreviewLifeStageException) { transitionCalled = true; }
        Check(transitionCalled, "Ordinary pawn life-stage initialization still invokes transition workers");

        FactionPawnRoleDraft role = Role();
        role.exactWeapon = role.exactApparel = true;
        ThingDef weapon = DefDatabase<ThingDef>.GetNamed("GearTest_Weapon");
        ThingDef shirt = DefDatabase<ThingDef>.GetNamed("GearTest_Shirt");
        role.weapon = new PawnGearDraft { thingDefName = weapon.defName, stuffDefName = "GearTest_Steel" };
        role.apparel.Add(new PawnGearDraft { thingDefName = shirt.defName, stuffDefName = "GearTest_Steel" });
        Call(sample, "Dress", pawn, role);
        Check(pawn.equipment.Primary?.def == weapon && pawn.apparel.WornApparel.Single().def == shirt, "Menu sample dresses in the selected equipment without a world");
        Check(pawn.equipment.Primary.holdingOwner == pawn.equipment.GetDirectlyHeldThings()
            && pawn.apparel.WornApparel.Single().Wearer == pawn, "Preview equipment retains native holder and wearer ownership");
        RunPreviewChecks(pawn);
        role.alternateWeaponDefNames.Add("GearTest_Alternate");
        role.weapon.stuffDefName = string.Empty;
        HashSet<string> samples = new();
        for (int seed = 0; seed < 16; seed++)
        {
            Rand.PushState(seed);
            try { Call(sample, "Dress", pawn, role); }
            finally { Rand.PopState(); }
            samples.Add(pawn.equipment.Primary.def.defName);
            if (pawn.equipment.AllEquipmentListForReading.Count != 1) throw new InvalidOperationException("A preview must carry exactly one pool weapon.");
        }
        Check(samples.SetEquals(new[] { weapon.defName, "GearTest_Alternate" }), "New menu samples vary between selected weapons while carrying exactly one");
        role.alternateWeaponDefNames.Clear();
        Thing[] oldGear = pawn.apparel.WornApparel.Cast<Thing>().Concat(pawn.equipment.AllEquipmentListForReading).ToArray();
        role.weapon = new PawnGearDraft { thingDefName = "RemovedWeapon" };
        role.apparel.Add(new PawnGearDraft { thingDefName = "RemovedApparel" });
        Call(sample, "Dress", pawn, role);
        Check(pawn.equipment.Primary == null && pawn.apparel.WornApparel.Count == 1 && oldGear.All(item => item.holdingOwner == null), "Redressing handles removed definitions and detaches old display equipment");

        Type editorType = Mod.GetType("FactionExporterTool.FactionExporterWindow").GetNestedType("PawnKindEditorWindow", BindingFlags.NonPublic);
        object editor = RuntimeHelpers.GetUninitializedObject(editorType);
        ApparelLayerDef shell = shirt.apparel.layers.Single();
        ApparelLayerDef middle = new ApparelLayerDef { defName = "GearTest_Middle", label = "Middle", drawOrder = 10 };
        shirt.apparel.layers.Add(middle);
        Set(editor, "role", role);
        Set(editor, "preview", pawn);
        MethodInfo apparelGroups = editorType.GetMethod("ApparelGroups", BindingFlags.Instance | BindingFlags.NonPublic);
        var groups = ((IEnumerable<KeyValuePair<string, List<PawnGearDraft>>>)apparelGroups.Invoke(editor, null)).ToList();
        Check(groups.SelectMany(group => group.Value).Count(gear => gear.thingDefName == shirt.defName) == 1,
            "Multi-layer apparel appears in exactly one apparel card");
        Check(groups.Single(group => group.Key == "Unavailable").Value.Single().thingDefName == "RemovedApparel",
            "Unavailable apparel remains in the apparel list for removal");
        ThingDef hat = Item("GearTest_Hat", apparel: true);
        hat.apparel.bodyPartGroups.Add(new BodyPartGroupDef { defName = "UpperHead" });
        ThingDef boots = Item("GearTest_Boots", apparel: true);
        boots.apparel.bodyPartGroups.Add(new BodyPartGroupDef { defName = "Feet" });
        role.apparel.Add(new PawnGearDraft { thingDefName = boots.defName });
        role.apparel.Add(new PawnGearDraft { thingDefName = hat.defName });
        groups = ((IEnumerable<KeyValuePair<string, List<PawnGearDraft>>>)apparelGroups.Invoke(editor, null)).ToList();
        Check(groups.First().Key == "Head" && groups.FindIndex(group => group.Key == "Feet") > 0 && groups.Last().Key == "Unavailable",
            "Apparel sections run from head downward and retain missing items last");
        role.apparel.Clear();
        groups = ((IEnumerable<KeyValuePair<string, List<PawnGearDraft>>>)apparelGroups.Invoke(editor, null)).ToList();
        Check(groups.All(group => group.Value.Count == 0) && groups.Select(group => group.Key).SequenceEqual(new[] { "Head", "Neck", "Torso", "Arms and hands", "Legs", "Feet", "Accessories" }),
            "Empty apparel retains every named section without stale cards");
        Check(Enum.GetNames(editorType.GetNestedType("Page", BindingFlags.NonPublic)).SequenceEqual(new[] { "Identity", "Apparel", "Weapons", "Implants", "Psycasting" }),
            "Editor separates clothing and weapons and merges character into identity");
        Call(sample, "ClearGear", pawn);
        Check(pawn.apparel.WornApparel.Count == 0 && pawn.equipment.Primary == null && Current.Game == null, "Closing a menu sample releases its display gear without game cleanup APIs");
    }

    private static void Set(object target, string field, object value) => target.GetType()
        .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

    private sealed class PreviewLifeStageException : Exception
    {
        internal PreviewLifeStageException() : base("Preview invoked a gameplay life-stage callback without a game.") { }
    }

    public sealed class PreviewLifeStageWorker : LifeStageWorker
    {
        public override void Notify_LifeStageStarted(Pawn pawn, LifeStageDef previousLifeStage) => throw new PreviewLifeStageException();
    }
}
