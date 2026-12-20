using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static List<SkillDef> EffectiveRequiredSkills(FactionPawnRoleDraft role, PawnKindDef source)
    {
        List<SkillDef> custom = role.skillRanges
            .Where(skill => skill != null && !string.IsNullOrWhiteSpace(skill.skillDefName))
            .Select(skill => DefDatabase<SkillDef>.GetNamedSilentFail(skill.skillDefName))
            .Where(def => def != null)
            .Distinct()
            .ToList();
        if (custom.Count > 0)
        {
            return custom;
        }

        return (source.skills ?? new List<SkillRange>())
            .Where(skill => skill?.Skill != null)
            .Select(skill => skill.Skill)
            .Distinct()
            .ToList();
    }

    private static Dictionary<SkillDef, int> EffectiveSkillMaximums(
        FactionPawnRoleDraft role,
        PawnKindDef source)
    {
        Dictionary<SkillDef, int> result = new Dictionary<SkillDef, int>();
        List<PawnRoleSkillDraft> custom = role.skillRanges
            .Where(skill => skill != null && !string.IsNullOrWhiteSpace(skill.skillDefName))
            .ToList();
        if (custom.Count > 0)
        {
            foreach (PawnRoleSkillDraft skill in custom)
            {
                SkillDef def = DefDatabase<SkillDef>.GetNamedSilentFail(skill.skillDefName);
                if (def == null)
                {
                    continue;
                }

                int maximum = Math.Max(0, Math.Min(20, Math.Max(skill.min, skill.max)));
                result[def] = result.TryGetValue(def, out int existing)
                    ? Math.Min(existing, maximum)
                    : maximum;
            }
            return result;
        }

        foreach (SkillRange skill in source.skills ?? new List<SkillRange>())
        {
            if (skill?.Skill == null)
            {
                continue;
            }

            int maximum = Math.Max(0, Math.Min(20, skill.Range.max));
            result[skill.Skill] = result.TryGetValue(skill.Skill, out int existing)
                ? Math.Min(existing, maximum)
                : maximum;
        }
        return result;
    }

    private static List<TraitChoice> EffectiveForcedTraits(FactionPawnRoleDraft role)
    {
        List<TraitChoice> custom = role.forcedTraits
            .Where(trait => trait != null && !string.IsNullOrWhiteSpace(trait.traitDefName))
            .Select(trait => new TraitChoice(
                DefDatabase<TraitDef>.GetNamedSilentFail(trait.traitDefName),
                trait.degree,
                trait.traitDefName))
            .ToList();
        if (custom.Count > 0)
        {
            return custom;
        }

        PawnKindDef source = DefDatabase<PawnKindDef>.GetNamedSilentFail(role.sourcePawnKindDefName);
        return (source?.forcedTraits ?? new List<TraitRequirement>())
            .Where(trait => trait?.def != null)
            .Select(trait => new TraitChoice(trait.def, trait.degree ?? 0, trait.def.defName))
            .ToList();
    }

    private static List<TraitChoice> EffectiveDisallowedTraits(FactionPawnRoleDraft role)
    {
        List<PawnRoleTraitDraft> customRows = role.disallowedTraits
            .Where(trait => trait != null && !string.IsNullOrWhiteSpace(trait.traitDefName))
            .ToList();
        if (customRows.Count > 0)
        {
            return customRows
                .Select(trait =>
                {
                    TraitDef def = DefDatabase<TraitDef>.GetNamedSilentFail(trait.traitDefName);
                    int? degree = def?.degreeDatas != null && def.degreeDatas.Count > 1
                        ? trait.degree
                        : (int?)null;
                    return new TraitChoice(def, degree, trait.traitDefName);
                })
                .ToList();
        }

        PawnKindDef source = DefDatabase<PawnKindDef>.GetNamedSilentFail(role.sourcePawnKindDefName);
        List<TraitChoice> result = (source?.disallowedTraits ?? new List<TraitDef>())
            .Where(def => def != null)
            .Select(def => new TraitChoice(def, null, def.defName))
            .ToList();
        result.AddRange((source?.disallowedTraitsWithDegree ?? new List<TraitRequirement>())
            .Where(trait => trait?.def != null)
            .Select(trait => new TraitChoice(trait.def, trait.degree, trait.def.defName)));
        return result;
    }

    private static FactionDef RoyalTitleFactionForDraft(FactionExportDraft draft)
    {
        FactionDef factionDef = !string.IsNullOrWhiteSpace(draft.outputDefName)
            ? DefDatabase<FactionDef>.GetNamedSilentFail(draft.outputDefName)
            : null;
        if (factionDef?.HasRoyalTitles != true && !string.IsNullOrWhiteSpace(draft.sourceDefName))
        {
            factionDef = DefDatabase<FactionDef>.GetNamedSilentFail(draft.sourceDefName);
        }

        return factionDef;
    }

}
