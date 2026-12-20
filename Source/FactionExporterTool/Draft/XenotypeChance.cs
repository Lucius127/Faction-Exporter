using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed class XenotypeChanceDraft
{
    public string xenotypeDefName;
    public float chance;
    public string chanceBuffer;

    public XenotypeChanceDraft(string xenotypeDefName, float chance)
    {
        this.xenotypeDefName = xenotypeDefName ?? string.Empty;
        this.chance = chance;
        SyncBuffer();
    }

    public void SyncBuffer()
    {
        chanceBuffer = Mathf.RoundToInt(chance * 100f).ToString();
    }
}

