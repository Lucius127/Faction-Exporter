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
    private static string Number(float value)
    {
        return value.ToString("R", CultureInfo.InvariantCulture);
    }

    private static string WeaponMoneyFor(IReadOnlyList<string> weaponTags)
    {
        if (weaponTags == null || weaponTags.Count == 0)
        {
            return null;
        }

        HashSet<string> tags = new HashSet<string>(weaponTags.Where(tag => !string.IsNullOrWhiteSpace(tag)));
        if (tags.Count == 0)
        {
            return null;
        }

        List<float> weaponValues = DefDatabase<ThingDef>.AllDefsListForReading
            .Where(def => def?.IsWeapon == true && def.weaponTags != null && def.weaponTags.Any(tags.Contains))
            .Select(def => Math.Max(1f, def.BaseMarketValue))
            .ToList();

        if (weaponValues.Count == 0)
        {
            return null;
        }

        float max = Mathf.Ceil(Math.Max(100f, weaponValues.Max()));
        return "0~" + Number(max);
    }

    private static string ColorValue(Color color)
    {
        return "(" + Number(color.r) + ", " + Number(color.g) + ", " + Number(color.b) + ")";
    }

    internal sealed class PawnKindExportInfo
    {
        public PawnKindExportInfo(
            string roleId,
            string pawnType,
            string sourceDefName,
            string generatedDefName,
            string parentName,
            string label,
            float commonality,
            IEnumerable<string> weaponTags,
            IEnumerable<string> apparelTags,
            IEnumerable<string> backstoryChildhoodCategories,
            IEnumerable<string> backstoryAdulthoodCategories,
            bool backstoryOverrideExplicit,
            IEnumerable<PawnRoleSkillDraft> skillRanges,
            IEnumerable<PawnRoleTraitDraft> forcedTraits,
            IEnumerable<PawnRoleTraitDraft> disallowedTraits,
            bool overrideXenotypes,
            IEnumerable<string> allowedXenotypes,
            PawnRoleHealthProfile healthProfile,
            FactionPawnRoleDraft roleDraft,
            XElement sourceElement,
            bool isGeneratedTrader = false)
        {
            RoleId = roleId ?? string.Empty;
            PawnType = pawnType ?? string.Empty;
            SourceDefName = sourceDefName;
            GeneratedDefName = generatedDefName;
            ParentName = parentName;
            Label = label ?? string.Empty;
            Commonality = commonality;
            WeaponTags = (weaponTags ?? Enumerable.Empty<string>()).Where(tag => !string.IsNullOrWhiteSpace(tag)).Distinct().ToList();
            ApparelTags = (apparelTags ?? Enumerable.Empty<string>()).Where(tag => !string.IsNullOrWhiteSpace(tag)).Distinct().ToList();
            BackstoryChildhoodCategories = (backstoryChildhoodCategories ?? Enumerable.Empty<string>()).Where(category => !string.IsNullOrWhiteSpace(category)).Distinct().ToList();
            BackstoryAdulthoodCategories = (backstoryAdulthoodCategories ?? Enumerable.Empty<string>()).Where(category => !string.IsNullOrWhiteSpace(category)).Distinct().ToList();
            BackstoryOverrideExplicit = backstoryOverrideExplicit;
            SkillRanges = (skillRanges ?? Enumerable.Empty<PawnRoleSkillDraft>())
                .Where(skill => !string.IsNullOrWhiteSpace(skill.skillDefName))
                .Select(skill => new PawnRoleSkillDraft(skill.skillDefName, skill.min, skill.max))
                .ToList();
            ForcedTraits = (forcedTraits ?? Enumerable.Empty<PawnRoleTraitDraft>())
                .Where(trait => !string.IsNullOrWhiteSpace(trait.traitDefName))
                .Select(trait => new PawnRoleTraitDraft(trait.traitDefName, trait.degree))
                .ToList();
            DisallowedTraits = (disallowedTraits ?? Enumerable.Empty<PawnRoleTraitDraft>())
                .Where(trait => !string.IsNullOrWhiteSpace(trait.traitDefName))
                .Select(trait => new PawnRoleTraitDraft(trait.traitDefName, trait.degree))
                .ToList();
            OverrideXenotypes = overrideXenotypes;
            AllowedXenotypes = (allowedXenotypes ?? Enumerable.Empty<string>()).Where(defName => !string.IsNullOrWhiteSpace(defName)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            HealthProfile = healthProfile;
            AugmentChance = roleDraft?.augmentChance ?? 0.15f;
            AugmentMoneyMin = roleDraft?.augmentMoneyMin ?? 600f;
            AugmentMoneyMax = roleDraft?.augmentMoneyMax ?? 1500f;
            AugmentMaxAmount = roleDraft?.augmentMaxAmount ?? 1;
            AugmentRequiredThingDefNames = (roleDraft?.augmentRequiredThingDefNames ?? Enumerable.Empty<string>())
                .Where(defName => !string.IsNullOrWhiteSpace(defName))
                .ToList();
            AugmentAllowedTags = (roleDraft?.augmentAllowedTags ?? Enumerable.Empty<string>())
                .Where(tag => !string.IsNullOrWhiteSpace(tag))
                .Distinct(StringComparer.Ordinal)
                .ToList();
            AugmentDisallowedTags = (roleDraft?.augmentDisallowedTags ?? Enumerable.Empty<string>())
                .Where(tag => !string.IsNullOrWhiteSpace(tag))
                .Distinct(StringComparer.Ordinal)
                .ToList();
            PsycastProfile = roleDraft?.psycastProfile ?? PawnRolePsycastProfile.Template;
            PsycastPsylinkLevel = roleDraft?.psycastPsylinkLevel ?? 0;
            PsycastAbilityDefNames = (roleDraft?.psycastAbilityDefNames ?? Enumerable.Empty<string>())
                .Where(defName => !string.IsNullOrWhiteSpace(defName))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            PsycastPathCategoryDefNames = (roleDraft?.psycastPathCategoryDefNames ?? Enumerable.Empty<string>())
                .Where(defName => !string.IsNullOrWhiteSpace(defName))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            PsycastTitleMode = roleDraft?.psycastTitleMode ?? PawnRolePsycastTitleMode.Automatic;
            PsycastRoyalTitleDefName = roleDraft?.psycastRoyalTitleDefName ?? string.Empty;
            VpePsycastsEnabled = roleDraft?.vpePsycastsEnabled == true;
            VpePsylinkLevel = roleDraft?.vpePsylinkLevel ?? 1;
            VpePathDefNames = (roleDraft?.vpePathDefNames ?? Enumerable.Empty<string>())
                .Where(defName => !string.IsNullOrWhiteSpace(defName))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            VpeAbilityDefNames = (roleDraft?.vpeAbilityDefNames ?? Enumerable.Empty<string>())
                .Where(defName => !string.IsNullOrWhiteSpace(defName))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            MeditationFocusDefName = roleDraft?.meditationFocusDefName ?? string.Empty;
            SourceElement = sourceElement == null ? null : new XElement(sourceElement);
            IsGeneratedTrader = isGeneratedTrader;
            ExactWeapon = roleDraft?.exactWeapon == true;
            ExactApparel = roleDraft?.exactApparel == true;
            Weapon = roleDraft?.weapon?.Copy() ?? new PawnGearDraft();
            WeaponDefNames = roleDraft == null ? new List<string>() : PawnGearUtility.WeaponNames(roleDraft).ToList();
            Apparel = (roleDraft?.apparel ?? Enumerable.Empty<PawnGearDraft>()).Select(gear => gear.Copy()).ToList();
        }

        public string RoleId { get; }
        public string PawnType { get; }
        public string SourceDefName { get; }
        public string GeneratedDefName { get; }
        public string ParentName { get; }
        public string Label { get; }
        public float Commonality { get; }
        public IReadOnlyList<string> WeaponTags { get; }
        public IReadOnlyList<string> ApparelTags { get; }
        public IReadOnlyList<string> BackstoryChildhoodCategories { get; }
        public IReadOnlyList<string> BackstoryAdulthoodCategories { get; }
        public bool BackstoryOverrideExplicit { get; }
        public IReadOnlyList<PawnRoleSkillDraft> SkillRanges { get; }
        public IReadOnlyList<PawnRoleTraitDraft> ForcedTraits { get; }
        public IReadOnlyList<PawnRoleTraitDraft> DisallowedTraits { get; }
        public bool OverrideXenotypes { get; }
        public IReadOnlyList<string> AllowedXenotypes { get; }
        public PawnRoleHealthProfile HealthProfile { get; }
        public float AugmentChance { get; }
        public float AugmentMoneyMin { get; }
        public float AugmentMoneyMax { get; }
        public int AugmentMaxAmount { get; }
        public IReadOnlyList<string> AugmentRequiredThingDefNames { get; }
        public IReadOnlyList<string> AugmentAllowedTags { get; }
        public IReadOnlyList<string> AugmentDisallowedTags { get; }
        public PawnRolePsycastProfile PsycastProfile { get; }
        public int PsycastPsylinkLevel { get; }
        public IReadOnlyList<string> PsycastAbilityDefNames { get; }
        public IReadOnlyList<string> PsycastPathCategoryDefNames { get; }
        public PawnRolePsycastTitleMode PsycastTitleMode { get; }
        public string PsycastRoyalTitleDefName { get; }
        public bool VpePsycastsEnabled { get; }
        public int VpePsylinkLevel { get; }
        public IReadOnlyList<string> VpePathDefNames { get; }
        public IReadOnlyList<string> VpeAbilityDefNames { get; }
        public string MeditationFocusDefName { get; }
        public XElement SourceElement { get; }
        public bool IsGeneratedTrader { get; }
        public bool ExactWeapon { get; }
        public bool ExactApparel { get; }
        public PawnGearDraft Weapon { get; }
        public IReadOnlyList<string> WeaponDefNames { get; }
        public IReadOnlyList<PawnGearDraft> Apparel { get; }
    }

}
