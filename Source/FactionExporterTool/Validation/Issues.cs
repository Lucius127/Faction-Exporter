using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static bool HasSelectableStructureMeme(
        HashSet<string> allowed,
        HashSet<string> disallowed,
        IReadOnlyList<MemeDef> required)
    {
        foreach (MemeDef meme in DefDatabase<MemeDef>.AllDefsListForReading)
        {
            if (meme == null
                || meme.category != MemeCategory.Structure
                || meme.randomizationSelectionWeightFactor <= 0f
                || meme.factionWhitelist != null
                || disallowed.Contains(meme.defName)
                || (allowed.Count > 0 && !allowed.Contains(meme.defName))
                || required.Any(requiredMeme => SharesExclusionTag(requiredMeme.exclusionTags, meme.exclusionTags)))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private static bool SharesExclusionTag(IEnumerable<string> first, IEnumerable<string> second)
    {
        HashSet<string> tags = new HashSet<string>(
            (first ?? Enumerable.Empty<string>()).Where(value => !string.IsNullOrWhiteSpace(value)),
            StringComparer.OrdinalIgnoreCase);
        return (second ?? Enumerable.Empty<string>()).Any(value => !string.IsNullOrWhiteSpace(value) && tags.Contains(value));
    }

    private static HashSet<string> DefNameSet(IEnumerable<string> values)
    {
        return new HashSet<string>(
            (values ?? Enumerable.Empty<string>())
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim()),
            StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsCombatRole(FactionPawnRoleDraft role)
    {
        return FactionTechPreset.IsCombatPawnType(role?.pawnType);
    }

    private static bool IsLeaderRole(FactionPawnRoleDraft role)
    {
        return role?.IsFactionLeader == true;
    }

    private static bool IsFiniteNonNegative(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
    }

    private static string WorkTagsLabel(WorkTags tags)
    {
        return string.Join(
            ", ",
            Enum.GetValues(typeof(WorkTags))
                .Cast<WorkTags>()
                .Where(value => value != WorkTags.None
                                && IsSingleFlag(value)
                                && (tags & value) != WorkTags.None)
                .Select(value => value.ToString()));
    }

    private static bool IsSingleFlag(WorkTags value)
    {
        long number = Convert.ToInt64(value);
        return number > 0 && (number & (number - 1)) == 0;
    }

    private static string DefLabel(Def def)
    {
        if (def == null)
        {
            return "unknown";
        }
        return string.IsNullOrWhiteSpace(def.label) ? def.defName : def.label;
    }

    private static void AddError(
        List<FactionValidationIssue> issues,
        string code,
        FactionValidationArea area,
        string message)
    {
        issues.Add(new FactionValidationIssue(code, FactionValidationSeverity.Error, area, message));
    }

    private static void AddWarning(
        List<FactionValidationIssue> issues,
        string code,
        FactionValidationArea area,
        string message)
    {
        issues.Add(new FactionValidationIssue(code, FactionValidationSeverity.Warning, area, message));
    }

    private static void AddRoleError(
        List<FactionValidationIssue> issues,
        string code,
        FactionPawnRoleDraft role,
        string message,
        string field)
    {
        issues.Add(new FactionValidationIssue(
            code,
            FactionValidationSeverity.Error,
            FactionValidationArea.PawnTypes,
            message,
            role?.id,
            field));
    }

    private static void AddRoleWarning(
        List<FactionValidationIssue> issues,
        string code,
        FactionPawnRoleDraft role,
        string message,
        string field)
    {
        issues.Add(new FactionValidationIssue(
            code,
            FactionValidationSeverity.Warning,
            FactionValidationArea.PawnTypes,
            message,
            role?.id,
            field));
    }

}
