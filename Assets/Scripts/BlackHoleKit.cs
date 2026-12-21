using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Theme (4) Black Hole — High-detail smooth-shaded procedural planetary collapse models (cached once and appended via PropMesh.Imported):
///   - boulder0..2 : sculpted 14x9 volcanic rock chunks with natural strata ridges & directional shading (also reused in LivingVista flying rock rings)
///   - crag0..1    : sculpted 18x8 terraced canyon cliff spires leaning subtly toward the Black Hole (+Z)
///   - slab0       : torn floating planetary earth slab (flat rocky surface + jagged bedrock stalactite underside)
///   - tree0..1    : uprooted gravity-bent mountain trees straining forward (+Z) with swept dusty-rust foliage tufts
///   - arch0..1    : weathered carved dark-stone planetary observatory arches (intact & shearing upward)
///   - pillar0..1  : 16-sided fluted dark-stone observatory column & sheared broken stump (with antique bronze collar)
///   - sundial0    : cracked antique stone & bronze astronomical sundial pedestal echoing the floating sky clocks
///   - crater0     : sculpted fractured bedrock crater rim left where earth chunks tore skyward
/// Palette sampled directly from Background(4) painted art: Asset 24@2x (#161821 / #272b3a / #92494d) & Asset 3@2x (#1c2237 / #533037 / #92494d).
/// </summary>
internal static class BlackHoleKit
{
    // Matte dark volcanic charcoal-basalt & deep burnt-maroon ridge palette matched tightly to Asset 24@2x & Asset 3@2x (zero pink/neon)
    private static readonly Color AbyssRock   = Hex(0x0f111a);
    private static readonly Color BasaltDark  = Hex(0x1a1d2b);
    private static readonly Color BasaltMid   = Hex(0x2a2738);
    private static readonly Color MaroonRock  = Hex(0x4c2630);
    private static readonly Color TerraCrest  = Hex(0x76373e);
    private static readonly Color HorizonRim  = Hex(0x284e68); // subtle cold sky bounce facing the Black Hole horizon (non-emissive)

    // Weathered planetary mountain-observatory masonry & aged bronze (echoes floating clocks without sci-fi glow)
    private static readonly Color StoneDark   = Hex(0x1d1d2a);
    private static readonly Color StoneMid    = Hex(0x3a3442);
    private static readonly Color StoneLight  = Hex(0x5c4a54);
    private static readonly Color BronzeDark  = Hex(0x523926);
    private static readonly Color BronzeWarm  = Hex(0xa67c52);

    // Gnarled highland mountain tree bark & swept dark volcanic-rust alpine foliage
    private static readonly Color BarkDark    = Hex(0x1e161e);
    private static readonly Color BarkMid     = Hex(0x412930);
    private static readonly Color FoliageDark = Hex(0x341923);
    private static readonly Color FoliageMid  = Hex(0x5a2630);
    private static readonly Color FoliageTip  = Hex(0x80383e);

    private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

    private static Color Hex(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
    private static float H(float n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.547f, 1f);

    public static Mesh Get(string name)
    {
        if (cache.TryGetValue(name, out Mesh mesh) && mesh != null) return mesh;
        int variant = char.IsDigit(name[name.Length - 1]) ? name[name.Length - 1] - '0' : 0;
        string shape = char.IsDigit(name[name.Length - 1]) ? name.Substring(0, name.Length - 1) : name;
        float seed = variant * 4.37f + shape.Length * 2.13f;

        Builder b;
        bool centerY = false;
        switch (shape)
        {
            case "boulder":
                b = new Builder(BasaltDark, TerraCrest);
                SculptedBoulder(b, variant, seed);
                centerY = true;
                break;
            case "crag":
                b = new Builder(BasaltDark, TerraCrest);
                TerracedCrag(b, variant, seed);
                break;
            case "slab":
                b = new Builder(AbyssRock, MaroonRock);
                TornEarthSlab(b, seed);
                centerY = true;
                break;
            case "tree":
                b = new Builder(BarkDark, BarkMid);
                GravityTree(b, variant, seed);
                break;
            case "arch":
                b = new Builder(StoneDark, StoneLight);
                ObservatoryArch(b, variant == 1);
                break;
            case "pillar":
                b = new Builder(StoneDark, StoneLight);
                FlutedColumn(b, variant == 1);
                break;
            case "sundial":
                b = new Builder(StoneDark, StoneLight);
                TimekeeperSundial(b);
                break;
            case "crater":
                b = new Builder(AbyssRock, MaroonRock);
                TornCrater(b, seed);
                break;
            default:
                return null;
        }
        cache[name] = mesh = b.Build(name, centerY);
        return mesh;
    }

    // Crisp volcanic rock shading matching Asset 24@2x & Asset 3@2x: predominantly deep volcanic charcoal-slate
    // with rich burnt-maroon & terracotta accents reserved for sharp sunlit ridges and upper fractured crests.
    private static Color RockTint(Vector3 dir, float h01, float ridge01)
    {
        float sunlit = Mathf.Clamp01(0.38f + 0.62f * Vector3.Dot(dir, new Vector3(-0.35f, 0.72f, -0.58f).normalized));
        float horizonBounce = Mathf.Clamp01(Vector3.Dot(dir, new Vector3(0.15f, 0.58f, 0.80f).normalized));
        Color c = Color.Lerp(AbyssRock, BasaltDark, Mathf.SmoothStep(0.05f, 0.42f, h01));
        c = Color.Lerp(c, BasaltMid, Mathf.SmoothStep(0.28f, 0.72f, h01 * 0.55f + sunlit * 0.45f));
        c = Color.Lerp(c, MaroonRock, Mathf.SmoothStep(0.46f, 0.84f, h01 * 0.48f + ridge01 * 0.34f + sunlit * 0.32f));
        c = Color.Lerp(c, TerraCrest, Mathf.SmoothStep(0.68f, 0.98f, h01 * 0.45f + ridge01 * 0.42f + sunlit * 0.28f));
        c = Color.Lerp(c, HorizonRim, horizonBounce * horizonBounce * 0.30f * Mathf.SmoothStep(0.32f, 0.86f, h01));
        return c;
    }

    // 1) High-detail 14x9 chiseled volcanic rock boulder (angular fracture planes & sharp ridge ribs, zero clay-blob look).
    private static void SculptedBoulder(Builder b, int variant, float seed)
    {
        const int Segs = 14, Rings = 9;
        float sx = variant == 0 ? 1.16f : variant == 1 ? 0.92f : 1.28f;
        float sy = variant == 0 ? 0.86f : variant == 1 ? 1.18f : 0.74f;
        float sz = variant == 0 ? 0.96f : variant == 1 ? 1.06f : 0.90f;

        Vector3 Displace(Vector3 u, out float ridge01)
        {
            // Sharp angular rock ridge ribs + flat fractured cleavage planes + stepped strata ledges
            float f1 = Mathf.Sin(u.x * 2.9f + seed) * Mathf.Cos(u.y * 2.6f - seed * 0.7f) + 0.65f * Mathf.Sin(u.z * 3.3f + seed * 1.3f);
            float rawCrease = Mathf.Abs(Mathf.Sin(u.x * 4.6f - u.z * 3.9f + seed * 2.1f));
            float crease = Mathf.Pow(rawCrease, 0.68f);
            float strata = 0.08f * Mathf.Sign(Mathf.Sin(u.y * 8.2f + f1)) * Mathf.Pow(Mathf.Abs(Mathf.Sin(u.y * 8.2f + f1)), 0.65f);
            // Flatten two fracture cleavage faces slightly so boulders feel sheared from jagged cliff stone
            float cleave = u.y < -0.22f ? Mathf.Lerp(1f, 0.76f, (-u.y - 0.22f) / 0.78f) : 1f;
            float sideFlat = u.x > 0.35f ? Mathf.Lerp(1f, 0.84f, (u.x - 0.35f) / 0.65f) : 1f;
            float r = (0.88f + 0.16f * f1 - 0.18f * crease + strata) * cleave * sideFlat;
            ridge01 = Mathf.Clamp01(0.50f + 0.45f * f1 - 0.65f * crease + (u.y > 0.35f ? 0.18f : 0f));
            return new Vector3(u.x * r * sx, u.y * r * sy, u.z * r * sz);
        }

        Vector3 botDir = Vector3.down;
        int bot = b.Add(Displace(botDir, out float rBot), RockTint(botDir, 0f, rBot));

        var ringIds = new List<int[]>(Rings - 1);
        for (int j = 1; j < Rings; j++)
        {
            float v = j / (float)Rings;
            float phi = -Mathf.PI * 0.5f + v * Mathf.PI;
            float cp = Mathf.Cos(phi), sp = Mathf.Sin(phi);
            var ring = new int[Segs];
            for (int s = 0; s < Segs; s++)
            {
                float a = s * Mathf.PI * 2f / Segs + (j % 2) * (Mathf.PI / Segs) * 0.35f;
                Vector3 dir = new Vector3(Mathf.Cos(a) * cp, sp, Mathf.Sin(a) * cp);
                Vector3 pos = Displace(dir, out float ridge);
                ring[s] = b.Add(pos, RockTint(dir, v, ridge));
            }
            ringIds.Add(ring);
        }

        Vector3 topDir = Vector3.up;
        int top = b.Add(Displace(topDir, out float rTop), RockTint(topDir, 1f, rTop));

        b.CapRingBottom(ringIds[0], bot);
        for (int r = 0; r < ringIds.Count - 1; r++) b.ConnectRings(ringIds[r], ringIds[r + 1]);
        b.CapRing(ringIds[ringIds.Count - 1], top);
    }

    // 2) Sculpted 18x8 stratified red-rock mountain crag spire curving gently toward +Z (pulled toward the Black Hole).
    private static void TerracedCrag(Builder b, int variant, float seed)
    {
        const int Segs = 18;
        float height = variant == 0 ? 3.55f : 2.85f;
        float baseRx = variant == 0 ? 1.42f : 1.62f;
        float baseRz = variant == 0 ? 1.32f : 1.46f;
        float leanZ  = variant == 0 ? 0.56f : 0.42f;
        float leanX  = variant == 0 ? -0.14f : 0.22f;

        // 8 elevation tiers with carved geological erosion ledges (not a smooth cone, not a 6-sided pyramid)
        float[] ys = { -0.12f, 0.14f, 0.30f, 0.48f, 0.64f, 0.78f, 0.91f, 1.00f };
        float[] rs = {  1.06f, 0.96f, 0.78f, 0.72f, 0.52f, 0.45f, 0.26f, 0.11f };

        var rings = new List<int[]>(ys.Length);
        for (int j = 0; j < ys.Length; j++)
        {
            float t = Mathf.Clamp01(ys[j]);
            float y = ys[j] * height;
            float shiftZ = leanZ * t * t;
            float shiftX = leanX * t * t;
            bool ledgeStep = j == 2 || j == 4 || j == 6;

            var ring = new int[Segs];
            for (int s = 0; s < Segs; s++)
            {
                float a = s * Mathf.PI * 2f / Segs + t * 0.24f;
                // Sharp chiseled canyon ridge fins & stepped angular basalt buttresses matching Asset 24@2x peaks
                float fin = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 2.5f + seed)), 0.72f);
                float rib = Mathf.Sin(a * 5f - seed * 1.4f + t * 1.4f);
                float buttress = 0.84f + 0.34f * fin + 0.13f * rib;
                float rx = baseRx * rs[j] * buttress;
                float rz = baseRz * rs[j] * (buttress * 0.94f + 0.06f * Mathf.Cos(a * 4f + j));
                float dy = 0.065f * height * (fin - 0.45f) * (1f - t * 0.35f);

                Vector3 p = new Vector3(shiftX + Mathf.Cos(a) * rx, y + dy, shiftZ + Mathf.Sin(a) * rz);
                Vector3 dir = new Vector3(Mathf.Cos(a), ledgeStep ? 0.72f : 0.24f + 0.48f * t, Mathf.Sin(a)).normalized;
                float ridge01 = Mathf.Clamp01(fin * 0.78f + (ledgeStep ? 0.22f : 0f));
                ring[s] = b.Add(p, RockTint(dir, t, ridge01));
            }
            rings.Add(ring);
        }

        for (int r = 0; r < rings.Count - 1; r++) b.ConnectRings(rings[r], rings[r + 1]);
        int apex = b.Add(new Vector3(leanX + 0.05f, height * 1.07f, leanZ + 0.10f), TerraCrest);
        b.CapRing(rings[rings.Count - 1], apex);

        // Secondary buttress shoulder crag fused cleanly to the lower flank
        int sSegs = 12;
        float subH = height * 0.46f;
        Vector3 subOff = new Vector3(variant == 0 ? 0.88f : -0.94f, -0.08f, variant == 0 ? -0.34f : 0.28f);
        float[] sYs = { 0f, 0.38f, 0.72f, 0.94f };
        float[] sRs = { 0.76f, 0.62f, 0.38f, 0.14f };
        var sRings = new List<int[]>(sYs.Length);
        for (int j = 0; j < sYs.Length; j++)
        {
            float t = sYs[j];
            var ring = new int[sSegs];
            for (int s = 0; s < sSegs; s++)
            {
                float a = s * Mathf.PI * 2f / sSegs;
                float rib = 1f + 0.16f * Mathf.Sin(a * 3f + seed * 2.1f);
                Vector3 p = subOff + new Vector3(Mathf.Cos(a) * sRs[j] * rib, t * subH, Mathf.Sin(a) * sRs[j] * 0.9f * rib + 0.18f * t);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0.45f + 0.4f * t, Mathf.Sin(a)).normalized;
                ring[s] = b.Add(p, RockTint(dir, t * 0.85f, 0.55f));
            }
            sRings.Add(ring);
        }
        for (int r = 0; r < sRings.Count - 1; r++) b.ConnectRings(sRings[r], sRings[r + 1]);
        int sApex = b.Add(subOff + new Vector3(0f, subH * 1.03f, 0.20f), MaroonRock);
        b.CapRing(sRings[sRings.Count - 1], sApex);
    }

    // 3) Torn floating planetary earth slab: thick rugged volcanic crust top + uneven multi-lobed sheared rock underside (never a pointy cone).
    private static void TornEarthSlab(Builder b, float seed)
    {
        const int Segs = 16;
        float[] ys = { -0.46f, -0.32f, -0.14f, 0.06f, 0.22f, 0.27f };
        float[] rs = {  0.54f,  0.96f,  1.24f, 1.42f, 1.40f, 0.98f };

        var rings = new List<int[]>(ys.Length);
        for (int j = 0; j < ys.Length; j++)
        {
            var ring = new int[Segs];
            bool topSurface = j >= 4;
            for (int s = 0; s < Segs; s++)
            {
                float a = s * Mathf.PI * 2f / Segs;
                float jag = 1f + 0.18f * Mathf.Cos(a * 3f + seed) + 0.12f * Mathf.Sin(a * 5f - seed * 1.6f);
                float r = rs[j] * jag;
                float underLobes = j < 3 ? 0.14f * Mathf.Sin(a * 3f + j * 1.5f) - 0.08f * Mathf.Abs(Mathf.Cos(a * 4f + seed)) : 0.025f * Mathf.Cos(a * 3f);
                float y = ys[j] + underLobes;
                Vector3 p = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r * 0.86f);
                Color col = topSurface
                    ? Color.Lerp(BasaltMid, MaroonRock, 0.55f + 0.35f * Mathf.Cos(a - 0.8f))
                    : j == 3 ? BasaltMid : Color.Lerp(AbyssRock, BasaltDark, j / 3f);
                ring[s] = b.Add(p, col);
            }
            rings.Add(ring);
        }

        int botTip = b.Add(new Vector3(0.06f, -0.58f, -0.04f), AbyssRock);
        b.CapRingBottom(rings[0], botTip);
        for (int r = 0; r < rings.Count - 1; r++) b.ConnectRings(rings[r], rings[r + 1]);
        int topCenter = b.Add(new Vector3(0f, 0.29f, 0f), MaroonRock);
        b.CapRing(rings[rings.Count - 1], topCenter);
    }

    // 4) Gravity-bent mountain tree leaning hard toward the Black Hole (+Z) with uprooted gnarled roots & windswept dusty-rust foliage.
    private static void GravityTree(Builder b, int variant, float seed)
    {
        float h = variant == 0 ? 3.55f : 2.55f;
        float lean = variant == 0 ? 0.95f : 0.72f;

        // Curved tapering gnarled trunk straining forward (+Z)
        Vector3[] trunk =
        {
            new Vector3(0f, -0.08f, 0f),
            new Vector3(0.06f, h * 0.24f, lean * 0.14f),
            new Vector3(-0.08f, h * 0.52f, lean * 0.42f),
            new Vector3(0.05f, h * 0.78f, lean * 0.76f),
            new Vector3(0.02f, h, lean * 1.12f)
        };
        b.Tube(9, h * 0.082f, h * 0.024f, BarkDark, BarkMid, trunk);

        // 4 exposed uprooted roots tearing loose on the -Z side (pulled out of the soil by the Black Hole!)
        for (int r = 0; r < 4; r++)
        {
            float a = -Mathf.PI * 0.5f + (r - 1.5f) * 0.78f + (variant == 1 ? 0.25f : 0f);
            float spread = h * (0.24f + 0.07f * (r % 2));
            bool lifted = r == 1 || r == 2;
            Vector3[] rootPath =
            {
                new Vector3(0f, h * 0.10f, 0.04f),
                new Vector3(Mathf.Cos(a) * spread * 0.55f, lifted ? 0.14f : 0.04f, Mathf.Sin(a) * spread * 0.55f),
                new Vector3(Mathf.Cos(a) * spread, lifted ? 0.22f : -0.10f, Mathf.Sin(a) * spread)
            };
            b.Tube(6, h * 0.045f, h * 0.012f, BarkDark, BasaltMid, rootPath);
        }

        // 5 windswept limbs streaming forward toward +Z, carrying sculpted torn dusty-rust foliage canopies
        int branchCount = variant == 0 ? 5 : 4;
        for (int i = 0; i < branchCount; i++)
        {
            float frac = 0.42f + 0.52f * (i / (float)(branchCount - 1));
            Vector3 start = SamplePath(trunk, frac);
            float side = (i % 2 == 0 ? 1f : -1f) * (0.55f + 0.45f * H(seed + i * 2.1f));
            float blen = h * (0.36f - 0.10f * frac);
            Vector3 mid = start + new Vector3(side * blen * 0.65f, blen * 0.26f, blen * 0.48f);
            Vector3 tip = start + new Vector3(side * blen * 0.92f, blen * 0.42f, blen * 1.15f);
            b.Tube(6, h * 0.032f, h * 0.010f, BarkDark, BarkMid, new[] { start, mid, tip });

            // Wind-stretched teardrop foliage tuft pulled horizontally toward +Z
            FoliageTuft(b, tip + new Vector3(0f, 0.06f, 0.18f), blen * 0.52f, blen * 0.30f, blen * 0.72f, seed + i * 3.1f);
        }
        // Crown windswept foliage tuft at tree apex
        FoliageTuft(b, trunk[trunk.Length - 1] + new Vector3(0f, 0.08f, 0.26f), h * 0.20f, h * 0.13f, h * 0.30f, seed + 9.7f);
    }

    private static void FoliageTuft(Builder b, Vector3 center, float rx, float ry, float rz, float seed)
    {
        const int Segs = 10, Rings = 5;
        int bot = b.Add(center + new Vector3(0f, -ry, -rz * 0.15f), FoliageDark);
        var rings = new List<int[]>(Rings - 1);
        for (int j = 1; j < Rings; j++)
        {
            float v = j / (float)Rings;
            float phi = -Mathf.PI * 0.5f + v * Mathf.PI;
            float cp = Mathf.Cos(phi), sp = Mathf.Sin(phi);
            var ring = new int[Segs];
            for (int s = 0; s < Segs; s++)
            {
                float a = s * Mathf.PI * 2f / Segs;
                float tuft = 0.86f + 0.18f * Mathf.Cos(a * 3f + seed + j);
                // Stretch along +Z so foliage visibly streams toward the Black Hole
                float zStretch = Mathf.Sin(a) > 0f ? 1.32f : 0.78f;
                Vector3 p = center + new Vector3(Mathf.Cos(a) * cp * rx * tuft, sp * ry * tuft, Mathf.Sin(a) * cp * rz * zStretch * tuft);
                Color col = Color.Lerp(FoliageDark, Color.Lerp(FoliageMid, FoliageTip, Mathf.Clamp01(Mathf.Sin(a) * 0.5f + 0.5f)), v);
                ring[s] = b.Add(p, col);
            }
            rings.Add(ring);
        }
        int top = b.Add(center + new Vector3(0f, ry * 0.92f, rz * 0.28f), FoliageTip);
        b.CapRingBottom(rings[0], bot);
        for (int r = 0; r < rings.Count - 1; r++) b.ConnectRings(rings[r], rings[r + 1]);
        b.CapRing(rings[rings.Count - 1], top);
    }

    // 5) Weathered carved dark-stone mountain observatory arch (intact or cracked/open at crown for upward collapse).
    private static void ObservatoryArch(Builder b, bool broken)
    {
        for (int s = -1; s <= 1; s += 2)
        {
            float px = s * 1.12f;
            // Stepped dark-stone plinth & weathered pier shaft
            b.Block(new Vector3(px, 0f, 0f), new Vector3(0.84f, 0.28f, 0.84f), StoneDark, StoneMid);
            b.Block(new Vector3(px, 0.28f, 0f), new Vector3(0.66f, 0.16f, 0.66f), StoneDark, StoneMid);
            b.Block(new Vector3(px, 0.44f, 0f), new Vector3(0.56f, 1.56f, 0.56f), StoneDark, StoneLight);
            // Subtle aged bronze band & stepped carved capital
            b.Block(new Vector3(px, 1.82f, 0f), new Vector3(0.62f, 0.08f, 0.62f), BronzeDark, BronzeWarm, 0.08f);
            b.Block(new Vector3(px, 1.90f, 0f), new Vector3(0.76f, 0.22f, 0.74f), StoneMid, StoneLight);
        }

        // Smooth 12-voussoir stone arch (when broken, upper 4 crown stones are omitted so OrbitalScenery floats them upward!)
        const int Segs = 12;
        float radius = 1.12f, thick = 0.25f, depth = 0.28f, cy = 2.10f;
        for (int i = 0; i < Segs; i++)
        {
            if (broken && i >= 4 && i <= 7) continue;
            float a0 = Mathf.PI * i / Segs, a1 = Mathf.PI * (i + 1) / Segs;
            Vector3 P(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r, z);
            Color cIn = StoneDark * 1.12f;
            Color cOut = Color.Lerp(StoneMid, StoneLight, Mathf.Sin((a0 + a1) * 0.5f));
            // Front (-Z), Back (+Z), Inner soffit & Outer extrados
            b.Face(P(a0, radius - thick, -depth), P(a0, radius + thick, -depth), P(a1, radius + thick, -depth), P(a1, radius - thick, -depth), cOut);
            b.Face(P(a1, radius - thick,  depth), P(a1, radius + thick,  depth), P(a0, radius + thick,  depth), P(a0, radius - thick,  depth), cOut);
            b.Face(P(a0, radius - thick,  depth), P(a0, radius - thick, -depth), P(a1, radius - thick, -depth), P(a1, radius - thick,  depth), cIn);
            b.Face(P(a0, radius + thick, -depth), P(a0, radius + thick,  depth), P(a1, radius + thick,  depth), P(a1, radius + thick, -depth), cOut);
            // Cap exposed fracture edges when broken
            if (broken && i == 3)
                b.Face(P(a1, radius - thick, -depth), P(a1, radius + thick, -depth), P(a1, radius + thick, depth), P(a1, radius - thick, depth), StoneDark);
            if (broken && i == 8)
                b.Face(P(a0, radius - thick, depth), P(a0, radius + thick, depth), P(a0, radius + thick, -depth), P(a0, radius - thick, -depth), StoneDark);
        }

        if (!broken)
        {
            // Carved stone keystone + muted antique bronze celestial emblem at crown (no neon)
            b.Block(new Vector3(0f, cy + radius - 0.14f, 0f), new Vector3(0.38f, 0.54f, 0.64f), StoneMid, StoneLight);
            b.Block(new Vector3(0f, cy + radius + 0.04f, -depth - 0.05f), new Vector3(0.18f, 0.24f, 0.08f), BronzeDark, BronzeWarm, 0.12f);
        }
    }

    // 6) 16-sided fluted planetary observatory stone column (full height or sheared mid-shaft stump).
    private static void FlutedColumn(Builder b, bool broken)
    {
        float h = broken ? 1.52f : 3.20f;
        // Square stepped plinth
        b.Block(Vector3.zero, new Vector3(0.96f, 0.22f, 0.96f), StoneDark, StoneMid);
        b.Block(new Vector3(0f, 0.22f, 0f), new Vector3(0.80f, 0.14f, 0.80f), StoneDark, StoneMid);

        // Torus base collar
        b.LatheColored(16, StoneDark, StoneMid, 0f, new[]
        {
            new Vector2(0.36f, 0.36f),
            new Vector2(0.39f, 0.44f),
            new Vector2(0.31f, 0.52f)
        });

        // 16-sided subtly fluted classical shaft
        const int Segs = 16;
        int tiers = broken ? 4 : 7;
        var rings = new List<int[]>(tiers);
        for (int j = 0; j < tiers; j++)
        {
            float t = j / (float)(tiers - 1);
            float y = Mathf.Lerp(0.50f, h - (broken ? 0f : 0.36f), t);
            float baseR = Mathf.Lerp(0.30f, 0.25f, t);
            var ring = new int[Segs];
            for (int s = 0; s < Segs; s++)
            {
                float a = s * Mathf.PI * 2f / Segs;
                float flute = 1f + (s % 2 == 0 ? 0.055f : -0.045f);
                float jag = broken && j == tiers - 1 ? 0.16f * Mathf.Sin(a * 2f + 0.7f) + 0.08f * Mathf.Cos(a * 3f) : 0f;
                Color col = Color.Lerp(StoneDark, StoneLight, 0.35f + 0.55f * t + (s % 2 == 0 ? 0.06f : -0.05f));
                ring[s] = b.Add(new Vector3(Mathf.Cos(a) * baseR * flute, y + jag, Mathf.Sin(a) * baseR * flute), col);
            }
            rings.Add(ring);
        }
        for (int r = 0; r < rings.Count - 1; r++) b.ConnectRings(rings[r], rings[r + 1]);

        if (broken)
        {
            int cap = b.Add(new Vector3(0f, h + 0.04f, 0f), StoneDark);
            b.CapRing(rings[rings.Count - 1], cap);
        }
        else
        {
            // Antique bronze neck band + flared carved stone capital & abacus
            b.LatheColored(16, BronzeDark, BronzeWarm, 0.10f, new[]
            {
                new Vector2(0.265f, h - 0.42f),
                new Vector2(0.280f, h - 0.36f),
                new Vector2(0.265f, h - 0.30f)
            });
            b.LatheColored(16, StoneMid, StoneLight, 0f, new[]
            {
                new Vector2(0.25f, h - 0.32f),
                new Vector2(0.38f, h - 0.14f),
                new Vector2(0.42f, h - 0.12f)
            });
            b.Block(new Vector3(0f, h - 0.12f, 0f), new Vector3(0.88f, 0.16f, 0.88f), StoneMid, StoneLight);
        }
    }

    // 7) Carved dark-stone & antique-bronze Celestial Clock Monument (echoes the floating clocks in the Black Hole sky).
    private static void TimekeeperSundial(Builder b)
    {
        // Stepped carved octagonal stone plinth & tapered monument base (y = 0 .. 1.32)
        b.LatheColored(8, StoneDark, StoneMid, 0f, new[]
        {
            new Vector2(0.92f, 0.00f),
            new Vector2(0.88f, 0.20f),
            new Vector2(0.70f, 0.26f),
            new Vector2(0.64f, 0.46f),
            new Vector2(0.46f, 0.56f),
            new Vector2(0.42f, 1.14f),
            new Vector2(0.56f, 1.24f),
            new Vector2(0.58f, 1.32f),
            new Vector2(0.00f, 1.34f)
        });
        // Four carved dark-stone corner buttress ribs anchoring the pedestal
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
            Vector3 ribPos = new Vector3(Mathf.Cos(a) * 0.50f, 0.22f, Mathf.Sin(a) * 0.50f);
            b.Block(ribPos, new Vector3(0.22f, 0.96f, 0.22f), StoneDark, StoneMid);
        }
        // Antique bronze collar band beneath the clock housing
        b.LatheColored(12, BronzeDark, BronzeWarm, 0.14f, new[]
        {
            new Vector2(0.46f, 1.12f),
            new Vector2(0.49f, 1.16f),
            new Vector2(0.46f, 1.20f)
        });

        // Upright circular carved stone clock housing facing the road (-Z) so the clock face reads unmistakably
        Vector3 center = new Vector3(0f, 2.04f, 0f);
        const int Segs = 16;
        float rOuter = 0.78f, rInner = 0.58f, halfD = 0.17f;

        // Carved stone outer ring (front & back faces + outer rim + inner recess)
        for (int s = 0; s < Segs; s++)
        {
            float a0 = s * Mathf.PI * 2f / Segs;
            float a1 = (s + 1) * Mathf.PI * 2f / Segs;
            Vector3 P(float a, float r, float z) => center + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
            Color rimCol = Color.Lerp(StoneMid, StoneLight, 0.5f + 0.5f * Mathf.Sin((a0 + a1) * 0.5f));
            // Front (-Z) & Back (+Z) stone bezel faces
            b.Face(P(a0, rInner, -halfD), P(a0, rOuter, -halfD), P(a1, rOuter, -halfD), P(a1, rInner, -halfD), rimCol);
            b.Face(P(a1, rInner,  halfD), P(a1, rOuter,  halfD), P(a0, rOuter,  halfD), P(a0, rInner,  halfD), StoneMid);
            // Outer stone drum & inner bevel
            b.Face(P(a0, rOuter, -halfD), P(a0, rOuter,  halfD), P(a1, rOuter,  halfD), P(a1, rOuter, -halfD), rimCol);
            b.Face(P(a1, rInner, -halfD), P(a1, rInner,  halfD), P(a0, rInner,  halfD), P(a0, rInner, -halfD), StoneDark);
        }

        // Recessed dark slate dial backing plate (front & back)
        for (int s = 0; s < Segs; s++)
        {
            float a0 = s * Mathf.PI * 2f / Segs;
            float a1 = (s + 1) * Mathf.PI * 2f / Segs;
            b.Face(center + new Vector3(Mathf.Cos(a0) * rInner, Mathf.Sin(a0) * rInner, -halfD + 0.05f),
                   center + new Vector3(Mathf.Cos(a1) * rInner, Mathf.Sin(a1) * rInner, -halfD + 0.05f),
                   center + new Vector3(0f, 0f, -halfD + 0.05f),
                   center + new Vector3(0f, 0f, -halfD + 0.05f), BasaltDark);
            b.Face(center + new Vector3(Mathf.Cos(a1) * rInner, Mathf.Sin(a1) * rInner, halfD - 0.05f),
                   center + new Vector3(Mathf.Cos(a0) * rInner, Mathf.Sin(a0) * rInner, halfD - 0.05f),
                   center + new Vector3(0f, 0f, halfD - 0.05f),
                   center + new Vector3(0f, 0f, halfD - 0.05f), StoneDark);
        }

        // Inner antique-bronze bezel ring + 12 raised bronze hour markers + sculpted hour & minute hands on BOTH faces
        for (int side = -1; side <= 1; side += 2)
        {
            float zFace = side * (halfD - 0.03f);
            float zHands = side * (halfD + 0.01f);
            for (int h = 0; h < 12; h++)
            {
                float a = h * Mathf.PI * 2f / 12f;
                bool cardinal = (h % 3 == 0);
                float len = cardinal ? 0.13f : 0.08f;
                float r0 = rInner - 0.03f - len, r1 = rInner - 0.03f;
                Vector3 p0 = center + new Vector3(Mathf.Cos(a) * r0, Mathf.Sin(a) * r0, zFace);
                Vector3 p1 = center + new Vector3(Mathf.Cos(a) * r1, Mathf.Sin(a) * r1, zFace);
                b.Tube(4, cardinal ? 0.026f : 0.016f, cardinal ? 0.026f : 0.016f, BronzeDark, BronzeWarm, new[] { p0, p1 }, 0.16f);
            }
            // Sculpted antique-bronze clock hands (classic 10:10 silhouette) + central bronze hub
            b.Tube(5, 0.032f, 0.014f, BronzeWarm, BronzeWarm, new[]
            {
                center + new Vector3(0f, 0f, zHands),
                center + new Vector3(-0.28f, 0.18f, zHands)
            }, 0.22f);
            b.Tube(5, 0.026f, 0.010f, BronzeWarm, BronzeWarm, new[]
            {
                center + new Vector3(0f, 0f, zHands),
                center + new Vector3(0.36f, 0.28f, zHands)
            }, 0.22f);
            b.Block(center + new Vector3(0f, -0.055f, zHands), new Vector3(0.11f, 0.11f, 0.07f), BronzeDark, BronzeWarm, 0.18f);
        }

        // Carved dark-stone crest crown & antique-bronze finial atop the clock ring
        b.Block(new Vector3(0f, 2.78f, 0f), new Vector3(0.46f, 0.16f, 0.36f), StoneMid, StoneLight);
        b.LatheColored(8, BronzeDark, BronzeWarm, 0.18f, new[]
        {
            new Vector2(0.11f, 2.94f),
            new Vector2(0.06f, 3.06f),
            new Vector2(0.09f, 3.14f),
            new Vector2(0.00f, 3.28f)
        });
    }

    // 8) Sculpted 18-sided fractured earth crater rim left behind where bedrock chunks were ripped skyward.
    private static void TornCrater(Builder b, float seed)
    {
        const int Segs = 18;
        float[] rs = { 1.48f, 1.24f, 0.96f, 0.62f };
        float[] ys = { -0.10f, 0.20f, 0.28f, -0.04f };
        var rings = new List<int[]>(rs.Length);
        for (int j = 0; j < rs.Length; j++)
        {
            var ring = new int[Segs];
            for (int s = 0; s < Segs; s++)
            {
                float a = s * Mathf.PI * 2f / Segs;
                float jag = 1f + 0.14f * Mathf.Cos(a * 4f + seed) + 0.08f * Mathf.Sin(a * 7f - seed);
                float r = rs[j] * jag;
                float y = ys[j] + (j is 1 or 2 ? 0.09f * Mathf.Sin(a * 5f + seed * 1.3f) : 0f);
                Color col = j == 3 ? AbyssRock : j == 2 ? BasaltMid : j == 1 ? MaroonRock : AbyssRock;
                ring[s] = b.Add(new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r * 0.92f), col);
            }
            rings.Add(ring);
        }
        for (int r = 0; r < rings.Count - 1; r++) b.ConnectRings(rings[r], rings[r + 1]);
        int pit = b.Add(new Vector3(0f, -0.14f, 0f), AbyssRock);
        b.CapRing(rings[rings.Count - 1], pit);
    }

    private static Vector3 SamplePath(Vector3[] pts, float t)
    {
        float f = Mathf.Clamp01(t) * (pts.Length - 1);
        int i = Mathf.Min(pts.Length - 2, Mathf.FloorToInt(f));
        return Vector3.Lerp(pts[i], pts[i + 1], f - i);
    }

    // ---------- builder ----------

    private sealed class Builder
    {
        private readonly List<Vector3> v = new List<Vector3>();
        private readonly List<Color?> fixedColor = new List<Color?>();
        private readonly List<float> glows = new List<float>();
        private readonly List<int> t = new List<int>();
        private readonly Color low, high;

        public Builder(Color low, Color high) { this.low = low; this.high = high; }

        public int Add(Vector3 p, Color? c = null, float glow = 0f)
        {
            v.Add(p);
            fixedColor.Add(c);
            glows.Add(glow);
            return v.Count - 1;
        }

        public void Face(Vector3 a, Vector3 b2, Vector3 c, Vector3 d, Color? col = null, float glow = 0f)
        {
            int i0 = Add(a, col, glow), i1 = Add(b2, col, glow), i2 = Add(c, col, glow), i3 = Add(d, col, glow);
            t.Add(i0); t.Add(i1); t.Add(i2);
            t.Add(i0); t.Add(i2); t.Add(i3);
        }

        public void ConnectRings(int[] a, int[] c)
        {
            int n = a.Length;
            for (int s = 0; s < n; s++)
            {
                int s1 = (s + 1) % n;
                t.Add(a[s]); t.Add(c[s]); t.Add(c[s1]);
                t.Add(a[s]); t.Add(c[s1]); t.Add(a[s1]);
            }
        }

        public void CapRing(int[] ring, int apex)
        {
            int n = ring.Length;
            for (int s = 0; s < n; s++)
            {
                t.Add(ring[s]); t.Add(apex); t.Add(ring[(s + 1) % n]);
            }
        }

        public void CapRingBottom(int[] ring, int bottom)
        {
            int n = ring.Length;
            for (int s = 0; s < n; s++)
            {
                t.Add(bottom); t.Add(ring[s]); t.Add(ring[(s + 1) % n]);
            }
        }

        public void LatheColored(int sides, Color cLow, Color cHigh, float glow, Vector2[] prof)
        {
            var rings = new List<int[]>(prof.Length);
            for (int j = 0; j < prof.Length; j++)
            {
                Color col = Color.Lerp(cLow, cHigh, j / (float)Mathf.Max(1, prof.Length - 1));
                var ring = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    ring[s] = Add(new Vector3(Mathf.Cos(a) * prof[j].x, prof[j].y, Mathf.Sin(a) * prof[j].x), col, glow);
                }
                rings.Add(ring);
            }
            for (int r = 0; r < rings.Count - 1; r++) ConnectRings(rings[r], rings[r + 1]);
        }

        public void Tube(int sides, float r0, float r1, Color c0, Color c1, Vector3[] path, float glow = 0f)
        {
            var rings = new List<int[]>(path.Length);
            for (int i = 0; i < path.Length; i++)
            {
                float k = i / (float)Mathf.Max(1, path.Length - 1);
                float r = Mathf.Lerp(r0, r1, k);
                Color col = Color.Lerp(c0, c1, k);
                Vector3 d = path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)];
                if (d.sqrMagnitude < 1e-6f) d = Vector3.up;
                Quaternion q = Quaternion.LookRotation(d, Mathf.Abs(d.normalized.y) > 0.92f ? Vector3.forward : Vector3.up);
                var ring = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    Vector3 offset = q * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
                    ring[s] = Add(path[i] + offset, col, glow);
                }
                rings.Add(ring);
            }
            for (int r = 0; r < rings.Count - 1; r++) ConnectRings(rings[r + 1], rings[r]);
        }

        public void Block(Vector3 bottomCenter, Vector3 size, Color? cBot = null, Color? cTop = null, float glow = 0f)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => bottomCenter + new Vector3(x * h.x, h.y + y * h.y, z * h.z);
            Color sideCol = cBot ?? low;
            Color topCol = cTop ?? high;
            Face(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), sideCol, glow);
            Face(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), sideCol, glow);
            Face(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), sideCol, glow);
            Face(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), sideCol, glow);
            Face(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), topCol, glow);
        }

        public Mesh Build(string name, bool centerY)
        {
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var p in v) { minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
            var colors = new Color[v.Count];
            for (int i = 0; i < v.Count; i++)
            {
                float k = Mathf.Clamp01((v[i].y - minY) / Mathf.Max(0.01f, maxY - minY));
                Color c = fixedColor[i] ?? Color.Lerp(low, high, Mathf.SmoothStep(0f, 1f, k));
                c.a = glows[i];
                colors[i] = c;
            }
            var verts = v.ToArray();
            if (centerY)
            {
                float midY = 0.5f * (minY + maxY);
                for (int i = 0; i < verts.Length; i++) verts[i].y -= midY;
            }
            else if (minY > 0f)
            {
                for (int i = 0; i < verts.Length; i++) verts[i].y -= minY;
            }
            var mesh = new Mesh { name = "BlackHole " + name, vertices = verts, colors = colors, triangles = t.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
