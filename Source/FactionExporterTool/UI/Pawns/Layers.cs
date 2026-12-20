using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow
{
    private sealed partial class PawnKindEditorWindow
    {
        private static readonly string[] ApparelSections = { "Head", "Neck", "Torso", "Arms and hands", "Legs", "Feet", "Accessories" };

        private static string ApparelSection(ThingDef def)
        {
            if (def?.apparel == null) return "Unavailable";
            List<BodyPartGroupDef> groups = def.apparel.bodyPartGroups;
            if (groups == null) return "Accessories";
            if (groups.Any(group => group.defName.IndexOf("Head", StringComparison.OrdinalIgnoreCase) >= 0 || group.defName == "Eyes" || group.defName == "Mouth")) return "Head";
            if (groups.Any(group => group.defName == "Neck") && !groups.Any(group => group.defName == "Torso")) return "Neck";
            if (groups.Any(group => group.defName == "Torso")) return "Torso";
            if (groups.Any(group => group.defName == "Arms" || group.defName == "Hands")) return "Arms and hands";
            if (groups.Any(group => group.defName == "Legs")) return "Legs";
            if (groups.Any(group => group.defName == "Feet")) return "Feet";
            return "Accessories";
        }

        private static int ApparelSectionOrder(string section) => section switch
        {
            "Head" => 0, "Neck" => 1, "Torso" => 2, "Arms and hands" => 3, "Legs" => 4, "Feet" => 5, "Accessories" => 6, _ => 7
        };

    }
}
