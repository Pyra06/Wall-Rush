using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Theme (5) Celestial Xeno Sanctuary (Alien World V3) — Museum-Grade Sculpted Stylized Procedural 3D Kit:
/// Built directly from our V3 stylized concept sheets (`t5_v3_flora_sheet` &amp; `t5_v3_arch_sheet`) in a cohesive
/// Midnight Sapphire-Indigo + Bioluminescent Cyan + Amethyst-Violet + Brushed Pearl-Ivory + Star-Gold palette.
/// ZERO mushrooms, ZERO flat oval canopy blobs, ZERO starfish bushes, ZERO clunky cylinders/spheres/boxes!
///   - lotusTree0..1     : Helix Starlight Lotus Tree (twisting double-helix trunk + 3 sculpted multi-petal glowing cyan-violet star-lotus crowns + hanging starlight threads)
///   - bellTree0..1      : Luminous Bell-Blossom Alien Lantern Tree (calligraphic S-curved stems + 4 sculpted hanging multi-petal glowing turquoise-violet bell lanterns)
///   - spiralFlora0..1   : Nautilus Spiral Alien Flora &amp; Amethyst-Cyan Crystal Cluster on a chiseled angular basalt shelf (replaces generic roadside bushes!)
///   - skyRock0..1       : Floating Hallelujah Sky-Rock (chiseled angular cliff-island tapering sharply underneath + glowing cyan-violet veins + draping vines + crystal spire)
///   - cleavedBase0      : Diagonally-Cleaved Obsidian &amp; Pearl-Ivory Anti-Gravity Monolith (lower stepped beveled half with 32-deg glowing plasma cut)
///   - cleavedTop0       : Floating Cleaved Upper Monolith Shard + Dual Tilted Star-Gold &amp; Cyan Orbital Rings (levitates independently!)
///   - crescentArch0     : Asymmetrical Double-Crescent Alien Warp Arch (sweeping obsidian, pearl-ivory &amp; gold blades + glowing cyan-violet inner plasma veil)
///   - relayBase0        : Celestial Harmonic Relay Spire (4 calligraphic arched obsidian-pearl-gold legs sweeping up into 4 tapered crown tines)
///   - relayCore0        : Levitating Glowing Cyan-Amethyst Star-Polyhedron Core + Dual Intersecting Tilted Gold &amp; Cyan Gyro-Rings
///   - cliff0..1         : Chiseled Terraced Midnight-Indigo Alien Canyon Cliffs with subtle luminous mineral fracture veins
///   - boulder0..2       : Crisp Angular Chiseled Indigo-Basalt Boulders &amp; Terraced Shelves
/// </summary>
internal static class AlienKit
{
    // Obsidian-Black & Deep Nocturnal Emerald Basalt
    private static readonly Color AbyssRock   = Hex(0x050a0c);
    private static readonly Color BasaltDark  = Hex(0x0a1618);
    private static readonly Color BasaltMid   = Hex(0x122a2a);
    private static readonly Color BasaltRim   = Hex(0x1f4c44);
    private static readonly Color MossTip     = Hex(0x1a7450);

    // Sculpted Alien Architecture: Deep Obsidian-Black + Sleek Dark Jade-Titanium + Subtle Star-Gold
    private static readonly Color Obsidian    = Hex(0x0a0f13);
    private static readonly Color SlateDark   = Hex(0x19282e);
    private static readonly Color PearlShade  = Hex(0x4c686a);
    private static readonly Color PearlIvory  = Hex(0x8eb4ae);
    private static readonly Color GoldDark    = Hex(0x7c6430);
    private static readonly Color GoldStar    = Hex(0xd8ba68);

    // Organic Bioluminescent Flora: 100% Pure Alien Emerald-Green, Electric Lime & Luminous Mint (ZERO purple!)
    private static readonly Color BarkDark    = Hex(0x0b1f20);
    private static readonly Color BarkMid     = Hex(0x16423e);
    private static readonly Color BarkLight   = Hex(0x267462);
    private static readonly Color VioletDeep  = Hex(0x0c4c36); // Deep Nocturnal Jade (replaces violet!)
    private static readonly Color VioletGlow  = Hex(0x4cff82); // Electric Lime-Emerald glow (replaces violet!)
    private static readonly Color OrchidRim   = Hex(0x98ffc4); // Luminous Pale Mint rim (replaces orchid!)
    private static readonly Color CyanDeep    = Hex(0x0e8454); // Rich Alien Emerald-Green core!
    private static readonly Color CyanBright  = Hex(0x36ff84); // Vivid Bioluminescent Alien Green!
    private static readonly Color CyanHot     = Hex(0xd6ffec);
    private static readonly Color StarWhite   = Hex(0xeffff8);

    private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

    private static Color Hex(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
    private static float H(float n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.547f, 1f);

    public static Mesh Get(string name)
    {
        if (cache.TryGetValue(name, out Mesh mesh) && mesh != null) return mesh;
        int variant = char.IsDigit(name[name.Length - 1]) ? name[name.Length - 1] - '0' : 0;
        string shape = char.IsDigit(name[name.Length - 1]) ? name.Substring(0, name.Length - 1) : name;
        float seed = variant * 5.13f + shape.Length * 2.71f;

        Builder b;
        bool centerY = false;
        switch (shape)
        {
            case "lotusTree":
                b = new Builder(BarkDark, CyanBright);
                HelixLotusTree(b, variant, seed);
                break;
            case "bellTree":
                b = new Builder(BarkDark, VioletGlow);
                BellLanternTree(b, variant, seed);
                break;
            case "spiralFlora":
                b = new Builder(BasaltDark, CyanBright);
                NautilusSpiralFlora(b, variant, seed);
                break;
            case "skyRock":
                b = new Builder(BasaltDark, BasaltRim);
                FloatingSkyRock(b, variant, seed);
                centerY = true;
                break;
            case "cleavedBase":
                b = new Builder(Obsidian, PearlIvory);
                CleavedMonolithBase(b);
                break;
            case "cleavedTop":
                b = new Builder(Obsidian, PearlIvory);
                CleavedMonolithTop(b);
                centerY = true;
                break;
            case "crescentArch":
                b = new Builder(Obsidian, PearlIvory);
                DoubleCrescentArch(b);
                break;
            case "archCore":
                b = new Builder(CyanBright, VioletGlow);
                WarpArchCore(b);
                centerY = true;
                break;
            case "relayBase":
                b = new Builder(Obsidian, PearlIvory);
                HarmonicRelayBase(b);
                break;
            case "relayCore":
                b = new Builder(CyanBright, OrchidRim);
                HarmonicRelayCore(b);
                centerY = true;
                break;
            case "cliff":
                b = new Builder(AbyssRock, BasaltRim);
                TerracedAlienCliff(b, variant, seed);
                break;
            case "boulder":
                b = new Builder(AbyssRock, BasaltRim);
                AngularBasaltBoulder(b, variant, seed);
                break;
            default:
                return null;
        }
        cache[name] = mesh = b.Build(name, centerY);
        return mesh;
    }

    // =========================================================================
    // 1) HELIX STARLIGHT LOTUS TREE (t5_v3_flora_sheet Asset A)
    //    Twisting double-helix dark indigo-teal trunk, flared organic roots,
    //    3 sweeping asymmetrical branches crowned with sculpted 2-tier 3D cupped
    //    cyan-to-amethyst glowing star-lotus blossoms & delicate hanging starlight threads!
    // =========================================================================
    private static void HelixLotusTree(Builder b, int variant, float seed)
    {
        float h = variant == 0 ? 4.30f : 3.55f;
        float dirSign = variant == 0 ? 1f : -1f;

        // Intertwined double-helix sculpted organic trunks!
        for (int strand = 0; strand < 2; strand++)
        {
            const int N = 13;
            var pts = new Vector3[N];
            float pOff = strand * Mathf.PI + seed * 0.5f;
            for (int i = 0; i < N; i++)
            {
                float t = i / (float)(N - 1);
                float twist = pOff + t * Mathf.PI * 2.1f * dirSign;
                float rad = Mathf.Lerp(0.24f, 0.05f, Mathf.Pow(t, 0.75f)) * Mathf.Sin(Mathf.Min(1f, t * 1.15f) * Mathf.PI * 0.85f + 0.25f);
                float swayX = dirSign * 0.24f * Mathf.Sin(t * Mathf.PI);
                pts[i] = new Vector3(swayX + Mathf.Cos(twist) * rad, -0.08f + t * h * 0.66f, Mathf.Sin(twist) * rad * 0.85f);
            }
            b.Tube(8, 0.21f, 0.075f, BarkDark, BarkLight, pts);
        }

        // 6 graceful flared buttress roots gripping the midnight-indigo terrain
        for (int r = 0; r < 6; r++)
        {
            float a = r * Mathf.PI * 2f / 6f + seed * 0.4f;
            float spread = 0.95f + 0.28f * H(seed + r * 2.9f);
            b.Tube(6, 0.14f, 0.025f, BarkDark, BasaltMid, new[]
            {
                new Vector3(Mathf.Cos(a) * 0.18f, 0.62f, Mathf.Sin(a) * 0.18f),
                new Vector3(Mathf.Cos(a) * spread * 0.58f, 0.22f, Mathf.Sin(a) * spread * 0.58f),
                new Vector3(Mathf.Cos(a) * spread, -0.08f, Mathf.Sin(a) * spread),
            });
        }

        // 3 sweeping smooth Bezier curved limbs carrying sculpted glowing star-lotus crowns (ZERO hanging strings!)
        var limbs = new (float az, float reach, float topY, float lotusScale)[]
        {
            (0f + dirSign * 14f,   0.36f, h * 0.98f, 1.14f),
            (-108f * dirSign,      1.26f, h * 0.78f, 0.80f),
            ( 104f * dirSign,      1.18f, h * 0.84f, 0.86f),
        };
        for (int k = 0; k < limbs.Length; k++)
        {
            var lb = limbs[k];
            float a = lb.az * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 p0 = new Vector3(dirSign * 0.12f, h * 0.56f, 0f);
            Vector3 tip = new Vector3(d.x * lb.reach, lb.topY, d.z * lb.reach);
            Vector3 c1 = p0 + d * (lb.reach * 0.28f) + Vector3.up * ((lb.topY - p0.y) * 0.62f);
            Vector3 c2 = p0 + d * (lb.reach * 0.86f) + Vector3.up * ((lb.topY - p0.y) * 0.76f);
            b.Tube(8, 0.115f, 0.048f, BarkMid, BarkLight, Bezier(p0, c1, c2, tip, 12));

            // Sculpted 2-tier cupped alien lotus blossom crown (clean botanical form — ZERO dangling strings!)
            LotusCrown(b, tip, lb.lotusScale * (variant == 0 ? 1f : 0.88f), seed + k * 3.7f);
        }
    }

    // Sculpted 2-tier concave glowing emerald-mint alien lotus blossom (solid faceted jewel heart, ZERO hanging strings!)
    private static void LotusCrown(Builder b, Vector3 center, float s, float seed)
    {
        // Sculpted layered jade calyx cup supporting the lotus smoothly from the branch tip
        b.LatheColored(12, BarkDark, BarkLight, 0.12f, new[]
        {
            new Vector2(0.05f * s, -0.22f * s), new Vector2(0.18f * s, -0.10f * s), new Vector2(0.32f * s, 0.04f * s), new Vector2(0.38f * s, 0.10f * s)
        }, center);

        // Outer tier: 7 lush curved cupped emerald-jade alien lotus petals
        for (int p = 0; p < 7; p++)
        {
            float a = p * Mathf.PI * 2f / 7f + seed;
            SculptedPetal(b, center, a, 1.12f * s, 0.42f * s, 0.38f * s, 0.46f * s, CyanDeep, CyanBright, 0.62f);
        }
        // Inner tier: 6 steeper glowing mint-emerald petals cradling the luminous crystal heart
        for (int p = 0; p < 6; p++)
        {
            float a = (p + 0.5f) * Mathf.PI * 2f / 6f + seed * 0.7f;
            SculptedPetal(b, center + Vector3.up * (0.06f * s), a, 0.74f * s, 0.58f * s, 0.27f * s, 0.34f * s, CyanBright, CyanHot, 0.88f);
        }
        // Solid sculpted glowing alien nectar crystal heart (ZERO thin wire stamens!)
        b.LatheColored(8, CyanBright, StarWhite, 0.98f, new[]
        {
            new Vector2(0.01f * s, 0.04f * s), new Vector2(0.24f * s, 0.18f * s), new Vector2(0.18f * s, 0.34f * s), new Vector2(0.01f * s, 0.46f * s)
        }, center);
    }

    // Curved 3D cupped leaf/petal mesh (5 longitudinal steps x 3 across with natural cup concavity!)
    private static void SculptedPetal(Builder b, Vector3 root, float angle, float len, float rise, float maxW, float curlUp, Color cBase, Color cTip, float glowMax)
    {
        Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        Vector3 side = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle));
        const int Steps = 5;
        var lId = new int[Steps + 1];
        var mId = new int[Steps + 1];
        var rId = new int[Steps + 1];
        for (int j = 0; j <= Steps; j++)
        {
            float u = j / (float)Steps;
            float r = len * Mathf.Pow(u, 0.85f);
            float y = rise * Mathf.Pow(u, 1.35f) + curlUp * Mathf.Sin(u * Mathf.PI) * 0.28f;
            // Broad lotus petal silhouette: narrow base -> lush wide belly -> crisp pointed tip
            float w = maxW * Mathf.Sin(Mathf.Pow(u, 0.72f) * Mathf.PI);
            float cup = w * 0.34f; // upward cup lip on outer edges -> rich 3D form!
            Vector3 pMid = root + dir * r + Vector3.up * y;
            Color col = Color.Lerp(cBase, cTip, Mathf.SmoothStep(0.10f, 0.95f, u));
            float gl = Mathf.Lerp(glowMax * 0.35f, glowMax, u * u);
            mId[j] = b.Add(pMid, col * 0.92f, gl * 0.95f);
            lId[j] = b.Add(pMid - side * w + Vector3.up * cup, col * 1.10f, gl);
            rId[j] = b.Add(pMid + side * w + Vector3.up * cup, col * 1.06f, gl);
        }
        for (int j = 0; j < Steps; j++)
        {
            b.Tri(lId[j], mId[j], mId[j + 1]);
            b.Tri(lId[j], mId[j + 1], lId[j + 1]);
            b.Tri(mId[j], rId[j], rId[j + 1]);
            b.Tri(mId[j], rId[j + 1], mId[j + 1]);
        }
    }

    // =========================================================================
    // 2) LUMINOUS BELL-BLOSSOM ALIEN LANTERN TREE (Redesigned Smooth Bezier Botanical Form)
    //    Silky smooth multi-point Bezier S-curved trunk & weeping arches suspending
    //    lush glowing emerald-mint bell lantern blossoms (ZERO sharp elbows, ZERO dangling strings!)
    // =========================================================================
    private static void BellLanternTree(Builder b, int variant, float seed)
    {
        float h = variant == 0 ? 4.05f : 3.35f;
        float sgn = variant == 0 ? 1f : -1f;

        // Silky 16-segment Cubic Bezier organic trunk arching smoothly over into the hero bell lantern!
        Vector3[] lowerTrunk = Bezier(
            new Vector3(0f, -0.08f, 0f),
            new Vector3(-sgn * 0.28f, h * 0.26f,  0.06f),
            new Vector3(-sgn * 0.34f, h * 0.58f, -0.04f),
            new Vector3( sgn * 0.10f, h * 0.86f,  0.04f), 12);
        Vector3[] upperArch = Bezier(
            new Vector3( sgn * 0.10f, h * 0.86f,  0.04f),
            new Vector3( sgn * 0.52f, h * 1.06f,  0.06f),
            new Vector3( sgn * 1.04f, h * 1.00f,  0.05f),
            new Vector3( sgn * 1.12f, h * 0.72f,  0.04f), 10);
        b.Tube(8, 0.25f, 0.115f, BarkDark, BarkMid, lowerTrunk);
        b.Tube(8, 0.115f, 0.048f, BarkMid, BarkLight, upperArch);

        // 5 smooth flared curved roots anchoring cleanly into the basalt ground
        for (int r = 0; r < 5; r++)
        {
            float a = r * Mathf.PI * 2f / 5f + seed;
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            b.Tube(6, 0.125f, 0.024f, BarkDark, BasaltMid, Bezier(
                new Vector3(0f, 0.44f, 0f),
                d * 0.28f + Vector3.up * 0.28f,
                d * 0.62f + Vector3.up * 0.06f,
                d * 0.90f + Vector3.down * 0.08f, 8));
        }

        // Hero hanging bell-blossom lantern at smooth arch tip
        HangingBellBlossom(b, upperArch[upperArch.Length - 1], 0.88f * (variant == 0 ? 1f : 0.88f), seed);

        // 3 silky smooth Bezier weeping side branches suspending companion glowing bell lanterns (ZERO sharp bends!)
        var sideBells = new (float tTrunk, Vector3 c1Off, Vector3 c2Off, Vector3 tipOff, float sc)[]
        {
            (0.68f, new Vector3(-sgn * 0.44f, 0.48f, -0.14f), new Vector3(-sgn * 0.98f, 0.42f, -0.30f), new Vector3(-sgn * 1.06f, 0.04f, -0.34f), 0.68f),
            (0.46f, new Vector3( sgn * 0.34f, 0.38f,  0.22f), new Vector3( sgn * 0.70f, 0.34f,  0.42f), new Vector3( sgn * 0.74f,-0.02f,  0.46f), 0.56f),
            (0.84f, new Vector3( sgn * 0.24f, 0.30f, -0.28f), new Vector3( sgn * 0.48f, 0.14f, -0.52f), new Vector3( sgn * 0.50f,-0.22f, -0.56f), 0.50f),
        };
        for (int k = 0; k < sideBells.Length; k++)
        {
            var sb = sideBells[k];
            Vector3 p0 = SamplePath(lowerTrunk, sb.tTrunk);
            Vector3[] branch = Bezier(p0, p0 + sb.c1Off, p0 + sb.c2Off, p0 + sb.tipOff, 10);
            b.Tube(7, 0.072f, 0.032f, BarkMid, BarkLight, branch);
            HangingBellBlossom(b, branch[branch.Length - 1], sb.sc * (variant == 0 ? 1f : 0.90f), seed + k * 4.1f);
        }
    }

    // Sculpted downward-hanging 6-petal glowing emerald-mint bell blossom (ZERO dangling strings!)
    private static void HangingBellBlossom(Builder b, Vector3 top, float s, float seed)
    {
        // Smooth organic calyx bell-cap cradling the petals cleanly from the weeping branch tip
        b.LatheColored(10, BarkDark, BarkLight, 0.16f, new[]
        {
            new Vector2(0.05f * s, 0.08f * s), new Vector2(0.18f * s, 0.00f * s), new Vector2(0.32f * s, -0.10f * s), new Vector2(0.36f * s, -0.20f * s)
        }, top);

        // 6 lush curved 3D hanging tulip-bell petals (smooth 7-step curvature!)
        for (int p = 0; p < 6; p++)
        {
            float a = p * Mathf.PI * 2f / 6f + seed;
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 side = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
            const int Steps = 7;
            var lId = new int[Steps + 1];
            var mId = new int[Steps + 1];
            var rId = new int[Steps + 1];
            for (int j = 0; j <= Steps; j++)
            {
                float u = j / (float)Steps;
                float rad = s * (0.14f + 0.44f * Mathf.Sin(u * Mathf.PI * 0.72f) + 0.14f * u * u);
                float yOff = -s * (0.06f + 1.02f * u);
                float w = s * 0.27f * Mathf.Sin(Mathf.Pow(u, 0.65f) * Mathf.PI * 0.96f);
                Vector3 pMid = top + dir * rad + Vector3.up * yOff;
                Color col = Color.Lerp(CyanDeep, CyanBright, Mathf.SmoothStep(0.10f, 0.80f, u));
                col = Color.Lerp(col, CyanHot, Mathf.SmoothStep(0.72f, 1.0f, u) * 0.72f);
                float gl = Mathf.Lerp(0.45f, 0.92f, u);
                mId[j] = b.Add(pMid + dir * (w * 0.20f), col * 1.08f, gl);
                lId[j] = b.Add(pMid - side * w, col * 0.88f, gl * 0.85f);
                rId[j] = b.Add(pMid + side * w, col * 0.94f, gl * 0.85f);
            }
            for (int j = 0; j < Steps; j++)
            {
                b.Tri(lId[j], mId[j + 1], mId[j]);
                b.Tri(lId[j], lId[j + 1], mId[j + 1]);
                b.Tri(mId[j], rId[j + 1], rId[j]);
                b.Tri(mId[j], mId[j + 1], rId[j + 1]);
            }
        }

        // Solid luminous teardrop lantern pearl glowing softly INSIDE the bell cup (ZERO dangling strings!)
        b.LatheColored(10, CyanBright, StarWhite, 1.0f, new[]
        {
            new Vector2(0.01f * s, -0.22f * s),
            new Vector2(0.18f * s, -0.44f * s),
            new Vector2(0.22f * s, -0.64f * s),
            new Vector2(0.13f * s, -0.82f * s),
            new Vector2(0.01f * s, -0.92f * s),
        }, top);
    }

    // =========================================================================
    // 3) ALIEN EMERALD CRYSTAL-AGAVE OUTCROP (Replaces lumpy squiggly spiral worms!)
    //    Crisp faceted basalt rock bed crowned with a sleek radiating rosette of
    //    smooth curved emerald-jade agave blades around a multi-spire crystal geode!
    // =========================================================================
    private static void NautilusSpiralFlora(Builder b, int variant, float seed)
    {
        // Sculpted angular dark-obsidian basalt rock bed
        ChiseledSlab(b, new Vector3(0f, 0f, 0f), 0.96f, 0.28f, 0.82f, seed);
        ChiseledSlab(b, new Vector3(0.42f, 0.02f, 0.14f), 0.56f, 0.22f, 0.50f, seed + 2.1f);

        // 6 graceful sweeping curved alien agave blades radiating outward in a clean botanical rosette!
        int blades = variant == 0 ? 6 : 5;
        for (int s = 0; s < blades; s++)
        {
            float a = s * Mathf.PI * 2f / blades + seed;
            float sc = (s % 2 == 0 ? 1.00f : 0.78f) * (variant == 0 ? 1f : 0.90f);
            SculptedPetal(b, new Vector3(0f, 0.24f, 0f), a, 0.96f * sc, 0.42f * sc, 0.22f * sc, 0.34f * sc, BarkMid, CyanBright, 0.58f);
        }

        // Bold sculpted multi-spire hexagonal alien emerald crystal cluster rising cleanly from the rosette center!
        var shards = new (Vector3 off, Vector3 rot, float r, float h)[]
        {
            (new Vector3( 0.00f, 0.24f,  0.00f), new Vector3(  6f, seed * 20f,       -7f), 0.19f, 1.06f),
            (new Vector3(-0.22f, 0.22f,  0.12f), new Vector3(-16f, seed * 31f + 45f, 22f), 0.14f, 0.74f),
            (new Vector3( 0.24f, 0.22f, -0.10f), new Vector3( 18f, seed * 17f - 38f,-24f), 0.13f, 0.68f),
            (new Vector3( 0.08f, 0.20f,  0.22f), new Vector3( 24f, seed * 11f + 90f, 14f), 0.10f, 0.50f),
            (new Vector3(-0.14f, 0.20f, -0.20f), new Vector3(-22f, seed * 19f - 70f,-16f), 0.10f, 0.46f),
        };
        foreach (var sh in shards)
            b.FacetedPrism(sh.off, Quaternion.Euler(sh.rot), 6, sh.r, sh.h, CyanDeep, CyanHot, 0.92f);
    }

    private static void CrystalCluster(Builder b, Vector3 pos, float s, Color cLo, Color cHi, float seed)
    {
        // 3 asymmetrical sharp hexagonal crystal prisms tilted cleanly at natural mineral angles!
        var shards = new (Vector3 off, Vector3 rot, float r, float h)[]
        {
            (Vector3.zero,                        new Vector3( 8f,  seed * 20f, -10f), 0.16f * s, 0.86f * s),
            (new Vector3(-0.14f * s, -0.04f, 0.08f * s), new Vector3(-16f, seed * 31f + 40f,  22f), 0.11f * s, 0.56f * s),
            (new Vector3( 0.15f * s, -0.04f,-0.06f * s), new Vector3( 18f, seed * 17f - 35f, -24f), 0.10f * s, 0.48f * s),
        };
        foreach (var sh in shards)
        {
            b.FacetedPrism(pos + sh.off, Quaternion.Euler(sh.rot), 6, sh.r, sh.h, cLo, cHi, 0.86f);
        }
    }

    // =========================================================================
    // 4) FLOATING HALLELUJAH SKY-ROCK (t5_v3_flora_sheet Asset D)
    //    Chiseled angular overhanging cliff-island tapering sharply to a craggy bottom
    //    point, split by glowing cyan & amethyst veins + draping vines + top crystal!
    // =========================================================================
    private static void FloatingSkyRock(Builder b, int variant, float seed)
    {
        float sx = variant == 0 ? 1.38f : 1.12f;
        float sy = variant == 0 ? 1.85f : 1.52f;
        float sz = variant == 0 ? 1.24f : 1.05f;

        // Sculpted terraced overhanging Pandora-style sky-island (layered cliff steps -> craggy bottom point, crisp moonlit rim!)
        const int Segs = 10;
        var levels = new (float y, float r, float moss)[]
        {
            (-0.96f, 0.08f, 0.00f),
            (-0.56f, 0.42f, 0.05f),
            (-0.18f, 0.78f, 0.22f),
            ( 0.10f, 0.72f, 0.35f), // carved mid cliff undercut terrace!
            ( 0.34f, 1.06f, 0.72f), // wide overhanging upper cliff plateau!
            ( 0.62f, 1.02f, 0.92f),
            ( 0.74f, 0.88f, 1.00f),
        };
        var rings = new List<int[]>(levels.Length);
        for (int j = 0; j < levels.Length; j++)
        {
            var ring = new int[Segs];
            for (int s = 0; s < Segs; s++)
            {
                float a = s * Mathf.PI * 2f / Segs + seed;
                float jag = 0.78f + 0.25f * Mathf.Abs(Mathf.Cos(a * 2.5f + seed + j * 0.35f)) + 0.12f * Mathf.Sin(a * 5f - seed);
                float r = levels[j].r * jag;
                Color c = Color.Lerp(BasaltDark, Color.Lerp(BasaltRim, Color.Lerp(MossTip, PearlShade, 0.35f), levels[j].moss), j / (float)(levels.Length - 1));
                ring[s] = b.Add(new Vector3(Mathf.Cos(a) * sx * r, levels[j].y * sy, Mathf.Sin(a) * sz * r), c, levels[j].moss * 0.08f);
            }
            rings.Add(ring);
        }
        b.CapRingBottom(rings[0], b.Add(new Vector3(0f, -1.06f * sy, 0f), AbyssRock));
        for (int r = 0; r < rings.Count - 1; r++) b.ConnectRings(rings[r], rings[r + 1]);
        b.CapRing(rings[rings.Count - 1], b.Add(new Vector3(0f, 0.76f * sy, 0f), MossTip));

        // Sculpted luminous alien emerald anti-gravity crystal core nestled cleanly into the tapered underside tip
        // (clean solid geometry — ZERO floating zigzag lines or wire sticks!)
        b.LatheColored(6, CyanDeep, CyanBright, 0.94f, new[]
        {
            new Vector2(0.01f, -1.26f * sy),
            new Vector2(0.24f * sx, -0.96f * sy),
            new Vector2(0.32f * sx, -0.74f * sy),
            new Vector2(0.08f * sx, -0.58f * sy),
        });
        // Subtle recessed glowing emerald energy collar hugging the carved mid-cliff terrace
        b.LatheColored(10, CyanBright, CyanHot, 0.84f, new[]
        {
            new Vector2(0.75f * sx, 0.06f * sy),
            new Vector2(0.79f * sx, 0.11f * sy),
            new Vector2(0.74f * sx, 0.15f * sy),
        });

        // Glowing miniature Alien Emerald-Green crystal cluster crowning the flat top plateau!
        CrystalCluster(b, new Vector3(0.14f, 0.72f * sy, -0.08f), 0.78f, CyanDeep, CyanHot, seed + 3.1f);
    }

    // =========================================================================
    // 5) DIAGONALLY-CLEAVED ANTI-GRAVITY MONOLITH (t5_v3_arch_sheet Asset A)
    //    Sleek faceted obsidian & brushed pearl-ivory spire sliced at a 32-deg
    //    diagonal fault-line, with floating upper shard & 2 slim tilted gold/cyan orbital rings!
    // =========================================================================
    private static void CleavedMonolithBase(Builder b)
    {
        // Stepped beveled obsidian & warm pearl-ivory hexagonal plinth
        b.LatheColored(6, Obsidian, SlateDark, 0f, new[]
        {
            new Vector2(1.06f, 0.00f), new Vector2(1.02f, 0.16f), new Vector2(0.86f, 0.22f), new Vector2(0.01f, 0.23f)
        });
        b.LatheColored(6, PearlShade, PearlIvory, 0.06f, new[]
        {
            new Vector2(0.84f, 0.22f), new Vector2(0.80f, 0.36f), new Vector2(0.68f, 0.44f), new Vector2(0.01f, 0.45f)
        });
        b.LatheColored(6, CyanDeep, CyanBright, 0.88f, new[]
        {
            new Vector2(0.87f, 0.21f), new Vector2(0.88f, 0.24f), new Vector2(0.83f, 0.26f)
        });

        // Lower beveled asymmetrical 6-sided monolith body rising to an OBLIQUE 32-degree glowing plasma fault cut!
        // x < 0 = chiseled dark obsidian flank; x > 0 = brushed gunmetal-titanium flank!
        Vector2[] hex =
        {
            new Vector2(-0.62f,  0.00f), // 0: left spine (obsidian)
            new Vector2(-0.34f, -0.50f), // 1: front-left
            new Vector2( 0.34f, -0.46f), // 2: front-right (gunmetal)
            new Vector2( 0.58f,  0.00f), // 3: right spine (gunmetal)
            new Vector2( 0.34f,  0.46f), // 4: back-right
            new Vector2(-0.34f,  0.50f), // 5: back-left
        };
        float CutY(float x) => 1.56f + x * 0.58f; // crisp 30-deg diagonal cleave rising from left to right!

        var botRing = new int[6];
        var midRing = new int[6];
        var cutRing = new int[6];
        var glowRing = new int[6];
        for (int s = 0; s < 6; s++)
        {
            bool pearl = hex[s].x > 0f;
            Color cBot = pearl ? PearlShade : Obsidian;
            Color cTop = pearl ? PearlIvory : SlateDark;
            botRing[s]  = b.Add(new Vector3(hex[s].x * 0.92f, 0.42f, hex[s].y * 0.92f), cBot);
            midRing[s]  = b.Add(new Vector3(hex[s].x * 1.06f, 0.98f, hex[s].y * 1.06f), cTop);
            cutRing[s]  = b.Add(new Vector3(hex[s].x * 0.96f, CutY(hex[s].x * 0.96f), hex[s].y * 0.96f), cTop);
            glowRing[s] = b.Add(new Vector3(hex[s].x * 0.91f, CutY(hex[s].x * 0.96f) + 0.02f, hex[s].y * 0.91f), CyanBright, 0.96f);
        }
        b.ConnectRings(botRing, midRing);
        b.ConnectRings(midRing, cutRing);
        int cutCenter = b.Add(new Vector3(0f, CutY(0f) + 0.04f, 0f), StarWhite, 1.0f);
        b.CapRing(glowRing, cutCenter);

        // Glowing emerald diagonal plasma seam channel inlaid across the front armor face
        b.Tube(4, 0.024f, 0.024f, CyanBright, CyanHot, new[]
        {
            new Vector3(-0.36f, 0.96f, -0.52f),
            new Vector3( 0.36f, 1.24f, -0.48f),
        }, 0.92f);
    }

    private static void CleavedMonolithTop(Builder b)
    {
        // Floating upper cleaved monolith shard matching the exact 30-deg diagonal plasma cut, tapering into a sharp oblique peak!
        Vector2[] hex =
        {
            new Vector2(-0.62f,  0.00f),
            new Vector2(-0.34f, -0.50f),
            new Vector2( 0.34f, -0.46f),
            new Vector2( 0.58f,  0.00f),
            new Vector2( 0.34f,  0.46f),
            new Vector2(-0.34f,  0.50f),
        };
        float CutY(float x) => -0.95f + x * 0.58f;

        var glowRing = new int[6];
        var botRing  = new int[6];
        var shldRing = new int[6];
        var tipRing  = new int[6];
        for (int s = 0; s < 6; s++)
        {
            bool pearl = hex[s].x > 0f;
            Color cMid = pearl ? PearlShade : Obsidian;
            Color cHi  = pearl ? PearlIvory : SlateDark;
            float cx = hex[s].x * 0.96f, cz = hex[s].y * 0.96f;
            glowRing[s] = b.Add(new Vector3(cx * 0.92f, CutY(cx) - 0.02f, cz * 0.92f), VioletGlow, 0.96f);
            botRing[s]  = b.Add(new Vector3(cx, CutY(cx), cz), cMid);
            shldRing[s] = b.Add(new Vector3(hex[s].x * 0.78f, 0.65f, hex[s].y * 0.78f), cHi);
            tipRing[s]  = b.Add(new Vector3(hex[s].x * 0.24f + 0.08f, 1.72f + hex[s].x * 0.42f, hex[s].y * 0.24f), cHi);
        }
        int cutCenter = b.Add(new Vector3(0f, CutY(0f) - 0.04f, 0f), CyanHot, 1.0f);
        b.CapRingBottom(glowRing, cutCenter);
        b.ConnectRings(botRing, shldRing);
        b.ConnectRings(shldRing, tipRing);
        b.CapRing(tipRing, b.Add(new Vector3(0.14f, 1.94f, 0f), PearlIvory, 0.14f));

        // Crisp glowing emerald conduit spine inlaid along the upper obsidian-titanium face
        b.Tube(4, 0.024f, 0.016f, CyanBright, CyanHot, new[]
        {
            new Vector3(0.02f, CutY(0f) + 0.08f, -0.49f),
            new Vector3(0.04f, 0.65f, -0.39f),
            new Vector3(0.10f, 1.66f, -0.14f),
        }, 0.90f);

        // Bold sculpted levitating emerald anti-gravity crystal core + 3 solid floating obsidian-titanium monolith splinters!
        b.LatheColored(6, CyanBright, StarWhite, 0.98f, new[]
        {
            new Vector2(0.01f, -1.52f), new Vector2(0.26f, -1.24f), new Vector2(0.30f, -1.14f), new Vector2(0.24f, -1.04f), new Vector2(0.01f, -0.78f)
        });
        for (int k = 0; k < 3; k++)
        {
            float a = (k * 120f + 25f) * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Cos(a) * 0.90f, -1.12f + (k - 1) * 0.14f, Mathf.Sin(a) * 0.86f);
            Quaternion rot = Quaternion.Euler(14f * (k - 1), -a * Mathf.Rad2Deg, -18f + k * 14f);
            FloatingShard(b, pos, rot, 0.14f, 0.34f, 0.10f, Obsidian, PearlIvory, CyanBright);
        }
    }

    // =========================================================================
    // 6) ARMORED HEXAGONAL ALIEN WARP GATE MONUMENT (`t5_v7_xeno_monuments_lamp` Asset C)
    //    Massive chunky beveled obsidian-black & gunmetal interstellar Stargate frame
    //    with recessed blazing emerald inner conduits & armored joint clamps — ZERO thin gold horns!
    // =========================================================================
    private static void DoubleCrescentArch(Builder b)
    {
        // Heavy 3-step beveled octagonal obsidian & dark-titanium platform dais
        b.LatheColored(8, Obsidian, SlateDark, 0f, new[]
        {
            new Vector2(2.05f, 0.00f), new Vector2(1.98f, 0.16f), new Vector2(1.82f, 0.22f), new Vector2(0.01f, 0.23f)
        });
        b.LatheColored(8, SlateDark, PearlShade, 0.04f, new[]
        {
            new Vector2(1.76f, 0.22f), new Vector2(1.70f, 0.36f), new Vector2(1.56f, 0.42f), new Vector2(0.01f, 0.43f)
        });
        // Glowing emerald plasma threshold bar set cleanly into the platform base
        b.Block(new Vector3(0f, 0.42f, 0f), new Vector3(1.80f, 0.05f, 0.46f), CyanBright, CyanHot, 0.96f);

        // Massive 8-segment Armored Hexagonal/Octagonal Stargate Ring Frame in the XY plane!
        Vector3 center = new Vector3(0f, 2.08f, 0f);
        const int Segs = 8;
        float rIn = 1.18f, rOut = 1.76f, halfD = 0.31f;
        var rings = new List<int[]>(Segs + 1);
        for (int i = 0; i <= Segs; i++)
        {
            // Start slightly rotated (22.5 deg) so top & bottom edges are flat monumental horizontal lintels!
            float a = (i * 360f / Segs + 22.5f) * Mathf.Deg2Rad;
            Vector3 rad = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            float bevel = 0.08f;
            var ring = new int[8];
            // 8-point chamfered dark obsidian-gunmetal armor cross-section with blazing recessed emerald inner trench!
            ring[0] = b.Add(center + rad * (rIn - 0.02f) + new Vector3(0f, 0f, -halfD * 0.42f), CyanHot,    0.98f);
            ring[1] = b.Add(center + rad * (rIn + 0.09f) + new Vector3(0f, 0f, -halfD),         SlateDark,  0.08f);
            ring[2] = b.Add(center + rad * (rOut - bevel) + new Vector3(0f, 0f, -halfD),        PearlShade, 0.06f);
            ring[3] = b.Add(center + rad * rOut           + new Vector3(0f, 0f, -halfD * 0.62f),SlateDark,  0.04f);
            ring[4] = b.Add(center + rad * rOut           + new Vector3(0f, 0f,  halfD * 0.62f),Obsidian,   0.02f);
            ring[5] = b.Add(center + rad * (rOut - bevel) + new Vector3(0f, 0f,  halfD),        SlateDark,  0.04f);
            ring[6] = b.Add(center + rad * (rIn + 0.09f)  + new Vector3(0f, 0f,  halfD),        SlateDark,  0.08f);
            ring[7] = b.Add(center + rad * (rIn - 0.02f)  + new Vector3(0f, 0f,  halfD * 0.42f),CyanHot,    0.98f);
            rings.Add(ring);
        }
        for (int i = 0; i < Segs; i++) b.ConnectRings(rings[i], rings[i + 1]);

        // 6 chunky beveled armored joint clamps bolted around the upper/side Stargate segments!
        for (int i = 0; i < Segs; i++)
        {
            float a = (i * 360f / Segs + 22.5f) * Mathf.Deg2Rad;
            Vector3 rad = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            Vector3 p = center + rad * ((rIn + rOut) * 0.50f);
            if (p.y < 0.72f) continue; // skip bottom clamps buried inside the dais
            OrientedBox(b, p, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg), new Vector3(0.68f, 0.24f, 0.74f), Obsidian, PearlIvory, 0.08f);
        }
    }

    // Spinning & levitating Armored Hexagonal Alien Warp Aperture Frame + Blazing Emerald Plasma Vortex Core!
    private static void WarpArchCore(Builder b)
    {
        // Armored hexagonal obsidian-titanium aperture frame ring (XY plane)
        const int Sides = 6;
        float rIn = 0.56f, rOut = 0.75f, halfD = 0.11f;
        var rings = new List<int[]>(Sides + 1);
        for (int i = 0; i <= Sides; i++)
        {
            float a = (i * 60f) * Mathf.Deg2Rad;
            Vector3 rad = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            var ring = new int[6];
            ring[0] = b.Add(rad * rIn  + new Vector3(0f, 0f, -halfD * 0.55f), CyanHot,    0.96f);
            ring[1] = b.Add(rad * rOut + new Vector3(0f, 0f, -halfD),         PearlIvory, 0.12f);
            ring[2] = b.Add(rad * (rOut + 0.04f),                             Obsidian,   0.04f);
            ring[3] = b.Add(rad * rOut + new Vector3(0f, 0f,  halfD),         SlateDark,  0.08f);
            ring[4] = b.Add(rad * rIn  + new Vector3(0f, 0f,  halfD * 0.55f), CyanHot,    0.96f);
            ring[5] = b.Add(rad * (rIn - 0.03f),                              StarWhite,  1.00f);
            rings.Add(ring);
        }
        for (int i = 0; i < Sides; i++) b.ConnectRings(rings[i], rings[i + 1]);

        // 6 chunky beveled armored corner clamp blocks studded symmetrically around the floating hexagonal ring!
        for (int i = 0; i < Sides; i++)
        {
            float a = (i * 60f) * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Cos(a) * 0.76f, Mathf.Sin(a) * 0.76f, 0f);
            OrientedBox(b, p, Quaternion.Euler(0f, 0f, i * 60f), new Vector3(0.24f, 0.18f, 0.28f), Obsidian, PearlIvory, 0.10f);
        }

        // Blazing double-sided alien emerald-to-white swirling plasma vortex disc inside the hexagonal aperture!
        var midF = new int[12]; var outerF = new int[12];
        var midB = new int[12]; var outerB = new int[12];
        int ctrF = b.Add(new Vector3(0f, 0f, -0.04f), StarWhite, 1.0f);
        int ctrB = b.Add(new Vector3(0f, 0f,  0.04f), StarWhite, 1.0f);
        for (int s = 0; s < 12; s++)
        {
            float a = s * Mathf.PI * 2f / 12f;
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            Color cMid = (s % 2 == 0) ? CyanHot : CyanBright;
            Color cOut = (s % 2 == 0) ? CyanBright : CyanDeep;
            midF[s]   = b.Add(new Vector3(ca * 0.30f, sa * 0.30f, -0.03f), cMid, 0.98f);
            outerF[s] = b.Add(new Vector3(ca * 0.58f, sa * 0.58f, -0.02f), cOut, 0.92f);
            midB[s]   = b.Add(new Vector3(ca * 0.30f, sa * 0.30f,  0.03f), cMid, 0.98f);
            outerB[s] = b.Add(new Vector3(ca * 0.58f, sa * 0.58f,  0.02f), cOut, 0.92f);
        }
        b.CapRing(midF, ctrF);
        b.ConnectRings(outerF, midF);
        b.CapRingBottom(midB, ctrB);
        b.ConnectRings(midB, outerB);
    }

    // =========================================================================
    // 7) FLOATING ALIEN PYRAMID REACTOR MONUMENT (`t5_v7_xeno_monuments_lamp` Asset B)
    //    Monumental stepped obsidian-black & gunmetal alien ziggurat reactor base with
    //    recessed glowing emerald circuit channels + 4 armored ramp buttresses,
    //    topped by 3 disconnected floating beveled pyramid armor tiers that SPIN & LEVITATE!
    // =========================================================================
    private static void HarmonicRelayBase(Builder b)
    {
        // Stepped 4-sided armored obsidian & gunmetal ziggurat base with glowing emerald horizontal plasma channel!
        PyramidFrustum(b, 0.00f, 0.38f, 1.72f, 1.58f, Obsidian,   SlateDark,  0.02f);
        PyramidFrustum(b, 0.36f, 0.62f, 1.56f, 1.42f, SlateDark,  PearlShade, 0.06f);
        // Blazing recessed horizontal alien emerald energy circuit band around all 4 pyramid faces!
        PyramidFrustum(b, 0.60f, 0.78f, 1.38f, 1.32f, CyanBright, CyanHot,    0.98f);
        // Upper beveled armor terrace of the grounded reactor base
        PyramidFrustum(b, 0.76f, 1.34f, 1.36f, 1.02f, Obsidian,   PearlIvory, 0.08f);
        // Blazing emerald-white central reactor emitter well on top of the ziggurat base
        PyramidFrustum(b, 1.32f, 1.40f, 0.74f, 0.62f, CyanBright, StarWhite,  1.00f);

        // 4 chunky angled obsidian-titanium armored buttress ramps climbing all 4 faces (bridging over the emerald channel!)
        for (int k = 0; k < 4; k++)
        {
            float deg = k * 90f;
            float a = deg * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            // Sloped solid buttress ramp centered on each face
            OrientedBox(b, d * 1.12f + Vector3.up * 0.68f,
                Quaternion.Euler(0f, -deg, 24f),
                new Vector3(0.32f, 1.42f, 0.44f), Obsidian, PearlIvory, 0.08f);
        }
    }

    private static void HarmonicRelayCore(Builder b)
    {
        // 3 disconnected, beveled floating obsidian-titanium pyramid armor tiers with blazing emerald plasma cores
        // glowing in the open anti-gravity gaps between every tier — spins & bobs majestically in 3D!

        // Plasma core 1 (glowing beneath floating Tier 1)
        PyramidFrustum(b, -1.26f, -0.92f, 0.50f, 0.56f, CyanBright, StarWhite, 1.00f);
        // Floating Tier 1: wide beveled obsidian-titanium pyramid frustum
        PyramidFrustum(b, -0.96f, -0.34f, 1.06f, 0.78f, Obsidian,   PearlIvory, 0.10f);
        PyramidFrustum(b, -0.36f, -0.30f, 0.64f, 0.56f, CyanBright, CyanHot,    0.96f);

        // Plasma core 2 (glowing between Tier 1 & Tier 2)
        PyramidFrustum(b, -0.32f, -0.02f, 0.40f, 0.44f, CyanBright, StarWhite, 1.00f);
        // Floating Tier 2: mid beveled gunmetal-titanium pyramid frustum
        PyramidFrustum(b, -0.06f,  0.48f, 0.76f, 0.50f, SlateDark,  PearlIvory, 0.12f);
        PyramidFrustum(b,  0.46f,  0.52f, 0.38f, 0.32f, CyanBright, CyanHot,    0.96f);

        // Plasma core 3 (glowing beneath the apex capstone pyramid)
        PyramidFrustum(b,  0.50f,  0.76f, 0.28f, 0.30f, CyanBright, StarWhite, 1.00f);
        // Floating Tier 3: razor-sharp 4-sided obsidian-titanium floating apex pyramid capstone!
        PyramidFrustum(b,  0.72f,  1.54f, 0.52f, 0.01f, Obsidian,   PearlIvory, 0.14f);
    }

    // Crisp 4-sided beveled alien pyramid frustum (aligned on X/Z faces at 45-deg corners, capped top & bottom!)
    private static void PyramidFrustum(Builder b, float y0, float y1, float r0, float r1, Color cBot, Color cTop, float glow)
    {
        var bot = new int[4];
        var top = new int[4];
        for (int s = 0; s < 4; s++)
        {
            float a = (s * 90f + 45f) * Mathf.Deg2Rad;
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            bot[s] = b.Add(new Vector3(ca * r0, y0, sa * r0), cBot, glow * 0.88f);
            top[s] = b.Add(new Vector3(ca * r1, y1, sa * r1), cTop, glow);
        }
        b.ConnectRings(bot, top);
        b.CapRingBottom(bot, b.Add(new Vector3(0f, y0, 0f), cBot, glow * 0.85f));
        b.CapRing(top, b.Add(new Vector3(0f, y1, 0f), cTop, glow));
    }

    // Solid oriented armored box helper (used for Stargate clamps & Pyramid Reactor buttresses)
    private static void OrientedBox(Builder b, Vector3 center, Quaternion rot, Vector3 size, Color cBot, Color cTop, float glow)
    {
        Vector3 h = size * 0.5f;
        Vector3 P(float x, float y, float z) => center + rot * new Vector3(x * h.x, y * h.y, z * h.z);
        b.Face(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), cBot, glow);
        b.Face(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), cBot, glow);
        b.Face(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), cBot, glow);
        b.Face(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), cBot, glow);
        b.Face(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), cTop, glow);
        b.Face(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), cBot, glow);
    }

    // =========================================================================
    // 8) CHISELED TERRACED ALIEN CANYON CLIFFS & ANGULAR INDIGO BASALT BOULDERS
    // =========================================================================
    private static void TerracedAlienCliff(Builder b, int variant, float seed)
    {
        const int Segs = 10, Tiers = 6;
        float h = variant == 0 ? 3.40f : 2.65f;
        float baseR = variant == 0 ? 1.52f : 1.24f;
        var rings = new List<int[]>(Tiers);
        for (int j = 0; j < Tiers; j++)
        {
            float t = j / (float)(Tiers - 1);
            float stepR = baseR * Mathf.Lerp(1.06f, 0.30f, Mathf.Pow(t, 0.84f));
            float y = -0.14f + t * h;
            var ring = new int[Segs];
            for (int s = 0; s < Segs; s++)
            {
                float a = s * Mathf.PI * 2f / Segs + seed;
                float jag = 0.78f + 0.24f * Mathf.Abs(Mathf.Cos(a * 2.5f + seed)) + 0.12f * Mathf.Sin(a * 5f - seed + t * 2.2f);
                Color col = Color.Lerp(AbyssRock, Color.Lerp(BasaltMid, BasaltRim, t), Mathf.SmoothStep(0.05f, 0.95f, t));
                ring[s] = b.Add(new Vector3(Mathf.Cos(a) * stepR * jag, y, Mathf.Sin(a) * stepR * jag * 0.86f), col);
            }
            rings.Add(ring);
        }
        for (int r = 0; r < rings.Count - 1; r++) b.ConnectRings(rings[r], rings[r + 1]);
        b.CapRing(rings[rings.Count - 1], b.Add(new Vector3(0f, h + 0.08f, 0f), BasaltRim));
        // Clean terraced obsidian-jade basalt strata (ZERO floating wireframe vein lines!)
        CrystalCluster(b, new Vector3(-0.18f, h * 0.92f, -0.14f), 0.52f, CyanDeep, CyanBright, seed + 2.7f);
    }

    private static void AngularBasaltBoulder(Builder b, int variant, float seed)
    {
        float sx = variant == 0 ? 1.28f : variant == 1 ? 0.96f : 1.50f;
        float sy = variant == 0 ? 0.52f : variant == 1 ? 0.72f : 0.40f;
        float sz = variant == 0 ? 1.08f : variant == 1 ? 0.92f : 1.26f;
        ChiseledSlab(b, Vector3.zero, sx, sy, sz, seed);
    }

    // Crisp angular chiseled stone slab helper (faceted natural basalt shelf, NEVER round blobs!)
    private static void ChiseledSlab(Builder b, Vector3 center, float sx, float sy, float sz, float seed)
    {
        const int Segs = 8;
        var bot = new int[Segs];
        var mid = new int[Segs];
        var top = new int[Segs];
        for (int s = 0; s < Segs; s++)
        {
            float a = s * Mathf.PI * 2f / Segs + seed;
            float jag = 0.78f + 0.28f * Mathf.Abs(Mathf.Cos(a * 2f + seed * 1.3f)) + 0.12f * Mathf.Sin(a * 3f - seed);
            float cx = Mathf.Cos(a) * sx * jag;
            float cz = Mathf.Sin(a) * sz * jag;
            bot[s] = b.Add(center + new Vector3(cx * 1.04f, -0.14f, cz * 1.04f), AbyssRock);
            mid[s] = b.Add(center + new Vector3(cx * 0.96f,  sy * 0.68f, cz * 0.96f), BasaltMid);
            top[s] = b.Add(center + new Vector3(cx * 0.78f,  sy, cz * 0.78f), BasaltRim);
        }
        b.ConnectRings(bot, mid);
        b.ConnectRings(mid, top);
        b.CapRing(top, b.Add(center + new Vector3(0f, sy + 0.04f, 0f), MossTip));
    }

    // Smooth Cubic Bezier curve sampler for silky organic tree trunks & weeping limbs (ZERO sharp bent-pipe elbows!)
    private static Vector3[] Bezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, int segs)
    {
        var pts = new Vector3[segs + 1];
        for (int i = 0; i <= segs; i++)
        {
            float t = i / (float)segs;
            float u = 1f - t;
            pts[i] = u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
        }
        return pts;
    }

    // Solid sculpted beveled diamond-profile floating architectural shard/fin (replaces skinny bent wire rings!)
    private static void FloatingShard(Builder b, Vector3 center, Quaternion rot, float rx, float ry, float rz, Color cOuter, Color cTrim, Color cInnerGlow)
    {
        Vector3 P(float x, float y, float z) => center + rot * new Vector3(x, y, z);
        int top = b.Add(P(0f,  ry, 0f), cTrim, 0.28f);
        int bot = b.Add(P(0f, -ry, 0f), cOuter, 0.06f);
        var ring = new int[4];
        ring[0] = b.Add(P(-rx, 0f,  0f), cInnerGlow, 0.92f); // glowing emerald inner edge facing the crystal!
        ring[1] = b.Add(P( 0f, 0f, -rz), cTrim, 0.24f);      // crisp gold chamfer flank
        ring[2] = b.Add(P( rx, 0f,  0f), cOuter, 0.06f);     // obsidian outer spine
        ring[3] = b.Add(P( 0f, 0f,  rz), cTrim, 0.24f);
        b.CapRing(ring, top);
        b.CapRingBottom(ring, bot);
    }

    private static Vector3 SamplePath(Vector3[] pts, float t)
    {
        float f = Mathf.Clamp01(t) * (pts.Length - 1);
        int i = Mathf.Min(pts.Length - 2, Mathf.FloorToInt(f));
        return Vector3.Lerp(pts[i], pts[i + 1], f - i);
    }

    // ---------- welded smooth/faceted builder ----------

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

        public void Tri(int a, int b2, int c) { t.Add(a); t.Add(b2); t.Add(c); }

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

        public void LatheColored(int sides, Color cLow, Color cHigh, float glow, Vector2[] prof, Vector3 offset = default)
        {
            var rings = new List<int[]>(prof.Length);
            for (int j = 0; j < prof.Length; j++)
            {
                Color col = Color.Lerp(cLow, cHigh, j / (float)Mathf.Max(1, prof.Length - 1));
                var ring = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    ring[s] = Add(offset + new Vector3(Mathf.Cos(a) * prof[j].x, prof[j].y, Mathf.Sin(a) * prof[j].x), col, glow);
                }
                rings.Add(ring);
            }
            for (int r = 0; r < rings.Count - 1; r++) ConnectRings(rings[r], rings[r + 1]);
        }

        public void OctaSpark(Vector3 c, float r, Color cTop, Color cMid, float glow)
        {
            int top = Add(c + Vector3.up * (r * 1.35f), cTop, glow);
            int bot = Add(c - Vector3.up * (r * 1.35f), cMid, glow);
            var ring = new int[4];
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                ring[i] = Add(c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), cMid, glow);
            }
            CapRing(ring, top);
            CapRingBottom(ring, bot);
        }

        public void FacetedPrism(Vector3 origin, Quaternion rot, int sides, float rad, float h, Color cLo, Color cHi, float glow)
        {
            var bot = new int[sides];
            var shl = new int[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                Vector3 d = new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad);
                bot[s] = Add(origin + rot * d, cLo, glow * 0.55f);
                shl[s] = Add(origin + rot * (d * 0.86f + Vector3.up * (h * 0.72f)), Color.Lerp(cLo, cHi, 0.72f), glow * 0.90f);
            }
            int tip = Add(origin + rot * (Vector3.up * h), cHi, glow);
            ConnectRings(bot, shl);
            CapRing(shl, tip);
        }

        public void TiltedRing(Vector3 center, float radius, float tubeR, Quaternion rot, Color c0, Color c1, float glow, int segs)
        {
            var pts = new Vector3[segs + 1];
            for (int i = 0; i <= segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                pts[i] = center + rot * new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            }
            Tube(5, tubeR, tubeR, c0, c1, pts, glow);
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
            var mesh = new Mesh { name = "Alien " + name, vertices = verts, colors = colors, triangles = t.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
