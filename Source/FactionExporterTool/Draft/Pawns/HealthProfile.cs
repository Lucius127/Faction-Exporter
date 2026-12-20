using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public enum PawnRoleHealthProfile
{
    Template,
    None,
    Light,
    Standard,
    Heavy,
    Elite,
    Prosthetics,
    BasicImplants,
    Bionics,
    CombatBionics,
    RoyalImplants,
    Custom
}

