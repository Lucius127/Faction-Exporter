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

internal sealed class SavedDraftInfo
{
    public SavedDraftInfo(string path, string label, string outputDefName, string draftId)
    {
        Path = path ?? string.Empty;
        OutputDefName = outputDefName ?? string.Empty;
        DraftId = draftId ?? string.Empty;
        string displayLabel = string.IsNullOrWhiteSpace(label) ? "Unnamed faction" : label;
        DisplayLabel = string.IsNullOrWhiteSpace(outputDefName)
            ? displayLabel
            : displayLabel + " - " + outputDefName;
    }

    public string Path { get; }
    public string OutputDefName { get; }
    public string DraftId { get; }
    public string DisplayLabel { get; }
}

