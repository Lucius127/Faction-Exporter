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
    private bool apparelColorWheelDragging;

    private void DrawIconColorPicker(float width, ref float y, ref Color iconColor, bool apparel = false)
    {
        GUI.color = Color.gray;
        Widgets.Label(new Rect(0f, y, width, 24f), apparel ? "Edit palette color" : "Choose icon color");
        GUI.color = Color.white;
        y += 28f;

        Rect wheelRect = new Rect(0f, y, 132f, 132f);
        Widgets.DrawMenuSection(wheelRect);
        Rect wheelInner = new Rect(wheelRect.x + 6f, wheelRect.y + 6f, 120f, 120f);
        if (apparel) Widgets.HSVColorWheel(wheelInner, ref iconColor, ref apparelColorWheelDragging);
        else Widgets.HSVColorWheel(wheelInner, ref iconColor, ref iconColorWheelDragging);
        iconColor.a = 1f;

        float controlsX = wheelRect.xMax + 18f;
        float controlsWidth = Math.Max(180f, width - controlsX);
        Rect swatchRect = new Rect(controlsX, y, 88f, 42f);
        Widgets.DrawMenuSection(swatchRect);
        Texture2D selectedIcon = apparel ? null : DraftFactionIconTexture();
        if (selectedIcon != null)
        {
            GUI.color = iconColor;
            Widgets.DrawTextureFitted(swatchRect.ContractedBy(5f), selectedIcon, 1f);
            GUI.color = Color.white;
        }
        else
        {
            Widgets.DrawBoxSolid(swatchRect, iconColor);
        }
        Widgets.DrawBox(swatchRect);

        Widgets.Label(new Rect(swatchRect.xMax + 12f, y + 2f, controlsWidth - swatchRect.width - 12f, 22f), "#" + ColorUtility.ToHtmlStringRGB(iconColor));
        GUI.color = Color.gray;
        Widgets.Label(new Rect(swatchRect.xMax + 12f, y + 22f, controlsWidth - swatchRect.width - 12f, 22f), "Selected color");
        GUI.color = Color.white;

        Color.RGBToHSV(iconColor, out float hue, out float saturation, out float value);
        Rect brightnessRect = new Rect(controlsX, y + 64f, controlsWidth, 32f);
        float newValue = Widgets.HorizontalSlider(
            brightnessRect,
            value,
            0f,
            1f,
            false,
            "Brightness " + (value * 100f).ToString("0") + "%",
            "0%",
            "100%",
            0.01f);

        if (Mathf.Abs(newValue - value) > 0.0001f)
        {
            iconColor = Color.HSVToRGB(hue, saturation, newValue);
            iconColor.a = 1f;
        }

        if (Widgets.ButtonText(new Rect(controlsX, y + 104f, 100f, 28f), "White", true, false, true))
        {
            iconColor = Color.white;
        }

        y += 146f;
    }

    private Color DraftFactionIconColor()
    {
        return draft.factionIconColors.Count > 0 ? draft.factionIconColors[0] : Color.white;
    }

    private void SetDraftFactionIconColor(Color color)
    {
        draft.factionIconColors.Clear();
        draft.factionIconColors.Add(color);
    }

    private static bool ColorsClose(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.001f
            && Mathf.Abs(a.g - b.g) < 0.001f
            && Mathf.Abs(a.b - b.b) < 0.001f
            && Mathf.Abs(a.a - b.a) < 0.001f;
    }
}
