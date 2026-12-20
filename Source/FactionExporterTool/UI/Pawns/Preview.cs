using System;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow
{
    private sealed partial class PawnKindEditorWindow
    {
        private void GeneratePreview()
        {
            ReleasePreview();
            previewSource = role.sourcePawnKindDefName;
            previewSeed = Guid.NewGuid().GetHashCode();
            PawnKindDef source = DefDatabase<PawnKindDef>.GetNamedSilentFail(previewSource);
            if (source?.race?.race?.Humanlike != true)
            {
                previewNotice = "Starting pawn is unavailable.";
                return;
            }
            if (Current.Game?.World == null && source.race.race.startingAnimation != null)
            {
                previewNotice = "This race needs an open game for its animated preview.";
                return;
            }
            previewXenotype = PreviewXenotypeName();
            Rand.PushState(previewSeed);
            try
            {
                XenotypeDef xenotype = string.IsNullOrWhiteSpace(previewXenotype) ? null : DefDatabase<XenotypeDef>.GetNamedSilentFail(previewXenotype);
                menuPreview = Current.Game?.World == null;
                preview = menuPreview ? MenuSample.Create(source, xenotype, previewSeed)
                    : PawnGenerator.GeneratePawn(new PawnGenerationRequest(source, forceGenerateNewPawn: true,
                    canGeneratePawnRelations: false, allowFood: false, allowAddictions: false,
                    forceNoIdeo: true, forceNoBackstory: true, forbidAnyTitle: true, forceNoGear: true,
                    forcedXenotype: xenotype,
                    developmentalStages: source.pawnGroupDevelopmentStage ?? DevelopmentalStage.Adult));
            }
            finally { Rand.PopState(); }
            previewNotice = preview == null ? "Could not create a preview pawn." : "Sample appearance; generated pawns can vary.";
            gearDirty = true;
        }

        private void ReleasePreview()
        {
            menuPortrait?.Dispose();
            menuPortrait = null;
            if (preview != null && menuPreview)
            {
                MenuSample.ClearGear(preview);
                BigSmallPreview.Release(preview);
            }
            else if (preview != null && Current.Game?.World != null)
            {
                if (Find.WorldPawns.Contains(preview)) Find.WorldPawns.RemovePawn(preview);
                preview.apparel?.DestroyAll();
                preview.equipment?.DestroyAllEquipment();
                preview.Discard();
            }
            preview = null;
        }

        private void DrawPreview(Rect rect, FactionValidationResult validation)
        {
            if (previewValidation != validation)
            {
                if (previewSource != role.sourcePawnKindDefName || previewXenotype != PreviewXenotypeName()) GeneratePreview();
                previewValidation = validation;
            }
            if (previewWeaponTagCount != role.weaponTags.Count || previewApparelTagCount != role.apparelTags.Count) gearDirty = true;
            if (gearDirty && preview != null) UpdatePreviewGear();
            Widgets.DrawMenuSection(rect);
            float imageSize = Math.Max(1f, Math.Min(rect.width - 16f, rect.height - 170f));
            Rect image = new Rect(rect.x + (rect.width - imageSize) / 2f, rect.y + Math.Max(8f, (rect.height - 170f - imageSize) / 2f), imageSize, imageSize);
            if (preview != null && Event.current.type == EventType.Repaint)
            {
                if (menuPreview)
                {
                    menuPortrait ??= MenuPortrait.Create();
                    GUI.DrawTexture(image, menuPortrait.Get(preview, image.size, rotation));
                }
                else GUI.DrawTexture(image, PortraitsCache.Get(preview, image.size, rotation, new Vector3(0f, 0f, 0.1f), 1.25f, stylingStation: true));
            }
            float y = rect.yMax - 150f;
            if (Widgets.ButtonImage(new Rect(rect.x + 12f, y, 28f, 28f), TexUI.RotLeftTex)) rotation.Rotate(RotationDirection.Counterclockwise);
            if (Widgets.ButtonImage(new Rect(rect.x + 48f, y, 28f, 28f), TexUI.RotRightTex)) rotation.Rotate(RotationDirection.Clockwise);
            if (Widgets.ButtonText(new Rect(rect.xMax - 114f, y, 102f, 28f), "New sample")) GeneratePreview();
            y += 38f;
            if (preview?.equipment?.Primary != null)
            {
                Widgets.ThingIcon(new Rect(rect.x + 12f, y, 34f, 34f), preview.equipment.Primary);
                string label = menuPreview ? MenuSample.GearLabel(preview.equipment.Primary) : preview.equipment.Primary.LabelCap.ToString();
                Widgets.Label(new Rect(rect.x + 52f, y + 4f, rect.width - 64f, 28f), label.Truncate(rect.width - 64f));
                y += 38f;
            }
            GUI.color = Color.gray;
            Widgets.Label(new Rect(rect.x + 12f, y, rect.width - 24f, rect.yMax - y - 6f), previewNotice ?? string.Empty);
            GUI.color = Color.white;
        }

        private void UpdatePreviewGear()
        {
            gearDirty = false;
            previewWeaponTagCount = role.weaponTags.Count;
            previewApparelTagCount = role.apparelTags.Count;
            PawnKindDef source = DefDatabase<PawnKindDef>.GetNamedSilentFail(role.sourcePawnKindDefName);
            if (source == null) return;
            if (menuPreview)
            {
                using var scope = new MenuPreviewScope(preview);
                Rand.PushState(previewSeed);
                try { MenuSample.Dress(preview, role); ApplyPreviewApparelColor(source); }
                finally { Rand.PopState(); }
                preview.Drawer.renderer.SetAllGraphicsDirty();
                menuPortrait?.SetDirty();
                return;
            }
            preview.kindDef = new PawnKindDef
            {
                defName = "FactionExporter_Preview", race = source.race, itemQuality = source.itemQuality,
                forceNormalGearQuality = source.forceNormalGearQuality, forceWeaponQuality = source.forceWeaponQuality,
                minApparelQuality = source.minApparelQuality, maxApparelQuality = source.maxApparelQuality,
                gearHealthRange = source.gearHealthRange, weaponStuffOverride = source.weaponStuffOverride,
                weaponStyleDef = source.weaponStyleDef,
                weaponTags = role.weaponTags.ToList(), weaponMoney = new FloatRange(999999f, 999999f),
                apparelTags = role.apparelTags.ToList(), apparelMoney = role.apparelTags.Count == 0 ? FloatRange.Zero : new FloatRange(999999f, 999999f),
                apparelRequired = source.apparelRequired, specificApparelRequirements = source.specificApparelRequirements,
                apparelIgnoreSeasons = true, apparelIgnorePollution = true,
                ignoreFactionApparelStuffRequirements = true
            };
            Rand.PushState(previewSeed);
            try
            {
                preview.equipment?.DestroyAllEquipment();
                if (role.exactWeapon)
                {
                    Thing thing = MakePreviewGear(PawnGearUtility.WeaponChoice(role, PawnGearUtility.WeaponNames(role)
                        .Where(name => PawnGearUtility.IsWieldableWeapon(DefDatabase<ThingDef>.GetNamedSilentFail(name))).RandomElementWithFallback()));
                    if (thing is ThingWithComps weapon && weapon.def.IsWeapon && weapon.def.equipmentType == EquipmentType.Primary)
                        preview.equipment?.AddEquipment(weapon);
                    else thing?.Destroy();
                }
                else PawnWeaponGenerator.TryGenerateWeaponFor(preview, new PawnGenerationRequest(preview.kindDef));
                preview.apparel?.DestroyAll();
                if (role.exactApparel)
                {
                    foreach (PawnGearDraft gear in role.apparel)
                    {
                        Thing thing = MakePreviewGear(gear);
                        if (thing is Apparel apparel && apparel.def.apparel.PawnCanWear(preview)
                            && preview.apparel != null && preview.apparel.WornApparel.All(worn => ApparelUtility.CanWearTogether(worn.def, apparel.def, preview.RaceProps.body)))
                            preview.apparel.Wear(apparel, false);
                        else thing?.Destroy();
                    }
                }
                else PawnApparelGenerator.GenerateStartingApparelFor(preview, new PawnGenerationRequest(preview.kindDef));
                ApplyPreviewApparelColor(source);
            }
            finally
            {
                preview.kindDef = source;
                Rand.PopState();
            }
            preview.Drawer.renderer.SetAllGraphicsDirty();
            PortraitsCache.SetDirty(preview);
        }

        private Thing MakePreviewGear(PawnGearDraft gear)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(gear.thingDefName);
            if (def == null) return null;
            ThingDef stuff = PawnGearUtility.MaterialFor(gear, def);
            if (def.MadeFromStuff && (stuff?.IsStuff != true || !stuff.stuffProps.CanMake(def))) return null;
            Thing thing = ThingMaker.MakeThing(def, stuff);
            PawnGenerator.PostProcessGeneratedGear(thing, preview);
            if (gear.quality.HasValue) thing.TryGetComp<CompQuality>()?.SetQuality(gear.quality.Value, ArtGenerationContext.Outsider);
            return thing;
        }

        private void ApplyPreviewApparelColor(PawnKindDef source)
        {
            Color[] palette = faction.ApparelPalette.ToArray();
            foreach (Apparel item in preview.apparel.WornApparel)
            {
                if (palette.Length > 0)
                {
                    Rand.PushState(Gen.HashCombineInt(previewSeed, GenText.StableStringHash(item.def.defName)));
                    try { item.SetColor(palette.RandomElement(), reportFailure: false); }
                    finally { Rand.PopState(); }
                }
                else if (source.apparelColor != Color.white) item.SetColor(source.apparelColor, reportFailure: false);
            }
        }

        private string PreviewXenotypeName()
        {
            if (!ModsConfig.BiotechActive) return null;
            var chances = FactionExportXmlWriter.EffectiveRoleXenotypeChances(faction, role)
                .Where(chance => chance.chance > 0f && DefDatabase<XenotypeDef>.GetNamedSilentFail(chance.xenotypeDefName) != null).ToList();
            if (chances.Count == 0) return null;
            double choice = new System.Random(previewSeed).NextDouble() * chances.Sum(chance => (double)chance.chance);
            foreach (XenotypeChanceDraft chance in chances)
            {
                choice -= chance.chance;
                if (choice < 0d) return chance.xenotypeDefName;
            }
            return chances[chances.Count - 1].xenotypeDefName;
        }
    }
}
