using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static List<BackstoryDef> BackstoryPool(
        FactionExportDraft draft,
        FactionPawnRoleDraft role,
        PawnKindDef source,
        BackstorySlot slot,
        DevelopmentalStage possibleStages,
        out bool fixedPool)
    {
        List<BackstoryDef> fixedBackstories = slot == BackstorySlot.Childhood
            ? source.fixedChildBackstories
            : source.fixedAdultBackstories;
        if (fixedBackstories != null && fixedBackstories.Any(backstory => backstory != null))
        {
            fixedPool = true;
            return fixedBackstories.Where(backstory => backstory != null).Distinct().ToList();
        }

        fixedPool = false;
        IEnumerable<BackstoryDef> loaded = BackstoryCategoryUtility.LoadedBackstoriesForSlot(slot);
        List<BackstoryCategoryFilter> filters = EffectiveBackstoryFilters(
            draft,
            role,
            source,
            possibleStages);
        return loaded.Where(backstory => filters.Any(filter => filter.Matches(backstory))).Distinct().ToList();
    }

    private static List<BackstoryCategoryFilter> EffectiveBackstoryFilters(
        FactionExportDraft draft,
        FactionPawnRoleDraft role,
        PawnKindDef source,
        DevelopmentalStage possibleStages)
    {
        List<BackstoryCategoryFilter> filters = new List<BackstoryCategoryFilter>();
        if ((possibleStages & (DevelopmentalStage.Newborn | DevelopmentalStage.Baby)) != DevelopmentalStage.None)
        {
            filters.Add(new BackstoryCategoryFilter
            {
                categories = new List<string> { "Newborn" }
            });
        }
        if ((possibleStages & DevelopmentalStage.Child) != DevelopmentalStage.None)
        {
            filters.Add(new BackstoryCategoryFilter
            {
                categories = new List<string> { "Child" }
            });
        }
        if ((possibleStages & DevelopmentalStage.Adult) != DevelopmentalStage.None)
        {
            if (role.backstoryCategoriesInitialized)
            {
                filters.Add(CreateBackstoryFilter(
                    role.backstoryChildhoodCategoryNames,
                    role.backstoryAdulthoodCategoryNames));
            }
            else
            {
                if (source.backstoryFilters != null)
                {
                    filters.AddRange(source.backstoryFilters.Where(filter => filter != null && filter.commonality > 0f));
                }
                filters.Add(CreateBackstoryFilter(
                    FactionExportXmlWriter.EffectiveFactionBackstoryCategories(draft, BackstorySlot.Childhood),
                    FactionExportXmlWriter.EffectiveFactionBackstoryCategories(draft, BackstorySlot.Adulthood)));
            }
        }
        if (filters.Count == 0)
        {
            filters.Add(new BackstoryCategoryFilter
            {
                categories = new List<string> { "Civil" }
            });
        }
        return filters;
    }

    private static List<SolidBioOption> SolidBioOptions(
        FactionExportDraft draft,
        FactionPawnRoleDraft role,
        PawnKindDef source,
        DevelopmentalStage possibleStages,
        WorkTags pawnKindRequiredWorkTags,
        IReadOnlyList<TraitChoice> disallowedTraits,
        Gender? requestFixedGender)
    {
        DevelopmentalStage solidBioStages = possibleStages
                                             & (DevelopmentalStage.Child | DevelopmentalStage.Adult);
        if (solidBioStages == DevelopmentalStage.None)
        {
            return new List<SolidBioOption>();
        }
        if (!TryGetGenerationAgePossibilities(
                source,
                solidBioStages,
                out _,
                out bool canGenerateUnderTwenty,
                out bool canGenerateAtLeastTwenty,
                out _,
                out _))
        {
            return new List<SolidBioOption>();
        }

        List<BackstoryCategoryFilter> filters = EffectiveBackstoryFilters(
            draft,
            role,
            source,
            solidBioStages);
        Gender? generatedGender = requestFixedGender ?? source.fixedGender;
        if (!generatedGender.HasValue
            && source.race?.race?.forceGender != Gender.None)
        {
            generatedGender = source.race.race.forceGender;
        }
        List<SolidBioOption> options = new List<SolidBioOption>();
        foreach (PawnBio bio in SolidBioDatabase.allBios ?? new List<PawnBio>())
        {
            if (bio?.childhood == null
                || (role.IsFactionLeader && !bio.pirateKing)
                || !SolidBioGenderMatches(bio, generatedGender)
                || !filters.Any(filter => filter.Matches(bio))
                || (bio.childhood.workDisables & pawnKindRequiredWorkTags) != WorkTags.None
                || (bio.adulthood != null
                    && (bio.adulthood.workDisables & pawnKindRequiredWorkTags) != WorkTags.None))
            {
                continue;
            }

            ConstraintOption childhood = ConstraintOption.ForBackstory(
                bio.childhood,
                disallowedTraits,
                "solid childhood");
            if (canGenerateUnderTwenty)
            {
                options.Add(new SolidBioOption(
                    childhood,
                    ConstraintOption.Empty("no adult backstory")));
            }
            if (canGenerateAtLeastTwenty && bio.adulthood != null)
            {
                options.Add(new SolidBioOption(
                    childhood,
                    ConstraintOption.ForBackstory(
                        bio.adulthood,
                        disallowedTraits,
                        "solid adulthood")));
            }
        }
        return options;
    }

    private static bool SolidBioGenderMatches(PawnBio bio, Gender? fixedGender)
    {
        if (!fixedGender.HasValue
            || fixedGender.Value == Gender.None
            || bio.gender == GenderPossibility.Either)
        {
            return true;
        }
        return fixedGender.Value == Gender.Male
            ? bio.gender == GenderPossibility.Male
            : fixedGender.Value == Gender.Female
                ? bio.gender == GenderPossibility.Female
                : true;
    }

    private static BackstoryCategoryFilter CreateBackstoryFilter(
        IEnumerable<string> childhoodCategories,
        IEnumerable<string> adulthoodCategories)
    {
        List<string> childhood = BackstoryCategoryUtility.NormalizeForSlot(
            childhoodCategories,
            BackstorySlot.Childhood);
        List<string> adulthood = BackstoryCategoryUtility.NormalizeForSlot(
            adulthoodCategories,
            BackstorySlot.Adulthood);
        return new BackstoryCategoryFilter
        {
            categoriesChildhood = childhood.Count > 0 ? childhood : null,
            categoriesAdulthood = adulthood.Count > 0 ? adulthood : null
        };
    }

}
