using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal sealed class FactionValidationIssue
{
    public FactionValidationIssue(
        string code,
        FactionValidationSeverity severity,
        FactionValidationArea area,
        string message,
        string roleId = null,
        string field = null)
    {
        Code = code ?? string.Empty;
        Severity = severity;
        Area = area;
        Message = message ?? string.Empty;
        RoleId = roleId;
        Field = field;
    }

    public string Code { get; }
    public FactionValidationSeverity Severity { get; }
    public FactionValidationArea Area { get; }
    public string Message { get; }
    public string RoleId { get; }
    public string Field { get; }
}

