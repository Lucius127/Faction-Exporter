using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed class PawnGroupMakerDraft
{
    public string kindDefName;
    public float commonality;
    public string commonalityBuffer;
    public float maxTotalPoints;
    public string maxTotalPointsBuffer;
    public readonly List<string> disallowedStrategyDefNames = new List<string>();
    public readonly List<WeightedDefDraft> options = new List<WeightedDefDraft>();
    public readonly List<WeightedDefDraft> traders = new List<WeightedDefDraft>();
    public readonly List<WeightedDefDraft> carriers = new List<WeightedDefDraft>();
    public readonly List<WeightedDefDraft> guards = new List<WeightedDefDraft>();

    public static PawnGroupMakerDraft FromSource(PawnGroupMaker source)
    {
        PawnGroupMakerDraft draft = new PawnGroupMakerDraft
        {
            kindDefName = source?.kindDef?.defName ?? string.Empty,
            commonality = source?.commonality ?? 0f,
            maxTotalPoints = source?.maxTotalPoints ?? 0f
        };

        if (source?.disallowedStrategies != null)
        {
            draft.disallowedStrategyDefNames.AddRange(source.disallowedStrategies.Where(def => def != null).Select(def => def.defName));
        }

        CopyOptions(source?.options, draft.options);
        CopyOptions(source?.traders, draft.traders);
        CopyOptions(source?.carriers, draft.carriers);
        CopyOptions(source?.guards, draft.guards);
        draft.SyncBuffers();
        return draft;
    }

    public void SyncBuffers()
    {
        commonalityBuffer = commonality.ToString("0.###");
        maxTotalPointsBuffer = maxTotalPoints.ToString("0.###");
        SyncWeightBuffers(options);
        SyncWeightBuffers(traders);
        SyncWeightBuffers(carriers);
        SyncWeightBuffers(guards);
    }

    private static void SyncWeightBuffers(IEnumerable<WeightedDefDraft> values)
    {
        foreach (WeightedDefDraft value in values)
        {
            value.SyncBuffer();
        }
    }

    private static void CopyOptions(IEnumerable<PawnGenOption> options, List<WeightedDefDraft> target)
    {
        if (options == null)
        {
            return;
        }

        target.AddRange(options.Where(option => option?.kind != null).Select(option => new WeightedDefDraft(option.kind.defName, option.selectionWeight)));
    }
}

