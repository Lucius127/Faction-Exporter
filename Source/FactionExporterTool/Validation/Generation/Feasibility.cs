using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateRoleFeasibility(
        List<FactionValidationIssue> issues,
        FactionExportDraft draft,
        FactionPawnRoleDraft role,
        PawnKindDef source,
        string label,
        DevelopmentalStage generationStages,
        bool requiresViolence,
        Gender? requestFixedGender = null)
    {
        if (!TryGetGenerationAgePossibilities(
                source,
                generationStages,
                out DevelopmentalStage possibleStages,
                out bool canGenerateUnderTwenty,
                out bool canGenerateAtLeastTwenty,
                out float minimumGenerationAge,
                out float maximumGenerationAge))
        {
            AddRoleError(
                issues,
                "pawn.template.no_generation_age",
                role,
                label + ": age range does not allow the required life stage.",
                "sourcePawnKindDefName");
            return;
        }

        List<TraitChoice> disallowedTraits = EffectiveDisallowedTraits(role);
        List<BackstoryDef> childhoodBackstories = BackstoryPool(
            draft,
            role,
            source,
            BackstorySlot.Childhood,
            possibleStages,
            out bool fixedChildhood);
        bool usesAdultBackstory = canGenerateAtLeastTwenty;
        bool fixedAdulthood = false;
        List<BackstoryDef> adulthoodBackstories = usesAdultBackstory
            ? BackstoryPool(
                draft,
                role,
                source,
                BackstorySlot.Adulthood,
                possibleStages,
                out fixedAdulthood)
            : new List<BackstoryDef>();
        WorkTags solidBioRequiredWorkTags = source.requiredWorkTags;
        if (requiresViolence)
        {
            solidBioRequiredWorkTags |= WorkTags.Violent;
        }
        List<SolidBioOption> solidBioOptions = SolidBioOptions(
            draft,
            role,
            source,
            possibleStages,
            solidBioRequiredWorkTags,
            disallowedTraits,
            requestFixedGender);

        if (fixedChildhood
            && role.backstoryCategoriesInitialized
            && role.backstoryChildhoodCategoryNames.Count > 0)
        {
            AddRoleWarning(
                issues,
                "pawn.backstory.child.fixed",
                role,
                label + ": fixed childhood overrides the selected backstories.",
                "backstoryChildhoodCategoryNames");
        }
        if (fixedAdulthood
            && role.backstoryCategoriesInitialized
            && role.backstoryAdulthoodCategoryNames.Count > 0)
        {
            AddRoleWarning(
                issues,
                "pawn.backstory.adult.fixed",
                role,
                label + ": fixed adulthood overrides the selected backstories.",
                "backstoryAdulthoodCategoryNames");
        }

        if (childhoodBackstories.Count == 0 && solidBioOptions.Count == 0)
        {
            AddRoleError(
                issues,
                "pawn.backstory.child.empty_pool",
                role,
                label + ": no childhood backstories match the selected groups.",
                "backstoryChildhoodCategoryNames");
            return;
        }
        if (usesAdultBackstory && adulthoodBackstories.Count == 0 && solidBioOptions.Count == 0)
        {
            AddRoleError(
                issues,
                "pawn.backstory.adult.empty_pool",
                role,
                label + ": no adult backstories match the selected groups.",
                "backstoryAdulthoodCategoryNames");
            return;
        }

        List<ConstraintOption> childhoodOptions = CompactOptions(
            childhoodBackstories.Select(backstory => ConstraintOption.ForBackstory(backstory, disallowedTraits, "childhood")));
        List<ConstraintOption> adulthoodOptions = usesAdultBackstory
            ? CompactOptions(adulthoodBackstories.Select(backstory => ConstraintOption.ForBackstory(backstory, disallowedTraits, "adulthood")))
            : new List<ConstraintOption>();
        if (canGenerateUnderTwenty)
        {
            adulthoodOptions.Add(ConstraintOption.Empty("no adult backstory"));
        }
        List<ConstraintOption> xenotypeOptions = EffectiveXenotypeOptions(
            draft,
            role,
            minimumGenerationAge,
            maximumGenerationAge);
        if (xenotypeOptions.Count == 0)
        {
            if (ModsConfig.BiotechActive)
            {
                AddRoleError(
                    issues,
                    "pawn.xenotype.no_viable_choice",
                    role,
                    label + ": no available xenotype can be used.",
                    "allowedXenotypeDefNames");
            }
            return;
        }

        ConstraintOption templateOption = ConstraintOption.ForTemplate(source, EffectiveForcedTraits(role));
        WorkTags requiredWorkTags = source.requiredWorkTags;
        if (requiresViolence)
        {
            requiredWorkTags |= WorkTags.Violent;
        }
        List<SkillDef> requiredSkills = EffectiveRequiredSkills(role, source);
        Dictionary<SkillDef, int> skillMaximums = EffectiveSkillMaximums(role, source);

        List<ConstraintOption> backstoryPairs = new List<ConstraintOption>();
        HashSet<string> backstoryPairKeys = new HashSet<string>(StringComparer.Ordinal);
        int compatibleBackstoryPairs = 0;
        foreach (ConstraintOption childhood in childhoodOptions)
        {
            foreach (ConstraintOption adulthood in adulthoodOptions)
            {
                if (!fixedAdulthood
                    && adulthood.SelectionRequiredTags != WorkTags.None
                    && adulthood.SelectionRequiredTags.OverlapsWithOnAnyWorkType(childhood.SelectionDisabledTags))
                {
                    continue;
                }

                compatibleBackstoryPairs++;
                AddBackstoryPair(backstoryPairs, backstoryPairKeys, childhood, adulthood);
            }
        }
        foreach (SolidBioOption solidBio in solidBioOptions)
        {
            compatibleBackstoryPairs++;
            AddBackstoryPair(
                backstoryPairs,
                backstoryPairKeys,
                solidBio.Childhood,
                solidBio.Adulthood);
        }

        if (compatibleBackstoryPairs == 0)
        {
            AddRoleError(
                issues,
                "pawn.backstory.no_compatible_pair",
                role,
                label + ": childhood and adult backstories cannot be combined.",
                "backstoryAdulthoodCategoryNames");
            return;
        }

        List<VariantEvaluation> evaluations = new List<VariantEvaluation>();
        HashSet<string> evaluatedProfileKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (ConstraintOption backstoryPair in backstoryPairs)
        {
            foreach (ConstraintOption xenotype in xenotypeOptions)
            {
                ConstraintProfile profile = ConstraintProfile.Combine(templateOption, backstoryPair, xenotype);
                if (!evaluatedProfileKeys.Add(profile.ConstraintKey()))
                {
                    continue;
                }
                evaluations.Add(EvaluateProfile(
                    profile,
                    requiredSkills,
                    requiredWorkTags,
                    source,
                    skillMaximums));
            }
        }

        List<IGrouping<XenotypeDef, VariantEvaluation>> unviableXenotypes = evaluations
            .Where(evaluation => evaluation.PrimaryXenotype != null)
            .GroupBy(evaluation => evaluation.PrimaryXenotype)
            .Where(group => group.All(evaluation => !evaluation.Valid))
            .ToList();
        if (unviableXenotypes.Count > 0)
        {
            foreach (IGrouping<XenotypeDef, VariantEvaluation> group in unviableXenotypes)
            {
                List<VariantEvaluation> invalidForXenotype = group.ToList();
                AddRoleError(
                    issues,
                    "pawn.xenotype.no_valid_generation_path",
                    role,
                    label
                    + " cannot generate as "
                    + DefLabel(group.Key)
                    + " - all combinations "
                    + FormatFailureDescriptions(invalidForXenotype)
                    + FormatExamples(invalidForXenotype),
                    role.overrideXenotypes ? "allowedXenotypeDefNames" : "generationConstraints");
            }
            return;
        }

        List<VariantEvaluation> invalid = evaluations.Where(evaluation => !evaluation.Valid).ToList();
        if (invalid.Count == 0)
        {
            return;
        }

        if (invalid.Count == evaluations.Count)
        {
            AddRoleError(
                issues,
                "pawn.feasibility.none",
                role,
                label
                + " cannot generate - all combinations "
                + FormatFailureDescriptions(invalid)
                + FormatExamples(invalid),
                "generationConstraints");
        }
    }
}
