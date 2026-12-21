using System.Collections.Generic;
using UnityEngine;
using static ThemeFx;

/// <summary>
/// Theme (3) Pirate Cove — Cohesive Stylized Coastal Harbor Scenery &amp; Rigged 3-Masted Pirate Galleon Landmark:
///   - Clean, spacious roadside composition keeping Skull Cave &amp; Lighthouse unobstructed.
///   - Real GPU cloth-billowing animations on the market stall's crimson-and-cream striped awning,
///     crisp textured tattered Skull-and-Crossbones Jolly Roger pirate flags (`FlagBatch` + `WallRushPirate` Mode 4),
///     and all 3-masted Galleon sails &amp; crimson pennants!
///   - Gentle ocean-breeze sway on curved tropical palms, and realistic rocking swell motion on the Hero Pirate Galleon.
/// </summary>
internal readonly struct PirateScenery
{
    /// <summary>Batches multi-segment GPU cloth-waving textured Jolly Roger banners for one 72-unit road section.</summary>
    internal sealed class FlagBatch
    {
        private readonly List<Vector3> verts = new();
        private readonly List<Vector3> norms = new();
        private readonly List<Vector2> uvs = new();
        private readonly List<Color> colors = new();
        private readonly List<int> tris = new();

        public void AddBanner(Matrix4x4 frame, Vector3 localTopLeft, float yawDeg, float length, float height, float phase01)
        {
            const int cols = 10, rows = 4;
            Matrix4x4 xform = frame * Matrix4x4.TRS(localTopLeft, Quaternion.Euler(0f, yawDeg, 0f), Vector3.one);
            int baseIdx = verts.Count;
            Color seedCol = new Color(Mathf.Repeat(phase01, 1f), 1f, 1f, 1f);
            Vector3 nrm = xform.MultiplyVector(Vector3.back).normalized;

            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows; // 0 = bottom, 1 = top
                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols; // 0 = pinned at flagpole, 1 = tattered free tip
                    float droop = -0.10f * u * u;
                    float y = -height * (1f - v) + droop;
                    verts.Add(xform.MultiplyPoint3x4(new Vector3(u * length, y, 0f)));
                    norms.Add(nrm);
                    uvs.Add(new Vector2(u, v));
                    colors.Add(seedCol);
                }
            }
            int stride = cols + 1;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int i = baseIdx + r * stride + c;
                    tris.Add(i); tris.Add(i + stride); tris.Add(i + 1);
                    tris.Add(i + 1); tris.Add(i + stride); tris.Add(i + stride + 1);
                }
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>Procedural 256x160 anti-aliased Tattered Skull-and-Crossbones Jolly Roger Pirate Flag texture!</summary>
    internal static Texture2D BuildJollyRogerTexture()
    {
        const int W = 256, H = 160;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, true)
        {
            name = "PirateJollyRoger",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[W * H];

        static float SdSeg(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }
        static float Smooth(float d, float edge) => Mathf.Clamp01(0.5f - d / edge);

        // Work in aspect-normalized flag space: u in [0..1.6], v in [0..1.0] (1.6 aspect ratio = W/H)
        for (int py = 0; py < H; py++)
        {
            float v = (py + 0.5f) / H;
            for (int pxIdx = 0; pxIdx < W; pxIdx++)
            {
                float uNorm = (pxIdx + 0.5f) / W;
                float u = uNorm * 1.6f;
                Vector2 p = new Vector2(u, v);

                // 1) Tattered pirate swallowtail & notched right fly edge alpha cutout!
                float swallowCut = 1.54f - 0.16f * Mathf.Exp(-Mathf.Pow((v - 0.50f) * 5.2f, 2f))
                                 - 0.055f * Mathf.Exp(-Mathf.Pow((v - 0.22f) * 14.0f, 2f))
                                 - 0.050f * Mathf.Exp(-Mathf.Pow((v - 0.78f) * 14.0f, 2f))
                                 - 0.025f * Mathf.Sin(v * 26.0f);
                float topEdge = 0.96f - 0.02f * Mathf.Exp(-Mathf.Pow((uNorm - 0.76f) * 16f, 2f));
                float botEdge = 0.04f + 0.025f * Mathf.Exp(-Mathf.Pow((uNorm - 0.68f) * 14f, 2f));
                float clothAlpha = Smooth(u - swallowCut, 0.018f) * Smooth(v - topEdge, 0.016f) * Smooth(botEdge - v, 0.016f) * Smooth(0.012f - u, 0.014f);

                // 2) Weathered obsidian-charcoal pirate linen + subtle deep-crimson & stitched gold trim near edges
                float weave = 0.94f + 0.06f * Mathf.Sin(u * 95f) * Mathf.Sin(v * 95f);
                Color cloth = new Color(0.11f, 0.09f, 0.14f, 1f) * weave;
                float borderBand = Mathf.Max(
                    Mathf.Exp(-Mathf.Pow((v - 0.91f) * 44f, 2f)),
                    Mathf.Exp(-Mathf.Pow((v - 0.09f) * 44f, 2f))) * Mathf.Clamp01((swallowCut - u) * 14f);
                cloth = Color.Lerp(cloth, new Color(0.56f, 0.14f, 0.18f, 1f), borderBand * 0.75f);
                // Pole leather sleeve at left edge
                if (u < 0.08f) cloth = Color.Lerp(cloth, new Color(0.28f, 0.14f, 0.12f, 1f), 0.7f);

                // 3) Crossed Pirate Bones (bold unmistakable X behind the skull with rounded bone-knuckle ends!)
                Vector2 center = new Vector2(0.70f, 0.50f);
                Vector2 a1 = center + new Vector2(-0.36f, -0.24f), b1 = center + new Vector2( 0.36f,  0.24f);
                Vector2 a2 = center + new Vector2(-0.36f,  0.24f), b2 = center + new Vector2( 0.36f, -0.24f);
                float dBone = Mathf.Min(SdSeg(p, a1, b1), SdSeg(p, a2, b2)) - 0.036f;
                // Double knuckle condyles at all 4 bone tips!
                Vector2[] tips = { a1, b1, a2, b2 };
                Vector2[] perps =
                {
                    new Vector2(-0.24f, 0.36f).normalized * 0.036f,
                    new Vector2(-0.24f, 0.36f).normalized * 0.036f,
                    new Vector2( 0.24f, 0.36f).normalized * 0.036f,
                    new Vector2( 0.24f, 0.36f).normalized * 0.036f,
                };
                for (int k = 0; k < 4; k++)
                {
                    dBone = Mathf.Min(dBone, (p - (tips[k] + perps[k])).magnitude - 0.044f);
                    dBone = Mathf.Min(dBone, (p - (tips[k] - perps[k])).magnitude - 0.044f);
                }
                float boneMask = Smooth(dBone, 0.015f);

                // 4) Iconic Crisp Pirate Skull Silhouette (smooth cranium + cheek arches + carved teeth jaw!)
                Vector2 craniumC = center + new Vector2(0f, 0.09f);
                float dCranium = new Vector2((p.x - craniumC.x) * 0.90f, (p.y - craniumC.y) * 1.04f).magnitude - 0.195f;
                // Lower jaw rectangle with rounded corners
                Vector2 jawP = p - (center + new Vector2(0f, -0.105f));
                Vector2 jawQ = new Vector2(Mathf.Abs(jawP.x) - 0.105f, Mathf.Abs(jawP.y) - 0.072f);
                float dJaw = new Vector2(Mathf.Max(jawQ.x, 0f), Mathf.Max(jawQ.y, 0f)).magnitude + Mathf.Min(Mathf.Max(jawQ.x, jawQ.y), 0f) - 0.025f;
                float dSkull = Mathf.Min(dCranium, dJaw);
                // Dark halo gap separating skull cleanly from the crossed bones behind it!
                float skullOutline = Smooth(dSkull - 0.022f, 0.014f);
                float skullMask = Smooth(dSkull, 0.014f);

                // Hollow dark eye sockets, inverted-heart nose & 3 crisp teeth vertical notches!
                float dEyeL = (p - (center + new Vector2(-0.076f, 0.075f))).magnitude - 0.052f;
                float dEyeR = (p - (center + new Vector2( 0.076f, 0.075f))).magnitude - 0.052f;
                float dNose = (p - (center + new Vector2(0f, -0.012f))).magnitude - 0.026f;
                float dTeeth = 1f;
                for (int ti = -1; ti <= 1; ti++)
                {
                    Vector2 ta = center + new Vector2(ti * 0.048f, -0.195f);
                    Vector2 tb = center + new Vector2(ti * 0.048f, -0.115f);
                    dTeeth = Mathf.Min(dTeeth, SdSeg(p, ta, tb) - 0.012f);
                }
                float hollows = Mathf.Max(
                    Mathf.Max(Smooth(dEyeL, 0.012f), Smooth(dEyeR, 0.012f)),
                    Mathf.Max(Smooth(dNose, 0.012f), Smooth(dTeeth, 0.010f)));

                Color boneColor = Color.Lerp(new Color(0.86f, 0.78f, 0.64f, 1f), new Color(0.98f, 0.94f, 0.84f, 1f), Mathf.Clamp01(v * 0.9f + 0.1f));
                Color finalCol = Color.Lerp(cloth, boneColor * 0.92f, boneMask);
                finalCol = Color.Lerp(finalCol, cloth * 0.85f, skullOutline);
                finalCol = Color.Lerp(finalCol, boneColor, skullMask * (1f - hollows));

                px[py * W + pxIdx] = new Color32(
                    (byte)(Mathf.Clamp01(finalCol.r) * 255f),
                    (byte)(Mathf.Clamp01(finalCol.g) * 255f),
                    (byte)(Mathf.Clamp01(finalCol.b) * 255f),
                    (byte)(Mathf.Clamp01(clothAlpha) * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(true, true);
        return tex;
    }
    private static readonly Color OakDark    = RGB(0x462022);
    private static readonly Color OakMid     = RGB(0x7c3e2b);
    private static readonly Color OakWarm    = RGB(0xb4693a);
    private static readonly Color PlankLight = RGB(0xcf844c);
    private static readonly Color IronDark   = RGB(0x1b1a26);
    private static readonly Color BrassDark  = RGB(0x8c561a);
    private static readonly Color GoldRich   = RGB(0xf2ad2c);
    private static readonly Color GoldBright = RGB(0xffe16b);
    private static readonly Color SailCream  = RGB(0xf7dfb4);
    private static readonly Color SailShade  = RGB(0xc89a6e);
    private static readonly Color Crimson    = RGB(0xb82834);
    private static readonly Color CrimsonHi  = RGB(0xe2423d);
    private static readonly Color LanternLo  = RGB(0xff7e1f);
    private static readonly Color LanternHi  = RGB(0xfff0a0);
    private static readonly Color RopeTan    = RGB(0xd9a86c);
    private static readonly Color SeaFoam    = RGB(0x69b8b4);
    private static readonly Color SeaDeep    = RGB(0x1d4e60);

    private readonly PropMesh m;
    private readonly Matrix4x4 root;
    private readonly FlagBatch flags;

    public PirateScenery(PropMesh mesh, Matrix4x4 frame, FlagBatch flags = null)
    {
        m = mesh;
        root = frame;
        this.flags = flags;
    }

    private float BaseY => root.m13;
    private float ScaleY => root.lossyScale.y;
    private static Vector2 V(float x, float y) => new Vector2(x, y);
    private static float H(float n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.547f, 1f);

    private void Local(Vector3 pos, float yaw = 0f, float tiltZ = 0f, float pitchX = 0f, float scale = 1f) =>
        m.at = root * Matrix4x4.TRS(pos, Quaternion.Euler(pitchX, yaw, tiltZ), Vector3.one * scale);

    private void Put(string name, Vector3 pos, Vector3 euler, float scale, float brightness = 1f)
    {
        Mesh mesh = PirateKit.Get(name);
        if (mesh == null) return;
        m.at = root * Matrix4x4.TRS(pos, Quaternion.Euler(euler), Vector3.one * scale);
        m.Imported(mesh, brightness);
    }

    private void Put(string name, Vector3 pos, Vector3 euler, Vector3 scale, float brightness = 1f)
    {
        Mesh mesh = PirateKit.Get(name);
        if (mesh == null) return;
        m.at = root * Matrix4x4.TRS(pos, Quaternion.Euler(euler), scale);
        m.Imported(mesh, brightness);
    }

    private void Sway(int first, float height, float phase, float sway = 0.24f, float lift = 0.08f, float glint = 0f) =>
        m.AnimateFrom(first, BaseY + 0.35f * ScaleY, height * ScaleY, phase, sway, lift, glint);

    // Weathered oak flagpole + brass finial + textured tattered GPU cloth-waving Skull-and-Crossbones Jolly Roger banner!
    private void JollyRogerFlag(Vector3 basePos, float poleH, float yaw, float phase)
    {
        // Weathered timber flagpole + coiled rope footing + burnished brass finial ball
        Local(basePos, yaw);
        m.Lathe(8, OakDark, OakMid, 0f, V(0.11f, 0f), V(0.068f, poleH));
        m.Lathe(8, BrassDark, GoldBright, 0.30f, V(0.04f, poleH), V(0.11f, poleH + 0.09f), V(0.001f, poleH + 0.19f));

        // Crisp textured tattered Skull-and-Crossbones Jolly Roger cloth banner angled cleanly toward the highway!
        if (flags != null)
            flags.AddBanner(root, basePos + Vector3.up * (poleH - 0.10f), yaw, 1.78f, 1.10f, phase * 0.17f);
    }

    public void Cluster(int kind, float phase)
    {
        float yaw = (H(phase * 1.43f) - 0.5f) * 18f;
        // Outward beach direction (+1 on right verge, -1 on left verge) so tall palms & cliffs always sit cleanly
        // BEHIND/OUTWARD of chests, stalls & barrels and NEVER clip across chests or encroach toward the boardwalk!
        float outDir = root.m03 >= 0f ? 1f : -1f;
        float outwardPalmYaw = outDir > 0f ? (14f + yaw * 0.5f) : (166f + yaw * 0.5f);
        switch (kind)
        {
        case 0:
            // 0: Hero Curved Coastal Palm atop shoreline boulder + low coastal fern upfront (ZERO overlapping trunks!)
            Put("boulder0", new Vector3(0.28f * outDir, -0.05f, 0.22f), new Vector3(0f, yaw + 18f, 0f), new Vector3(0.94f, 0.68f, 0.90f));
            {
                int p = m.VertexCount;
                Put("palm0", new Vector3(0.24f * outDir, 0.02f, 0.16f), new Vector3(0f, outwardPalmYaw, 0f), 0.98f);
                Sway(p, 4.4f, phase + 0.2f, 0.28f, 0.08f);
            }
            {
                int f = m.VertexCount;
                Put("fringe1", new Vector3(-0.92f * outDir, -0.02f, -0.82f), new Vector3(0f, yaw + 40f, 0f), 0.96f);
                Sway(f, 0.95f, phase + 1.2f, 0.14f, 0.04f);
            }
            break;

        case 1:
            // 1: Overflowing Pirate Treasure Chest upfront + curved palm cleanly behind & outward (ZERO trunk-in-chest clipping!)
            Put("chest0", new Vector3(-0.35f * outDir, 0.00f, -0.25f), new Vector3(0f, yaw * 0.4f - 8f * outDir, 0f), 0.98f);
            {
                int p = m.VertexCount;
                // Distance from chest center = sqrt(1.60^2 + 1.30^2) = 2.06m; palm curves outward away from chest lid!
                Put("palm0", new Vector3(1.25f * outDir, -0.02f, 1.05f), new Vector3(0f, outwardPalmYaw, 0f), 0.88f);
                Sway(p, 3.8f, phase + 0.6f, 0.26f, 0.08f);
            }
            break;

        case 2:
            // 2: Iron-Hooped Rum Barrels & Cross-Braced Pirate Cargo Stack on timber wharf
            Put("barrels0", new Vector3(0f, 0f, 0f), new Vector3(0f, yaw * 0.45f, 0f), 0.94f);
            break;

        case 3:
            // 3: Wheeled Cast-Iron Naval Pirate Cannon & Stacked Cannonballs on gun-deck timber platform
            Put("cannon0", new Vector3(0f, 0f, 0f), new Vector3(0f, yaw * 0.35f - 10f * outDir, 0f), 0.94f);
            break;

        case 4:
            // 4: Harbor Market Stall with GPU Cloth-Billowing Crimson/Cream Striped Awning & clear exterior Jolly Roger Flag
            Put("stall0", new Vector3(0f, 0f, 0f), new Vector3(0f, yaw * 0.30f, 0f), 0.92f);
            // Striped scalloped canvas awning roof with smooth GPU cloth flutter along the front eave!
            Local(new Vector3(0f, 0f, 0f), yaw * 0.30f, 0f, 0f, 0.92f);
            for (int j = 0; j < 7; j++)
            {
                float x0 = -1.58f + j * (3.16f / 7f);
                float x1 = x0 + (3.16f / 7f);
                Color stripe = j % 2 == 0 ? CrimsonHi : SailCream;
                Color shade  = j % 2 == 0 ? Crimson   : SailShade;
                m.Quad(new Vector3(x0, 3.12f, -0.96f), new Vector3(x0, 2.54f, 1.08f),
                       new Vector3(x1, 2.54f,  1.08f), new Vector3(x1, 3.12f, -0.96f), shade, stripe, 0.06f);
                m.Quad(new Vector3(x0, 3.12f, -0.96f), new Vector3(x0, 2.58f, -1.24f),
                       new Vector3(x1, 2.58f, -1.24f), new Vector3(x1, 3.12f, -0.96f), stripe, shade, 0f, -0.45f);
            }
            JollyRogerFlag(new Vector3(1.80f * outDir, 0.00f, -0.20f), 4.35f, yaw * 0.25f - 10f, phase + 0.3f);
            break;

        case 5:
            // 5: Antique Forged Iron Harbor Anchor & Spoked Wooden Ship's Wheel Monument + clear exterior Pirate Flag
            Put("anchor0", new Vector3(0f, 0f, 0f), new Vector3(0f, yaw * 0.40f, 0f), 0.92f);
            JollyRogerFlag(new Vector3(1.52f * outDir, 0.00f, 0.62f), 3.72f, yaw * 0.25f + 8f, phase + 0.9f);
            break;

        case 6:
            // 6: Coastal Twilight Headland Cliff & Swaying Palm outward + neat rum barrel cleanly upfront (ZERO rock burial!)
            Put("cliff0", new Vector3(0.75f * outDir, -0.04f, 0.55f), new Vector3(0f, yaw - 18f, 0f), 0.76f);
            Put("fringe2", new Vector3(-0.98f * outDir, 0.00f, -0.96f), new Vector3(0f, yaw + 16f, 0f), 1.02f);
            {
                int p = m.VertexCount;
                Put("palm0", new Vector3(0.84f * outDir, 0.98f, 0.56f), new Vector3(0f, outwardPalmYaw, 0f), 0.84f);
                Sway(p, 4.0f, phase + 1.1f, 0.28f, 0.08f);
            }
            break;

        default:
            // 7: Captain's Cove Stash: Open Treasure Chest + clear side rum barrel & rear Jolly Roger Banner (ZERO deck overlap!)
            Put("chest0", new Vector3(-0.30f * outDir, 0f, -0.25f), new Vector3(0f, yaw * 0.35f + 12f * outDir, 0f), 0.94f);
            Put("fringe2", new Vector3(1.24f * outDir, 0f, 0.14f), new Vector3(0f, yaw * 0.4f - 22f, 0f), 1.04f);
            JollyRogerFlag(new Vector3(0.78f * outDir, 0.00f, 1.05f), 4.25f, yaw * 0.25f - 8f, phase + 1.7f);
            break;
        }
    }

    public void Fringe(int variant, float phase)
    {
        float yaw = (H(phase * 2.1f) - 0.5f) * 64f;
        int mod = Mathf.Abs(variant) % 3;
        int first = m.VertexCount;
        Put("fringe" + mod, Vector3.zero, new Vector3(0f, yaw, 0f), mod == 1 ? 0.92f : 0.84f);
        if (mod == 1) Sway(first, 0.95f, phase + 0.5f, 0.14f, 0.04f);
    }

    public void Bank(int variant, float phase)
    {
        float yaw = (H(phase * 1.9f) - 0.5f) * 32f;
        float outDir = root.m03 >= 0f ? 1f : -1f;
        int mod = Mathf.Abs(variant) % 3;
        bool usePalm0 = mod == 0;
        // palm0 leans +X, palm1 leans -X -> orient both so every Bank palm arches cleanly OUTWARD away from foreground props!
        float palmYaw = ((usePalm0 ? outDir : -outDir) > 0f ? 14f : 166f) + yaw * 0.5f;
        // Compact outer beach rock terrace + outward-leaning coastal palm so it stays strictly behind the foreground wharf!
        Put("cliff0", new Vector3(0f, -0.06f, 0f), new Vector3(0f, yaw, 0f), 0.68f + 0.08f * H(phase));
        int p = m.VertexCount;
        Put(usePalm0 ? "palm0" : "palm1", new Vector3(0.14f * outDir, 0.72f, -0.10f), new Vector3(0f, palmYaw, 0f), 0.92f);
        Sway(p, 4.2f, phase + 0.7f, 0.28f, 0.08f);
    }

    public void Shelf(int variant, float phase)
    {
        float yaw = (H(phase * 1.7f) - 0.5f) * 38f;
        // Compact outer skyline rock shelf (never encroaches inward into WorldArt's 100%-speed Bank corridor!)
        Put("cliff0", Vector3.down * 0.24f, new Vector3(0f, yaw, 0f), 1.12f);
        int p = m.VertexCount;
        Put(variant % 2 == 0 ? "palm0" : "palm1", new Vector3(0.28f, 1.16f, -0.22f), new Vector3(0f, yaw + 24f, 0f), 1.28f);
        if (variant == 1)
            Put("palm1", new Vector3(-0.72f, 0.90f, 0.58f), new Vector3(0f, yaw - 68f, 0f), 0.98f);
        Sway(p, 5.4f, phase, 0.30f, 0.09f);
    }

    // =========================================================================
    // HERO LANDMARK: RIGGED 3-MASTED PIRATE GALLEON (Concept Sheet #5!)
    //   Base = coastal sea-foam cove water & framing harbor rocks
    //   Moving child = sculpted wooden 3-masted pirate galleon gently rocking!
    // =========================================================================
    public void GalleonBase()
    {
        // Deep twilight tidal water basin + soft foam rim cradling the rocking galleon
        Local(new Vector3(0f, -0.06f, 0f));
        m.at *= Matrix4x4.Scale(new Vector3(1.52f, 1f, 0.96f));
        m.Lathe(18, SeaDeep, SeaFoam, 0.16f, V(2.45f, 0f), V(2.26f, 0.18f), V(1.68f, 0.22f), V(0.01f, 0.22f));
        Put("boulder0", new Vector3(-2.45f, -0.06f,  0.95f), new Vector3(0f,  24f, 0f), new Vector3(1.05f, 0.78f, 0.96f));
        Put("boulder1", new Vector3( 2.38f, -0.06f,  0.88f), new Vector3(0f, -38f, 0f), new Vector3(0.92f, 0.72f, 0.88f));
        Put("boulder1", new Vector3(-1.82f, -0.06f, -1.24f), new Vector3(0f,  58f, 0f), new Vector3(0.64f, 0.42f, 0.62f));
    }

    public void GalleonHull()
    {
        // Sculpted curved multi-deck oak galleon hull (+X = stern quarterdeck, -X = sweeping bow!)
        Local(Vector3.zero);
        m.at *= Matrix4x4.Scale(new Vector3(2.42f, 1f, 1.04f));
        m.Lathe(16, OakDark, OakMid, 0f,
            V(0.58f, 0.00f), V(0.96f, 0.56f), V(1.16f, 1.18f), V(1.06f, 1.48f), V(0.98f, 1.48f), V(0.92f, 1.24f), V(0.01f, 1.24f));
        // Golden carved wale trim lines wrapping the entire hull!
        m.Lathe(16, BrassDark, GoldBright, 0.26f, V(1.175f, 1.12f), V(1.195f, 1.22f), V(1.155f, 1.28f));
        m.Lathe(16, BrassDark, GoldRich,   0.18f, V(1.08f,  1.42f), V(1.09f,  1.50f));

        // Raised Captain's Stern Quarterdeck Castle (+X end) with glowing brass stern windows!
        Local(new Vector3(1.56f, 1.18f, 0f));
        m.Box(new Vector3(1.62f, 0.94f, 1.56f), OakDark, OakWarm, 0f);
        Local(new Vector3(1.56f, 2.08f, 0f));
        m.Box(new Vector3(1.74f, 0.14f, 1.72f), BrassDark, GoldRich, 0.22f);
        // 3 warm glowing stern gallery windows on both port/starboard & rear face
        for (int w = -1; w <= 1; w++)
        {
            Local(new Vector3(1.56f + w * 0.44f, 1.42f, -0.80f));
            m.Box(new Vector3(0.26f, 0.40f, 0.06f), LanternLo, LanternHi, 0.96f);
            Local(new Vector3(1.56f + w * 0.44f, 1.42f,  0.80f));
            m.Box(new Vector3(0.26f, 0.40f, 0.06f), LanternLo, LanternHi, 0.96f);
        }
        // Ornate brass stern poop-deck lantern glowing above the captain's cabin!
        Local(new Vector3(2.38f, 2.22f, 0f));
        m.Lathe(8, BrassDark, GoldRich, 0.20f, V(0.14f, 0f), V(0.18f, 0.10f));
        m.Lathe(8, LanternLo, LanternHi, 1f, V(0.14f, 0.10f), V(0.17f, 0.30f), V(0.13f, 0.46f));
        m.Lathe(8, IronDark, GoldRich, 0.16f, V(0.22f, 0.46f), V(0.08f, 0.62f), V(0.001f, 0.70f));

        // Raised Forecastle deck at the bow (-X end) + long raked wooden bowsprit spar & golden figurehead!
        Local(new Vector3(-1.72f, 1.22f, 0f));
        m.Box(new Vector3(1.16f, 0.44f, 1.28f), OakMid, OakWarm, 0f);
        m.at = root;
        m.Tube(7, 0.12f, 0.052f, OakMid, PlankLight, 0f,
            new Vector3(-1.82f, 1.38f, 0f), new Vector3(-3.68f, 2.42f, 0f));
        Local(new Vector3(-2.55f, 1.20f, 0f), 0f, 28f);
        m.Lathe(8, BrassDark, GoldBright, 0.38f, V(0.14f, 0f), V(0.20f, 0.36f), V(0.08f, 0.74f), V(0.001f, 0.88f));

        // 4 protruding cast-iron naval cannon muzzles + golden gunport rings along both hull broadsides!
        for (int s = -1; s <= 1; s += 2)
        {
            for (int c = 0; c < 4; c++)
            {
                float cx = -1.08f + c * 0.72f;
                float cz = s * (1.08f - 0.06f * Mathf.Abs(cx));
                Local(new Vector3(cx, 0.82f, cz), 0f, 0f, s > 0 ? 90f : -90f);
                m.Lathe(8, BrassDark, GoldRich, 0.24f, V(0.14f, -0.02f), V(0.14f, 0.04f));
                m.Lathe(8, IronDark, IronDark, 0f, V(0.085f, 0f), V(0.072f, 0.28f), V(0.095f, 0.32f), V(0.045f, 0.32f));
            }
            // Carved timber gunwale stanchions & deck railing
            for (int r = -3; r <= 2; r++)
            {
                Local(new Vector3(r * 0.56f, 1.38f, s * 0.92f));
                m.Box(new Vector3(0.08f, 0.42f, 0.08f), OakDark, OakMid, 0f);
            }
            Local(new Vector3(-0.28f, 1.76f, s * 0.92f));
            m.Box(new Vector3(3.16f, 0.08f, 0.10f), OakWarm, PlankLight, 0f);
        }

        // 3 Sculpted Rigged Masts (Foremast, Tall Mainmast, Mizzenmast) with Crow's Nests,
        // Silky 8x8 Smooth Dome-Bellied Curved Canvas Sails (ZERO sharp folds or clipping!), Aft Shroud Rigging & Crimson Pennants!
        var masts = new (float x, float baseY, float h, float sailW, bool main)[]
        {
            (-1.46f, 1.56f, 3.85f, 0.66f, false), // Foremast (well clear of Mainmast!)
            ( 0.06f, 1.24f, 5.25f, 0.88f, true),  // Tall Mainmast
            ( 1.58f, 2.18f, 3.40f, 0.58f, false), // Stern Mizzenmast (well clear of Mainmast!)
        };

        for (int i = 0; i < masts.Length; i++)
        {
            var ms = masts[i];
            float topY = ms.baseY + ms.h;
            Local(new Vector3(ms.x, ms.baseY, 0f));
            m.Lathe(8, OakDark, OakWarm, 0f, V(0.125f, 0f), V(0.062f, ms.h));

            // Crow's Nest lookout basket near upper third of Foremast & Mainmast
            if (i < 2)
            {
                float nestY = ms.baseY + ms.h * 0.66f;
                Local(new Vector3(ms.x, nestY, 0f));
                m.Lathe(10, OakDark, OakWarm, 0f, V(0.16f, 0f), V(0.35f, 0.15f), V(0.38f, 0.42f), V(0.32f, 0.42f));
                m.Lathe(10, BrassDark, GoldRich, 0.22f, V(0.39f, 0.36f), V(0.39f, 0.43f));
            }

            // Two tiers of silky 8x8 dome-bellied square sails with classic pirate arched bottom clew cutout!
            int tiers = i == 2 ? 1 : 2;
            for (int k = 0; k < tiers; k++)
            {
                float yYard = topY - 0.56f - k * (ms.main ? 1.88f : 1.46f);
                float halfSpan = ms.sailW * (k == 0 ? 0.78f : 1.02f);
                float sailDrop = ms.main ? (k == 0 ? 1.38f : 1.62f) : (k == 0 ? 1.04f : 1.22f);
                float bulge = ms.main ? 0.26f : 0.21f;

                // Horizontal tapered wooden yardarm spar (gently angled 8 deg for 3D depth)
                Local(new Vector3(ms.x, yYard, -0.06f), 8f);
                m.Box(new Vector3(halfSpan * 2.22f, 0.085f, 0.085f), OakDark, OakMid, 0f);
                // Neatly bound canvas lashing collar along yardarm top
                m.Box(new Vector3(halfSpan * 1.92f, 0.115f, 0.115f), SailShade, SailCream, 0f);

                // Smooth 8x8 2D dome-bellied sail mesh (parabolic horizontal + vertical wind pillow + arched foot hem!)
                const int cols = 8, rows = 8;
                Vector3 SailPt(float u, float v)
                {
                    // u in [0..1] left->right, v in [0..1] top yardarm->arched bottom foot
                    float s = u * 2f - 1f; // -1..+1
                    float xW = s * halfSpan * (0.94f + 0.11f * v); // slight classic trapezoidal flare toward bottom clews
                    float archLift = 0.24f * sailDrop * Mathf.Sin(Mathf.PI * u) * v * v; // classic curved pirate sail arch!
                    float y = -sailDrop * v + archLift;
                    // Smooth 2D pillow inflation: zero at yardarm & taut side leeches, gentle plump pillow in center!
                    float z = -0.05f - bulge * Mathf.Sin(Mathf.PI * v) * (0.45f + 0.55f * Mathf.Sin(Mathf.PI * u));
                    return new Vector3(xW, y, z);
                }

                for (int r = 0; r < rows; r++)
                {
                    float v0 = r / (float)rows, v1 = (r + 1f) / rows;
                    bool bottomTrim = r == rows - 1;
                    for (int c = 0; c < cols; c++)
                    {
                        float u0 = c / (float)cols, u1 = (c + 1f) / cols;
                        // Subtle stitched vertical canvas cloth-panel warmth variation (positive glow = seamless smooth 8x8 pillow mesh!)
                        float panelTone = (c % 2 == 0) ? 1.0f : 0.94f;
                        Color col0 = Color.Lerp(SailCream, SailShade, v0 * 0.36f) * panelTone;
                        Color col1 = bottomTrim ? Color.Lerp(SailShade, Crimson, 0.58f) : Color.Lerp(SailCream, SailShade, v1 * 0.36f) * panelTone;
                        m.Quad(SailPt(u0, v0), SailPt(u0, v1), SailPt(u1, v1), SailPt(u1, v0), col0, col1, 0.04f);
                    }
                }
            }

            // Fluttering Crimson Pirate Masthead Pennant streaming smoothly off the top of every mast!
            Local(new Vector3(ms.x, topY, 0f));
            for (int s = 0; s < 4; s++)
            {
                float u0 = s / 4f, u1 = (s + 1f) / 4f;
                float x0 = u0 * 1.05f, x1 = u1 * 1.05f;
                float h0 = 0.32f * (1f - u0 * 0.85f), h1 = 0.32f * (1f - u1 * 0.85f);
                m.Quad(
                    new Vector3(x0, -h0, 0f), new Vector3(x1, -h1, 0f),
                    new Vector3(x1,  0f, 0f), new Vector3(x0,  0f, 0f),
                    CrimsonHi, Crimson, -u0, -u1);
            }

            // Standing shroud rigging cables anchored cleanly AFT (+0.26 Z behind masts) so they NEVER slice through sails!
            m.at = root;
            for (int side = -1; side <= 1; side += 2)
                m.Tube(4, 0.022f, 0.022f, RopeTan, RopeTan, 0f,
                    new Vector3(ms.x, topY - 0.32f, 0.04f),
                    new Vector3(ms.x + 0.24f, ms.baseY + 0.14f, side * 0.92f));
        }

        // Mast-to-mast mainstay ropes + sleek curved 4x4 forward bowsprit Jib Sail!
        m.at = root;
        m.Tube(4, 0.024f, 0.024f, RopeTan, RopeTan, 0f,
            new Vector3(-3.62f, 2.38f, 0f),
            new Vector3(-1.46f, 5.28f, 0f),
            new Vector3( 0.06f, 6.32f, 0f),
            new Vector3( 1.58f, 5.42f, 0f),
            new Vector3( 2.26f, 2.22f, 0f));

        // Sleek 4x4 smoothly curved triangular Jib Sail between bowsprit and foremast
        Local(Vector3.zero);
        Vector3 jibTip = new Vector3(-3.42f, 2.36f, -0.02f);
        Vector3 jibTop = new Vector3(-1.54f, 4.96f, -0.02f);
        Vector3 jibFoot = new Vector3(-1.62f, 2.18f, -0.08f);
        const int jSegs = 4;
        Vector3 JibPt(float u, float v)
        {
            // u=0 at bowsprit tip, u=1 along aft leech (v=0 top -> v=1 foot)
            Vector3 aft = Vector3.Lerp(jibTop, jibFoot, v);
            Vector3 p = Vector3.Lerp(jibTip, aft, u);
            float billow = -0.18f * Mathf.Sin(Mathf.PI * u) * Mathf.Sin(Mathf.PI * v);
            return p + new Vector3(0f, 0f, billow);
        }
        for (int r = 0; r < jSegs; r++)
        {
            float v0 = r / (float)jSegs, v1 = (r + 1f) / jSegs;
            for (int c = 0; c < jSegs; c++)
            {
                float u0 = c / (float)jSegs, u1 = (c + 1f) / jSegs;
                Color col0 = Color.Lerp(SailCream, SailShade, v0 * 0.35f);
                Color col1 = Color.Lerp(SailCream, SailShade, v1 * 0.35f);
                m.Quad(JibPt(u0, v0), JibPt(u0, v1), JibPt(u1, v1), JibPt(u1, v0), col0, col1, 0.04f);
            }
        }
    }
}
