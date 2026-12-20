using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private sealed class TraitChoice
    {
        public TraitChoice(TraitDef def, int? degree, string defName)
        {
            Def = def;
            Degree = degree;
            DefName = defName ?? def?.defName ?? string.Empty;
        }

        public TraitDef Def { get; }
        public int? Degree { get; }
        public string DefName { get; }
    }

    private sealed class ConstraintOption
    {
        public string Label { get; set; }
        public WorkTags DisabledTags { get; private set; }
        public WorkTags SelectionDisabledTags { get; private set; }
        public WorkTags SelectionRequiredTags { get; private set; }
        public HashSet<WorkTypeDef> DisabledWorkTypes { get; } = new HashSet<WorkTypeDef>();
        public List<TraitChoice> ForcedTraits { get; } = new List<TraitChoice>();
        public XenotypeDef PrimaryXenotype { get; private set; }

        public static ConstraintOption Empty(string label)
        {
            return new ConstraintOption
            {
                Label = label
            };
        }

        public static ConstraintOption ForTemplate(PawnKindDef source, IEnumerable<TraitChoice> forcedTraits)
        {
            ConstraintOption option = Empty("template " + source.defName);
            option.DisabledTags = source.disabledWorkTags;
            foreach (TraitChoice trait in forcedTraits ?? Enumerable.Empty<TraitChoice>())
            {
                option.AddTrait(trait);
            }
            return option;
        }

        public static ConstraintOption ForBackstory(
            BackstoryDef backstory,
            IReadOnlyList<TraitChoice> disallowedTraits,
            string slotLabel)
        {
            ConstraintOption option = Empty(slotLabel + " " + DefLabel(backstory));
            option.DisabledTags = backstory.workDisables;
            option.SelectionDisabledTags = backstory.workDisables;
            option.SelectionRequiredTags = backstory.requiredWorkTags;
            foreach (BackstoryTrait trait in backstory.forcedTraits ?? new List<BackstoryTrait>())
            {
                TraitChoice choice = new TraitChoice(trait.def, trait.degree, trait.def?.defName);
                if (choice.Def != null
                    && !disallowedTraits.Any(rule => rule.Def == choice.Def && !rule.Degree.HasValue))
                {
                    option.AddTrait(choice);
                }
            }
            return option;
        }

        public static ConstraintOption ForXenotype(
            XenotypeDef xenotype,
            float activeAge,
            string ageLabel)
        {
            ConstraintOption option = ForGenes(
                "xenotype "
                + DefLabel(xenotype)
                + (string.IsNullOrWhiteSpace(ageLabel) ? string.Empty : " " + ageLabel),
                (xenotype.genes ?? new List<GeneDef>())
                    .Where(gene => gene != null)
                    .Select(gene => new GeneDefWithType(gene, !xenotype.inheritable)),
                activeAge);
            option.PrimaryXenotype = xenotype;
            return option;
        }

        public static ConstraintOption ForXenotypeCombination(
            XenotypeDef primary,
            XenotypeDef secondary,
            float activeAge,
            string ageLabel)
        {
            List<GeneDefWithType> genes = new List<GeneDefWithType>();
            if (secondary.inheritable)
            {
                genes.AddRange((secondary.genes ?? new List<GeneDef>())
                    .Where(gene => gene != null)
                    .Select(gene => new GeneDefWithType(gene, xenogene: false)));
            }
            genes.AddRange((primary.genes ?? new List<GeneDef>())
                .Where(gene => gene != null)
                .Select(gene => new GeneDefWithType(gene, !primary.inheritable)));
            ConstraintOption option = ForGenes(
                "xenotypes "
                + DefLabel(primary)
                + " + "
                + DefLabel(secondary)
                + (string.IsNullOrWhiteSpace(ageLabel) ? string.Empty : " " + ageLabel),
                genes,
                activeAge);
            option.PrimaryXenotype = primary;
            return option;
        }

        public static ConstraintOption CombineBackstories(
            ConstraintOption childhood,
            ConstraintOption adulthood)
        {
            ConstraintOption result = Empty(CombinedLabel(childhood, adulthood));
            foreach (ConstraintOption option in new[] { childhood, adulthood })
            {
                if (option == null)
                {
                    continue;
                }

                result.DisabledTags |= option.DisabledTags;
                result.DisabledWorkTypes.UnionWith(option.DisabledWorkTypes);
            }
            return result;
        }

        private static string CombinedLabel(ConstraintOption childhood, ConstraintOption adulthood)
        {
            string childhoodLabel = childhood?.Label ?? string.Empty;
            string adulthoodLabel = adulthood?.Label ?? string.Empty;
            if (string.IsNullOrWhiteSpace(adulthoodLabel)
                || string.Equals(adulthoodLabel, "no adult backstory", StringComparison.Ordinal))
            {
                return childhoodLabel;
            }
            if (string.IsNullOrWhiteSpace(childhoodLabel))
            {
                return adulthoodLabel;
            }
            return childhoodLabel + ", " + adulthoodLabel;
        }

        private static ConstraintOption ForGenes(
            string label,
            IEnumerable<GeneDefWithType> sourceGenes,
            float activeAge)
        {
            ConstraintOption option = Empty(label);
            List<GeneDefWithType> typedGenes = (sourceGenes ?? Enumerable.Empty<GeneDefWithType>())
                .Where(gene => gene.geneDef != null)
                .ToList();
            List<GeneDef> genes = typedGenes.Select(gene => gene.geneDef).ToList();
            if (ModsConfig.BiotechActive && typedGenes.Count > 0)
            {
                genes = typedGenes.NonOverriddenGenes().ToList();
            }
            float biologicalYears = (float)Math.Floor(Math.Max(0f, activeAge));
            genes.RemoveAll(gene => gene.minAgeActive > biologicalYears);
            foreach (GeneDef gene in genes)
            {
                option.DisabledTags |= gene.disabledWorkTags;
                foreach (GeneticTraitData trait in gene.forcedTraits ?? new List<GeneticTraitData>())
                {
                    option.AddTrait(new TraitChoice(trait.def, trait.degree, trait.def?.defName));
                }
            }
            return option;
        }

        public string ConstraintKey()
        {
            return Convert.ToInt64(DisabledTags)
                   + "|" + PrimaryXenotype?.defName
                   + "|"
                   + Convert.ToInt64(SelectionDisabledTags)
                   + "|"
                   + Convert.ToInt64(SelectionRequiredTags)
                   + "|"
                   + string.Join(",", DisabledWorkTypes.Where(def => def != null).Select(def => def.defName).OrderBy(value => value));
        }

        private void AddTrait(TraitChoice choice)
        {
            if (choice?.Def == null || ForcedTraits.Any(existing => existing.Def == choice.Def))
            {
                return;
            }

            ForcedTraits.Add(choice);
            DisabledTags |= choice.Def.disabledWorkTags;
            foreach (WorkTypeDef workType in choice.Def.disabledWorkTypes ?? new List<WorkTypeDef>())
            {
                if (workType != null)
                {
                    DisabledWorkTypes.Add(workType);
                }
            }
        }
    }

    private sealed class ConstraintProfile
    {
        public WorkTags DisabledTags { get; private set; }
        public HashSet<WorkTypeDef> DisabledWorkTypes { get; } = new HashSet<WorkTypeDef>();
        public XenotypeDef PrimaryXenotype { get; private set; }
        public string Summary { get; private set; }

        public static ConstraintProfile Combine(params ConstraintOption[] options)
        {
            ConstraintProfile result = new ConstraintProfile();
            List<string> labels = new List<string>();
            foreach (ConstraintOption option in options.Where(option => option != null))
            {
                result.DisabledTags |= option.DisabledTags;
                result.DisabledWorkTypes.UnionWith(option.DisabledWorkTypes);
                result.PrimaryXenotype ??= option.PrimaryXenotype;
                if (!string.IsNullOrWhiteSpace(option.Label)
                    && !option.Label.StartsWith("template ", StringComparison.Ordinal)
                    && option.Label != "no adult backstory"
                    && option.Label != "no xenotype")
                {
                    labels.Add(option.Label);
                }
            }
            result.Summary = string.Join(", ", labels);
            return result;
        }

        public string ConstraintKey()
        {
            return Convert.ToInt64(DisabledTags)
                   + "|" + PrimaryXenotype?.defName
                   + "|"
                   + string.Join(",", DisabledWorkTypes.Where(def => def != null).Select(def => def.defName).OrderBy(value => value));
        }
    }

    private sealed class SolidBioOption
    {
        public SolidBioOption(
            ConstraintOption childhood,
            ConstraintOption adulthood)
        {
            Childhood = childhood;
            Adulthood = adulthood;
        }

        public ConstraintOption Childhood { get; }
        public ConstraintOption Adulthood { get; }
    }

    private sealed class VariantEvaluation
    {
        public VariantEvaluation(
            string summary,
            XenotypeDef primaryXenotype,
            Dictionary<string, string> failures)
        {
            Summary = summary;
            PrimaryXenotype = primaryXenotype;
            Failures = failures ?? new Dictionary<string, string>();
        }

        public string Summary { get; }
        public XenotypeDef PrimaryXenotype { get; }
        public Dictionary<string, string> Failures { get; }
        public bool Valid => Failures.Count == 0;
    }
}
