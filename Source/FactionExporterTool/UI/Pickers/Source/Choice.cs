using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal sealed class SourceChoice<T>
{
    public readonly T value;
    public readonly string sourceKey;
    public readonly string sourceLabel;

    public SourceChoice(T value, string sourceKey, string sourceLabel)
    {
        this.value = value;
        this.sourceKey = string.IsNullOrWhiteSpace(sourceKey) ? "unknown" : sourceKey;
        this.sourceLabel = string.IsNullOrWhiteSpace(sourceLabel) ? "Unknown source" : sourceLabel;
    }
}
