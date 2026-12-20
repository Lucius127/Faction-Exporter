using System;
using System.Collections.Generic;
using System.Reflection;
using Verse;

namespace FactionExporterTool;

internal static class FacialPreview
{
    private static readonly FieldInfo Comps = typeof(ThingWithComps).GetField("comps", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo CompsByType = typeof(ThingWithComps).GetField("compsByType", BindingFlags.Instance | BindingFlags.NonPublic);

    internal static void Remove(Pawn pawn)
    {
        List<ThingComp> comps = pawn.AllComps;
        Dictionary<Type, ThingComp[]> byType = null;
        bool changed = false;
        for (int i = comps.Count - 1; i >= 0; i--)
        {
            Type type = comps[i].GetType();
            if (!IsFacialComp(type)) continue;
            if (!changed) byType = CompsByType?.GetValue(pawn) as Dictionary<Type, ThingComp[]>;
            changed = true;
            byType?.Remove(type);
            comps.RemoveAt(i);
        }
        // GetComp in 1.7 expects an absent component list to be null, not empty.
        if (changed && comps.Count == 0) Comps.SetValue(pawn, null);
    }

    private static bool IsFacialComp(Type type)
    {
        for (; type != null && type != typeof(ThingComp); type = type.BaseType)
            if (type.Assembly.GetName().Name == "FacialAnimation") return true;
        return false;
    }
}
