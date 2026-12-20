using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed class PawnRoleTraitDraft
{
    public string traitDefName;
    public int degree;
    public string degreeBuffer;

    public PawnRoleTraitDraft(string traitDefName, int degree)
    {
        this.traitDefName = traitDefName ?? string.Empty;
        this.degree = degree;
        SyncBuffer();
    }

    public void SyncBuffer()
    {
        degreeBuffer = degree.ToString();
    }
}

