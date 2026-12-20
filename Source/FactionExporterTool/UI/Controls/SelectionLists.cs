using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RimWorld;
using UnityEngine;
using Verse;

#pragma warning disable 0618

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow : Window
{
    private void DrawStringChoiceListEditor(float width, ref float y, string title, List<string> values, Action addAction)
    {
        DrawStringChoiceListEditor(width, ref y, title, values, addAction, value => value);
    }

    private void DrawStringChoiceListEditor(float width, ref float y, string title, List<string> values, Action addAction, Func<string, string> labelFunc)
    {
        Widgets.Label(new Rect(0f, y, width - 130f, 28f), title);
        if (Widgets.ButtonText(new Rect(width - 120f, y, 120f, 28f), "Add", true, false, true))
        {
            addAction();
        }
        y += 34f;

        if (values == null || values.Count == 0)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(16f, y, width - 16f, 24f), "none");
            GUI.color = Color.white;
            y += 30f;
            return;
        }

        for (int i = 0; i < values.Count; i++)
        {
            Rect row = new Rect(12f, y, width - 12f, 26f);
            Widgets.DrawHighlightIfMouseover(row);
            Widgets.Label(new Rect(row.x + 4f, row.y + 3f, row.width - 92f, 22f), labelFunc(values[i]));
            if (Widgets.ButtonText(new Rect(row.xMax - 80f, row.y, 80f, row.height), "Remove", true, false, true))
            {
                values.RemoveAt(i);
                i--;
            }
            y += 30f;
        }
    }

    private void DrawStringChoiceListEditorAt(float x, float width, ref float y, string title, List<string> values, Action addAction)
    {
        DrawStringChoiceListEditorAt(x, width, ref y, title, values, addAction, value => value);
    }

    private void DrawStringChoiceListEditorAt(float x, float width, ref float y, string title, List<string> values, Action addAction, Func<string, string> labelFunc, string titleTooltip = null)
    {
        Rect titleRect = new Rect(x, y, width - 130f, 28f);
        Widgets.Label(titleRect, title);
        TipIfPresent(titleRect, titleTooltip);
        if (Widgets.ButtonText(new Rect(x + width - 120f, y, 120f, 28f), "Add", true, false, true))
        {
            addAction();
        }
        y += 34f;

        if (values == null || values.Count == 0)
        {
            GUI.color = Color.gray;
            Widgets.Label(new Rect(x + 16f, y, width - 16f, 24f), "none");
            GUI.color = Color.white;
            y += 30f;
            return;
        }

        for (int i = 0; i < values.Count; i++)
        {
            Rect row = new Rect(x + 12f, y, width - 12f, 26f);
            Widgets.DrawHighlightIfMouseover(row);
            Widgets.Label(new Rect(row.x + 4f, row.y + 3f, row.width - 92f, 22f), labelFunc(values[i]));
            if (Widgets.ButtonText(new Rect(row.xMax - 80f, row.y, 80f, row.height), "Remove", true, false, true))
            {
                values.RemoveAt(i);
                i--;
            }
            y += 30f;
        }
    }
}
