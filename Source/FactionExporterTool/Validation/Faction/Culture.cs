using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateCulture(List<FactionValidationIssue> issues, FactionExportDraft draft)
    {
        AddMissingDefIssues<CultureDef>(
            issues,
            draft.allowedCultureDefNames,
            "culture.allowed",
            FactionValidationArea.Culture,
            "Allowed culture");
        if (!ModsConfig.IdeologyActive) return;

        AddMissingDefIssues<PreceptDef>(
            issues,
            draft.disallowedPreceptDefNames,
            "culture.disallowed_precept",
            FactionValidationArea.Culture,
            "Disallowed precept");

        AddMissingDefIssues<MemeDef>(
            issues,
            draft.requiredMemeDefNames,
            "culture.required_meme",
            FactionValidationArea.Culture,
            "Required meme");
        AddMissingDefIssues<MemeDef>(
            issues,
            draft.allowedMemeDefNames,
            "culture.allowed_meme",
            FactionValidationArea.Culture,
            "Allowed meme");
        AddMissingDefIssues<MemeDef>(
            issues,
            draft.EffectiveDisallowedMemeDefNames,
            "culture.disallowed_meme",
            FactionValidationArea.Culture,
            "Disallowed meme");
        AddMissingDefIssues<StyleCategoryDef>(
            issues,
            draft.styleCategoryDefNames,
            "culture.style",
            FactionValidationArea.Culture,
            "Allowed style");

        HashSet<string> allowed = DefNameSet(draft.allowedMemeDefNames);
        HashSet<string> disallowed = DefNameSet(draft.EffectiveDisallowedMemeDefNames);
        HashSet<string> required = DefNameSet(draft.requiredMemeDefNames);
        List<MemeDef> requiredDefs = required
            .Select(DefDatabase<MemeDef>.GetNamedSilentFail)
            .Where(def => def != null)
            .ToList();
        int requiredStructureCount = requiredDefs.Count(def => def.category == MemeCategory.Structure);
        if (requiredStructureCount > 1)
        {
            AddError(
                issues,
                "culture.structure.multiple_required",
                FactionValidationArea.Culture,
                "Choose only one required ideology structure.");
        }
        else if (requiredStructureCount == 0
                 && !FactionExportXmlWriter.TemplateStructureMemes(draft).Any(meme =>
                     !requiredDefs.Any(requiredMeme => SharesExclusionTag(requiredMeme.exclusionTags, meme.exclusionTags)))
                 && !HasSelectableStructureMeme(allowed, disallowed, requiredDefs))
        {
            AddError(
                issues,
                "culture.structure.none_selectable",
                FactionValidationArea.Culture,
                "No ideology structure is available. Choose a required or allowed structure.");
        }

        for (int i = 0; i < requiredDefs.Count; i++)
        {
            for (int j = i + 1; j < requiredDefs.Count; j++)
            {
                if (SharesExclusionTag(requiredDefs[i].exclusionTags, requiredDefs[j].exclusionTags))
                {
                    AddError(
                        issues,
                        "culture.meme.required_conflict",
                        FactionValidationArea.Culture,
                        "Conflicting required memes: "
                        + DefLabel(requiredDefs[i])
                        + " and "
                        + DefLabel(requiredDefs[j])
                        + ".");
                }
            }
        }
    }

}
