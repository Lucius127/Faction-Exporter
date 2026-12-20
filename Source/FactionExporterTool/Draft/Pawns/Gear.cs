using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace FactionExporterTool;

public sealed class PawnGearDraft
{
    public string thingDefName = string.Empty;
    public string stuffDefName = string.Empty;
    public QualityCategory? quality;

    public PawnGearDraft Copy() => new PawnGearDraft { thingDefName = thingDefName, stuffDefName = stuffDefName, quality = quality };
}

internal static class PawnGearUtility
{
    internal static bool IsWieldableWeapon(ThingDef def) => def?.IsWeapon == true && def.category == ThingCategory.Item
        && def.equipmentType == EquipmentType.Primary && !def.destroyOnDrop && def.thingClass != null
        && typeof(ThingWithComps).IsAssignableFrom(def.thingClass) && def.HasComp(typeof(CompEquippable))
        && def.generateCommonality > 0f && def.generateAllowChance >= 1f;

    internal static IEnumerable<string> WeaponNames(FactionPawnRoleDraft role) => new[] { role.weapon.thingDefName }
        .Concat(role.alternateWeaponDefNames).Where(name => !string.IsNullOrWhiteSpace(name)).Distinct(StringComparer.Ordinal);

    internal static PawnGearDraft WeaponChoice(FactionPawnRoleDraft role, string name)
        => new PawnGearDraft { thingDefName = name ?? string.Empty, stuffDefName = role.weapon.stuffDefName, quality = role.weapon.quality };

    internal static void ToggleWeapon(FactionPawnRoleDraft role, string name)
    {
        if (role.weapon.thingDefName == name)
        {
            role.weapon.thingDefName = role.alternateWeaponDefNames.FirstOrDefault() ?? string.Empty;
            if (role.alternateWeaponDefNames.Count > 0) role.alternateWeaponDefNames.RemoveAt(0);
        }
        else if (!role.alternateWeaponDefNames.Remove(name))
        {
            if (string.IsNullOrWhiteSpace(role.weapon.thingDefName)) role.weapon.thingDefName = name;
            else role.alternateWeaponDefNames.Add(name);
        }
    }

    internal static IEnumerable<ThingDef> WeaponMaterials(FactionPawnRoleDraft role)
    {
        List<ThingDef> weapons = WeaponNames(role).Select(DefDatabase<ThingDef>.GetNamedSilentFail).ToList();
        if (weapons.Count == 0 || weapons.Any(def => def?.MadeFromStuff != true)) return Enumerable.Empty<ThingDef>();
        return MaterialsFor(weapons[0]).Where(stuff => weapons.All(stuff.stuffProps.CanMake));
    }

    internal static IEnumerable<ThingDef> MaterialsFor(ThingDef def) => DefDatabase<ThingDef>.AllDefsListForReading
        .Where(stuff => stuff.IsStuff && stuff.stuffProps.allowedInStuffGeneration && stuff.stuffProps.commonality > 0f && stuff.stuffProps.CanMake(def));

    internal static ThingDef MaterialFor(PawnGearDraft gear, ThingDef def)
    {
        if (def?.MadeFromStuff != true) return null;
        if (!string.IsNullOrWhiteSpace(gear.stuffDefName)) return DefDatabase<ThingDef>.GetNamedSilentFail(gear.stuffDefName);
        return MaterialsFor(def).OrderBy(stuff => stuff.defName, StringComparer.Ordinal).FirstOrDefault();
    }

    internal static IEnumerable<string> Problems(FactionPawnRoleDraft role, PawnKindDef source)
    {
        if ((!role.exactWeapon || !WeaponNames(role).Any()) && (!role.exactApparel || role.apparel.Count == 0)) yield break;
        if (source?.race?.race?.ToolUser != true)
        {
            yield return "This pawn cannot use equipment.";
            yield break;
        }
        if (role.exactWeapon)
        {
            foreach (string name in WeaponNames(role))
                foreach (string problem in ItemProblems(WeaponChoice(role, name), false)) yield return problem;
        }
        if (!role.exactApparel) yield break;
        for (int i = 0; i < role.apparel.Count; i++)
        {
            foreach (string problem in ApparelProblems(role.apparel[i], source, role.apparel.Take(i))) yield return problem;
        }
    }

    internal static IEnumerable<string> ApparelProblems(PawnGearDraft gear, PawnKindDef source, IEnumerable<PawnGearDraft> selected)
    {
        foreach (string problem in ItemProblems(gear, true)) yield return problem;
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(gear.thingDefName);
        if (def?.apparel == null) yield break;
        RaceProperties race = source?.race?.race;
        if (race?.body == null || !race.ToolUser || !race.IsFlesh || race.IsAnomalyEntity)
        {
            yield return "This pawn cannot generate apparel.";
            yield break;
        }
        DevelopmentalStage stages = source.pawnGroupDevelopmentStage ?? DevelopmentalStage.Adult;
        if ((def.apparel.developmentalStageFilter & stages) != stages)
            yield return def.LabelCap + " cannot be worn at this pawn's life stage.";
        if (!race.body.AllParts.Any(part => def.apparel.bodyPartGroups.Any(part.groups.Contains)))
            yield return def.LabelCap + " does not fit this pawn's body.";
        foreach (PawnGearDraft otherGear in selected)
        {
            ThingDef other = DefDatabase<ThingDef>.GetNamedSilentFail(otherGear.thingDefName);
            if (other?.apparel != null && !ApparelUtility.CanWearTogether(def, other, race.body))
                yield return def.LabelCap + " cannot be worn with " + other.LabelCap + ".";
        }
    }

    private static IEnumerable<string> ItemProblems(PawnGearDraft gear, bool apparel)
    {
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(gear.thingDefName);
        if (def == null)
        {
            yield return "Equipment is unavailable: " + gear.thingDefName + ".";
            yield break;
        }
        if (apparel ? !def.IsApparel : !def.IsWeapon || def.equipmentType != EquipmentType.Primary)
            yield return def.LabelCap + " is not " + (apparel ? "apparel." : "a primary weapon.");
        if (!apparel && !IsWieldableWeapon(def)) yield return def.LabelCap + " cannot be wielded as a pawn weapon.";
        if (def.generateCommonality <= 0f || (!apparel && def.generateAllowChance < 1f))
            yield return def.LabelCap + " cannot be reliably generated as starting equipment.";
        if (def.MadeFromStuff)
        {
            ThingDef stuff = MaterialFor(gear, def);
            if (stuff == null || !stuff.IsStuff || !stuff.stuffProps.allowedInStuffGeneration
                || stuff.stuffProps.commonality <= 0f || !stuff.stuffProps.CanMake(def))
                yield return "Choose an available material for " + def.LabelCap + ".";
        }
        else if (!string.IsNullOrWhiteSpace(gear.stuffDefName))
            yield return def.LabelCap + " does not use a material.";
        if (gear.quality.HasValue && !Enum.IsDefined(typeof(QualityCategory), gear.quality.Value))
            yield return "Choose a valid quality for " + def.LabelCap + ".";
    }
}
