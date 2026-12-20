using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed class PawnRoleSkillDraft
{
    public string skillDefName;
    public int min;
    public int max;
    public string minBuffer;
    public string maxBuffer;

    public PawnRoleSkillDraft(string skillDefName, int min, int max)
    {
        this.skillDefName = skillDefName ?? string.Empty;
        this.min = min;
        this.max = max;
        SyncBuffers();
    }

    public void SyncBuffers()
    {
        minBuffer = min.ToString();
        maxBuffer = max.ToString();
    }
}

