using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidatePawnGroupDevelopmentStages(
        List<FactionValidationIssue> issues,
        IReadOnlyCollection<PawnKindDef> combatSources,
        IReadOnlyCollection<PawnKindDef> peacefulSources)
    {
        List<PawnKindDef> allSources = combatSources
            .Concat(peacefulSources)
            .Where(source => source != null)
            .ToList();
        List<string> unavailableGroups = new List<string>();
        if (combatSources.Count > 0
            && !combatSources.Any(CanUsePawnGroupOptionWhenChildRaidersAreDisabled))
        {
            unavailableGroups.Add("Combat");
        }
        IReadOnlyCollection<PawnKindDef> peacefulOptions = peacefulSources.Count > 0
            ? peacefulSources
            : allSources;
        if (peacefulOptions.Count > 0
            && !peacefulOptions.Any(CanUsePawnGroupOptionWhenChildRaidersAreDisabled))
        {
            unavailableGroups.Add("Peaceful");
        }
        if (allSources.Count > 0
            && !allSources.Any(CanUsePawnGroupOptionWhenChildRaidersAreDisabled))
        {
            unavailableGroups.Add("Settlement");
        }
        if (unavailableGroups.Count == 0)
        {
            return;
        }

        string message = unavailableGroups.Remove("Combat")
            ? "Combat pawn groups have no eligible raiders when child raiders are disabled."
            : string.Empty;
        if (unavailableGroups.Count > 0)
        {
            message += (message.Length > 0 ? "\n" : string.Empty)
                + string.Join(", ", unavailableGroups)
                + " pawn groups have no eligible pawns when child raiders are disabled.";
        }

        AddError(
            issues,
            "pawn.group.child_raiders_unavailable",
            FactionValidationArea.PawnTypes,
            message);
    }

    private static bool CanUsePawnGroupOptionWhenChildRaidersAreDisabled(PawnKindDef source)
    {
        return source?.pawnGroupDevelopmentStage == null
            || source.pawnGroupDevelopmentStage.Value == DevelopmentalStage.Adult;
    }

    private static IReadOnlyList<Gender> PossibleLeaderRequestGenders(FactionExportDraft draft)
    {
        if (!ModsConfig.IdeologyActive)
        {
            return Array.Empty<Gender>();
        }

        HashSet<string> possibleMemes = new HashSet<string>(
            PotentialIdeologyMemes(draft).Select(meme => meme.defName),
            StringComparer.OrdinalIgnoreCase);
        List<Gender> genders = new List<Gender>();
        if (possibleMemes.Contains("MaleSupremacy"))
        {
            genders.Add(Gender.Male);
        }
        if (possibleMemes.Contains("FemaleSupremacy"))
        {
            genders.Add(Gender.Female);
        }
        return genders;
    }

    private static void ValidateGeneratedPawnKindCollisions(
        List<FactionValidationIssue> issues,
        FactionExportDraft draft)
    {
        foreach (string defName in FactionExportXmlWriter.GeneratedPawnKindDefNamesForDraft(draft))
        {
            PawnKindDef loaded = DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
            if (loaded != null && !FactionExportXmlWriter.IsGeneratedExportDef(loaded))
            {
                AddError(
                    issues,
                    "pawn.generated_def_name.collision",
                    FactionValidationArea.PawnTypes,
                    "Pawn ID is already in use: " + defName + ".");
            }
        }
    }

}
