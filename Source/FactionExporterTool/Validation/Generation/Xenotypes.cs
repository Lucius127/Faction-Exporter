using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static List<ConstraintOption> EffectiveXenotypeOptions(
        FactionExportDraft draft,
        FactionPawnRoleDraft role,
        float minimumGenerationAge,
        float maximumGenerationAge)
    {
        if (!ModsConfig.BiotechActive)
        {
            return new List<ConstraintOption> { ConstraintOption.Empty("no xenotype") };
        }

        List<XenotypeDef> xenotypes = PossibleRoleXenotypes(draft, role);

        float youngerAge = Math.Max(0f, minimumGenerationAge);
        float olderAge = Math.Max(youngerAge, maximumGenerationAge);
        List<ConstraintOption> options = new List<ConstraintOption>();
        foreach (XenotypeDef xenotype in xenotypes)
        {
            List<XenotypeChance> secondaryChances = (xenotype.doubleXenotypeChances
                                                       ?? new List<XenotypeChance>())
                .Where(chance => chance?.xenotype != null && chance.chance > 0f)
                .ToList();
            float secondaryTotal = secondaryChances.Sum(chance => chance.chance);
            if (secondaryTotal < 1f || secondaryChances.Count == 0)
            {
                options.Add(ConstraintOption.ForXenotype(xenotype, youngerAge, "at younger ages"));
                if (olderAge > youngerAge)
                {
                    options.Add(ConstraintOption.ForXenotype(xenotype, olderAge, "at older ages"));
                }
            }
            foreach (XenotypeChance secondary in secondaryChances)
            {
                options.Add(ConstraintOption.ForXenotypeCombination(
                    xenotype,
                    secondary.xenotype,
                    youngerAge,
                    "at younger ages"));
                if (olderAge > youngerAge)
                {
                    options.Add(ConstraintOption.ForXenotypeCombination(
                        xenotype,
                        secondary.xenotype,
                        olderAge,
                        "at older ages"));
                }
            }
        }
        return CompactOptions(options);
    }

    private static List<XenotypeDef> PossibleRoleXenotypes(FactionExportDraft draft, FactionPawnRoleDraft role)
    {
        if (!ModsConfig.BiotechActive) return new List<XenotypeDef>();
        PawnXenotypeRules rules = FactionExportXmlWriter.RoleXenotypeRules(draft, role);
        List<MemeDef> required = FactionExportXmlWriter.RequiredXenotypeMemes(draft);
        var result = new HashSet<XenotypeDef>();
        void Add(IEnumerable<MemeDef> memes)
        {
            foreach (XenotypeChanceDraft chance in FactionExportXmlWriter.EffectivePawnXenotypeChances(draft, rules, memes))
            {
                XenotypeDef def = DefDatabase<XenotypeDef>.GetNamedSilentFail(chance.xenotypeDefName);
                if (def != null && chance.chance > 0f) result.Add(def);
            }
        }
        Add(required);
        foreach (MemeDef meme in PotentialIdeologyMemes(draft).Where(meme => meme.xenotypeSet?.Count > 0 && !required.Contains(meme)))
            Add(required.Concat(new[] { meme }));
        return result.ToList();
    }

    private static IEnumerable<MemeDef> PotentialIdeologyMemes(FactionExportDraft draft)
    {
        if (!ModsConfig.IdeologyActive) yield break;
        HashSet<string> requiredNames = DefNameSet(draft.requiredMemeDefNames);
        HashSet<string> allowedNames = DefNameSet(draft.allowedMemeDefNames);
        HashSet<string> disallowedNames = DefNameSet(draft.EffectiveDisallowedMemeDefNames);
        List<MemeDef> required = requiredNames
            .Select(DefDatabase<MemeDef>.GetNamedSilentFail)
            .Where(def => def != null)
            .ToList();
        HashSet<MemeDef> seen = new HashSet<MemeDef>();
        foreach (MemeDef meme in required)
        {
            if (seen.Add(meme))
            {
                yield return meme;
            }
        }

        IEnumerable<MemeDef> candidates = allowedNames.Count > 0
            ? allowedNames.Select(DefDatabase<MemeDef>.GetNamedSilentFail)
            : DefDatabase<MemeDef>.AllDefsListForReading;
        HashSet<MemeDef> templateStructures = new HashSet<MemeDef>(FactionExportXmlWriter.TemplateStructureMemes(draft));
        foreach (MemeDef meme in candidates.Concat(templateStructures).Where(def => def != null))
        {
            if (seen.Contains(meme)
                || (meme.category != MemeCategory.Normal && meme.category != MemeCategory.Structure)
                || (meme.category == MemeCategory.Normal && meme.randomizationSelectionWeightFactor <= 0f)
                || (!templateStructures.Contains(meme) && (disallowedNames.Contains(meme.defName) || meme.factionWhitelist != null))
                || required.Any(requiredMeme => SharesExclusionTag(requiredMeme.exclusionTags, meme.exclusionTags)))
            {
                continue;
            }

            seen.Add(meme);
            yield return meme;
        }
    }

    private static IEnumerable<string> PositiveFactionXenotypeDefNames(FactionExportDraft draft)
    {
        return draft.xenotypeChances
            .Where(chance => chance != null
                             && !string.IsNullOrWhiteSpace(chance.xenotypeDefName)
                             && IsFiniteNonNegative(chance.chance)
                             && chance.chance > 0f)
            .Select(chance => chance.xenotypeDefName.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

}
