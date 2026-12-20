using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace FactionExporterTool;

public static partial class FactionExportXmlWriter
{
    private static void ApplyRaidRoster(XElement groups, FactionExportDraft draft, IReadOnlyList<PawnKindExportInfo> pawnKinds)
    {
        if (!draft.customizeRaidRoster) return;
        groups.SetAttributeValue("Inherit", "False");
        Dictionary<string, float> roleWeights = draft.roles
            .Where(role => role.raidAllowed && role.raidWeight > 0f && FactionTechPreset.IsCombatPawnType(role.pawnType))
            .ToDictionary(role => role.id, role => role.raidWeight, StringComparer.OrdinalIgnoreCase);
        Dictionary<string, float> selected = (pawnKinds ?? Array.Empty<PawnKindExportInfo>())
            .Where(info => !info.IsGeneratedTrader && roleWeights.ContainsKey(info.RoleId))
            .ToDictionary(info => info.GeneratedDefName, info => roleWeights[info.RoleId], StringComparer.OrdinalIgnoreCase);
        List<XElement> combatGroups = groups.Elements("li")
            .Where(group => string.Equals(group.Element("kindDef")?.Value, "Combat", StringComparison.OrdinalIgnoreCase)).ToList();
        foreach (XElement group in combatGroups)
        {
            XElement options = group.Element("options");
            foreach (XElement option in options?.Elements().ToList() ?? new List<XElement>())
            {
                if (selected.TryGetValue(option.Name.LocalName, out float weight)) option.Value = Number(weight);
                else option.Remove();
            }
            if (options == null || !options.HasElements) group.Remove();
        }

        HashSet<string> represented = new HashSet<string>(combatGroups.Where(group => group.Parent != null && CombatGroupCommonality(group) > 0f)
            .SelectMany(group => group.Element("options").Elements()).Select(option => option.Name.LocalName), StringComparer.OrdinalIgnoreCase);
        bool hasGeneralGroup = combatGroups.Any(group => group.Parent != null && CombatGroupCommonality(group) > 0f
            && (group.Element("maxTotalPoints") == null || (float)group.Element("maxTotalPoints") >= 9999999f)
            && group.Element("disallowedStrategies") == null);
        if (selected.Count == 0 || (hasGeneralGroup && selected.Keys.All(represented.Contains))) return;

        groups.Add(new XElement("li", new XElement("kindDef", "Combat"), new XElement("commonality", "100"),
            new XElement("options", selected.Select(pair => new XElement(pair.Key, Number(pair.Value))))));
    }

    private static float CombatGroupCommonality(XElement group)
    {
        return float.TryParse(group.Element("commonality")?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) ? value : 100f;
    }
}
