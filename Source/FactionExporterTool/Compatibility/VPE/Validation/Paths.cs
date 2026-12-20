using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateVpePathRequirements(
        List<FactionValidationIssue> issues,
        FactionExportDraft draft,
        FactionPawnRoleDraft role,
        PawnKindDef source,
        string label,
        VpePathInfo path,
        string focusDefName)
    {
        if (!string.IsNullOrWhiteSpace(path.RequiredFocusDefName)
            && !string.IsNullOrWhiteSpace(focusDefName)
            && !string.Equals(path.RequiredFocusDefName, focusDefName, StringComparison.OrdinalIgnoreCase))
        {
            AddRoleError(
                issues,
                "pawn.vpe.path.focus_mismatch",
                role,
                label + " VPE path " + path.Label + " requires meditation focus " + path.RequiredFocusDefName + ", not " + focusDefName + ".",
                "meditationFocusDefName");
        }

        ValidateVpeBackstoryRequirements(
            issues,
            draft,
            role,
            source,
            label,
            "VPE path " + path.Label,
            path.RequiredBackstories,
            "vpePathDefNames");
        ValidateVpeMemeRequirement(issues, draft, role, label, path);
        ValidateVpeGeneRequirement(issues, draft, role, source, label, path);
        if (path.RequiredMechanitor)
        {
            AddRoleError(
                issues,
                "pawn.vpe.path.mechanitor",
                role,
                label + " VPE path " + path.Label + " requires a player-controlled mechanitor.",
                "vpePathDefNames");
        }
    }

    private static void ValidateVpeMemeRequirement(
        List<FactionValidationIssue> issues,
        FactionExportDraft draft,
        FactionPawnRoleDraft role,
        string label,
        VpePathInfo path)
    {
        if (string.IsNullOrWhiteSpace(path.RequiredMemeDefName))
        {
            return;
        }
        if (!ModsConfig.IdeologyActive)
        {
            AddRoleError(issues, "pawn.vpe.path.meme_no_ideology", role, label + " VPE path " + path.Label + " requires Ideology.", "vpePathDefNames");
            return;
        }

        MemeDef meme = DefDatabase<MemeDef>.GetNamedSilentFail(path.RequiredMemeDefName);
        if (meme == null)
        {
            AddRoleError(issues, "pawn.vpe.path.meme_missing", role, label + " VPE path " + path.Label + " requires an unavailable meme: " + path.RequiredMemeDefName + ".", "vpePathDefNames");
            return;
        }

        HashSet<string> required = DefNameSet(draft.requiredMemeDefNames);
        if (required.Contains(meme.defName))
        {
            return;
        }
        HashSet<string> allowed = DefNameSet(draft.allowedMemeDefNames);
        HashSet<string> disallowed = DefNameSet(draft.EffectiveDisallowedMemeDefNames);
        if (disallowed.Contains(meme.defName)
            || (allowed.Count > 0 && !allowed.Contains(meme.defName))
            || meme.factionWhitelist != null
            || meme.randomizationSelectionWeightFactor <= 0f)
        {
            AddRoleError(
                issues,
                "pawn.vpe.path.meme_impossible",
                role,
                label + " cannot unlock VPE path " + path.Label + " - meme " + DefLabel(meme) + " is excluded. Add it to Required memes.",
                "vpePathDefNames");
            return;
        }

        AddRoleWarning(
            issues,
            "pawn.vpe.path.meme_probabilistic",
            role,
            label + ": " + path.Label + " requires meme " + DefLabel(meme) + ".",
            "vpePathDefNames");
    }

    private static void ValidateVpeGeneRequirement(
        List<FactionValidationIssue> issues,
        FactionExportDraft draft,
        FactionPawnRoleDraft role,
        PawnKindDef source,
        string label,
        VpePathInfo path)
    {
        if (string.IsNullOrWhiteSpace(path.RequiredGeneDefName))
        {
            return;
        }
        if (!ModsConfig.BiotechActive)
        {
            AddRoleError(issues, "pawn.vpe.path.gene_no_biotech", role, label + " VPE path " + path.Label + " requires Biotech.", "vpePathDefNames");
            return;
        }

        GeneDef gene = DefDatabase<GeneDef>.GetNamedSilentFail(path.RequiredGeneDefName);
        if (gene == null)
        {
            AddRoleError(issues, "pawn.vpe.path.gene_missing", role, label + " VPE path " + path.Label + " requires an unavailable gene: " + path.RequiredGeneDefName + ".", "vpePathDefNames");
            return;
        }

        List<XenotypeDef> xenotypes = VpePossibleRoleXenotypes(draft, role);
        if (xenotypes.Count == 0)
        {
            return;
        }

        bool anyCanHaveGene = xenotypes.Any(xenotype => VpeXenotypeCanHaveGene(xenotype, gene));
        if (!anyCanHaveGene || (source != null && source.maxGenerationAge < gene.minAgeActive))
        {
            AddRoleError(
                issues,
                "pawn.vpe.path.gene_impossible",
                role,
                label + " cannot unlock VPE path " + path.Label + " - no xenotype or age allows active gene " + DefLabel(gene) + ".",
                "vpePathDefNames");
            return;
        }

        bool guaranteed = xenotypes.All(xenotype => VpeXenotypeGuaranteesGene(xenotype, gene))
            && (source == null || source.minGenerationAge >= gene.minAgeActive);
        if (!guaranteed)
        {
            AddRoleWarning(
                issues,
                "pawn.vpe.path.gene_probabilistic",
                role,
                label + ": " + path.Label + " requires active gene " + DefLabel(gene) + ".",
                "vpePathDefNames");
        }
    }

    private static List<XenotypeDef> VpePossibleRoleXenotypes(
        FactionExportDraft draft,
        FactionPawnRoleDraft role)
        => PossibleRoleXenotypes(draft, role);

    private static bool VpeXenotypeCanHaveGene(XenotypeDef xenotype, GeneDef gene)
    {
        return xenotype?.genes?.Contains(gene) == true
            || (xenotype?.doubleXenotypeChances ?? new List<XenotypeChance>())
                .Any(chance => chance?.xenotype?.genes?.Contains(gene) == true && chance.chance > 0f);
    }

    private static bool VpeXenotypeGuaranteesGene(XenotypeDef xenotype, GeneDef gene)
    {
        if (xenotype == null
            || (xenotype.doubleXenotypeChances ?? new List<XenotypeChance>())
                .Any(chance => chance?.xenotype != null && chance.chance > 0f))
        {
            return false;
        }
        return (xenotype.genes ?? new List<GeneDef>())
            .Where(value => value != null)
            .Select(value => new GeneDefWithType(value, !xenotype.inheritable))
            .ToList()
            .NonOverriddenGenes()
            .Contains(gene);
    }
}
