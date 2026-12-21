using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Theme (8) Sugarheart Grove V3 — Studio-Craft Stylized Fairytale Patisserie &amp; Candy Wonderland 3D Kit:
/// Built directly from the V3 diverse concept sheet with ZERO billiard-ball sphere trees &amp; ZERO stark white ground plates!
///   - tree0..1       : Enchanted Scalloped Sakura-Fluff Candy Trees (warm caramel-rose flared-root trunks + fluted meringue-cloud boughs!)
///   - coneTree0..1   : Swirled Strawberry-Vanilla &amp; Mint-Vanilla Soft-Serve Ice-Cream Cone Spire Trees with sprinkles &amp; ruby cherry!
///   - donut0         : Giant Frosted Sprinkled Donut Monument perched on a golden waffle pedestal!
///   - bonbon0        : Giant Glossy Wrapped Pastel Raspberry &amp; Lavender Twisted Bonbons + meringue swirls!
///   - gazebo0        : Whipped-Cream &amp; Waffle-Cone Octagonal Patisserie Gazebo Turret with glowing arched windows &amp; star roof!
///   - macaron0       : Staggered/Tilted Pastel French Macaron Stack (sakura/lavender/mint) + fluted glazed raspberry tart!
///   - fountainBase0  : Tiered Rose-Gold &amp; Cream Peppermint Candy-Cane Fountain (crowned by GPU-spinning Crystal Heart!)
///   - cottage0       : Enchanted Frosted Sugarheart Patisserie Cottage with scalloped icing eaves &amp; glowing heart doorway!
///   - cake0          : Layered Strawberry Shortcake Patisserie Stand with piped cream rosettes &amp; ruby berries!
///   - lollipop0      : Silky Glossy Strawberry-Cream Spiral Lollipop + lavender swirl duo!
///   - arch0          : Twisted Strawberry-and-Cream Candy-Cane Archway crowned with a glowing frosted Sugarheart!
///   - cloudMound0    : Ground-blended velvety pastel pink cotton-candy cloud hill for outer vista!
///   - fringe0..4     : 5 distinct shoulder accents (glazed berry tartlet, sakura blossom cushion, wrapped bonbon, meringue trio, cherry cupcake)!
/// </summary>
internal static class CandyKit
{
    // Harmonized Sugarheart Grove Palette (soft blush ground-blended shades + vibrant patisserie accents)
    private static readonly Color GroundBlush  = Hex(0xffc3df);
    private static readonly Color GroundHi     = Hex(0xffdced);

    private static readonly Color SakuraDeep   = Hex(0xf27cb2);
    private static readonly Color SakuraMid    = Hex(0xffaad4);
    private static readonly Color SakuraLight  = Hex(0xffd8ec);
    private static readonly Color BlossomWhite = Hex(0xfff8fc);

    private static readonly Color BerryDeep    = Hex(0x961a52);
    private static readonly Color BerryRich    = Hex(0xdc2a74);
    private static readonly Color BerryBright  = Hex(0xff5e9a);
    private static readonly Color CherryRed    = Hex(0xdc1646);
    private static readonly Color CherryHi     = Hex(0xff547c);

    private static readonly Color BarkLo       = Hex(0xc27a88);
    private static readonly Color BarkHi       = Hex(0xf2bcc8);
    private static readonly Color WaferLo      = Hex(0xc88454);
    private static readonly Color WaferMid     = Hex(0xeab67c);
    private static readonly Color WaferHi      = Hex(0xfde2b4);

    private static readonly Color CreamLo      = Hex(0xf0d6c2);
    private static readonly Color CreamMid     = Hex(0xfff2e0);
    private static readonly Color CreamHi      = Hex(0xfffcf6);

    private static readonly Color LavLo        = Hex(0xb484dc);
    private static readonly Color LavHi        = Hex(0xead2ff);
    private static readonly Color MintLo       = Hex(0x7cd0ba);
    private static readonly Color MintHi       = Hex(0xccfaec);
    private static readonly Color LemonHi      = Hex(0xfff2a6);
    private static readonly Color RoseGoldLo   = Hex(0xba745c);
    private static readonly Color RoseGoldHi   = Hex(0xf8d0a4);
    private static readonly Color WindowWarm   = Hex(0xffd478);
    private static readonly Color WindowHi     = Hex(0xfff8cc);
    private static readonly Color CrystalLo    = Hex(0xee6ca8);
    private static readonly Color CrystalHi    = Hex(0xffecf6);

    private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

    private static Color Hex(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
    private static float H(float n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.547f, 1f);

    public static Mesh Get(string name)
    {
        if (cache.TryGetValue(name, out Mesh mesh) && mesh != null) return mesh;
        int variant = char.IsDigit(name[name.Length - 1]) ? name[name.Length - 1] - '0' : 0;
        string shape = char.IsDigit(name[name.Length - 1]) ? name.Substring(0, name.Length - 1) : name;
        float seed = variant * 5.17f + shape.Length * 2.31f;

        Builder b;
        switch (shape)
        {
            case "tree":
                b = new Builder(BarkLo, BlossomWhite);
                ScallopedSakuraTree(b, variant, seed);
                break;
            case "coneTree":
                b = new Builder(WaferLo, CreamHi);
                IceCreamConeSpire(b, variant, seed);
                break;
            case "donut":
                b = new Builder(WaferMid, SakuraLight);
                FrostedDonutMonument(b, seed);
                break;
            case "bonbon":
                b = new Builder(BerryBright, LavHi);
                WrappedBonbonCluster(b, seed);
                break;
            case "gazebo":
                b = new Builder(WaferMid, CreamHi);
                PatisserieGazebo(b);
                break;
            case "macaron":
                b = new Builder(CreamLo, SakuraLight);
                MacaronAndBerryTart(b);
                break;
            case "fountainBase":
                b = new Builder(RoseGoldLo, BlossomWhite);
                PeppermintFountainBase(b);
                break;
            case "cottage":
                b = new Builder(WaferLo, CreamHi);
                SugarheartCottage(b);
                break;
            case "cake":
                b = new Builder(WaferMid, CreamHi);
                StrawberryCakeStand(b);
                break;
            case "lollipop":
                b = new Builder(BerryRich, CreamHi);
                SpiralLollipopDuo(b, seed);
                break;
            case "arch":
                b = new Builder(BerryRich, CreamHi);
                SugarheartArch(b);
                break;
            case "cloudMound":
                b = new Builder(GroundBlush, BlossomWhite);
                CottonCandyMound(b, seed);
                break;
            case "fringe":
                b = new Builder(SakuraDeep, CreamHi);
                CandyFringe(b, variant, seed);
                break;
            default:
                return null;
        }
        cache[name] = mesh = b.Build(name);
        return mesh;
    }

    // =========================================================================
    // 1) ENCHANTED SCALLOPED SAKURA-FLUFF CANDY TREE (Concept #1 — ZERO Spheres!)
    // =========================================================================
    private static void ScallopedSakuraTree(Builder b, int variant, float seed)
    {
        float h = variant == 0 ? 3.55f : 2.95f;
        float lean = variant == 0 ? 0.34f : -0.38f;
        Color cLo = variant == 0 ? SakuraDeep : Hex(0xd888d4);
        Color cMid = variant == 0 ? SakuraMid : Hex(0xf8b6ec);
        Color cHi = BlossomWhite;

        // 5 Organic flared caramel-rose root tendrils hugging the pink meadow (NO flat white plate!)
        for (int r = 0; r < 5; r++)
        {
            float a = r * Mathf.PI * 2f / 5f + seed * 0.4f;
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            b.Tube(7, 0.22f, 0.055f, BarkLo, BarkHi, new[]
            {
                new Vector3(0f, 0.72f, 0f) + dir * 0.14f,
                new Vector3(0f, 0.28f, 0f) + dir * 0.44f,
                new Vector3(0f, 0.04f, 0f) + dir * 0.84f,
                new Vector3(0f, -0.05f, 0f) + dir * 1.06f,
            });
        }

        // Graceful gently curving caramel-rose trunk
        Vector3 p0 = new Vector3(0f, -0.04f, 0f);
        Vector3 p1 = new Vector3(-lean * 0.28f, h * 0.32f, 0.06f);
        Vector3 p2 = new Vector3( lean * 0.38f, h * 0.64f, -0.04f);
        Vector3 p3 = new Vector3( lean * 0.52f, h * 0.84f, 0.02f);
        var spine = new Vector3[10];
        for (int i = 0; i < spine.Length; i++)
            spine[i] = Cubic(p0, p1, p2, p3, i / (float)(spine.Length - 1));
        b.Tube(10, 0.34f, 0.15f, BarkLo, BarkHi, spine);

        // 4 Sculpted sweeping wooden limbs supporting 5 fluffy, plump scalloped meringue-blossom cloud boughs!
        Vector3 fork = spine[6];
        var boughs = new (Vector3 off, Vector3 rad, int lobes, float glow)[]
        {
            (new Vector3( 0.00f,  0.90f,  0.00f), new Vector3(1.24f, 0.88f, 1.14f), 11, 0.36f), // Plump fluffy crown centerpiece
            (new Vector3(-1.08f,  0.28f, -0.18f), new Vector3(0.96f, 0.74f, 0.90f), 10, 0.32f), // Left wide cloud bough
            (new Vector3( 1.06f,  0.34f,  0.14f), new Vector3(0.94f, 0.72f, 0.88f), 10, 0.34f), // Right wide cloud bough
            (new Vector3(-0.36f,  0.50f, -0.68f), new Vector3(0.88f, 0.66f, 0.82f),  9, 0.34f), // Front-left tiered cloud
            (new Vector3( 0.44f,  0.42f,  0.56f), new Vector3(0.86f, 0.66f, 0.82f),  9, 0.30f), // Back-right tiered cloud
        };
        float cs = variant == 0 ? 1.0f : 0.88f;
        for (int i = 0; i < boughs.Length; i++)
        {
            var bg = boughs[i];
            Vector3 tip = p3 + bg.off * cs;
            if (i > 0)
            {
                Vector3 mid = Vector3.Lerp(fork, tip - Vector3.up * 0.20f, 0.55f) + Vector3.down * 0.10f;
                b.Tube(7, 0.15f, 0.065f, BarkLo, BarkHi, new[] { fork, mid, tip - Vector3.up * 0.18f });
            }
            // Genuine scalloped/ruffled meringue-cloud tier (NEVER a plain sphere!)
            ScallopedBlossomBough(b, tip, bg.rad * cs, bg.lobes, cLo, cMid, cHi, bg.glow, seed + i * 1.3f);
        }

        // Cute 5-petal cream-gold glowing sakura flowers perched atop the sunlit front scallops!
        for (int i = 0; i < 6; i++)
        {
            float a = i * 1.12f + seed;
            Vector3 fp = p3 + new Vector3(Mathf.Sin(a) * 1.05f, 0.48f + 0.55f * H(a * 2.3f), -0.65f - 0.14f * Mathf.Cos(a)) * cs;
            MiniBlossom(b, fp, 0.16f);
        }
    }

    // =========================================================================
    // 2) SWIRLED STRAWBERRY-VANILLA ICE-CREAM CONE SPIRE TREE (Concept #2!)
    // =========================================================================
    private static void IceCreamConeSpire(Builder b, int variant, float seed)
    {
        bool mint = variant == 1;
        Color swirlAltLo = mint ? MintLo : SakuraDeep;
        Color swirlAltHi = mint ? MintHi : SakuraLight;

        // Tapered golden honey-wafer cone base + crisp flared waffle rim collar (y = 0 .. 1.65)
        b.LatheColored(16, WaferLo, WaferHi, 0.08f, new[]
        {
            new Vector2(0.46f, -0.04f),
            new Vector2(0.50f,  0.12f),
            new Vector2(0.68f,  1.18f),
            new Vector2(0.76f,  1.24f),
            new Vector2(0.84f,  1.54f),
            new Vector2(0.92f,  1.62f),
            new Vector2(0.86f,  1.68f),
            new Vector2(0.68f,  1.64f),
        }, Vector3.zero);
        // Decorative waffle rib rings around the cone collar
        b.LatheColored(16, WaferMid, WaferHi, 0.10f, new[]
        {
            new Vector2(0.88f, 1.54f), new Vector2(0.95f, 1.59f), new Vector2(0.88f, 1.64f)
        }, Vector3.zero);

        // Tall 3D Helical Double-Ribbon Soft-Serve Swirl (2.8 turns spiraling smoothly from y=1.58 to y=4.08!)
        const int steps = 46;
        var pathA = new Vector3[steps];
        var pathB = new Vector3[steps];
        for (int i = 0; i < steps; i++)
        {
            float t = i / (float)(steps - 1);
            float ang = t * Mathf.PI * 2f * 2.75f + seed;
            float r = Mathf.Lerp(0.76f, 0.04f, Mathf.Pow(t, 0.92f));
            float y = 1.64f + t * 2.28f;
            pathA[i] = new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r);
            pathB[i] = new Vector3(Mathf.Cos(ang + Mathf.PI) * r, y, Mathf.Sin(ang + Mathf.PI) * r);
        }
        // Central soft-serve body core sealing any spiral gap
        b.LatheColored(14, CreamLo, CreamHi, 0.24f, new[]
        {
            new Vector2(0.76f, 1.60f), new Vector2(0.68f, 2.05f), new Vector2(0.48f, 2.65f),
            new Vector2(0.28f, 3.25f), new Vector2(0.10f, 3.78f), new Vector2(0.001f, 4.02f)
        }, Vector3.zero);
        b.Tube(9, 0.30f, 0.055f, CreamMid, CreamHi, pathA, 0.26f);
        b.Tube(9, 0.28f, 0.050f, swirlAltLo, swirlAltHi, pathB, 0.26f);

        // Cute curled soft-serve tip peak!
        b.Tube(7, 0.095f, 0.015f, CreamMid, BlossomWhite, new[]
        {
            new Vector3(0.00f, 3.88f, 0.00f),
            new Vector3(0.06f, 4.10f, -0.04f),
            new Vector3(0.16f, 4.24f, -0.08f),
        }, 0.28f);

        // Cheerful pastel sugar sprinkles embedded along the soft-serve swirls
        Color[] spCols = { BerryBright, MintLo, LemonHi, LavLo, CherryHi };
        for (int s = 0; s < 16; s++)
        {
            float t = 0.08f + 0.74f * (s / 16f);
            float a = s * 1.85f + seed;
            float r = Mathf.Lerp(0.94f, 0.28f, t);
            Vector3 sp = new Vector3(Mathf.Cos(a) * r, 1.72f + t * 2.05f, Mathf.Sin(a) * r);
            b.Tube(5, 0.042f, 0.042f, spCols[s % spCols.Length], spCols[s % spCols.Length], new[]
            {
                sp + new Vector3(-0.04f, -0.03f, 0.02f), sp + new Vector3(0.04f, 0.03f, -0.02f)
            }, 0.34f);
        }

        // Glossy glazed ruby-red cherry + curved stem tucked playfully near the crest!
        Vector3 chPos = new Vector3(0.32f, 3.55f, -0.26f);
        b.Ellipsoid(chPos, new Vector3(0.24f, 0.22f, 0.24f), CherryRed, CherryHi, 0.38f, 10, 6);
        b.Tube(5, 0.024f, 0.015f, BerryDeep, BarkHi, new[]
        {
            chPos + new Vector3(0f, 0.19f, 0f),
            chPos + new Vector3(0.10f, 0.38f, -0.04f),
            chPos + new Vector3(0.24f, 0.50f, -0.06f),
        });
    }

    // =========================================================================
    // 3) GIANT FROSTED SPRINKLED DONUT MONUMENT (Concept #3!)
    // =========================================================================
    private static void FrostedDonutMonument(Builder b, float seed)
    {
        // Golden fluted waffle pedestal stand (y = 0 .. 0.86)
        b.LatheColored(16, WaferLo, WaferHi, 0.08f, new[]
        {
            new Vector2(0.84f, -0.03f), new Vector2(0.88f, 0.10f), new Vector2(0.76f, 0.16f),
            new Vector2(0.32f, 0.22f), new Vector2(0.30f, 0.58f), new Vector2(0.78f, 0.72f),
            new Vector2(0.84f, 0.82f), new Vector2(0.68f, 0.84f)
        }, Vector3.zero);

        // Plump warm golden-baked upright 3D Torus Donut (center at y = 2.08, major R = 1.02, tube r = 0.46)
        Vector3 center = new Vector3(0f, 2.08f, 0f);
        const int U = 24, V = 14;
        float R = 1.02f, r = 0.46f;
        var rings = new int[U][];
        for (int i = 0; i < U; i++)
        {
            float u = i * Mathf.PI * 2f / U;
            float cu = Mathf.Cos(u), su = Mathf.Sin(u);
            rings[i] = new int[V];
            for (int j = 0; j < V; j++)
            {
                float v = j * Mathf.PI * 2f / V;
                float cv = Mathf.Cos(v), sv = Mathf.Sin(v);
                float rr = R + r * cv;
                Vector3 p = center + new Vector3(cu * rr, su * rr, r * sv);
                Color dough = Color.Lerp(WaferLo, WaferHi, Mathf.Clamp01(0.45f + 0.45f * su + 0.25f * cv));
                rings[i][j] = b.Add(p, dough, 0.10f);
            }
        }
        for (int i = 0; i < U; i++)
            b.ConnectRings(rings[i], rings[(i + 1) % U]);

        // Glossy Scalloped Strawberry-Pink Icing Glaze shell draped cleanly across the front & upper crest!
        const int gV = 9;
        var gRings = new int[U][];
        for (int i = 0; i < U; i++)
        {
            float u = i * Mathf.PI * 2f / U;
            float cu = Mathf.Cos(u), su = Mathf.Sin(u);
            float dripWave = 0.22f * Mathf.Sin(u * 7f + seed) + 0.10f * Mathf.Cos(u * 13f);
            gRings[i] = new int[gV];
            for (int j = 0; j < gV; j++)
            {
                // Span from front-facing (-Z -> v = -PI/2) outward with wavy scalloped rim!
                float k = j / (float)(gV - 1);
                float halfArc = 1.38f + dripWave;
                float v = -Mathf.PI * 0.5f + Mathf.Lerp(-halfArc, halfArc, k);
                float cv = Mathf.Cos(v), sv = Mathf.Sin(v);
                float rGlaze = r + (j == 0 || j == gV - 1 ? 0.008f : 0.042f);
                float rr = R + rGlaze * cv;
                Vector3 p = center + new Vector3(cu * rr, su * rr, rGlaze * sv);
                Color glaze = Color.Lerp(SakuraDeep, SakuraLight, Mathf.Clamp01(0.55f + 0.35f * su - 0.15f * Mathf.Abs(k - 0.5f)));
                gRings[i][j] = b.Add(p, glaze, 0.32f);
            }
        }
        for (int i = 0; i < U; i++)
            for (int j = 0; j < gV - 1; j++)
                b.Quad(gRings[i][j], gRings[(i + 1) % U][j], gRings[(i + 1) % U][j + 1], gRings[i][j + 1]);

        // 20 Cheerful Colorful Pill Sprinkles scattered across the glossy pink icing!
        Color[] spCols = { MintHi, LemonHi, LavHi, CreamHi, BerryRich, CherryHi };
        for (int s = 0; s < 20; s++)
        {
            float u = s * (Mathf.PI * 2f / 20f) + 0.15f * Mathf.Sin(s * 3.1f);
            float v = -Mathf.PI * 0.5f + 0.72f * Mathf.Sin(s * 2.7f + seed);
            float cu = Mathf.Cos(u), su = Mathf.Sin(u);
            float cv = Mathf.Cos(v), sv = Mathf.Sin(v);
            float rr = R + (r + 0.062f) * cv;
            Vector3 sp = center + new Vector3(cu * rr, su * rr, (r + 0.062f) * sv);
            float tilt = s * 1.15f;
            Vector3 dir = new Vector3(Mathf.Cos(tilt) * 0.075f, Mathf.Sin(tilt) * 0.075f, 0f);
            Color c = spCols[s % spCols.Length];
            b.Tube(5, 0.042f, 0.042f, c, c, new[] { sp - dir, sp + dir }, 0.36f);
        }
    }

    // =========================================================================
    // 4) GIANT GLOSSY WRAPPED BONBONS & MERINGUE CLUSTER (Concept #4!)
    // =========================================================================
    private static void WrappedBonbonCluster(Builder b, float seed)
    {
        // Soft blush wafer-biscuit base blending cleanly with the meadow
        b.SoftMound(new Vector3(0f, -0.04f, 0f), 1.38f, 0.18f, 1.18f, GroundBlush, SakuraLight, seed);

        // Hero Giant Glossy Wrapped Raspberry-Pink Bonbon tilted playfully upward!
        WrappedCandy(b, new Vector3(-0.22f, 1.18f, 0.06f), Quaternion.Euler(10f, 16f, 34f), 0.78f, BerryRich, SakuraLight, 0.34f);

        // Second Giant Wrapped Soft-Lavender Bonbon resting snugly upfront!
        WrappedCandy(b, new Vector3(0.46f, 0.62f, -0.34f), Quaternion.Euler(-12f, -24f, -14f), 0.64f, LavLo, LavHi, 0.34f);

        // Two piped vanilla meringue swirls + glossy strawberry jewel gem tucking the base
        WhippedCreamSwirl(b, new Vector3(-0.78f, 0.06f, -0.44f), 0.34f, 0.56f);
        WhippedCreamSwirl(b, new Vector3( 0.06f, 0.06f, -0.58f), 0.30f, 0.48f);
        b.Ellipsoid(new Vector3(-0.36f, 0.32f, -0.56f), new Vector3(0.24f, 0.20f, 0.24f), BerryRich, BerryBright, 0.42f, 8, 5);
    }

    private static void WrappedCandy(Builder b, Vector3 center, Quaternion rot, float sc, Color cLo, Color cHi, float glow)
    {
        // Sculpted plump glossy candy barrel + pinched wrapper necks + fluted fanned ribbon wrapper tails!
        const int N = 14;
        var profile = new (float r, float x, float fluting, float gMul)[]
        {
            (0.68f, -1.58f, 0.20f, 0.90f),
            (0.48f, -1.24f, 0.14f, 0.85f),
            (0.16f, -0.84f, 0.05f, 0.80f),
            (0.48f, -0.62f, 0.02f, 1.00f),
            (0.72f, -0.26f, 0.00f, 1.15f),
            (0.76f,  0.00f, 0.00f, 1.25f),
            (0.72f,  0.26f, 0.00f, 1.15f),
            (0.48f,  0.62f, 0.02f, 1.00f),
            (0.16f,  0.84f, 0.05f, 0.80f),
            (0.48f,  1.24f, 0.14f, 0.85f),
            (0.68f,  1.58f, 0.20f, 0.90f),
        };
        var rings = new int[profile.Length][];
        for (int k = 0; k < profile.Length; k++)
        {
            var pr = profile[k];
            rings[k] = new int[N];
            for (int s = 0; s < N; s++)
            {
                float a = s * Mathf.PI * 2f / N;
                float rad = pr.r * sc * (1f + pr.fluting * Mathf.Cos(a * 5f));
                float ySquash = Mathf.Abs(pr.x) > 0.9f ? 0.56f : 0.92f;
                Vector3 local = new Vector3(pr.x * sc, Mathf.Sin(a) * rad * ySquash, Mathf.Cos(a) * rad);
                Color col = Color.Lerp(cLo, cHi, Mathf.Clamp01(0.42f + 0.42f * Mathf.Sin(a) + (Mathf.Abs(pr.x) > 0.82f ? 0.22f : 0f)));
                rings[k][s] = b.Add(center + rot * local, col, glow * pr.gMul);
            }
        }
        for (int k = 0; k < profile.Length - 1; k++)
            b.ConnectRings(rings[k], rings[k + 1]);
    }

    // =========================================================================
    // 5) WHIPPED-CREAM & WAFFLE-CONE PATISSERIE GAZEBO TURRET (Concept #5!)
    // =========================================================================
    private static void PatisserieGazebo(Builder b)
    {
        // Octagonal stepped vanilla & wafer terrace base
        b.LatheColored(8, CreamLo, CreamHi, 0.12f, new[]
        {
            new Vector2(1.48f, -0.04f), new Vector2(1.48f, 0.22f), new Vector2(1.36f, 0.28f)
        }, Vector3.zero);
        // Warm golden honey-wafer octagonal pavilion body (y = 0.26 .. 2.28)
        b.LatheColored(8, WaferLo, WaferHi, 0.08f, new[]
        {
            new Vector2(1.26f, 0.24f), new Vector2(1.22f, 2.26f), new Vector2(1.32f, 2.34f)
        }, Vector3.zero);

        // 8 Slender Striped Strawberry-and-Cream Candy-Cane Columns + Scalloped Buttercream Cornice Puffs!
        for (int k = 0; k < 8; k++)
        {
            float a = (k + 0.5f) * Mathf.PI * 2f / 8f;
            Vector3 cp = new Vector3(Mathf.Cos(a) * 1.24f, 0.26f, Mathf.Sin(a) * 1.24f);
            CandyCanePillar(b, cp, 2.02f, 0.11f);
            b.Ellipsoid(new Vector3(Mathf.Cos(a) * 1.30f, 2.34f, Mathf.Sin(a) * 1.30f), new Vector3(0.24f, 0.19f, 0.24f), CreamMid, CreamHi, 0.22f, 8, 5);
        }
        // Extra cream puffs midway between columns for plush scalloped cornice!
        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.PI * 2f / 8f;
            b.Ellipsoid(new Vector3(Mathf.Cos(a) * 1.26f, 2.34f, Mathf.Sin(a) * 1.26f), new Vector3(0.22f, 0.17f, 0.22f), CreamMid, CreamHi, 0.22f, 8, 5);
        }

        // Glowing warm patisserie arched front doorway & flanking arched windows!
        for (int w = -1; w <= 1; w++)
        {
            float yaw = w * 45f;
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 wp = q * new Vector3(0f, w == 0 ? 0.30f : 0.72f, -1.18f);
            b.BoxOriented(wp, q, new Vector3(w == 0 ? 0.72f : 0.56f, w == 0 ? 1.48f : 1.02f, 0.14f), CreamLo, CreamHi, 0.16f);
            Vector3 gl = q * new Vector3(0f, w == 0 ? 0.34f : 0.78f, -1.23f);
            b.BoxOriented(gl, q, new Vector3(w == 0 ? 0.54f : 0.40f, w == 0 ? 1.32f : 0.86f, 0.10f), WindowWarm, WindowHi, 0.96f);
        }

        // Towering Swirled Strawberry-and-Vanilla Whipped-Cream Dome Roof!
        b.LatheColored(16, SakuraMid, BlossomWhite, 0.26f, new[]
        {
            new Vector2(1.24f, 2.38f), new Vector2(1.12f, 2.86f), new Vector2(0.84f, 3.32f),
            new Vector2(0.46f, 3.74f), new Vector2(0.14f, 4.04f), new Vector2(0.001f, 4.18f)
        }, Vector3.zero);
        const int rSteps = 32;
        var roofSwirl = new Vector3[rSteps];
        for (int i = 0; i < rSteps; i++)
        {
            float t = i / (float)(rSteps - 1);
            float a = t * Mathf.PI * 2f * 2.1f;
            float r = Mathf.Lerp(1.14f, 0.10f, t);
            roofSwirl[i] = new Vector3(Mathf.Cos(a) * r, 2.46f + t * 1.56f, Mathf.Sin(a) * r);
        }
        b.Tube(8, 0.24f, 0.055f, CreamMid, CreamHi, roofSwirl, 0.26f);

        // Glowing Pastel Star Finial crowning the gazebo spire!
        SculptedHeart(b, new Vector3(0f, 4.46f, 0f), Quaternion.identity, 0.36f, 0.12f, WindowWarm, WindowHi, 0.92f);
    }

    // =========================================================================
    // 6) STAGGERED PASTEL MACARON STACK & FLUTED BERRY TART (Concept #6!)
    // =========================================================================
    private static void MacaronAndBerryTart(Builder b)
    {
        // Playfully tilted/staggered stack of 3 pastel French Macarons (sakura -> lavender -> mint!)
        var tiers = new (Vector3 pos, Quaternion rot, Color lo, Color hi, float r)[]
        {
            (new Vector3(-0.34f, 0.02f,  0.04f), Quaternion.Euler( 0f,  0f,  0f), SakuraDeep, SakuraLight, 0.94f),
            (new Vector3(-0.24f, 0.74f,  0.02f), Quaternion.Euler( 3f, 14f,  6f), LavLo,      LavHi,       0.88f),
            (new Vector3(-0.38f, 1.44f, -0.02f), Quaternion.Euler(-4f,-12f, -7f), MintLo,     MintHi,      0.82f),
        };
        foreach (var tr in tiers)
            MacaronOriented(b, tr.pos, tr.rot, tr.r, tr.lo, tr.hi);

        // Fluted Golden-Crust Glazed Raspberry Tart sitting proudly upfront-right!
        FlutedBerryTart(b, new Vector3(0.84f, 0.00f, -0.44f), 0.76f);
    }

    private static void MacaronOriented(Builder b, Vector3 pos, Quaternion rot, float r, Color shellLo, Color shellHi)
    {
        // Bottom shell, creamy filling, and puffed scalloped top shell rotated cleanly
        var profShellBot = new Vector2[] { new(r * 0.80f, 0f), new(r * 0.98f, 0.12f), new(r * 0.94f, 0.24f) };
        var profCream    = new Vector2[] { new(r * 0.92f, 0.22f), new(r * 0.96f, 0.34f), new(r * 0.92f, 0.44f) };
        var profShellTop = new Vector2[] { new(r * 0.96f, 0.42f), new(r * 1.00f, 0.56f), new(r * 0.82f, 0.70f), new(r * 0.42f, 0.77f), new(0.01f, 0.79f) };
        LatheOriented(b, 16, shellLo, shellHi, 0.20f, profShellBot, pos, rot);
        LatheOriented(b, 16, CreamMid, CreamHi, 0.22f, profCream, pos, rot);
        LatheOriented(b, 16, shellLo, shellHi, 0.24f, profShellTop, pos, rot);
    }

    private static void FlutedBerryTart(Builder b, Vector3 pos, float r)
    {
        // Fluted crimped golden pastry tart shell
        const int sides = 24;
        var bot = new int[sides];
        var rim = new int[sides];
        var inner = new int[sides];
        for (int s = 0; s < sides; s++)
        {
            float a = s * Mathf.PI * 2f / sides;
            float flute = 1f + 0.075f * Mathf.Cos(a * 12f);
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            bot[s] = b.Add(pos + d * (r * 0.78f), WaferLo, 0.08f);
            rim[s] = b.Add(pos + d * (r * flute) + Vector3.up * (r * 0.56f), WaferHi, 0.14f);
            inner[s] = b.Add(pos + d * (r * 0.84f) + Vector3.up * (r * 0.52f), BerryDeep, 0.22f);
        }
        b.ConnectRings(bot, rim);
        b.ConnectRings(rim, inner);
        // Glossy glazed ruby jam top + mounded plump raspberries!
        b.LatheColored(14, BerryDeep, BerryBright, 0.38f, new[]
        {
            new Vector2(r * 0.86f, r * 0.52f), new Vector2(r * 0.52f, r * 0.62f), new Vector2(0.01f, r * 0.66f)
        }, pos);
        for (int k = 0; k < 5; k++)
        {
            float a = k * Mathf.PI * 2f / 5f;
            Vector3 bp = pos + new Vector3(Mathf.Cos(a) * r * 0.34f, r * 0.72f, Mathf.Sin(a) * r * 0.34f);
            b.Ellipsoid(bp, Vector3.one * (r * 0.24f), CherryRed, CherryHi, 0.42f, 8, 5);
        }
        b.Ellipsoid(pos + Vector3.up * (r * 0.88f), Vector3.one * (r * 0.26f), BerryRich, BerryBright, 0.46f, 8, 5);
    }

    // =========================================================================
    // 7) PEPPERMINT CANDY-CANE FOUNTAIN BASE (Concept #7!)
    // =========================================================================
    private static void PeppermintFountainBase(Builder b)
    {
        // Sculpted rose-gold & pearl-cream 2-tier fairytale fountain basin
        b.LatheColored(18, RoseGoldLo, RoseGoldHi, 0.18f, new[]
        {
            new Vector2(1.16f, -0.04f), new Vector2(1.12f, 0.14f), new Vector2(0.56f, 0.28f),
            new Vector2(0.46f, 0.64f), new Vector2(1.06f, 0.86f), new Vector2(1.18f, 1.06f),
            new Vector2(1.06f, 1.10f), new Vector2(0.92f, 0.94f), new Vector2(0.32f, 0.92f),
            new Vector2(0.28f, 1.38f), new Vector2(0.66f, 1.54f), new Vector2(0.72f, 1.66f),
            new Vector2(0.58f, 1.66f), new Vector2(0.01f, 1.52f)
        }, Vector3.zero);
        // Shimmering iridescent pink sugar-glaze water pools inside both bowls!
        b.LatheColored(16, SakuraMid, BlossomWhite, 0.56f, new[] { new Vector2(0.96f, 1.02f), new Vector2(0.01f, 1.04f) }, Vector3.zero);
        b.LatheColored(14, SakuraLight, BlossomWhite, 0.64f, new[] { new Vector2(0.60f, 1.62f), new Vector2(0.01f, 1.64f) }, Vector3.zero);

        // 4 Graceful Hooked Striped Peppermint Candy Canes arching playfully around the fountain!
        for (int s = -1; s <= 1; s += 2)
        {
            HookedCandyCane(b, new Vector3(s * 1.24f, 0f, 0.12f), s, 2.28f, 0.12f);
            HookedCandyCane(b, new Vector3(s * 1.54f, 0f, -0.44f), s, 1.48f, 0.095f);
        }
    }

    private static void HookedCandyCane(Builder b, Vector3 foot, float side, float h, float r)
    {
        const int segs = 16;
        var pts = new Vector3[segs + 1];
        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs;
            if (t <= 0.65f)
            {
                float k = t / 0.65f;
                pts[i] = foot + new Vector3(0f, k * (h - 0.36f), 0f);
            }
            else
            {
                float a = ((t - 0.65f) / 0.35f) * Mathf.PI;
                pts[i] = foot + new Vector3(-side * (0.28f - 0.28f * Mathf.Cos(a)), (h - 0.36f) + 0.34f * Mathf.Sin(a), 0f);
            }
        }
        for (int i = 0; i < segs; i++)
        {
            bool red = i % 2 == 0;
            b.Tube(8, r, r, red ? BerryRich : CreamMid, red ? BerryBright : CreamHi, new[] { pts[i], pts[i + 1] }, red ? 0.14f : 0.18f);
        }
    }

    // =========================================================================
    // 8) ENCHANTED FROSTED SUGARHEART PATISSERIE COTTAGE (Clean ground-blended!)
    // =========================================================================
    private static void SugarheartCottage(Builder b)
    {
        b.BoxOriented(new Vector3(0f, 0.00f, 0f), Quaternion.identity, new Vector3(2.38f, 1.88f, 2.02f), WaferLo, WaferMid, 0.06f);
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                CandyCanePillar(b, new Vector3(sx * 1.20f, 0f, sz * 1.02f), 1.90f, 0.14f);

        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 pMid = new Vector3(s * 0.78f, 2.52f, 0f);
            Quaternion rRoof = Quaternion.Euler(0f, 0f, -s * 42f);
            b.BoxOriented(pMid - rRoof * new Vector3(0f, 0.12f, 0f), rRoof, new Vector3(1.94f, 0.24f, 2.46f), BerryRich, SakuraMid, 0.14f);
            b.BoxOriented(pMid + rRoof * new Vector3(0f, 0.12f, 0f), rRoof, new Vector3(1.98f, 0.18f, 2.54f), CreamMid, CreamHi, 0.22f);
            for (int d = 0; d < 6; d++)
            {
                float t = d / 5f;
                Vector3 dp = new Vector3(s * Mathf.Lerp(0.14f, 1.48f, t), Mathf.Lerp(3.20f, 1.98f, t), -1.24f);
                b.Ellipsoid(dp, new Vector3(0.20f, 0.19f, 0.19f), CreamMid, CreamHi, 0.24f, 8, 5);
            }
        }
        // Soft pastel gable fill
        int g0 = b.Add(new Vector3(-1.18f, 1.86f, -1.02f), WaferMid, 0.06f);
        int g1 = b.Add(new Vector3( 1.18f, 1.86f, -1.02f), WaferMid, 0.06f);
        int g2 = b.Add(new Vector3( 0.00f, 3.06f, -1.02f), WaferHi,  0.10f);
        b.Tri(g0, g2, g1);

        // Glowing arched sugarheart doorway + warm windows
        b.BoxOriented(new Vector3(0f, 0.02f, -1.06f), Quaternion.identity, new Vector3(0.84f, 1.18f, 0.12f), CreamLo, CreamHi, 0.14f);
        b.BoxOriented(new Vector3(0f, 0.04f, -1.10f), Quaternion.identity, new Vector3(0.64f, 1.04f, 0.10f), BerryRich, BerryBright, 0.22f);
        SculptedHeart(b, new Vector3(0f, 0.62f, -1.18f), Quaternion.identity, 0.18f, 0.04f, WindowWarm, WindowHi, 0.96f);
        SculptedHeart(b, new Vector3(0f, 2.38f, -1.10f), Quaternion.identity, 0.28f, 0.05f, WindowWarm, WindowHi, 0.92f);

        for (int s = -1; s <= 1; s += 2)
        {
            b.BoxOriented(new Vector3(s * 0.78f, 0.52f, -1.05f), Quaternion.identity, new Vector3(0.50f, 0.56f, 0.10f), CreamLo, CreamHi, 0.14f);
            b.BoxOriented(new Vector3(s * 0.78f, 0.58f, -1.09f), Quaternion.identity, new Vector3(0.36f, 0.44f, 0.08f), WindowWarm, WindowHi, 0.96f);
        }
        b.BoxOriented(new Vector3(-0.74f, 2.40f, 0.24f), Quaternion.identity, new Vector3(0.42f, 0.92f, 0.42f), WaferLo, WaferHi, 0.06f);
        b.Ellipsoid(new Vector3(-0.74f, 3.36f, 0.24f), new Vector3(0.28f, 0.15f, 0.28f), CreamMid, CreamHi, 0.24f, 8, 5);
    }

    // =========================================================================
    // 9) LAYERED STRAWBERRY SHORTCAKE STAND
    // =========================================================================
    private static void StrawberryCakeStand(Builder b)
    {
        b.LatheColored(16, CreamLo, CreamHi, 0.16f, new[]
        {
            new Vector2(0.86f, 0f), new Vector2(0.30f, 0.22f), new Vector2(0.28f, 0.48f),
            new Vector2(1.42f, 0.62f), new Vector2(1.46f, 0.70f), new Vector2(0.01f, 0.70f)
        }, Vector3.zero);
        b.LatheColored(18, WaferMid, WaferHi, 0.08f, new[] { new Vector2(1.22f, 0.70f), new Vector2(1.22f, 1.06f) }, Vector3.zero);
        b.LatheColored(18, BerryRich, BerryBright, 0.22f, new[] { new Vector2(1.24f, 1.04f), new Vector2(1.24f, 1.32f) }, Vector3.zero);
        b.LatheColored(18, CreamMid, CreamHi, 0.20f, new[] { new Vector2(1.25f, 1.30f), new Vector2(1.25f, 1.72f), new Vector2(0.01f, 1.74f) }, Vector3.zero);
        b.LatheColored(16, SakuraMid, SakuraLight, 0.24f, new[] { new Vector2(0.82f, 1.72f), new Vector2(0.82f, 2.26f), new Vector2(0.01f, 2.30f) }, Vector3.zero);

        for (int k = 0; k < 10; k++)
        {
            float a = k * Mathf.PI * 2f / 10f;
            b.Ellipsoid(new Vector3(Mathf.Cos(a) * 1.12f, 1.76f, Mathf.Sin(a) * 1.12f), new Vector3(0.20f, 0.18f, 0.20f), CreamMid, CreamHi, 0.24f, 8, 5);
        }
        for (int k = 0; k < 5; k++)
        {
            float a = k * Mathf.PI * 2f / 5f;
            b.Ellipsoid(new Vector3(Mathf.Cos(a) * 0.50f, 2.40f, Mathf.Sin(a) * 0.50f), new Vector3(0.18f, 0.22f, 0.18f), CherryRed, CherryHi, 0.36f, 8, 5);
        }
        WhippedCreamSwirl(b, new Vector3(0f, 2.28f, 0f), 0.36f, 0.58f);
        b.Ellipsoid(new Vector3(0f, 2.94f, 0f), new Vector3(0.22f, 0.22f, 0.22f), CherryRed, CherryHi, 0.42f, 9, 6);
    }

    // =========================================================================
    // 10) SILKY GLOSSY SPIRAL LOLLIPOP DUO (Clean ground-blended!)
    // =========================================================================
    private static void SpiralLollipopDuo(Builder b, float seed)
    {
        Vector3 head1 = new Vector3(0.08f, 2.66f, 0.04f);
        b.Tube(9, 0.095f, 0.085f, CreamLo, CreamHi, new[] { new Vector3(-0.06f, -0.04f, 0.04f), head1 - Vector3.up * 0.85f });
        LollipopDisc(b, head1, 1.02f, 0.24f, BerryRich, BerryBright, CreamHi, Quaternion.Euler(0f, 12f, -6f));

        Vector3 head2 = new Vector3(-0.98f, 1.74f, -0.34f);
        b.Tube(8, 0.075f, 0.068f, CreamLo, CreamHi, new[] { new Vector3(-0.84f, -0.04f, -0.34f), head2 - Vector3.up * 0.55f });
        LollipopDisc(b, head2, 0.68f, 0.19f, LavLo, LavHi, CreamHi, Quaternion.Euler(0f, -14f, 11f));

        WhippedCreamSwirl(b, new Vector3(0.68f, -0.02f, -0.36f), 0.44f, 0.64f);
    }

    private static void LollipopDisc(Builder b, Vector3 center, float radius, float thick, Color cLo, Color cHi, Color swirlCol, Quaternion rot)
    {
        const int segs = 22;
        var profile = new Vector2[]
        {
            new(0.01f, -thick), new(radius * 0.88f, -thick * 0.90f), new(radius, 0f),
            new(radius * 0.88f, thick * 0.90f), new(0.01f, thick)
        };
        Quaternion discRot = rot * Quaternion.Euler(90f, 0f, 0f);
        LatheOriented(b, segs, cLo, cHi, 0.28f, profile, center, discRot);

        const int pts = 34;
        var spiralF = new Vector3[pts];
        var spiralB = new Vector3[pts];
        for (int i = 0; i < pts; i++)
        {
            float t = i / (float)(pts - 1);
            float a = t * Mathf.PI * 2f * 2.4f;
            float r = 0.06f + t * (radius * 0.82f);
            spiralF[i] = center + rot * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -thick * 0.92f);
            spiralB[i] = center + rot * new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r,  thick * 0.92f);
        }
        b.Tube(6, 0.075f * radius, 0.092f * radius, CreamMid, swirlCol, spiralF, 0.34f);
        b.Tube(6, 0.075f * radius, 0.092f * radius, CreamMid, swirlCol, spiralB, 0.26f);
    }

    // =========================================================================
    // 11) TWISTED CANDY-CANE SUGARHEART ARCHWAY
    // =========================================================================
    private static void SugarheartArch(Builder b)
    {
        const int segs = 24;
        var pts = new Vector3[segs + 1];
        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs;
            float x, y;
            if (t < 0.32f) { x = -1.46f; y = (t / 0.32f) * 2.15f; }
            else if (t > 0.68f) { x = 1.46f; y = ((1f - t) / 0.32f) * 2.15f; }
            else
            {
                float a = Mathf.Lerp(Mathf.PI, 0f, (t - 0.32f) / 0.36f);
                x = 1.46f * Mathf.Cos(a);
                y = 2.15f + 1.46f * Mathf.Sin(a);
            }
            pts[i] = new Vector3(x, y, 0f);
        }
        for (int i = 0; i < segs; i++)
        {
            bool red = i % 2 == 0;
            b.Tube(10, 0.22f, 0.22f, red ? BerryRich : CreamMid, red ? BerryBright : CreamHi, new[] { pts[i], pts[i + 1] }, red ? 0.16f : 0.20f);
        }
        for (int s = -1; s <= 1; s += 2)
            b.LatheColored(12, RoseGoldLo, RoseGoldHi, 0.20f, new[] { new Vector2(0.36f, -0.02f), new Vector2(0.30f, 0.20f), new Vector2(0.24f, 0.24f) }, new Vector3(s * 1.46f, 0f, 0f));
        SculptedHeart(b, new Vector3(0f, 3.68f, -0.06f), Quaternion.identity, 0.56f, 0.16f, SakuraMid, BlossomWhite, 0.66f);
    }

    // =========================================================================
    // 12) VELVET GROUND-BLENDED COTTON-CANDY CLOUD HILL (Outer vista)
    // =========================================================================
    private static void CottonCandyMound(Builder b, float seed)
    {
        // Soft blush-pink scalloped meadow mound blending cleanly with terrain
        b.SoftMound(new Vector3(0f, -0.10f, 0f), 2.38f, 1.15f, 2.08f, GroundBlush, SakuraLight, seed);
        b.SoftMound(new Vector3(-1.05f, -0.06f, 0.34f), 1.48f, 0.82f, 1.38f, GroundBlush, GroundHi, seed + 2.3f);
        b.SoftMound(new Vector3( 1.02f, -0.06f, -0.28f), 1.44f, 0.78f, 1.34f, SakuraMid, BlossomWhite, seed + 4.7f);
    }

    // =========================================================================
    // 13) FIVE COMPLETELY DISTINCT ROADSIDE FRINGE ACCENTS (ZERO Repetition!)
    // =========================================================================
    private static void CandyFringe(Builder b, int variant, float seed)
    {
        switch (variant % 5)
        {
        case 0:
            // 0: Mini Fluted Golden Glazed Berry Tartlet!
            FlutedBerryTart(b, Vector3.zero, 0.50f);
            break;
        case 1:
            // 1: Sculpted 5-Petal Sakura Blossom Cushion!
            MiniBlossom(b, new Vector3(0f, 0.14f, 0f), 0.52f);
            break;
        case 2:
            // 2: Single Glossy Wrapped Pastel Candy Bonbon!
            WrappedCandy(b, new Vector3(0f, 0.36f, 0f), Quaternion.Euler(6f, 20f, 10f), 0.42f, LavLo, LavHi, 0.34f);
            break;
        case 3:
            // 3: Swirling Piped Meringue Kiss Trio (vanilla, sakura, mint!)
            WhippedCreamSwirlColored(b, new Vector3( 0.00f, 0f,  0.04f), 0.30f, 0.54f, CreamLo, CreamHi);
            WhippedCreamSwirlColored(b, new Vector3(-0.34f, 0f, -0.14f), 0.24f, 0.42f, SakuraDeep, SakuraLight);
            WhippedCreamSwirlColored(b, new Vector3( 0.34f, 0f, -0.10f), 0.23f, 0.38f, MintLo, MintHi);
            break;
        default:
            // 4: Mini Frosted Ruby-Cherry Cupcake (1 in 5 only — never back-to-back!)
            b.LatheColored(12, BerryDeep, BerryRich, 0.10f, new[] { new Vector2(0.32f, 0f), new Vector2(0.42f, 0.46f), new Vector2(0.01f, 0.46f) }, Vector3.zero);
            WhippedCreamSwirl(b, new Vector3(0f, 0.44f, 0f), 0.42f, 0.48f);
            b.Ellipsoid(new Vector3(0f, 0.96f, 0f), Vector3.one * 0.14f, CherryRed, CherryHi, 0.42f, 8, 5);
            break;
        }
    }

    // =========================================================================
    // SHARED SCULPTING PRIMITIVES
    // =========================================================================
    // Genuine Scalloped/Fluted Meringue-Blossom Cloud Bough (ruffled multi-lobe cloud silhouette — NOT a sphere!)
    private static void ScallopedBlossomBough(Builder b, Vector3 center, Vector3 rad, int lobes, Color cLo, Color cMid, Color cHi, float glow, float seed)
    {
        const int stacks = 9;
        int slices = lobes * 3;
        var rings = new int[stacks - 1][];
        int bot = b.Add(center + new Vector3(0f, -rad.y * 0.58f, 0f), cLo, glow * 0.72f);
        int top = b.Add(center + new Vector3(0f,  rad.y * 1.02f, 0f), cHi, glow * 1.15f);

        for (int st = 1; st < stacks; st++)
        {
            float k = st / (float)stacks; // 0 bottom -> 1 top
            // Flat ruffled underside + lush plump overhanging scalloped cloud waist + soft meringue dome top!
            float yNorm = k < 0.35f ? Mathf.Lerp(-0.58f, -0.10f, k / 0.35f) : Mathf.Lerp(-0.10f, 1.00f, (k - 0.35f) / 0.65f);
            float baseR = k < 0.35f ? Mathf.Lerp(0.42f, 1.06f, Mathf.Sin((k / 0.35f) * Mathf.PI * 0.5f))
                                    : Mathf.Cos(((k - 0.35f) / 0.65f) * Mathf.PI * 0.5f) * 1.06f;
            float lobeAmp = Mathf.Sin(k * Mathf.PI) * (k < 0.55f ? 0.15f : 0.08f);
            rings[st - 1] = new int[slices];
            for (int sl = 0; sl < slices; sl++)
            {
                float a = sl * Mathf.PI * 2f / slices;
                float scall = 1f + lobeAmp * Mathf.Abs(Mathf.Cos(a * lobes * 0.5f + seed));
                float yScall = yNorm + (k < 0.45f ? 0.08f * Mathf.Abs(Mathf.Sin(a * lobes * 0.5f + seed)) : 0f);
                Vector3 p = center + new Vector3(Mathf.Cos(a) * rad.x * baseR * scall, yScall * rad.y, Mathf.Sin(a) * rad.z * baseR * scall);
                Color col = k < 0.48f ? Color.Lerp(cLo, cMid, k / 0.48f) : Color.Lerp(cMid, cHi, (k - 0.48f) / 0.52f);
                rings[st - 1][sl] = b.Add(p, col, glow * Mathf.Lerp(0.80f, 1.12f, k));
            }
        }
        for (int sl = 0; sl < slices; sl++) b.Tri(bot, rings[0][sl], rings[0][(sl + 1) % slices]);
        for (int r = 0; r < stacks - 2; r++) b.ConnectRings(rings[r], rings[r + 1]);
        int last = stacks - 2;
        for (int sl = 0; sl < slices; sl++) b.Tri(rings[last][sl], top, rings[last][(sl + 1) % slices]);
    }

    private static void MiniBlossom(Builder b, Vector3 center, float r)
    {
        for (int k = 0; k < 5; k++)
        {
            float a = k * Mathf.PI * 2f / 5f;
            Vector3 pp = center + new Vector3(Mathf.Cos(a) * r * 0.52f, 0f, Mathf.Sin(a) * r * 0.52f);
            b.Ellipsoid(pp, new Vector3(r * 0.44f, r * 0.18f, r * 0.36f), SakuraDeep, BlossomWhite, 0.34f, 8, 4);
        }
        b.Ellipsoid(center + Vector3.up * (r * 0.08f), Vector3.one * (r * 0.28f), WindowWarm, WindowHi, 0.65f, 8, 4);
    }

    private static void CandyCanePillar(Builder b, Vector3 basePos, float h, float r)
    {
        const int bands = 8;
        float step = h / bands;
        for (int i = 0; i < bands; i++)
        {
            bool cream = i % 2 == 0;
            b.LatheColored(10, cream ? CreamMid : BerryRich, cream ? CreamHi : BerryBright, cream ? 0.16f : 0.14f, new[]
            {
                new Vector2(r, i * step), new Vector2(r, (i + 1) * step)
            }, basePos);
        }
    }

    private static void WhippedCreamSwirl(Builder b, Vector3 basePos, float r, float h) =>
        WhippedCreamSwirlColored(b, basePos, r, h, CreamLo, CreamHi);

    private static void WhippedCreamSwirlColored(Builder b, Vector3 basePos, float r, float h, Color cLo, Color cHi)
    {
        b.LatheColored(14, cLo, cHi, 0.22f, new[]
        {
            new Vector2(0.01f, 0f),
            new Vector2(r * 0.98f, h * 0.08f),
            new Vector2(r * 1.02f, h * 0.22f),
            new Vector2(r * 0.72f, h * 0.34f),
            new Vector2(r * 0.80f, h * 0.48f),
            new Vector2(r * 0.52f, h * 0.62f),
            new Vector2(r * 0.56f, h * 0.74f),
            new Vector2(r * 0.24f, h * 0.88f),
            new Vector2(0.001f, h * 1.02f)
        }, basePos);
    }

    private static void LatheOriented(Builder b, int sides, Color cLo, Color cHi, float glow, Vector2[] profile, Vector3 origin, Quaternion rot)
    {
        var rings = new int[profile.Length][];
        for (int r = 0; r < profile.Length; r++)
        {
            float t = r / (float)Mathf.Max(1, profile.Length - 1);
            Color col = Color.Lerp(cLo, cHi, t);
            rings[r] = new int[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                Vector3 local = new Vector3(Mathf.Cos(a) * profile[r].x, profile[r].y, Mathf.Sin(a) * profile[r].x);
                rings[r][s] = b.Add(origin + rot * local, col, glow);
            }
        }
        for (int r = 0; r < profile.Length - 1; r++)
            b.ConnectRings(rings[r], rings[r + 1]);
    }

    // Smooth plump 3D sculpted heart emblem (16-segment parametric heart contour extruded cleanly!)
    internal static void SculptedHeart(Builder b, Vector3 center, Quaternion rot, float scale, float depth, Color cLo, Color cHi, float glow)
    {
        const int N = 16;
        int frontC = b.Add(center + rot * new Vector3(0f, 0f, -depth), cHi, glow);
        int backC  = b.Add(center + rot * new Vector3(0f, 0f,  depth), cLo, glow * 0.7f);
        var ring = new int[N];
        for (int i = 0; i < N; i++)
        {
            float t = i * Mathf.PI * 2f / N;
            float hx = 16f * Mathf.Pow(Mathf.Sin(t), 3f) / 16f;
            float hy = (13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t)) / 16f;
            Color c = Color.Lerp(cLo, cHi, Mathf.Clamp01(hy * 0.55f + 0.55f));
            ring[i] = b.Add(center + rot * new Vector3(hx * scale, hy * scale, 0f), c, glow * 0.9f);
        }
        for (int i = 0; i < N; i++)
        {
            int n = (i + 1) % N;
            b.Tri(frontC, ring[i], ring[n]);
            b.Tri(backC, ring[n], ring[i]);
        }
    }

    private static Vector3 Cubic(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        float u = 1f - t;
        return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
    }

    internal sealed class Builder
    {
        private readonly List<Vector3> v = new List<Vector3>(256);
        private readonly List<Color?> fixedColor = new List<Color?>(256);
        private readonly List<float> glows = new List<float>(256);
        private readonly List<int> t = new List<int>(512);
        private readonly Color low, high;

        public Builder(Color low, Color high) { this.low = low; this.high = high; }

        public int Add(Vector3 p, Color? col = null, float glow = 0f)
        {
            v.Add(p); fixedColor.Add(col); glows.Add(glow);
            return v.Count - 1;
        }

        public void Tri(int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); }
        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        public void ConnectRings(int[] r0, int[] r1)
        {
            // Unity left-handed outward winding: (r0[i] -> r1[i] -> r1[j] -> r0[j]) guarantees outward-pointing normals!
            int n = r0.Length;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Quad(r0[i], r1[i], r1[j], r0[j]);
            }
        }

        public void SoftMound(Vector3 center, float rx, float ry, float rz, Color cLo, Color cHi, float seed)
        {
            const int sides = 14, stacks = 4;
            var rings = new int[stacks][];
            for (int st = 0; st < stacks; st++)
            {
                float k = st / (float)stacks;
                float rScale = Mathf.Cos(k * Mathf.PI * 0.48f);
                float y = center.y + Mathf.Sin(k * Mathf.PI * 0.5f) * ry;
                rings[st] = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    float wob = 1f + 0.08f * Mathf.Sin(a * 3f + seed) + 0.05f * Mathf.Cos(a * 5f - seed);
                    Vector3 p = new Vector3(center.x + Mathf.Cos(a) * rx * rScale * wob, y, center.z + Mathf.Sin(a) * rz * rScale * wob);
                    rings[st][s] = Add(p, Color.Lerp(cLo, cHi, k), 0.16f + 0.06f * k);
                }
            }
            int top = Add(new Vector3(center.x, center.y + ry, center.z), cHi, 0.22f);
            for (int st = 0; st < stacks - 1; st++) ConnectRings(rings[st], rings[st + 1]);
            for (int s = 0; s < sides; s++) Tri(rings[stacks - 1][s], top, rings[stacks - 1][(s + 1) % sides]);
        }

        public void Ellipsoid(Vector3 center, Vector3 rad, Color cLo, Color cHi, float glow, int slices = 10, int stacks = 6)
        {
            var rings = new int[stacks - 1][];
            int bot = Add(center - new Vector3(0f, rad.y, 0f), cLo, glow * 0.8f);
            int top = Add(center + new Vector3(0f, rad.y, 0f), cHi, glow);
            for (int st = 1; st < stacks; st++)
            {
                float phi = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, st / (float)stacks);
                float cp = Mathf.Cos(phi), sp = Mathf.Sin(phi);
                Color col = Color.Lerp(cLo, cHi, (sp + 1f) * 0.5f);
                rings[st - 1] = new int[slices];
                for (int sl = 0; sl < slices; sl++)
                {
                    float a = sl * Mathf.PI * 2f / slices;
                    Vector3 p = center + new Vector3(Mathf.Cos(a) * cp * rad.x, sp * rad.y, Mathf.Sin(a) * cp * rad.z);
                    rings[st - 1][sl] = Add(p, col, glow);
                }
            }
            for (int sl = 0; sl < slices; sl++) Tri(bot, rings[0][sl], rings[0][(sl + 1) % slices]);
            for (int r = 0; r < stacks - 2; r++) ConnectRings(rings[r], rings[r + 1]);
            int last = stacks - 2;
            for (int sl = 0; sl < slices; sl++) Tri(rings[last][sl], top, rings[last][(sl + 1) % slices]);
        }

        public void LatheColored(int sides, Color cLo, Color cHi, float glow, Vector2[] profile, Vector3 origin)
        {
            var rings = new int[profile.Length][];
            for (int r = 0; r < profile.Length; r++)
            {
                float k = r / (float)Mathf.Max(1, profile.Length - 1);
                Color col = Color.Lerp(cLo, cHi, k);
                rings[r] = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    rings[r][s] = Add(origin + new Vector3(Mathf.Cos(a) * profile[r].x, profile[r].y, Mathf.Sin(a) * profile[r].x), col, glow);
                }
            }
            for (int r = 0; r < profile.Length - 1; r++)
                ConnectRings(rings[r], rings[r + 1]);
        }

        public void Tube(int sides, float r0, float r1, Color c0, Color c1, Vector3[] pts, float glow = 0f)
        {
            var rings = new int[pts.Length][];
            for (int i = 0; i < pts.Length; i++)
            {
                float k = i / (float)Mathf.Max(1, pts.Length - 1);
                float rad = Mathf.Lerp(r0, r1, k);
                Color col = Color.Lerp(c0, c1, k);
                Vector3 fwd = i == 0 ? (pts[1] - pts[0]) : (i == pts.Length - 1 ? (pts[i] - pts[i - 1]) : (pts[i + 1] - pts[i - 1]));
                if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.up;
                fwd.Normalize();
                Vector3 up = Mathf.Abs(Vector3.Dot(fwd, Vector3.up)) > 0.92f ? Vector3.forward : Vector3.up;
                Vector3 right = Vector3.Cross(up, fwd).normalized;
                up = Vector3.Cross(fwd, right).normalized;
                rings[i] = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    rings[i][s] = Add(pts[i] + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * rad, col, glow);
                }
            }
            for (int i = 0; i < pts.Length - 1; i++)
                ConnectRings(rings[i + 1], rings[i]); // Tube basis is opposite XZ rings -> reversed order keeps Tube normals 100% outward!
        }

        public void BoxOriented(Vector3 baseCenter, Quaternion rot, Vector3 size, Color cLo, Color cHi, float glow = 0f)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => baseCenter + rot * new Vector3(x * h.x, y * size.y, z * h.z);
            int b0 = Add(P(-1, 0, -1), cLo, glow), b1 = Add(P( 1, 0, -1), cLo, glow);
            int b2 = Add(P( 1, 0,  1), cLo, glow), b3 = Add(P(-1, 0,  1), cLo, glow);
            int t0 = Add(P(-1, 1, -1), cHi, glow), t1 = Add(P( 1, 1, -1), cHi, glow);
            int t2 = Add(P( 1, 1,  1), cHi, glow), t3 = Add(P(-1, 1,  1), cHi, glow);
            // Outward-facing left-handed winding for all 5 visible box faces!
            Quad(b0, t0, t1, b1); Quad(b1, t1, t2, b2);
            Quad(b2, t2, t3, b3); Quad(b3, t3, t0, b0);
            Quad(t0, t3, t2, t1);
        }

        public Mesh Build(string name)
        {
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < v.Count; i++) { if (v[i].y < minY) minY = v[i].y; if (v[i].y > maxY) maxY = v[i].y; }
            var colors = new Color[v.Count];
            for (int i = 0; i < v.Count; i++)
            {
                float k = Mathf.Clamp01((v[i].y - minY) / Mathf.Max(0.01f, maxY - minY));
                Color c = fixedColor[i] ?? Color.Lerp(low, high, Mathf.SmoothStep(0f, 1f, k));
                c.a = glows[i];
                colors[i] = c;
            }
            var mesh = new Mesh { name = "Candy " + name, vertices = v.ToArray(), colors = colors, triangles = t.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
