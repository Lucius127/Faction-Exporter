using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static VariantEvaluation EvaluateProfile(
        ConstraintProfile profile,
        IEnumerable<SkillDef> requiredSkills,
        WorkTags requiredWorkTags,
        PawnKindDef source,
        IReadOnlyDictionary<SkillDef, int> skillMaximums)
    {
        Dictionary<string, string> failures = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (SkillDef skill in requiredSkills.Where(skill => skill != null).Distinct())
        {
            if (skill.IsDisabled(profile.DisabledTags, profile.DisabledWorkTypes))
            {
                failures["skill:" + skill.defName] = "disable required skill " + DefLabel(skill);
            }
        }

        WorkTags disabledRequiredTags = profile.DisabledTags & requiredWorkTags;
        if (disabledRequiredTags != WorkTags.None)
        {
            failures["work:" + disabledRequiredTags] = "disable required work " + WorkTagsLabel(disabledRequiredTags);
        }

        int maximumBestSkill = 0;
        int maximumTotalSkills = 0;
        foreach (SkillDef skill in DefDatabase<SkillDef>.AllDefsListForReading.Where(skill => skill != null))
        {
            int maximum = skill.IsDisabled(profile.DisabledTags, profile.DisabledWorkTypes)
                ? 0
                : skillMaximums.TryGetValue(skill, out int configuredMaximum)
                    ? configuredMaximum
                    : 20;
            maximumBestSkill = Math.Max(maximumBestSkill, maximum);
            maximumTotalSkills += maximum;
        }
        if (source.minBestSkillLevel > maximumBestSkill)
        {
            failures["minimum:best_skill"] =
                "cannot reach the required skill level of " + source.minBestSkillLevel;
        }
        if (source.minTotalSkillLevels > maximumTotalSkills)
        {
            failures["minimum:total_skills"] =
                "cannot reach the required total skill level of " + source.minTotalSkillLevels;
        }

        return new VariantEvaluation(profile.Summary, profile.PrimaryXenotype, failures);
    }

    private static string FormatFailureDescriptions(IReadOnlyList<VariantEvaluation> invalid)
    {
        HashSet<string> commonKeys = new HashSet<string>(invalid[0].Failures.Keys, StringComparer.Ordinal);
        for (int i = 1; i < invalid.Count; i++)
        {
            commonKeys.IntersectWith(invalid[i].Failures.Keys);
        }

        IEnumerable<string> descriptions = commonKeys.Count > 0
            ? commonKeys.Select(key => invalid[0].Failures[key])
            : invalid.SelectMany(evaluation => evaluation.Failures.Values);
        List<string> distinct = descriptions
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(3)
            .ToList();
        if (distinct.Count == 0)
        {
            return "do not meet this pawn type's requirements.";
        }

        return string.Join(" and ", distinct) + ".";
    }

    private static string FormatExamples(IEnumerable<VariantEvaluation> invalid)
    {
        List<string> examples = invalid
            .Select(evaluation => evaluation.Summary)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(2)
            .ToList();
        return examples.Count == 0
            ? string.Empty
            : " Example" + (examples.Count == 1 ? ": " : "s: ") + string.Join("; ", examples) + ".";
    }
}
