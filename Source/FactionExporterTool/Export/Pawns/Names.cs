using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public static partial class FactionExportXmlWriter
{
    private static string RemappedPawnKindDefName(string defName, IReadOnlyDictionary<string, PawnKindExportInfo> pawnKindRemaps)
    {
        if (pawnKindRemaps != null && !string.IsNullOrWhiteSpace(defName) && pawnKindRemaps.TryGetValue(defName, out PawnKindExportInfo info))
        {
            return info.GeneratedDefName;
        }

        return defName;
    }

    private static string RemappedPawnKindDefName(
        WeightedDefDraft value,
        IReadOnlyDictionary<string, PawnKindExportInfo> pawnKindRemaps,
        IReadOnlyDictionary<string, PawnKindExportInfo> rolePawnKindRemaps)
    {
        if (value == null)
        {
            return string.Empty;
        }
        if (!string.IsNullOrWhiteSpace(value.roleId))
        {
            return rolePawnKindRemaps != null
                   && rolePawnKindRemaps.TryGetValue(value.roleId, out PawnKindExportInfo bound)
                ? bound.GeneratedDefName
                : string.Empty;
        }
        return RemappedPawnKindDefName(value.defName, pawnKindRemaps);
    }

    private static string GeneratedPawnKindDefName(string outputDefName, string sourceDefName)
    {
        string raw = outputDefName + "_" + sourceDefName;
        char[] chars = raw.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray();
        string result = new string(chars);
        if (string.IsNullOrWhiteSpace(result) || (!char.IsLetter(result[0]) && result[0] != '_'))
        {
            result = "Generated_" + result;
        }

        return result;
    }
}
