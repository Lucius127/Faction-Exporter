using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal sealed class FactionValidationResult
{
    public FactionValidationResult(IEnumerable<FactionValidationIssue> issues)
    {
        Issues = (issues ?? Enumerable.Empty<FactionValidationIssue>())
            .Where(issue => issue != null && !string.IsNullOrWhiteSpace(issue.Message))
            .GroupBy(
                issue => issue.Severity + "|" + issue.Code + "|" + issue.RoleId + "|" + issue.Field + "|" + issue.Message,
                StringComparer.Ordinal)
            .Select(group => group.First())
            .ToList();
        Errors = Issues.Where(issue => issue.Severity == FactionValidationSeverity.Error).ToList();
        Warnings = Issues.Where(issue => issue.Severity == FactionValidationSeverity.Warning).ToList();
    }

    public IReadOnlyList<FactionValidationIssue> Issues { get; }
    public IReadOnlyList<FactionValidationIssue> Errors { get; }
    public IReadOnlyList<FactionValidationIssue> Warnings { get; }
    public bool CanExport => Errors.Count == 0;

    public string FormatErrors()
    {
        return string.Join(
            Environment.NewLine,
            Errors.Select(issue => "- " + issue.Message));
    }
}

