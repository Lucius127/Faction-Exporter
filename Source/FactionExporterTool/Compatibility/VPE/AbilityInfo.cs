using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;

namespace FactionExporterTool;

internal sealed class VpeAbilityInfo
{
    internal VpeAbilityInfo(
        string defName,
        string label,
        int level,
        string pathDefName,
        string pathLabel,
        IReadOnlyList<string> prerequisiteDefNames,
        string packageId)
    {
        DefName = defName ?? string.Empty;
        Label = label ?? DefName;
        Level = level;
        PathDefName = pathDefName ?? string.Empty;
        PathLabel = pathLabel ?? PathDefName;
        PrerequisiteDefNames = prerequisiteDefNames ?? Array.Empty<string>();
        PackageId = packageId ?? string.Empty;
    }

    internal string DefName { get; }
    internal string Label { get; }
    internal int Level { get; }
    internal string PathDefName { get; }
    internal string PathLabel { get; }
    internal IReadOnlyList<string> PrerequisiteDefNames { get; }
    internal string PackageId { get; }
}
