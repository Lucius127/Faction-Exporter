using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed class WeightedDefDraft
{
    private string pawnKindDefName;
    public string defName
    {
        get => pawnKindDefName;
        set
        {
            string normalized = value ?? string.Empty;
            if (!string.Equals(pawnKindDefName, normalized, System.StringComparison.OrdinalIgnoreCase))
            {
                roleId = string.Empty;
            }
            pawnKindDefName = normalized;
        }
    }
    public string roleId;
    public float weight;
    public string weightBuffer;

    public WeightedDefDraft(string defName, float weight, string roleId = null)
    {
        pawnKindDefName = defName ?? string.Empty;
        this.roleId = roleId ?? string.Empty;
        this.weight = weight;
        SyncBuffer();
    }

    public void SyncBuffer()
    {
        weightBuffer = weight.ToString("0.###");
    }
}
