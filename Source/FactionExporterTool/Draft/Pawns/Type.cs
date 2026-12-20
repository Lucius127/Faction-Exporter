using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed class PawnTypeDefinition
{
    private readonly List<string> sourceCandidates;

    public PawnTypeDefinition(string group, string label, params string[] sourceCandidates)
    {
        Group = group ?? "Other";
        Label = label ?? "Pawn type";
        this.sourceCandidates = sourceCandidates.Where(candidate => !string.IsNullOrWhiteSpace(candidate)).ToList();
    }

    public string Group { get; }
    public string Label { get; }

    public bool IsAvailable(string techPresetKey)
    {
        return !string.IsNullOrWhiteSpace(ResolveSourceDefName(techPresetKey));
    }

    public string ResolveSourceDefName(string techPresetKey)
    {
        IEnumerable<string> ordered = OrderedCandidatesForTech(techPresetKey);
        foreach (string candidate in ordered)
        {
            PawnKindDef def = DefDatabase<PawnKindDef>.GetNamedSilentFail(candidate);
            if (def?.race?.race?.Humanlike == true && !def.trader)
            {
                return def.defName;
            }
        }

        return string.Empty;
    }

    private IEnumerable<string> OrderedCandidatesForTech(string techPresetKey)
    {
        if (techPresetKey == "Neolithic" || techPresetKey == "Medieval")
        {
            foreach (string candidate in sourceCandidates.Where(candidate => candidate.StartsWith("Tribal_", System.StringComparison.OrdinalIgnoreCase)))
            {
                yield return candidate;
            }
        }
        else if (techPresetKey == "Ultra")
        {
            foreach (string candidate in sourceCandidates.Where(candidate => candidate.StartsWith("Empire_", System.StringComparison.OrdinalIgnoreCase)))
            {
                yield return candidate;
            }
        }

        foreach (string candidate in sourceCandidates)
        {
            yield return candidate;
        }
    }
}

