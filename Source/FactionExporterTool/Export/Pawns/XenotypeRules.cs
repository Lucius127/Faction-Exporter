using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using Verse;

namespace FactionExporterTool;

internal sealed class PawnXenotypeRules
{
    internal PawnXenotypeRules(bool preserveTemplate, bool useFaction, bool combat, List<XenotypeChanceDraft> chances)
    {
        PreserveTemplate = preserveTemplate;
        UseFaction = useFaction;
        Combat = combat;
        Chances = chances;
    }

    internal bool PreserveTemplate { get; }
    internal bool UseFaction { get; }
    internal bool Combat { get; }
    internal List<XenotypeChanceDraft> Chances { get; }
}

public static partial class FactionExportXmlWriter
{
    private static PawnXenotypeRules ResolvePawnXenotypeRules(FactionExportDraft draft, string sourceDefName,
        bool overrideXenotypes, IReadOnlyList<string> allowed, bool combat, XElement sourceElement)
    {
        if (!ModsConfig.BiotechActive)
            return new PawnXenotypeRules(false, false, combat, new List<XenotypeChanceDraft>());
        if (!overrideXenotypes && sourceElement != null && OfficialVanillaDefXml.HasPawnKindDef(sourceDefName))
        {
            bool useFaction = sourceElement.Element("useFactionXenotypes") == null
                || bool.Parse(sourceElement.Element("useFactionXenotypes").Value);
            List<XenotypeChanceDraft> chances = (sourceElement.Element("xenotypeSet")?.Element("xenotypeChances")?.Elements()
                ?? Enumerable.Empty<XElement>()).Select(entry => new XenotypeChanceDraft(entry.Name.LocalName,
                    float.Parse(entry.Value, NumberStyles.Float, CultureInfo.InvariantCulture))).ToList();
            return new PawnXenotypeRules(true, useFaction, combat, chances);
        }
        if (!overrideXenotypes && !combat)
            return new PawnXenotypeRules(false, true, false, new List<XenotypeChanceDraft>());
        List<XenotypeChanceDraft> selected = overrideXenotypes
            ? NormalizedRoleXenotypeChances(draft, allowed) : NormalizedFactionXenotypeChances(draft);
        return new PawnXenotypeRules(false, false, combat, combat ? CombatCapableXenotypeChances(selected) : selected);
    }

    internal static PawnXenotypeRules RoleXenotypeRules(FactionExportDraft draft, FactionPawnRoleDraft role)
    {
        XElement sourceElement = null;
        if (ModsConfig.BiotechActive && !role.overrideXenotypes && OfficialVanillaDefXml.HasPawnKindDef(role.sourcePawnKindDefName))
            TryLoadPawnKindTemplateElement(DefDatabase<PawnKindDef>.GetNamedSilentFail(role.sourcePawnKindDefName), out sourceElement);
        return ResolvePawnXenotypeRules(draft, role.sourcePawnKindDefName, role.overrideXenotypes,
            role.allowedXenotypeDefNames, FactionTechPreset.IsCombatPawnType(role.pawnType), sourceElement);
    }

    internal static List<MemeDef> RequiredXenotypeMemes(FactionExportDraft draft)
    {
        return ModsConfig.IdeologyActive
            ? draft.requiredMemeDefNames.Select(DefDatabase<MemeDef>.GetNamedSilentFail).Where(meme => meme != null).Distinct().ToList()
            : new List<MemeDef>();
    }

    internal static List<XenotypeChanceDraft> EffectiveRoleXenotypeChances(FactionExportDraft draft, FactionPawnRoleDraft role)
        => EffectivePawnXenotypeChances(draft, RoleXenotypeRules(draft, role), RequiredXenotypeMemes(draft));

    internal static List<XenotypeChanceDraft> EffectivePawnXenotypeChances(FactionExportDraft draft,
        PawnXenotypeRules rules, IEnumerable<MemeDef> memes)
    {
        var weights = new Dictionary<string, float>(StringComparer.Ordinal);
        if (!ModsConfig.BiotechActive) return new List<XenotypeChanceDraft>();
        void Add(string name, float chance)
        {
            if (string.IsNullOrWhiteSpace(name) || name == "Baseliner" || chance <= 0f || float.IsNaN(chance) || float.IsInfinity(chance)) return;
            weights.TryGetValue(name, out float previous);
            weights[name] = previous + chance;
        }
        if (rules.UseFaction)
            foreach (XenotypeChanceDraft chance in draft.xenotypeChances)
                if (chance != null) Add(chance.xenotypeDefName, chance.chance);
        if (ModsConfig.IdeologyActive)
            foreach (MemeDef meme in memes ?? Enumerable.Empty<MemeDef>())
                for (int i = 0; i < (meme?.xenotypeSet?.Count ?? 0); i++)
                    Add(meme.xenotypeSet[i].xenotype?.defName, meme.xenotypeSet[i].chance);
        foreach (XenotypeChanceDraft chance in rules.Chances) Add(chance.xenotypeDefName, chance.chance);
        float remaining = 1f - weights.Sum(item => item.Value);
        if (remaining > 0f) weights.Add("Baseliner", remaining);
        List<XenotypeChanceDraft> result = weights
            .Where(item => !rules.Combat || IsCombatCapableXenotype(item.Key))
            .Select(item => new XenotypeChanceDraft(item.Key, item.Value)).ToList();
        if (result.Count == 0) result.Add(new XenotypeChanceDraft("Baseliner", 1f));
        double total = result.Sum(chance => (double)chance.chance);
        foreach (XenotypeChanceDraft chance in result) chance.chance = (float)(chance.chance / total);
        return result;
    }
}
