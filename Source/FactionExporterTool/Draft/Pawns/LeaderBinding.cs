using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed class FixedLeaderRoleBindingDraft
{
    public string sourcePawnKindDefName;
    public string roleId;

    public FixedLeaderRoleBindingDraft(string sourcePawnKindDefName, string roleId)
    {
        this.sourcePawnKindDefName = sourcePawnKindDefName ?? string.Empty;
        this.roleId = roleId ?? string.Empty;
    }
}

