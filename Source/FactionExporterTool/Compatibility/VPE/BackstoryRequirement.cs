using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;

namespace FactionExporterTool;

internal sealed class VpeBackstoryRequirement
{
    internal VpeBackstoryRequirement(string categoryName, BackstorySlot slot)
    {
        CategoryName = categoryName ?? string.Empty;
        Slot = slot;
    }

    internal string CategoryName { get; }
    internal BackstorySlot Slot { get; }
}
