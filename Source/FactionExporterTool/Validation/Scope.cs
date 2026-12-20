using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal enum FactionValidationScope
{
    Full,
    Editor,
    XenotypesOnly
}

