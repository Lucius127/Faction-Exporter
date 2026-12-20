using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateVpeMeditationFocusAvailability(
        List<FactionValidationIssue> issues,
        FactionExportDraft draft,
        FactionPawnRoleDraft role,
        PawnKindDef source,
        string label,
        MeditationFocusDef focus)
    {
        List<VpeBackstoryRequirement> requirements = (focus.requiredBackstoriesAny
                                                       ?? new List<BackstoryCategoryAndSlot>())
            .Where(requirement => requirement != null && !string.IsNullOrWhiteSpace(requirement.categoryName))
            .Select(requirement => new VpeBackstoryRequirement(requirement.categoryName, requirement.slot))
            .ToList();
        ValidateVpeBackstoryRequirements(
            issues,
            draft,
            role,
            source,
            label,
            "Meditation focus " + DefLabel(focus),
            requirements,
            "meditationFocusDefName");

    }

    private static void ValidateVpeBackstoryRequirements(
        List<FactionValidationIssue> issues,
        FactionExportDraft draft,
        FactionPawnRoleDraft role,
        PawnKindDef source,
        string label,
        string subject,
        IReadOnlyList<VpeBackstoryRequirement> requirements,
        string field)
    {
        if (requirements == null || requirements.Count == 0)
        {
            return;
        }
        if (!TryVpeBackstoryAvailability(draft, role, source, requirements, out bool canMatch, out bool guaranteed))
        {
            return;
        }
        else if (!canMatch)
        {
            AddRoleError(
                issues,
                "pawn.vpe.backstory.impossible",
                role,
                label + " cannot unlock " + subject + " - no backstory matches: " + VpeBackstoryRequirementLabel(requirements) + ".",
                field);
        }
        else if (!guaranteed)
        {
            AddRoleWarning(
                issues,
                "pawn.vpe.backstory.probabilistic",
                role,
                label + ": " + subject + " requires backstory " + VpeBackstoryRequirementLabel(requirements) + ".",
                field);
        }
    }

    private static bool TryVpeBackstoryAvailability(
        FactionExportDraft draft,
        FactionPawnRoleDraft role,
        PawnKindDef source,
        IReadOnlyList<VpeBackstoryRequirement> requirements,
        out bool canMatch,
        out bool guaranteed)
    {
        canMatch = false;
        guaranteed = false;
        if (source?.race?.race?.Humanlike != true)
        {
            return false;
        }

        DevelopmentalStage generationStages = source.pawnGroupDevelopmentStage ?? DevelopmentalStage.Adult;
        if (!TryGetGenerationAgePossibilities(
                source,
                generationStages,
                out DevelopmentalStage possibleStages,
                out bool canGenerateUnderTwenty,
                out bool canGenerateAtLeastTwenty,
                out _,
                out _))
        {
            return false;
        }

        List<VpeBackstoryRequirement> childhoodRequirements = requirements
            .Where(requirement => requirement.Slot == BackstorySlot.Childhood)
            .ToList();
        List<VpeBackstoryRequirement> adulthoodRequirements = requirements
            .Where(requirement => requirement.Slot == BackstorySlot.Adulthood)
            .ToList();
        if (childhoodRequirements.Count > 0)
        {
            List<BackstoryDef> childhood = BackstoryPool(
                draft,
                role,
                source,
                BackstorySlot.Childhood,
                possibleStages,
                out _);
            bool anyChildhood = childhood.Any(backstory => VpeBackstoryMatches(backstory, childhoodRequirements));
            canMatch |= anyChildhood;
            guaranteed |= childhood.Count > 0
                && childhood.All(backstory => VpeBackstoryMatches(backstory, childhoodRequirements));
        }
        if (adulthoodRequirements.Count > 0 && canGenerateAtLeastTwenty)
        {
            List<BackstoryDef> adulthood = BackstoryPool(
                draft,
                role,
                source,
                BackstorySlot.Adulthood,
                possibleStages,
                out _);
            bool anyAdulthood = adulthood.Any(backstory => VpeBackstoryMatches(backstory, adulthoodRequirements));
            canMatch |= anyAdulthood;
            guaranteed |= !canGenerateUnderTwenty
                && adulthood.Count > 0
                && adulthood.All(backstory => VpeBackstoryMatches(backstory, adulthoodRequirements));
        }
        return true;
    }

    private static bool VpeBackstoryMatches(
        BackstoryDef backstory,
        IEnumerable<VpeBackstoryRequirement> requirements)
    {
        return backstory?.spawnCategories != null
            && requirements.Any(requirement => backstory.slot == requirement.Slot
                && backstory.spawnCategories.Contains(requirement.CategoryName));
    }

    private static string VpeBackstoryRequirementLabel(IEnumerable<VpeBackstoryRequirement> requirements)
    {
        return string.Join(
            ", ",
            requirements
                .Where(requirement => requirement != null)
                .Select(requirement => requirement.CategoryName + " (" + requirement.Slot.ToString().ToLowerInvariant() + ")")
                .Distinct(StringComparer.OrdinalIgnoreCase));
    }
}
