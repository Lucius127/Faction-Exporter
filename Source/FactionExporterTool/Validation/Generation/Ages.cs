using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static List<ConstraintOption> CompactOptions(IEnumerable<ConstraintOption> options)
    {
        return (options ?? Enumerable.Empty<ConstraintOption>())
            .Where(option => option != null)
            .GroupBy(option => option.ConstraintKey(), StringComparer.Ordinal)
            .Select(group =>
            {
                ConstraintOption first = group.First();
                int count = group.Count();
                if (count > 1)
                {
                    first.Label += " and " + (count - 1) + " similar choice" + (count == 2 ? string.Empty : "s");
                }
                return first;
            })
            .ToList();
    }

    private static void AddBackstoryPair(
        List<ConstraintOption> pairs,
        ISet<string> seenKeys,
        ConstraintOption childhood,
        ConstraintOption adulthood)
    {
        ConstraintOption pair = ConstraintOption.CombineBackstories(childhood, adulthood);
        if (seenKeys.Add(pair.ConstraintKey()))
        {
            pairs.Add(pair);
        }
    }

    private static List<DevelopmentalStage> GenerationStageContexts(
        DevelopmentalStage stages)
    {
        if ((stages & DevelopmentalStage.Newborn) != DevelopmentalStage.None)
        {
            return new List<DevelopmentalStage> { DevelopmentalStage.Newborn };
        }

        List<DevelopmentalStage> contexts = new List<DevelopmentalStage>();
        foreach (DevelopmentalStage stage in new[]
                 {
                     DevelopmentalStage.Baby,
                     DevelopmentalStage.Child,
                     DevelopmentalStage.Adult
                 })
        {
            if ((stages & stage) != DevelopmentalStage.None)
            {
                contexts.Add(stage);
            }
        }
        if (contexts.Count == 0)
        {
            contexts.Add(DevelopmentalStage.None);
        }
        return contexts;
    }

    private static bool CanGenerateAtDevelopmentalStage(
        PawnKindDef source,
        DevelopmentalStage developmentalStage)
    {
        return TryGetGenerationAgePossibilities(
            source,
            developmentalStage,
            out _,
            out _,
            out _,
            out _,
            out _);
    }

    private static bool TryGetGenerationAgePossibilities(
        PawnKindDef source,
        DevelopmentalStage allowedStages,
        out DevelopmentalStage possibleStages,
        out bool canGenerateUnderTwenty,
        out bool canGenerateAtLeastTwenty,
        out float minimumGenerationAge,
        out float maximumGenerationAge)
    {
        possibleStages = DevelopmentalStage.None;
        canGenerateUnderTwenty = false;
        canGenerateAtLeastTwenty = false;
        minimumGenerationAge = float.PositiveInfinity;
        maximumGenerationAge = float.NegativeInfinity;
        if (source == null || allowedStages == DevelopmentalStage.None)
        {
            return false;
        }

        if ((allowedStages & DevelopmentalStage.Newborn) != DevelopmentalStage.None)
        {
            possibleStages |= DevelopmentalStage.Newborn;
            canGenerateUnderTwenty = true;
            minimumGenerationAge = 0f;
            maximumGenerationAge = 0f;
        }

        DevelopmentalStage nonNewbornStages = allowedStages & ~DevelopmentalStage.Newborn;
        if (nonNewbornStages == DevelopmentalStage.None)
        {
            return true;
        }
        if (source.minGenerationAge > source.maxGenerationAge)
        {
            return possibleStages != DevelopmentalStage.None;
        }

        List<LifeStageAge> stages = source.race?.race?.lifeStageAges;
        if (stages == null || stages.Count == 0)
        {
            possibleStages |= nonNewbornStages;
            minimumGenerationAge = Math.Min(minimumGenerationAge, source.minGenerationAge);
            maximumGenerationAge = Math.Max(maximumGenerationAge, source.maxGenerationAge);
            canGenerateUnderTwenty |= source.minGenerationAge < 20;
            canGenerateAtLeastTwenty = source.maxGenerationAge >= 20;
            return true;
        }

        for (int i = 0; i < stages.Count; i++)
        {
            LifeStageAge stage = stages[i];
            if (stage?.def == null
                || (stage.def.developmentalStage & nonNewbornStages) == DevelopmentalStage.None)
            {
                continue;
            }

            float lower = Math.Max(stage.minAge, source.minGenerationAge);
            float upperExclusive = i + 1 < stages.Count
                ? stages[i + 1].minAge
                : float.PositiveInfinity;
            if (lower > source.maxGenerationAge || lower >= upperExclusive)
            {
                continue;
            }

            float upper = source.maxGenerationAge;
            if (!float.IsPositiveInfinity(upperExclusive))
            {
                upper = Math.Min(upper, Math.Max(lower, upperExclusive - 0.001f));
            }
            if (upper < lower)
            {
                continue;
            }

            possibleStages |= stage.def.developmentalStage & nonNewbornStages;
            minimumGenerationAge = Math.Min(minimumGenerationAge, lower);
            maximumGenerationAge = Math.Max(maximumGenerationAge, upper);
            if (lower < 20f)
            {
                canGenerateUnderTwenty = true;
            }

            float adulthoodLower = Math.Max(lower, 20f);
            if (adulthoodLower <= source.maxGenerationAge && adulthoodLower < upperExclusive)
            {
                canGenerateAtLeastTwenty = true;
            }
        }

        return possibleStages != DevelopmentalStage.None;
    }

}
