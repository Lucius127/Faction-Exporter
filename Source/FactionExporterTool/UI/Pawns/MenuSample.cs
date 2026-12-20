using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static class MenuSample
{
    private static readonly FieldInfo BiologicalAge = typeof(Pawn_AgeTracker).GetField("ageBiologicalTicksInt", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo LifeStageIndex = typeof(Pawn_AgeTracker).GetField("cachedLifeStageIndex", BindingFlags.Instance | BindingFlags.NonPublic);

    internal static Pawn Create(PawnKindDef source, XenotypeDef xenotype, int seed)
    {
        Pawn pawn = (Pawn)Activator.CreateInstance(source.race.thingClass);
        using var scope = new MenuPreviewScope(pawn);
        pawn.def = source.race;
        pawn.kindDef = source;
        pawn.thingIDNumber = seed & int.MaxValue;
        pawn.gender = source.fixedGender ?? (source.race.race.hasGenders
            ? source.race.race.forceGender != Gender.None ? source.race.race.forceGender : Rand.Bool ? Gender.Male : Gender.Female
            : Gender.None);
        pawn.health = new Pawn_HealthTracker(pawn);
        pawn.story = new Pawn_StoryTracker(pawn);
        pawn.style = new Pawn_StyleTracker(pawn) { beardDef = BeardDefOf.NoBeard };
        pawn.needs = new Pawn_NeedsTracker();
        pawn.ageTracker = new Pawn_AgeTracker(pawn);
        pawn.apparel = new Pawn_ApparelTracker(pawn);
        pawn.equipment = new Pawn_EquipmentTracker(pawn);
        pawn.genes = new Pawn_GeneTracker(pawn);
        if (ModsConfig.BiotechActive && xenotype != null)
        {
            pawn.genes.SetXenotypeDirect(xenotype);
            foreach (GeneDef def in xenotype.genes)
                pawn.genes.Endogenes.Add(new Gene { def = def, pawn = pawn });
        }
        DevelopmentalStage stage = source.pawnGroupDevelopmentStage ?? DevelopmentalStage.Adult;
        LifeStageAge age = source.race.race.lifeStageAges.FirstOrDefault(value => stage.Has(value.def.developmentalStage))
            ?? source.race.race.lifeStageAges.Last();
        // The public age setter requires a running game's growth timer.
        BiologicalAge.SetValue(pawn.ageTracker, (long)(Math.Max(age.minAge, age.def.developmentalStage.Adult() ? 24f : age.minAge) * 3600000f));
        pawn.ageTracker.lockedLifeStageIndex = source.race.race.lifeStageAges.IndexOf(age);
        // A display sample must not fire gameplay life-stage transitions on its first appearance query.
        LifeStageIndex.SetValue(pawn.ageTracker, pawn.ageTracker.lockedLifeStageIndex);
        pawn.ageTracker.AgeChronologicalTicks = pawn.ageTracker.AgeBiologicalTicks;
        pawn.story.bodyType = PawnGenerator.GetBodyTypeFor(pawn);
        List<Gene> genes = pawn.genes.GenesListForReading;
        Gene headGene = genes.FirstOrDefault(gene => gene.Active && !gene.def.forcedHeadTypes.NullOrEmpty());
        pawn.story.TryGetRandomHeadFromSet(headGene?.def.forcedHeadTypes ?? DefDatabase<HeadTypeDef>.AllDefs.Where(def => def.randomChosen));
        pawn.story.hairDef = DefDatabase<HairDef>.AllDefs.Where(def => def.styleGender == StyleGender.Any
            || def.styleGender == (pawn.gender == Gender.Female ? StyleGender.Female : StyleGender.Male)).RandomElementWithFallback(HairDefOf.Bald);
        pawn.story.HairColor = source.forcedHairColor ?? genes.FirstOrDefault(gene => gene.Active && gene.def.hairColorOverride.HasValue)?.def.hairColorOverride
            ?? new Color(0.2f, 0.15f, 0.1f);
        pawn.story.SkinColorBase = genes.FirstOrDefault(gene => gene.Active && gene.def.skinColorBase.HasValue)?.def.skinColorBase
            ?? PawnSkinColors.SkinColorGenesInOrder.RandomElementWithFallback()?.skinColorBase ?? new Color(0.8f, 0.65f, 0.5f);
        pawn.story.skinColorOverride = source.skinColorOverride ?? genes.LastOrDefault(gene => gene.Active && gene.def.skinColorOverride.HasValue)?.def.skinColorOverride;
        pawn.story.furDef = genes.FirstOrDefault(gene => gene.Active && gene.def.fur != null)?.def.fur;
        pawn.InitializeComps();
        FacialPreview.Remove(pawn);
        BigSmallPreview.Refresh(pawn);
        return pawn;
    }

    internal static void Dress(Pawn pawn, FactionPawnRoleDraft role)
    {
        using var scope = new MenuPreviewScope(pawn);
        ClearGear(pawn);
        PawnGearDraft weapon = role.exactWeapon ? PawnGearUtility.WeaponChoice(role, PawnGearUtility.WeaponNames(role)
            .Where(name => PawnGearUtility.IsWieldableWeapon(DefDatabase<ThingDef>.GetNamedSilentFail(name))).RandomElementWithFallback()) : new PawnGearDraft
        {
            thingDefName = DefDatabase<ThingDef>.AllDefsListForReading.Where(def => PawnGearUtility.IsWieldableWeapon(def)
                && def.weaponTags?.Any(role.weaponTags.Contains) == true)
                .RandomElementWithFallback()?.defName ?? string.Empty
        };
        if (MakeGear(weapon, pawn.kindDef.itemQuality) is ThingWithComps equipment && equipment.def.IsWeapon)
        {
            pawn.equipment.AllEquipmentListForReading.Add(equipment);
            equipment.holdingOwner = pawn.equipment.GetDirectlyHeldThings();
        }
        IEnumerable<PawnGearDraft> apparel = role.exactApparel ? role.apparel : GroupApparel(pawn, role);
        foreach (PawnGearDraft gear in apparel)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(gear.thingDefName);
            if (def?.apparel == null || !def.apparel.PawnCanWear(pawn)
                || !ApparelUtility.HasPartsToWear(pawn, def) || !pawn.apparel.CanWearWithoutDroppingAnything(def)) continue;
            if (MakeGear(gear, pawn.kindDef.itemQuality) is Apparel item)
            {
                // Display-only contents must not run equipment or ability gameplay hooks.
                pawn.apparel.WornApparel.Add(item);
                item.holdingOwner = pawn.apparel.GetDirectlyHeldThings();
            }
        }
        pawn.apparel.WornApparel.Sort((a, b) => a.def.apparel.LastLayer.drawOrder.CompareTo(b.def.apparel.LastLayer.drawOrder));
        BigSmallPreview.Refresh(pawn);
    }

    private static IEnumerable<PawnGearDraft> GroupApparel(Pawn pawn, FactionPawnRoleDraft role)
    {
        IEnumerable<ThingDef> required = pawn.kindDef.apparelRequired ?? Enumerable.Empty<ThingDef>();
        IEnumerable<ThingDef> choices = DefDatabase<ThingDef>.AllDefsListForReading.Where(def => def.IsApparel && def.generateCommonality > 0f
            && def.apparel.tags?.Any(role.apparelTags.Contains) == true).InRandomOrder();
        return required.Concat(choices).Distinct().Select(def => new PawnGearDraft { thingDefName = def.defName });
    }

    internal static Thing MakeGear(PawnGearDraft gear, QualityCategory quality)
    {
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(gear.thingDefName);
        if (def == null) return null;
        ThingDef stuff = PawnGearUtility.MaterialFor(gear, def);
        if (def.MadeFromStuff && (stuff?.IsStuff != true || !stuff.stuffProps.CanMake(def))) return null;
        ThingWithComps thing = Activator.CreateInstance(def.thingClass) as ThingWithComps;
        if (thing == null) return null;
        using var scope = new MenuPreviewScope(thing);
        thing.def = def;
        // Apparel variants index wornGraphicPaths with this ID, so -1 is invalid.
        thing.thingIDNumber = Rand.Range(1, int.MaxValue);
        thing.SetStuffDirect(stuff);
        thing.InitializeComps();
        thing.TryGetComp<CompQuality>()?.SetQuality(gear.quality ?? quality, null);
        return thing;
    }

    internal static string GearLabel(Thing thing)
    {
        string label = GenLabel.ThingLabel(thing.def, thing.Stuff);
        if (thing.TryGetQuality(out QualityCategory quality)) label += " (" + quality.GetLabel() + ")";
        return label.CapitalizeFirst();
    }

    internal static void ClearGear(Pawn pawn)
    {
        foreach (Thing item in pawn.apparel.WornApparel.Cast<Thing>().Concat(pawn.equipment.AllEquipmentListForReading)) item.holdingOwner = null;
        pawn.apparel.WornApparel.Clear();
        pawn.equipment.AllEquipmentListForReading.Clear();
    }
}
