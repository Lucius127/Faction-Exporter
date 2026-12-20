using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed class FactionPawnRoleDraft
{
    public bool IsFactionLeader => System.String.Equals(pawnType, "Leader", System.StringComparison.OrdinalIgnoreCase);

    public string id;
    public string label;
    public string pawnType;
    public string sourcePawnKindDefName;
    public string loadoutId;
    public float commonality;
    public string commonalityBuffer;
    public bool raidAllowed;
    public float raidWeight = 1f;
    public string raidWeightBuffer = "1";
    public readonly List<string> weaponTags = new List<string>();
    public readonly List<string> apparelTags = new List<string>();
    public bool exactWeapon;
    public bool exactApparel;
    public PawnGearDraft weapon = new PawnGearDraft();
    public readonly List<string> alternateWeaponDefNames = new List<string>();
    public readonly List<PawnGearDraft> apparel = new List<PawnGearDraft>();
    public readonly List<string> backstoryCategoryNames = new List<string>();
    public readonly List<string> backstoryChildhoodCategoryNames = new List<string>();
    public readonly List<string> backstoryAdulthoodCategoryNames = new List<string>();
    public bool backstoryCategoriesInitialized;
    public readonly List<PawnRoleSkillDraft> skillRanges = new List<PawnRoleSkillDraft>();
    public readonly List<PawnRoleTraitDraft> forcedTraits = new List<PawnRoleTraitDraft>();
    public readonly List<PawnRoleTraitDraft> disallowedTraits = new List<PawnRoleTraitDraft>();
    public bool overrideXenotypes;
    public readonly List<string> allowedXenotypeDefNames = new List<string>();
    public PawnRoleHealthProfile healthProfile;
    public float augmentChance = 0.15f;
    public string augmentChanceBuffer;
    public float augmentMoneyMin = 600f;
    public string augmentMoneyMinBuffer;
    public float augmentMoneyMax = 1500f;
    public string augmentMoneyMaxBuffer;
    public int augmentMaxAmount = 1;
    public string augmentMaxAmountBuffer;
    public readonly List<string> augmentRequiredThingDefNames = new List<string>();
    public readonly List<string> augmentAllowedTags = new List<string>();
    public readonly List<string> augmentDisallowedTags = new List<string>();
    public PawnRolePsycastProfile psycastProfile;
    public int psycastPsylinkLevel;
    public string psycastPsylinkLevelBuffer;
    public readonly List<string> psycastAbilityDefNames = new List<string>();
    public readonly List<string> psycastPathCategoryDefNames = new List<string>();
    public PawnRolePsycastTitleMode psycastTitleMode;
    public string psycastRoyalTitleDefName;
    public bool vpePsycastsEnabled;
    public int vpePsylinkLevel = 1;
    public string vpePsylinkLevelBuffer;
    public readonly List<string> vpePathDefNames = new List<string>();
    public readonly List<string> vpeAbilityDefNames = new List<string>();
    public string meditationFocusDefName;

    public FactionPawnRoleDraft(string id, string label, string pawnType, string sourcePawnKindDefName, string loadoutId, float commonality)
    {
        this.id = id ?? string.Empty;
        this.label = label ?? string.Empty;
        this.pawnType = pawnType ?? string.Empty;
        this.sourcePawnKindDefName = sourcePawnKindDefName ?? string.Empty;
        this.loadoutId = loadoutId ?? string.Empty;
        this.commonality = commonality;
        SyncBuffer();
    }

    public void SyncBuffer()
    {
        commonalityBuffer = commonality.ToString("0.###");
        raidWeightBuffer = raidWeight.ToString("0.###");
        foreach (PawnRoleSkillDraft skill in skillRanges)
        {
            skill.SyncBuffers();
        }
        foreach (PawnRoleTraitDraft trait in forcedTraits)
        {
            trait.SyncBuffer();
        }
        foreach (PawnRoleTraitDraft trait in disallowedTraits)
        {
            trait.SyncBuffer();
        }
        augmentChanceBuffer = (augmentChance * 100f).ToString("0.###");
        augmentMoneyMinBuffer = augmentMoneyMin.ToString("0.###");
        augmentMoneyMaxBuffer = augmentMoneyMax.ToString("0.###");
        augmentMaxAmountBuffer = augmentMaxAmount.ToString();
        psycastPsylinkLevelBuffer = psycastPsylinkLevel.ToString();
        psycastRoyalTitleDefName ??= string.Empty;
        vpePsylinkLevel = System.Math.Max(0, vpePsylinkLevel);
        vpePsylinkLevelBuffer = vpePsylinkLevel.ToString();
        meditationFocusDefName ??= string.Empty;
    }
}

