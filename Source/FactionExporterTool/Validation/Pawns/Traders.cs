using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateGeneratedTrader(
        List<FactionValidationIssue> issues,
        FactionExportDraft draft,
        bool includeExhaustiveChecks)
    {
        if (!FactionExportXmlWriter.NeedsGeneratedTraderPawnKind(draft))
        {
            return;
        }

        PawnKindDef source = FactionExportXmlWriter.ResolveGeneratedTraderPawnKindSource(draft);
        if (source?.race?.race?.Humanlike != true)
        {
            AddError(
                issues,
                "trade.generated_trader.source_missing",
                FactionValidationArea.Trade,
                "No humanlike trader pawn type is available for caravans.");
            return;
        }
        if (includeExhaustiveChecks
            && !FactionExportXmlWriter.CanExportGeneratedTraderPawnKindTemplate(source))
        {
            AddError(
                issues,
                "trade.generated_trader.template_missing",
                FactionValidationArea.Trade,
                "Caravan trader source file is missing: " + source.defName + ".");
            return;
        }

        FactionPawnRoleDraft role = new FactionPawnRoleDraft(
            "GeneratedTrader",
            "Caravan trader",
            "Trader",
            source.defName,
            string.Empty,
            1f);
        if (draft.backstoryChildhoodCategoryNames.Count > 0
            || draft.backstoryAdulthoodCategoryNames.Count > 0)
        {
            role.backstoryCategoriesInitialized = true;
            role.backstoryChildhoodCategoryNames.AddRange(draft.backstoryChildhoodCategoryNames);
            role.backstoryAdulthoodCategoryNames.AddRange(draft.backstoryAdulthoodCategoryNames);
        }

        if (includeExhaustiveChecks)
        {
            ValidateRoleFeasibility(
                issues,
                draft,
                role,
                source,
                "Caravan trader",
                DevelopmentalStage.Adult,
                requiresViolence: false);
        }
    }
}
