using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RimWorld;
using UnityEngine;
using Verse;

#pragma warning disable 0618

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow : Window
{
    private static IEnumerable<TagChoice> SelectableWeaponTagChoices()
    {
        int thingDefCount = DefDatabase<ThingDef>.AllDefsListForReading.Count;
        int pawnKindDefCount = DefDatabase<PawnKindDef>.AllDefsListForReading.Count;
        if (cachedWeaponTagChoices == null
            || cachedWeaponTagThingDefCount != thingDefCount
            || cachedWeaponTagPawnKindDefCount != pawnKindDefCount)
        {
            cachedWeaponTagChoices = BuildSelectableWeaponTagChoices().ToList();
            cachedWeaponTagThingDefCount = thingDefCount;
            cachedWeaponTagPawnKindDefCount = pawnKindDefCount;
        }

        return cachedWeaponTagChoices;
    }

    private static IEnumerable<TagChoice> BuildSelectableWeaponTagChoices()
    {
        Dictionary<string, TagChoice> choices = new Dictionary<string, TagChoice>(StringComparer.OrdinalIgnoreCase);
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def?.weaponTags == null || !def.IsWeapon)
            {
                continue;
            }

            foreach (string tag in def.weaponTags)
            {
                if (string.IsNullOrWhiteSpace(tag))
                {
                    continue;
                }

                AddTagChoice(choices, tag, def.modContentPack);
            }
        }

        foreach (PawnKindDef def in DefDatabase<PawnKindDef>.AllDefsListForReading)
        {
            if (def?.weaponTags == null)
            {
                continue;
            }
            foreach (string tag in def.weaponTags)
            {
                if (string.IsNullOrWhiteSpace(tag))
                {
                    continue;
                }

                AddTagChoice(choices, tag, def.modContentPack);
            }
        }

        return choices.Values;
    }

    private static IEnumerable<TagChoice> SelectableApparelTagChoices()
    {
        int thingDefCount = DefDatabase<ThingDef>.AllDefsListForReading.Count;
        if (cachedApparelTagChoices == null || cachedApparelTagThingDefCount != thingDefCount)
        {
            cachedApparelTagChoices = BuildSelectableApparelTagChoices().ToList();
            cachedApparelTagThingDefCount = thingDefCount;
        }

        return cachedApparelTagChoices;
    }

    private static IEnumerable<TagChoice> BuildSelectableApparelTagChoices()
    {
        Dictionary<string, TagChoice> choices = new Dictionary<string, TagChoice>(StringComparer.OrdinalIgnoreCase);
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def?.apparel?.tags == null)
            {
                continue;
            }
            foreach (string tag in def.apparel.tags)
            {
                if (string.IsNullOrWhiteSpace(tag))
                {
                    continue;
                }

                AddTagChoice(choices, tag, def.modContentPack);
            }
        }

        return choices.Values;
    }

    private static IEnumerable<TagChoice> SelectableAugmentTagChoices()
    {
        int thingDefCount = DefDatabase<ThingDef>.AllDefsListForReading.Count;
        if (cachedAugmentTagChoices == null || cachedAugmentTagThingDefCount != thingDefCount)
        {
            cachedAugmentTagChoices = BuildSelectableAugmentTagChoices().ToList();
            cachedAugmentTagThingDefCount = thingDefCount;
        }

        return cachedAugmentTagChoices;
    }

    private static IEnumerable<TagChoice> BuildSelectableAugmentTagChoices()
    {
        Dictionary<string, TagChoice> choices = new Dictionary<string, TagChoice>(StringComparer.OrdinalIgnoreCase);
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def?.techHediffsTags == null || !IsSelectableAugmentThing(def))
            {
                continue;
            }

            foreach (string tag in def.techHediffsTags)
            {
                if (!string.IsNullOrWhiteSpace(tag))
                {
                    AddTagChoice(choices, tag, def.modContentPack);
                }
            }
        }

        return choices.Values;
    }

    private static bool IsSelectableAugmentThing(ThingDef def)
    {
        if (def == null)
        {
            return false;
        }
        if (def.isTechHediff)
        {
            return true;
        }

        return def.GetCompProperties<CompProperties_UseEffectInstallImplant>()?.hediffDef != null;
    }

    private static void AddTagChoice(Dictionary<string, TagChoice> choices, string tag, ModContentPack source)
    {
        if (string.IsNullOrWhiteSpace(tag))
        {
            return;
        }

        if (!choices.TryGetValue(tag, out TagChoice choice))
        {
            choice = new TagChoice(tag);
            choices.Add(tag, choice);
        }

        choice.AddSource(ModSourceLabel(source));
    }

}
