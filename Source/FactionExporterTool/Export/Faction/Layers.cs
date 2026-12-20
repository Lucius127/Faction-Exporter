using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace FactionExporterTool;

public static partial class FactionExportXmlWriter
{
    internal static XElement EffectiveLayerSettings(FactionExportDraft draft)
    {
        XElement faction = PristineFactionTemplateElement(draft) ?? new XElement("FactionDef");
        ApplyLayerSettings(faction, draft);
        return faction;
    }

    private static void ApplyLayerSettings(XElement faction, FactionExportDraft draft)
    {
        if (draft.settlementLocation != FactionSettlementLocation.Template)
            ReplaceLayerLists(faction, "layer", draft.settlementLocation == FactionSettlementLocation.Orbit ? new[] { "Orbit" } : new[] { "Surface" });
        ApplyArrivalLocation(faction, "arrivalLayer", draft.arrivalLocation);
        ApplyArrivalLocation(faction, "neutralArrivalLayer", draft.neutralArrivalLocation);
    }

    private static void ApplyArrivalLocation(XElement faction, string prefix, FactionArrivalLocation location)
    {
        if (location == FactionArrivalLocation.Template) return;
        ReplaceLayerLists(faction, prefix, location == FactionArrivalLocation.Both ? new[] { "Surface", "Orbit" }
            : new[] { location == FactionArrivalLocation.Orbit ? "Orbit" : "Surface" });
    }

    private static void ReplaceLayerLists(XElement faction, string prefix, IEnumerable<string> layers)
    {
        faction.Elements(prefix + "Whitelist").Remove();
        faction.Elements(prefix + "Blacklist").Remove();
        faction.Add(new XElement(prefix + "Whitelist", new XAttribute("Inherit", "False"), layers.Select(layer => new XElement("li", layer))));
        faction.Add(new XElement(prefix + "Blacklist", new XAttribute("Inherit", "False")));
    }

    internal static bool LayerListAllows(XElement faction, string prefix, string layer, bool allowedWhenEmpty)
    {
        IEnumerable<string> allowed = faction.Element(prefix + "Whitelist")?.Elements("li").Select(item => item.Value) ?? Enumerable.Empty<string>();
        IEnumerable<string> blocked = faction.Element(prefix + "Blacklist")?.Elements("li").Select(item => item.Value) ?? Enumerable.Empty<string>();
        return !blocked.Contains(layer, StringComparer.OrdinalIgnoreCase)
            && (allowed.Any() ? allowed.Contains(layer, StringComparer.OrdinalIgnoreCase) : allowedWhenEmpty);
    }

    internal static bool RequiresOrbit(XElement faction)
    {
        return LayerListAllows(faction, "layer", "Orbit", false)
            || LayerListAllows(faction, "arrivalLayer", "Orbit", false);
    }

    internal static XDocument FactionDocumentForValidation(FactionExportDraft draft)
        => FactionDocumentForValidation(draft, out _);

    internal static XDocument FactionDocumentForValidation(FactionExportDraft draft, out List<PawnKindExportInfo> roles)
    {
        roles = BuildRolePawnKindExports(draft);
        Dictionary<string, PawnKindExportInfo> remaps = roles.Count > 0 ? BuildRolePawnKindRemaps(draft, roles) : BuildPawnKindRemaps(draft);
        return BuildFactionDefDocument(draft, remaps, roles);
    }
}
