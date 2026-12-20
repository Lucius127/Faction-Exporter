using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace FactionExporterTool;

public static partial class FactionExportXmlWriter
{
    private static IEnumerable<XElement> CustomTraderDefs(FactionExportDraft draft, XElement faction)
    {
        foreach (CustomTraderStockDraft stock in draft.customTraderStocks)
        {
            string listName = stock.slot switch
            {
                TraderStockSlot.SettlementStock => "baseTraderKinds",
                TraderStockSlot.Caravans => "caravanTraderKinds",
                TraderStockSlot.Visitors => "visitorTraderKinds",
                _ => "orbitalTraderKinds"
            };
            XElement references = faction.Element(listName);
            if (references == null)
            {
                references = new XElement(listName);
                faction.Add(references);
            }
            string defName = stock.GeneratedDefName(draft.outputDefName);
            if (!references.Elements("li").Any(item => string.Equals(item.Value, defName, StringComparison.OrdinalIgnoreCase)))
                references.Add(new XElement("li", defName));
            yield return new XElement("TraderKindDef",
                new XElement("defName", defName),
                new XElement("label", draft.label + " custom trader"),
                new XElement("faction", draft.outputDefName),
                new XElement("orbital", stock.slot == TraderStockSlot.Orbital ? "true" : "false"),
                new XElement("stockGenerators", stock.items.Select(item =>
                    new XElement("li", new XAttribute("Class", "StockGenerator_SingleDef"),
                        new XElement("thingDef", item.thingDefName),
                        new XElement("countRange", item.minCount.ToString(CultureInfo.InvariantCulture)
                            + "~" + item.maxCount.ToString(CultureInfo.InvariantCulture))))));
        }
    }

    private static void ValidateCustomTraderFileCollisions(FactionExportDraft draft, string defsDir, string currentFactionPath)
    {
        if (draft.customTraderStocks.Count == 0 || !Directory.Exists(defsDir)) return;
        HashSet<string> names = new HashSet<string>(draft.customTraderStocks.Select(stock => stock.GeneratedDefName(draft.outputDefName)), StringComparer.OrdinalIgnoreCase);
        string currentFullPath = Path.GetFullPath(currentFactionPath);
        foreach (string path in ExportXmlFiles(defsDir))
        {
            if (string.Equals(Path.GetFullPath(path), currentFullPath, StringComparison.OrdinalIgnoreCase)) continue;
            XDocument document = XDocument.Load(path);
            foreach (XElement trader in document.Root?.Elements("TraderKindDef") ?? Enumerable.Empty<XElement>())
            {
                string name = trader.Element("defName")?.Value?.Trim();
                if (name != null && names.Contains(name))
                    throw new InvalidOperationException("Exported trader ID '" + name + "' already belongs to another faction: " + path + ".");
            }
        }
    }
}
