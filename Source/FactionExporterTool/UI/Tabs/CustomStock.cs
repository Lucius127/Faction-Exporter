using System.Linq;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow
{
    private void OpenCustomStock(TraderStockSlot slot)
    {
        CustomTraderStockDraft stock = draft.customTraderStocks.FirstOrDefault(value => value.slot == slot);
        if (stock == null)
        {
            stock = new CustomTraderStockDraft { slot = slot };
            draft.customTraderStocks.Add(stock);
            InvalidateValidation();
        }
        Find.WindowStack.Add(new TraderStockPickerWindow("Custom " + TraderStockSlotLabel(slot), stock, InvalidateValidation));
    }

    private void DrawCustomStock(float width, ref float y, TraderStockSlot slot)
    {
        CustomTraderStockDraft stock = draft.customTraderStocks.FirstOrDefault(value => value.slot == slot);
        if (stock == null) return;
        Widgets.Label(new Rect(16f, y + 3f, width - 204f, 26f), "Custom (" + stock.items.Count + " items)");
        if (Widgets.ButtonText(new Rect(width - 180f, y, 84f, 28f), "Edit")) OpenCustomStock(slot);
        if (Widgets.ButtonText(new Rect(width - 88f, y, 88f, 28f), "Remove"))
        {
            draft.customTraderStocks.Remove(stock);
            InvalidateValidation();
        }
        y += 34f;
    }

    private string StockCount(int presets, TraderStockSlot slot)
    {
        CustomTraderStockDraft stock = draft.customTraderStocks.FirstOrDefault(value => value.slot == slot);
        return stock == null ? presets.ToString() : presets + " presets + custom (" + stock.items.Count + " items)";
    }
}
