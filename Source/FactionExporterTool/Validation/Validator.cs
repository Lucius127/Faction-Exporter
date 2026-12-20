using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static readonly Dictionary<string, HashSet<string>> WeaponTagProviderPackageIds = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
    private static readonly HashSet<string> ApparelTagProviders = new HashSet<string>(StringComparer.Ordinal);
    private static int indexedThingDefCount = -1;

    public static FactionValidationResult Validate(
        FactionExportDraft draft,
        FactionValidationScope scope = FactionValidationScope.Full)
    {
        List<FactionValidationIssue> issues = new List<FactionValidationIssue>();
        if (draft == null)
        {
            AddError(issues, "draft.missing", FactionValidationArea.Identity, "No draft loaded.");
            return new FactionValidationResult(issues);
        }

        if (scope != FactionValidationScope.XenotypesOnly)
        {
            ValidateIdentity(issues, draft);
            ValidateBehavior(issues, draft);
            ValidateCulture(issues, draft);
            ValidateTrade(issues, draft);
            ValidatePawnTypes(issues, draft, scope == FactionValidationScope.Full);
        }

        ValidateXenotypes(issues, draft);
        if (scope == FactionValidationScope.Full && !issues.Any(issue => issue.Severity == FactionValidationSeverity.Error))
        {
            ValidateOrbitalSettlementPawns(issues, draft);
            ValidateCaravanPawns(issues, draft);
        }
        return new FactionValidationResult(issues);
    }

    public static FactionValidationResult EnsureCanExport(FactionExportDraft draft)
    {
        FactionValidationResult result = Validate(draft);
        if (!result.CanExport)
        {
            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(issue => issue.Message)));
        }

        return result;
    }

}
