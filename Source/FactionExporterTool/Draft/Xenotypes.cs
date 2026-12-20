using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExportDraft
{
    public static List<XenotypeChanceDraft> PlayerFacingXenotypeChances(FactionDef source)
    {
        List<XenotypeChanceDraft> result = new List<XenotypeChanceDraft>();
        if (source?.xenotypeSet == null)
        {
            if (DefDatabase<XenotypeDef>.GetNamedSilentFail("Baseliner") != null)
            {
                result.Add(new XenotypeChanceDraft("Baseliner", 1f));
            }
            return result;
        }

        List<XenotypeChanceDraft> explicitChances = new List<XenotypeChanceDraft>();
        float explicitSum = 0f;
        for (int i = 0; i < source.xenotypeSet.Count; i++)
        {
            XenotypeChance chance = source.xenotypeSet[i];
            if (chance?.xenotype == null || chance.xenotype.defName == "Baseliner")
            {
                continue;
            }

            float safeChance = chance.chance < 0f ? 0f : chance.chance;
            explicitSum += safeChance;
            explicitChances.Add(new XenotypeChanceDraft(chance.xenotype.defName, safeChance));
        }

        float baselinerChance = 1f - explicitSum;
        if (baselinerChance < 0f)
        {
            baselinerChance = 0f;
        }

        float totalWeight = explicitSum + baselinerChance;
        if (totalWeight <= 0f)
        {
            totalWeight = 1f;
        }

        if (DefDatabase<XenotypeDef>.GetNamedSilentFail("Baseliner") != null)
        {
            result.Add(new XenotypeChanceDraft("Baseliner", baselinerChance / totalWeight));
        }

        foreach (XenotypeChanceDraft chance in explicitChances)
        {
            chance.chance /= totalWeight;
            chance.SyncBuffer();
            result.Add(chance);
        }

        return result;
    }
#pragma warning restore 0618

    private static void CopyDefNames<T>(IEnumerable<T> defs, List<string> target) where T : Def
    {
        if (defs == null)
        {
            return;
        }

        foreach (T def in defs.Where(def => def != null))
        {
            AddUnique(target, def.defName);
        }
    }

    private static void CopyColors(IEnumerable<Color> colors, List<Color> target)
    {
        if (colors == null)
        {
            return;
        }

        target.AddRange(colors);
    }

}
