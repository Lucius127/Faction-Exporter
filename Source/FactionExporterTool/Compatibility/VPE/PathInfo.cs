using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;

namespace FactionExporterTool;

internal sealed class VpePathInfo
{
    internal VpePathInfo(
        string defName,
        string label,
        int order,
        string requiredFocusDefName,
        string requiredMemeDefName,
        string requiredGeneDefName,
        bool requiredMechanitor,
        IReadOnlyList<VpeBackstoryRequirement> requiredBackstories,
        string packageId)
    {
        DefName = defName ?? string.Empty;
        Label = label ?? DefName;
        Order = order;
        RequiredFocusDefName = requiredFocusDefName ?? string.Empty;
        RequiredMemeDefName = requiredMemeDefName ?? string.Empty;
        RequiredGeneDefName = requiredGeneDefName ?? string.Empty;
        RequiredMechanitor = requiredMechanitor;
        RequiredBackstories = requiredBackstories ?? Array.Empty<VpeBackstoryRequirement>();
        PackageId = packageId ?? string.Empty;
    }

    internal string DefName { get; }
    internal string Label { get; }
    internal int Order { get; }
    internal string RequiredFocusDefName { get; }
    internal string RequiredMemeDefName { get; }
    internal string RequiredGeneDefName { get; }
    internal bool RequiredMechanitor { get; }
    internal IReadOnlyList<VpeBackstoryRequirement> RequiredBackstories { get; }
    internal string PackageId { get; }
}
