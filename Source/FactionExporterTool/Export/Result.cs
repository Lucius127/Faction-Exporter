using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed class FactionExportResult
{
    public FactionExportResult(
        string modRoot,
        string aboutPath,
        string factionDefPath,
        IEnumerable<string> warnings = null)
    {
        ModRoot = modRoot;
        AboutPath = aboutPath;
        FactionDefPath = factionDefPath;
        Warnings = (warnings ?? Enumerable.Empty<string>())
            .Where(warning => !string.IsNullOrWhiteSpace(warning))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    public string ModRoot { get; }
    public string AboutPath { get; }
    public string FactionDefPath { get; }
    public IReadOnlyList<string> Warnings { get; }
}

