using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal sealed class MenuPortrait : MonoBehaviour
{
    private Camera camera;
    private RenderTexture texture;
    private Pawn pawn;
    private Rot4 rotation;
    private bool dirty = true;

    internal static MenuPortrait Create()
    {
        GameObject owner = new GameObject("FactionExporterPortrait", typeof(Camera));
        owner.SetActive(false);
        MenuPortrait portrait = owner.AddComponent<MenuPortrait>();
        portrait.camera = owner.GetComponent<Camera>();
        portrait.camera.transform.position = new Vector3(0f, 10f, 0.1f);
        portrait.camera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        portrait.camera.orthographic = true;
        portrait.camera.orthographicSize = 1f / 1.25f;
        portrait.camera.cullingMask = 0;
        portrait.camera.clearFlags = CameraClearFlags.Color;
        portrait.camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
        portrait.camera.useOcclusionCulling = false;
        portrait.camera.renderingPath = RenderingPath.Forward;
        portrait.camera.nearClipPlane = 5f;
        portrait.camera.farClipPlane = 12f;
        return portrait;
    }

    internal void SetDirty() => dirty = true;

    internal RenderTexture Get(Pawn sample, Vector2 size, Rot4 facing)
    {
        int width = Mathf.Max(1, Mathf.RoundToInt(size.x * 1.25f * Prefs.UIScale));
        int height = Mathf.Max(1, Mathf.RoundToInt(size.y * 1.25f * Prefs.UIScale));
        if (texture == null || texture.width != width || texture.height != height)
        {
            if (texture != null) Object.Destroy(texture);
            texture = new RenderTexture(width, height, 24) { name = "FactionExporterPortrait", useMipMap = false, filterMode = FilterMode.Bilinear };
            dirty = true;
        }
        if (pawn != sample || rotation != facing || !texture.IsCreated()) dirty = true;
        pawn = sample;
        rotation = facing;
        if (dirty)
        {
            camera.SetTargetBuffers(texture.colorBuffer, texture.depthBuffer);
            try { camera.Render(); }
            finally { camera.targetTexture = null; }
            dirty = false;
        }
        return texture;
    }

    internal static PawnDrawParms DrawParms(Pawn sample, Rot4 facing) => new PawnDrawParms
    {
        pawn = sample,
        matrix = Matrix4x4.TRS(sample.ageTracker.CurLifeStage.bodyDrawOffset, Quaternion.identity, Vector3.one),
        facing = facing,
        rotDrawMode = RotDrawMode.Fresh,
        posture = sample.GetPosture(),
        flags = PawnRenderFlags.Portrait | PawnRenderFlags.Cache | PawnRenderFlags.DrawNow
            | PawnRenderFlags.StylingStation | PawnRenderFlags.Headgear | PawnRenderFlags.Clothes,
        tint = Color.white
    };

    public void OnPostRender()
    {
        using var scope = new MenuPreviewScope(pawn);
        PawnRenderTree tree = pawn.Drawer.renderer.renderTree;
        tree.EnsureInitialized(PawnRenderFlags.Portrait | PawnRenderFlags.Cache);
        PawnDrawParms parms = DrawParms(pawn, rotation);
        tree.ParallelPreDraw(parms);
        tree.Draw(parms);
    }

    internal void Dispose()
    {
        pawn = null;
        if (texture != null) Object.Destroy(texture);
        Object.Destroy(gameObject);
    }
}
