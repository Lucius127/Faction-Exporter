using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public enum FactionRelationMode
{
    Unspecified,
    Neutral,
    Hostile,
    PermanentEnemy
}

