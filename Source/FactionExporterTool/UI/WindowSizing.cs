using System;
using System.Reflection;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static class WindowSizing
{
    private static readonly FieldInfo Resizer = typeof(Window).GetField("resizer", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new MissingFieldException(typeof(Window).FullName, "resizer");

    internal static void Configure(Window window, float width, float height)
    {
        Resizer.SetValue(window, new WindowResizer { minWindowSize = new Vector2(width, height) });
    }

    internal static bool Ensure(Window window, float width, float height)
    {
        Rect before = window.windowRect;
        window.windowRect = Constrain(before, new Vector2(width, height), new Vector2(UI.screenWidth, UI.screenHeight));
        return before.size == window.windowRect.size;
    }

    internal static Rect Constrain(Rect rect, Vector2 minimum, Vector2 screen)
    {
        float availableWidth = Math.Max(1f, screen.x - 20f);
        float availableHeight = Math.Max(1f, screen.y - 20f);
        rect.width = Mathf.Clamp(rect.width, Math.Min(minimum.x, availableWidth), availableWidth);
        rect.height = Mathf.Clamp(rect.height, Math.Min(minimum.y, availableHeight), availableHeight);
        rect.x = Mathf.Clamp(rect.x, 0f, screen.x - rect.width);
        rect.y = Mathf.Clamp(rect.y, 0f, screen.y - rect.height);
        return rect;
    }
}
