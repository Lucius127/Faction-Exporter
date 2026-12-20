using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed class PawnLoadoutDraft
{
    public string id;
    public string label;
    public readonly List<string> weaponTags = new List<string>();
    public readonly List<string> apparelTags = new List<string>();

    public PawnLoadoutDraft(string id, string label)
    {
        this.id = id ?? string.Empty;
        this.label = label ?? string.Empty;
    }
}

