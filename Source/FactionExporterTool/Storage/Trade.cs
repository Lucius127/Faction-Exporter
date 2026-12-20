using System;
using System.Linq;
using System.Xml.Linq;

namespace FactionExporterTool;

internal static partial class FactionDraftFileStore
{
    private static XElement CustomStockList(FactionExportDraft draft)
    {
        return new XElement("customTraderStocks", draft.customTraderStocks.Select(stock =>
            new XElement("li", Element("slot", stock.slot),
                new XElement("items", stock.items.Select(item => new XElement("li",
                    Element("thingDefName", item.thingDefName),
                    Element("minCount", item.minCount), Element("maxCount", item.maxCount)))))));
    }

    private static void ReadCustomStocks(XElement root, FactionExportDraft draft)
    {
        if (root == null) return;
        foreach (XElement element in root.Elements("li"))
        {
            if (!Enum.TryParse(element.Element("slot")?.Value, out TraderStockSlot slot)
                || !Enum.IsDefined(typeof(TraderStockSlot), slot))
            {
                throw new InvalidOperationException("Unknown custom trader stock slot.");
            }
            CustomTraderStockDraft stock = new CustomTraderStockDraft { slot = slot };
            foreach (XElement item in element.Element("items")?.Elements("li") ?? Enumerable.Empty<XElement>())
            {
                stock.items.Add(new TraderStockItemDraft
                {
                    thingDefName = item.Element("thingDefName")?.Value,
                    minCount = (int?)item.Element("minCount") ?? 1,
                    maxCount = (int?)item.Element("maxCount") ?? 1
                });
            }
            draft.customTraderStocks.Add(stock);
        }
    }
}
