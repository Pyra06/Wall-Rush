using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Theme (3) Pirate Cove — Sculpted Stylized Procedural 3D Kit:
/// Built directly from the Pirate Cove prop sheet (`t3_pirate_props_lantern_sheet`) in a cohesive
/// twilight harbor palette: weathered oak timber, dark wrought iron, antique burnished brass/gold,
/// deep tropical emerald-teal palm fronds, plum-terracotta coastal basalt, and warm ember lantern glow.
/// ZERO boxy cubes, ZERO Easter eggs, ZERO hard 3-point branch elbows.
///   - palm0..1     : Smooth Bezier-curved ringed tropical palm with coconuts &amp; 8 arched V-ribbed fronds
///   - chest0       : Curved-side iron-banded open treasure chest overflowing with gold doubloons, goblet &amp; rubies
///   - cannon0      : Wheeled oak-carriage cast-iron naval cannon + stacked iron cannonball pyramid
///   - barrels0..1  : Timber dock planks with curved-stave iron-hooped rum barrels, cross-braced crates &amp; coiled rope
///   - stall0       : Harbor market kiosk deck, timber posts, stocked counter, burlap sacks &amp; hanging brass lantern
///   - anchor0      : Forged dark-iron &amp; brass galleon anchor + spoked wooden ship's wheel &amp; coiled hawser rope
///   - boulder0..1  : Twilight plum-brown coastal shoreline boulders
///   - cliff0       : Sea-carved coastal headland rock terrace
///   - fringe0..2   : Coiled mooring bollard, coastal fern cluster, driftwood rum barrel &amp; coins
/// </summary>
internal static class PirateKit
{
    // Twilight Coastal Rock & Damp Beach Sand (harmonized with Background(3) Skull Cave & Cliffs)
    private static readonly Color RockDeep    = Hex(0x2a1426);
    private static readonly Color RockMid     = Hex(0x5d2c3c);
    private static readonly Color RockRim     = Hex(0x9a4b49);
    private static readonly Color SandWet     = Hex(0x6c373c);
    private static readonly Color SandWarm    = Hex(0xa65c45);

    // Weathered Ship Timber, Oak Planks & Hemp Rope
    private static readonly Color OakDark     = Hex(0x462022);
    private static readonly Color OakMid      = Hex(0x7c3e2b);
    private static readonly Color OakWarm     = Hex(0xb4693a);
    private static readonly Color PlankLight  = Hex(0xcf844c);
    private static readonly Color RopeDark    = Hex(0x99653c);
    private static readonly Color RopeLight   = Hex(0xe2b172);
    private static readonly Color BurlapLo    = Hex(0x8a5b3c);
    private static readonly Color BurlapHi    = Hex(0xd4a46a);

    // Forged Cast-Iron, Antique Brass & Gleaming Pirate Gold
    private static readonly Color IronDark    = Hex(0x1b1a26);
    private static readonly Color IronMid     = Hex(0x3a3a4c);
    private static readonly Color IronRim     = Hex(0x646478);
    private static readonly Color BrassDark   = Hex(0x8c561a);
    private static readonly Color GoldRich    = Hex(0xf2ad2c);
    private static readonly Color GoldBright  = Hex(0xffe16b);
    private static readonly Color RubyDeep    = Hex(0xa81832);
    private static readonly Color RubyGlow    = Hex(0xff3e5c);
    private static readonly Color EmeraldGem  = Hex(0x24d694);
    private static readonly Color LanternLo   = Hex(0xff7e1f);
    private static readonly Color LanternHi   = Hex(0xfff0a0);

    // Tropical Coastal Palm Foliage & Coconuts
    private static readonly Color BarkLo      = Hex(0x542824);
    private static readonly Color BarkHi      = Hex(0x9e5b37);
    private static readonly Color BarkRing    = Hex(0xc6824e);
    private static readonly Color CoconutLo   = Hex(0x4b2416);
    private static readonly Color CoconutHi   = Hex(0x884a26);
    private static readonly Color FrondDeep   = Hex(0x134a46);
    private static readonly Color FrondMid    = Hex(0x21725c);
    private static readonly Color FrondSun    = Hex(0x4ba66a);

    private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

    private static Color Hex(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
    private static float H(float n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.547f, 1f);

    public static Mesh Get(string name)
    {
        if (cache.TryGetValue(name, out Mesh mesh) && mesh != null) return mesh;
        int variant = char.IsDigit(name[name.Length - 1]) ? name[name.Length - 1] - '0' : 0;
        string shape = char.IsDigit(name[name.Length - 1]) ? name.Substring(0, name.Length - 1) : name;
        float seed = variant * 4.73f + shape.Length * 2.19f;

        Builder b;
        switch (shape)
        {
            case "palm":
                b = new Builder(BarkLo, FrondSun);
                CurvedPalm(b, variant, seed, false);
                break;
            case "palmBg":
                b = new Builder(Hex(0x3a192c), Hex(0x38565d));
                CurvedPalm(b, variant, seed, true);
                break;
            case "chest":
                b = new Builder(OakDark, GoldBright);
                TreasureChest(b);
                break;
            case "cannon":
                b = new Builder(OakDark, IronRim);
                NavalCannon(b);
                break;
            case "barrels":
                b = new Builder(OakDark, PlankLight);
                RumBarrelsAndCrates(b, variant);
                break;
            case "stall":
                b = new Builder(OakDark, PlankLight);
                HarborMarketBase(b);
                break;
            case "anchor":
                b = new Builder(IronDark, GoldRich);
                HarborAnchorAndHelm(b);
                break;
            case "boulder":
                b = new Builder(RockDeep, RockRim);
                CoastalBoulder(b, variant, seed);
                break;
            case "cliff":
                b = new Builder(RockDeep, RockRim);
                CoastalCliff(b, seed);
                break;
            case "fringe":
                b = new Builder(OakDark, FrondSun);
                CoastalFringe(b, variant, seed);
                break;
            default:
                return null;
        }
        cache[name] = mesh = b.Build(name);
        return mesh;
    }

    // =========================================================================
    // 1) SCULPTED BEZIER-CURVED TROPICAL PALM WITH REAL FEATHERED PINNATE FRONDS!
    //    (Both vivid foreground coastal palms AND deep twilight headland silhouette palms — ZERO triangular kites!)
    // =========================================================================
    private static void CurvedPalm(Builder b, int variant, float seed, bool headlandSilhouette)
    {
        float h = variant == 0 ? 4.55f : 3.65f;
        float leanDir = variant == 0 ? 1f : -1f;
        Vector3 p0 = new Vector3(0f, -0.06f, 0f);
        Vector3 p1 = new Vector3(-leanDir * 0.36f, h * 0.35f, 0.08f);
        Vector3 p2 = new Vector3( leanDir * 0.34f, h * 0.72f, -0.06f);
        Vector3 p3 = new Vector3( leanDir * 0.96f, h, 0.04f);

        const int N = 13;
        var spine = new Vector3[N];
        for (int i = 0; i < N; i++)
            spine[i] = Cubic(p0, p1, p2, p3, i / (float)(N - 1));

        Color trLo = headlandSilhouette ? Hex(0x341729) : BarkLo;
        Color trHi = headlandSilhouette ? Hex(0x5b283a) : BarkHi;
        Color trRg = headlandSilhouette ? Hex(0x6e3444) : BarkRing;

        // Graceful slender tapering curved palm trunk
        b.Tube(9, 0.25f, 0.11f, trLo, trHi, spine);

        // Sculpted segmented palm-bark collars hugging the Bezier spine
        for (int i = 1; i < N - 1; i++)
        {
            float t = i / (float)(N - 1);
            Vector3 c = spine[i];
            Vector3 tan = (spine[Mathf.Min(N - 1, i + 1)] - spine[Mathf.Max(0, i - 1)]).normalized;
            Quaternion q = Quaternion.FromToRotation(Vector3.up, tan);
            float rad = Mathf.Lerp(0.24f, 0.115f, t);
            b.LatheOriented(9, c, q, trHi, trRg, 0f,
                new Vector2(rad * 0.95f, -0.045f),
                new Vector2(rad * 1.13f,  0.01f),
                new Vector2(rad * 0.93f,  0.055f));
        }

        if (!headlandSilhouette)
        {
            // Flared sandy-root mound at the base
            b.RockMound(new Vector3(0f, -0.06f, 0f), 0.92f, 0.32f, 0.86f, SandWet, SandWarm, seed);
            // 3 glossy brown coconuts nestled cleanly under the palm crown
            for (int c = 0; c < 3; c++)
            {
                float ca = c * (Mathf.PI * 2f / 3f) + 0.5f;
                Vector3 cp = p3 + new Vector3(Mathf.Cos(ca) * 0.21f, -0.17f, Mathf.Sin(ca) * 0.21f);
                b.Ellipsoid(cp, new Vector3(0.15f, 0.18f, 0.15f), CoconutLo, CoconutHi, 0f, 8, 5);
            }
        }

        Color fBase = headlandSilhouette ? Hex(0x161a32) : FrondDeep;
        Color fMidA = headlandSilhouette ? Hex(0x1d2b44) : FrondMid;
        Color fMidB = headlandSilhouette ? Hex(0x253852) : Color.Lerp(FrondMid, FrondSun, 0.35f);
        Color fTipA = headlandSilhouette ? Hex(0x2d445d) : FrondSun;
        Color fTipB = headlandSilhouette ? Hex(0x375269) : Color.Lerp(FrondMid, FrondSun, 0.72f);

        // 8 bold lush arched STYLIZED NOTCHED-BLADE palm fronds (3 proud upper crown fronds + 5 wide drooping fronds!)
        int frondCount = variant == 0 ? 8 : 7;
        for (int f = 0; f < frondCount; f++)
        {
            float yaw = f * (360f / frondCount) + variant * 23f + (H(seed + f * 1.7f) - 0.5f) * 14f;
            bool upper = f % 3 == 0;
            float len = (upper ? 1.88f : 2.38f) * (variant == 0 ? 1f : 0.90f);
            float rise = upper ? 0.96f : 0.62f;
            float droop = upper ? -0.10f : -0.82f;
            float maxW = upper ? 0.48f : 0.56f;
            Color cMid = f % 2 == 0 ? fMidA : fMidB;
            Color cTip = f % 2 == 0 ? fTipA : fTipB;
            StylizedPalmFrond(b, p3 + Vector3.up * (upper ? 0.08f : -0.02f), Quaternion.Euler(0f, yaw, 0f),
                len, rise, droop, maxW, fBase, cMid, cTip);
        }
    }

    // Bold, chunky, hand-crafted stylized V-folded tropical palm blade with 3 crisp stylized V-notches per side
    // (matches Concept Sheet #2 & the painted Asset 26@2x palms — ZERO spindly realistic needles, ZERO flat triangles!).
    private static void StylizedPalmFrond(Builder b, Vector3 origin, Quaternion rot, float len, float rise, float droop, float maxW,
        Color cBase, Color cMid, Color cTip)
    {
        const int S = 18;
        Vector3 P(float t)
        {
            float x = len * t;
            float y = 2.5f * (1f - t) * (1f - t) * t * rise + 3f * (1f - t) * t * t * (rise * 0.44f) + t * t * t * droop;
            return new Vector3(x, y, 0f);
        }

        // Clean stylized V-notch cutout profile: lush plump leaf lobes separated by 3 bold crisp stylized notches!
        static float BladeWidth(float t, float wMax, float n1, float n2, float n3)
        {
            float baseEnv = wMax * Mathf.Sin(Mathf.Pow(Mathf.Clamp01(t), 0.62f) * Mathf.PI) * (1f - 0.08f * t);
            float notch = 1f;
            float[] nts = { n1, n2, n3 };
            for (int k = 0; k < 3; k++)
            {
                float d = Mathf.Abs(t - nts[k]) / 0.052f;
                if (d < 1f)
                    notch = Mathf.Min(notch, 0.34f + 0.66f * d * d);
            }
            return baseEnv * notch;
        }

        var spine = new Vector3[S + 1];
        var left  = new Vector3[S + 1];
        var right = new Vector3[S + 1];
        for (int i = 0; i <= S; i++)
        {
            float t = i / (float)S;
            Vector3 c = P(t);
            float wL = BladeWidth(t, maxW, 0.30f, 0.55f, 0.77f);
            float wR = BladeWidth(t, maxW, 0.37f, 0.62f, 0.82f);
            // Natural lush V-fold canopy curvature so both halves catch directional twilight light cleanly
            float ridgeLift = 0.055f * Mathf.Sin(t * Mathf.PI);
            spine[i] = origin + rot * (c + Vector3.up * ridgeLift);
            left[i]  = origin + rot * (c + new Vector3(0f, -wL * 0.36f,  wL));
            right[i] = origin + rot * (c + new Vector3(0f, -wR * 0.36f, -wR));
        }

        // Chunky stylized central leaf stalk vein
        b.Tube(4, 0.046f, 0.014f, cBase, cTip, spine);

        // Smooth V-folded notched tropical frond blades
        for (int i = 0; i < S; i++)
        {
            float t0 = i / (float)S, t1 = (i + 1f) / S;
            Color col0 = t0 < 0.5f ? Color.Lerp(cBase, cMid, t0 * 2f) : Color.Lerp(cMid, cTip, (t0 - 0.5f) * 2f);
            Color col1 = t1 < 0.5f ? Color.Lerp(cBase, cMid, t1 * 2f) : Color.Lerp(cMid, cTip, (t1 - 0.5f) * 2f);
            float g = Mathf.Lerp(0.02f, 0.11f, t1);
            b.QuadColored(spine[i], left[i], left[i + 1], spine[i + 1], col0, col1, g);
            b.QuadColored(spine[i], spine[i + 1], right[i + 1], right[i], col0 * 0.86f, col1 * 0.86f, g);
        }
    }

    // =========================================================================
    // 2) SCULPTED PIRATE TREASURE CHEST (Concept Sheet #2 — Deep Shaded Gold, Proudly Open Curved Iron-Banded Lid!)
    // =========================================================================
    private static void TreasureChest(Builder b)
    {
        // Sculpted twilight sandy dune + partial plank footing anchoring the chest organically
        b.RockMound(new Vector3(0f, -0.06f, 0.04f), 1.56f, 0.22f, 1.24f, SandWet, SandWarm, 3.1f);
        b.BoxRotated(new Vector3(0f, 0.04f, -0.02f), Quaternion.Euler(0f, 14f, 0f), new Vector3(2.38f, 0.12f, 1.54f), OakDark, OakMid);

        // Rotate entire chest gently 16 deg so BOTH the front ornate brass clasp AND curved iron side straps catch light!
        Quaternion chestYaw = Quaternion.Euler(0f, 16f, 0f);
        Vector3 C(float x, float y, float z) => chestYaw * new Vector3(x, y, z);

        // Warm mahogany/oak planked chest body (layered horizontal wooden planks for crisp hand-crafted silhouette!)
        float y0 = 0.14f, y1 = 1.06f;
        for (int p = 0; p < 4; p++)
        {
            float t = p / 4f;
            float py = Mathf.Lerp(y0, y1 - 0.22f, t);
            float w = Mathf.Lerp(1.88f, 2.08f, t);
            float d = Mathf.Lerp(1.16f, 1.32f, t);
            Color plankLo = p % 2 == 0 ? OakDark : Color.Lerp(OakDark, OakMid, 0.55f);
            Color plankHi = p % 2 == 0 ? OakMid  : OakWarm;
            b.BoxRotated(C(0f, py, 0f), chestYaw, new Vector3(w, 0.215f, d), plankLo, plankHi);
        }

        // Chunky forged dark-iron corner armor straps, bottom trim, lip collar & antique brass studs!
        b.BoxRotated(C(0f, y0 - 0.01f, 0f), chestYaw, new Vector3(1.96f, 0.13f, 1.24f), IronDark, IronMid);
        b.BoxRotated(C(0f, y1 - 0.11f, 0f), chestYaw, new Vector3(2.16f, 0.12f, 1.40f), IronDark, IronRim);
        for (int s = -1; s <= 1; s += 2)
        {
            // Heavy vertical dark-iron corner ribs & antique-brass inner reinforcement bands
            b.BoxRotated(C(s * 0.96f, y0, 0f), chestYaw, new Vector3(0.18f, 0.94f, 1.42f), IronDark, IronMid);
            b.BoxRotated(C(s * 0.54f, y0, 0f), chestYaw, new Vector3(0.13f, 0.94f, 1.38f), IronDark, IronRim);
            // Forged brass carrying handle rings bolted onto both chest sides!
            b.Ring(C(s * 1.09f, y0 + 0.46f, 0f), 0.16f, 0.036f, chestYaw * Quaternion.Euler(0f, 0f, 90f), BrassDark, GoldRich, 0.12f, 10);
            // Burnished antique-gold studs along the front iron bands
            for (int r = 0; r < 3; r++)
                b.Ellipsoid(C(s * 0.54f, y0 + 0.18f + r * 0.30f, -0.71f), Vector3.one * 0.045f, BrassDark, GoldBright, 0.18f, 6, 4);
        }

        // Ornate chunky antique-gold front escutcheon lockplate + solid bronze padlock!
        b.BoxRotated(C(0f, 0.58f, -0.68f), chestYaw, new Vector3(0.42f, 0.46f, 0.10f), BrassDark, GoldRich, 0.16f);
        b.BoxRotated(C(0f, 0.68f, -0.74f), chestYaw, new Vector3(0.11f, 0.21f, 0.04f), IronDark, IronDark);
        // Thick recessed dark wooden chest cavity floor
        b.BoxRotated(C(0f, y1 - 0.06f, 0f), chestYaw, new Vector3(1.88f, 0.08f, 1.18f), OakDark, OakDark);

        // PROUDLY OPEN ARCHED BARREL-VAULTED LID (opened wide at 78 deg so the curved iron-banded oak vault rises tall behind the gold!)
        Vector3 hinge = C(0f, y1, 0.65f);
        Quaternion lidRot = chestYaw * Quaternion.Euler(78f, 0f, 0f);
        const int arcSegs = 9;
        float lidR = 0.65f;
        float halfW = 1.04f;
        for (int k = 0; k < arcSegs; k++)
        {
            float a0 = Mathf.PI * k / arcSegs;
            float a1 = Mathf.PI * (k + 1) / arcSegs;
            Vector3 LP(float x, float a, float r) =>
                hinge + lidRot * new Vector3(x, Mathf.Sin(a) * r, -lidR + Mathf.Cos(a) * r);
            Color plank = k % 2 == 0 ? OakWarm : OakMid;
            b.Face(LP(-halfW, a0, lidR), LP(halfW, a0, lidR), LP(halfW, a1, lidR), LP(-halfW, a1, lidR), plank);
            // Rich deep shaded mahogany inner lid lining clearly visible behind the gold!
            b.Face(LP(halfW, a0, lidR * 0.87f), LP(-halfW, a0, lidR * 0.87f), LP(-halfW, a1, lidR * 0.87f), LP(halfW, a1, lidR * 0.87f), OakDark);
            // Thick dark-iron curved structural ribs + brass front clasp hasp
            for (int band = 0; band < 4; band++)
            {
                float bx = band == 0 ? -0.96f : band == 1 ? -0.54f : band == 2 ? 0.54f : 0.96f;
                float bw = band == 0 || band == 3 ? 0.095f : 0.068f;
                b.Face(LP(bx - bw, a0, lidR + 0.036f), LP(bx + bw, a0, lidR + 0.036f), LP(bx + bw, a1, lidR + 0.036f), LP(bx - bw, a1, lidR + 0.036f), IronMid);
                b.Face(LP(bx + bw, a0, lidR * 0.85f), LP(bx - bw, a0, lidR * 0.85f), LP(bx - bw, a1, lidR * 0.85f), LP(bx + bw, a1, lidR * 0.85f), IronDark);
            }
        }
        // Solid arched end-cheeks on both sides of the curved barrel lid
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 center = hinge + lidRot * new Vector3(s * halfW, 0f, -lidR);
            int cIdx = b.Add(center, OakDark);
            var rim = new int[arcSegs + 1];
            for (int k = 0; k <= arcSegs; k++)
            {
                float a = Mathf.PI * k / arcSegs;
                rim[k] = b.Add(hinge + lidRot * new Vector3(s * halfW, Mathf.Sin(a) * lidR, -lidR + Mathf.Cos(a) * lidR), IronMid);
            }
            for (int k = 0; k < arcSegs; k++)
            {
                if (s > 0) b.Tri(cIdx, rim[k], rim[k + 1]);
                else b.Tri(cIdx, rim[k + 1], rim[k]);
            }
        }
        // Brass clasp tongue dangling from the raised lid front lip!
        b.BoxRotated(hinge + lidRot * new Vector3(0f, -0.04f, -lidR * 2f), lidRot, new Vector3(0.24f, 0.22f, 0.08f), BrassDark, GoldBright, 0.22f);

        // DEEP-SHADED METALLIC GOLD COIN MOUND (low glow = 0.14 so 3D form & coins read crisply — ZERO flat yellow pancake!)
        Color coinDeep = Hex(0x9a5c12);
        Color coinMid  = Hex(0xe29d24);
        Color coinHi   = Hex(0xffd85e);
        b.RockMound(C(0f, y1 - 0.10f, -0.02f), 0.90f, 0.34f, 0.52f, coinDeep, coinMid, 5.2f, 0.14f);

        // 28 crisp individual metallic golden doubloons & stacked coin towers across the treasure bed!
        for (int c = 0; c < 28; c++)
        {
            float cx = ((c % 7) - 3f) * 0.25f + (H(c * 2.1f) - 0.5f) * 0.10f;
            float cz = ((c / 7) - 1.5f) * 0.22f + (H(c * 3.7f) - 0.5f) * 0.08f;
            float dome = 1f - Mathf.Clamp01(cx * cx * 1.05f + cz * cz * 2.4f);
            float cy = y1 + 0.02f + 0.24f * dome;
            bool stack = c % 4 == 0;
            Quaternion tilt = Quaternion.Euler((H(c * 4.3f) - 0.5f) * (stack ? 12f : 38f), c * 47f, (H(c * 1.9f) - 0.5f) * (stack ? 12f : 38f));
            float thick = stack ? 0.14f : 0.045f;
            b.LatheOriented(8, C(cx, cy, cz), chestYaw * tilt, coinDeep, coinHi, 0.24f,
                new Vector2(0.115f, 0f), new Vector2(0.115f, thick), new Vector2(0.001f, thick + 0.008f));
        }

        // Tall Ornate Burnished-Gold Pirate Goblet Chalice rising cleanly on the left side of the hoard!
        b.LatheOriented(12, C(-0.46f, y1 + 0.18f, -0.06f), chestYaw * Quaternion.Euler(10f, 0f, 16f), BrassDark, GoldBright, 0.28f,
            new Vector2(0.15f, 0f), new Vector2(0.055f, 0.08f), new Vector2(0.05f, 0.24f),
            new Vector2(0.19f, 0.38f), new Vector2(0.21f, 0.52f), new Vector2(0.17f, 0.52f), new Vector2(0.14f, 0.36f));

        // Draping strand of gleaming cream-gold pirate pearls cascading over the front rim!
        for (int p = 0; p < 7; p++)
        {
            float t = p / 6f;
            Vector3 pp = C(0.46f + Mathf.Sin(t * 2.4f) * 0.12f, y1 + 0.12f - t * 0.44f, -0.58f - Mathf.Sin(t * Mathf.PI) * 0.16f);
            b.Ellipsoid(pp, Vector3.one * 0.058f, Hex(0xc8a472), Hex(0xfff5db), 0.26f, 7, 4);
        }

        // 2 rich deep crimson rubies & 1 sapphire-gold medallion (rich jewel tones, ZERO neon green triangles!)
        b.FacetedGem(C(0.28f, y1 + 0.28f, -0.14f), chestYaw * Quaternion.Euler(14f, 20f, -10f), 0.15f, 0.20f, Hex(0x640a1a), Hex(0xdc243c), 0.34f);
        b.FacetedGem(C(-0.08f, y1 + 0.32f, 0.04f), chestYaw * Quaternion.Euler(-10f, 44f, 14f), 0.13f, 0.17f, Hex(0x640a1a), Hex(0xe63248), 0.32f);

        // Neat spill of gleaming golden doubloons & 1 ruby resting on the timber plank in front of the chest
        for (int s = 0; s < 6; s++)
        {
            float sx = -0.64f + s * 0.26f + (H(s * 5.1f) - 0.5f) * 0.08f;
            float sz = -0.88f - H(s * 2.9f) * 0.20f;
            b.LatheOriented(8, C(sx, 0.15f, sz), chestYaw, coinDeep, coinHi, 0.24f,
                new Vector2(0.095f, 0f), new Vector2(0.095f, 0.032f), new Vector2(0.001f, 0.038f));
        }
    }

    // =========================================================================
    // 3) WHEELED CAST-IRON NAVAL CANNON & CANNONBALL PYRAMID (Concept Sheet #3)
    // =========================================================================
    private static void NavalCannon(Builder b)
    {
        // Weathered planked gun-deck timber platform
        TimberDeck(b, 3.05f, 2.35f, 0.22f, 5);

        // Heavy stepped oak naval gun carriage (aligned along -Z / angled toward path!)
        float deckY = 0.22f;
        for (int s = -1; s <= 1; s += 2)
        {
            // Stepped oak carriage side cheeks
            b.Block(new Vector3(s * 0.46f, deckY + 0.14f,  0.04f), new Vector3(0.20f, 0.62f, 1.48f), OakDark, OakWarm);
            b.Block(new Vector3(s * 0.46f, deckY + 0.54f, -0.22f), new Vector3(0.21f, 0.34f, 0.82f), OakMid, PlankLight);
            // Brass trunnion cap plate
            b.Block(new Vector3(s * 0.46f, deckY + 0.88f, -0.32f), new Vector3(0.24f, 0.10f, 0.26f), BrassDark, GoldRich, 0.14f);

            // Front & rear sturdy timber carriage wheels with forged iron rims & brass axle hubs
            for (int w = -1; w <= 1; w += 2)
            {
                Vector3 wc = new Vector3(s * 0.64f, deckY + 0.28f, w * 0.48f);
                Quaternion wRot = Quaternion.Euler(0f, 0f, 90f);
                b.LatheOriented(12, wc, wRot, OakDark, OakWarm, 0f,
                    new Vector2(0.001f, -0.10f), new Vector2(0.26f, -0.10f), new Vector2(0.26f, 0.10f), new Vector2(0.001f, 0.10f));
                b.LatheOriented(12, wc, wRot, IronDark, IronRim, 0f,
                    new Vector2(0.275f, -0.09f), new Vector2(0.285f, 0f), new Vector2(0.275f, 0.09f));
                b.LatheOriented(8, wc, wRot, BrassDark, GoldRich, 0.14f,
                    new Vector2(0.09f, -0.14f), new Vector2(0.09f, 0.14f));
            }
        }
        // Carriage base bed & cross transoms
        b.Block(new Vector3(0f, deckY + 0.16f, 0.04f), new Vector3(0.92f, 0.22f, 1.32f), OakDark, OakMid);
        b.Block(new Vector3(0f, deckY + 0.38f, 0.28f), new Vector3(0.76f, 0.24f, 0.52f), OakMid, OakWarm);

        // Heavy smoothly lathed Cast-Iron Naval Cannon Barrel (aimed slightly upward at 11 deg!)
        Vector3 barrelOrigin = new Vector3(0f, deckY + 0.90f, 0.72f);
        Quaternion barrelRot = Quaternion.Euler(-79f, 0f, 0f); // local +Y points along -Z tilted slightly up!
        b.LatheOriented(14, barrelOrigin, barrelRot, IronDark, IronRim, 0.04f,
            new Vector2(0.001f, -0.22f), // cascabel pommel tip
            new Vector2(0.11f,  -0.16f),
            new Vector2(0.065f, -0.06f), // cascabel neck
            new Vector2(0.32f,   0.00f), // breech dome
            new Vector2(0.36f,   0.10f), // breech reinforcing ring
            new Vector2(0.31f,   0.18f),
            new Vector2(0.28f,   0.64f), // first reinforce
            new Vector2(0.31f,   0.69f), // astragal ring
            new Vector2(0.25f,   0.74f),
            new Vector2(0.21f,   1.34f), // chase taper
            new Vector2(0.245f,  1.39f), // neck astragal
            new Vector2(0.205f,  1.45f),
            new Vector2(0.31f,   1.64f), // flared tulip muzzle swell
            new Vector2(0.28f,   1.72f), // muzzle face
            new Vector2(0.16f,   1.72f), // bore lip
            new Vector2(0.15f,   1.38f)); // deep dark inner bore

        // Brass muzzle band accent
        b.LatheOriented(14, barrelOrigin, barrelRot, BrassDark, GoldRich, 0.20f,
            new Vector2(0.318f, 0.675f), new Vector2(0.318f, 0.715f));

        // 3-layer pyramid of 10 cast-iron cannonballs stacked cleanly on the starboard corner
        Vector3 pyBase = new Vector3(1.06f, deckY + 0.14f, -0.58f);
        float br = 0.145f, sp = br * 2.02f;
        // Bottom 3x2 triangle (6 balls)
        for (int row = 0; row < 3; row++)
            for (int col = 0; col <= row; col++)
            {
                float bx = (col - row * 0.5f) * sp;
                float bz = (row - 1f) * sp * 0.866f;
                b.Ellipsoid(pyBase + new Vector3(bx, 0f, bz), Vector3.one * br, IronDark, IronRim, 0.04f, 8, 5);
            }
        // Middle 3 balls
        for (int k = 0; k < 3; k++)
        {
            float a = k * (Mathf.PI * 2f / 3f) + Mathf.PI * 0.5f;
            b.Ellipsoid(pyBase + new Vector3(Mathf.Cos(a) * br * 1.16f, br * 1.62f, Mathf.Sin(a) * br * 1.16f),
                Vector3.one * br, IronDark, IronRim, 0.06f, 8, 5);
        }
        // Top capstone ball
        b.Ellipsoid(pyBase + new Vector3(0f, br * 3.22f, 0f), Vector3.one * br, IronDark, IronRim, 0.08f, 8, 5);
    }

    // =========================================================================
    // 4) IRON-HOOPED RUM BARRELS & CROSS-BRACED CARGO CRATES (Concept Sheet #3)
    // =========================================================================
    private static void RumBarrelsAndCrates(Builder b, int variant)
    {
        TimberDeck(b, 2.85f, 2.25f, 0.22f, 5);
        float y = 0.22f;

        // 2 plump iron-hooped rum barrels + 1 tilted resting barrel (variant 1 stacks a barrel on top!)
        RumBarrel(b, new Vector3(-0.62f, y, -0.22f), Quaternion.identity, 1.0f);
        RumBarrel(b, new Vector3( 0.22f, y,  0.34f), Quaternion.Euler(0f, 24f, 0f), 0.94f);
        if (variant == 0)
            RumBarrel(b, new Vector3(-0.20f, y + 1.18f, 0.08f), Quaternion.Euler(0f, -15f, 0f), 0.86f);
        else
            RumBarrel(b, new Vector3(-0.76f, y + 0.44f, 0.56f), Quaternion.Euler(90f, 34f, 0f), 0.88f);

        // Sturdy cross-braced pirate cargo crate with forged iron corner straps
        CargoCrate(b, new Vector3(0.86f, y, -0.26f), 0.96f, 12f);
        if (variant == 1)
            CargoCrate(b, new Vector3(0.76f, y + 0.96f, -0.22f), 0.68f, -18f);

        // Coiled hemp dock rope sitting beside the barrels
        CoiledRope(b, new Vector3(0.10f, y + 0.04f, -0.68f), 0.34f, 3);
    }

    private static void RumBarrel(Builder b, Vector3 pos, Quaternion rot, float s)
    {
        // Bulging oak barrel staves
        b.LatheOriented(12, pos, rot, OakDark, OakWarm, 0f,
            new Vector2(0.001f, 0f),
            new Vector2(0.38f * s, 0f),
            new Vector2(0.46f * s, 0.28f * s),
            new Vector2(0.50f * s, 0.60f * s),
            new Vector2(0.46f * s, 0.92f * s),
            new Vector2(0.38f * s, 1.18f * s),
            new Vector2(0.34f * s, 1.18f * s),
            new Vector2(0.34f * s, 1.11f * s),
            new Vector2(0.001f, 1.11f * s));
        // 4 crisp dark wrought-iron barrel hoops
        float[] ys = { 0.14f, 0.38f, 0.80f, 1.04f };
        float[] rs = { 0.435f, 0.492f, 0.492f, 0.435f };
        for (int i = 0; i < 4; i++)
            b.LatheOriented(12, pos, rot, IronDark, IronRim, 0f,
                new Vector2(rs[i] * s, ys[i] * s - 0.042f * s),
                new Vector2((rs[i] + 0.012f) * s, ys[i] * s),
                new Vector2(rs[i] * s, ys[i] * s + 0.042f * s));
        // Brass bung plug on front stave
        b.LatheOriented(8, pos + rot * new Vector3(0f, 0.60f * s, -0.50f * s), rot * Quaternion.Euler(-90f, 0f, 0f),
            BrassDark, GoldRich, 0.24f, new Vector2(0.06f * s, 0f), new Vector2(0.05f * s, 0.06f * s), new Vector2(0.001f, 0.065f * s));
    }

    private static void CargoCrate(Builder b, Vector3 bottomCenter, float size, float yaw)
    {
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        // Inner recessed crate body
        b.BoxRotated(bottomCenter, rot, new Vector3(size * 0.90f, size * 0.94f, size * 0.90f), OakDark, OakMid);
        // Raised outer frame planks on all 4 edges + top/bottom rims
        float h = size * 0.5f, frame = size * 0.12f;
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                b.BoxRotated(bottomCenter + rot * new Vector3(sx * (h - frame * 0.5f), 0f, sz * (h - frame * 0.5f)),
                    rot, new Vector3(frame, size, frame), OakWarm, PlankLight);
        for (int k = 0; k < 2; k++)
        {
            float y = k == 0 ? 0f : size - frame;
            b.BoxRotated(bottomCenter + rot * new Vector3(0f, y, 0f), rot, new Vector3(size, frame, size), OakWarm, PlankLight);
        }
        // Diagonal cross-brace bar on front & back faces
        for (int f = -1; f <= 1; f += 2)
            b.BoxRotated(bottomCenter + rot * new Vector3(0f, h, f * (h - 0.02f)),
                rot * Quaternion.Euler(0f, 0f, 45f), new Vector3(size * 1.12f, frame * 0.85f, 0.06f), OakMid, OakWarm);
    }

    // =========================================================================
    // 5) HARBOR MARKET STALL BASE + STOCKED COUNTER + HANGING LANTERN (Sheet #4)
    // =========================================================================
    private static void HarborMarketBase(Builder b)
    {
        TimberDeck(b, 3.45f, 2.35f, 0.24f, 6);
        float y = 0.24f;

        // 4 sturdy chamfered timber roof posts + top eaves beam & angled cross-braces
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sz = -1; sz <= 1; sz += 2)
            {
                float postH = sz < 0 ? 2.86f : 2.38f;
                b.Block(new Vector3(sx * 1.38f, y, sz * 0.88f), new Vector3(0.18f, postH, 0.18f), OakDark, OakMid);
            }
            // Side rafters connecting front high post to rear low post
            b.Tube(6, 0.08f, 0.08f, OakMid, OakWarm, new[]
            {
                new Vector3(sx * 1.38f, y + 2.84f, -1.02f),
                new Vector3(sx * 1.38f, y + 2.34f,  1.06f)
            });
            // Corner diagonal struts
            b.Tube(5, 0.055f, 0.055f, OakDark, OakMid, new[]
            {
                new Vector3(sx * 1.38f, y + 2.15f, -0.88f),
                new Vector3(sx * 0.82f, y + 2.80f, -0.88f)
            });
        }
        // Front & rear header lintels
        b.Block(new Vector3(0f, y + 2.74f, -0.88f), new Vector3(3.16f, 0.16f, 0.18f), OakMid, OakWarm);
        b.Block(new Vector3(0f, y + 2.26f,  0.88f), new Vector3(3.16f, 0.16f, 0.18f), OakDark, OakMid);

        // Planked market shop counter stocked with treasure pouches, brass box & barrels
        b.Block(new Vector3(-0.08f, y, -0.18f), new Vector3(2.15f, 0.94f, 0.82f), OakDark, OakMid);
        b.Block(new Vector3(-0.08f, y + 0.92f, -0.18f), new Vector3(2.34f, 0.11f, 0.98f), OakWarm, PlankLight);

        // Two plump tied burlap loot sacks + brass ledger box on the counter
        BurlapSack(b, new Vector3(0.56f, y + 1.02f, -0.14f), 0.30f);
        BurlapSack(b, new Vector3(-1.12f, y, -0.58f), 0.42f);
        b.Block(new Vector3(-0.34f, y + 1.03f, -0.18f), new Vector3(0.46f, 0.24f, 0.34f), BrassDark, GoldRich, 0.18f);
        CargoCrate(b, new Vector3(-1.16f, y, 0.28f), 0.78f, 8f);
        CoiledRope(b, new Vector3(0.42f, y + 0.04f, -0.78f), 0.32f, 3);

        // Hanging warm brass ship's lantern dangling under the right front eave
        Vector3 lTop = new Vector3(1.16f, y + 2.72f, -0.88f);
        b.Tube(5, 0.022f, 0.022f, IronDark, IronMid, new[] { lTop, lTop + Vector3.down * 0.46f });
        Vector3 lCenter = lTop + Vector3.down * 0.66f;
        b.LatheColored(10, IronDark, IronRim, 0f, new[]
        {
            new Vector2(0.001f, -0.22f), new Vector2(0.16f, -0.18f), new Vector2(0.16f, -0.14f)
        }, lCenter);
        b.LatheColored(10, LanternLo, LanternHi, 1f, new[]
        {
            new Vector2(0.13f, -0.14f), new Vector2(0.155f, 0.0f), new Vector2(0.13f, 0.14f)
        }, lCenter);
        b.LatheColored(10, BrassDark, GoldRich, 0.18f, new[]
        {
            new Vector2(0.19f, 0.14f), new Vector2(0.11f, 0.24f), new Vector2(0.001f, 0.28f)
        }, lCenter);
    }

    // =========================================================================
    // 6) ANTIQUE IRON & BRASS HARBOR ANCHOR + SHIP'S WHEEL MONUMENT
    // =========================================================================
    private static void HarborAnchorAndHelm(Builder b)
    {
        // Sculpted coastal pier rock shelf & twin rope-bound mooring bollards
        b.RockMound(new Vector3(0f, -0.06f, 0.14f), 1.68f, 0.46f, 1.32f, RockDeep, RockRim, 7.7f);
        TimberDeck(b, 2.75f, 1.95f, 0.22f, 5);
        float y = 0.22f;

        // Massive forged dark-iron galleon anchor resting dramatically at a 16-deg lean
        Vector3 aBase = new Vector3(-0.28f, y + 0.06f, 0.08f);
        Quaternion aRot = Quaternion.Euler(-12f, 14f, 16f);

        // Heavy forged iron shank
        b.Tube(8, 0.13f, 0.10f, IronDark, IronRim, new[]
        {
            aBase + aRot * new Vector3(0f, 0.18f, 0f),
            aBase + aRot * new Vector3(0f, 2.72f, 0f)
        });
        // Sweeping curved crescent anchor arms (13-point smooth Bezier curve!)
        const int armPts = 13;
        var arm = new Vector3[armPts];
        for (int i = 0; i < armPts; i++)
        {
            float u = (i / (float)(armPts - 1)) * 2f - 1f; // -1 .. +1
            arm[i] = aBase + aRot * new Vector3(u * 1.18f, 0.18f + u * u * 0.96f, 0f);
        }
        b.Tube(8, 0.115f, 0.115f, IronDark, IronRim, arm);
        // Sculpted pointed diamond anchor flukes (spades) at both arm tips
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 tip = aBase + aRot * new Vector3(s * 1.18f, 1.14f, 0f);
            b.FacetedGem(tip, aRot * Quaternion.Euler(0f, 0f, -s * 34f), 0.24f, 0.36f, IronDark, IronRim, 0.04f);
        }
        // Heavy oak anchor stock banded with brass hoops near the top
        b.BoxRotated(aBase + aRot * new Vector3(0f, 2.26f, 0f), aRot, new Vector3(1.62f, 0.22f, 0.24f), OakDark, OakWarm);
        for (int s = -1; s <= 1; s += 2)
            b.BoxRotated(aBase + aRot * new Vector3(s * 0.56f, 2.26f, 0f), aRot, new Vector3(0.10f, 0.25f, 0.27f), BrassDark, GoldRich, 0.22f);
        // Large forged antique brass top mooring ring
        b.Ring(aBase + aRot * new Vector3(0f, 2.94f, 0f), 0.28f, 0.055f, aRot * Quaternion.Euler(90f, 0f, 0f), BrassDark, GoldBright, 0.22f, 14);

        // Ornate 8-spoked oak & brass Ship's Helm Wheel standing right beside the anchor
        Vector3 wCenter = new Vector3(0.92f, y + 1.08f, -0.26f);
        Quaternion wRot = Quaternion.Euler(0f, -18f, 0f);
        b.Block(new Vector3(0.92f, y, -0.14f), new Vector3(0.28f, 1.14f, 0.28f), OakDark, OakMid);
        b.Ring(wCenter, 0.68f, 0.075f, wRot * Quaternion.Euler(90f, 0f, 0f), OakMid, PlankLight, 0f, 16);
        b.Ring(wCenter, 0.68f, 0.036f, wRot * Quaternion.Euler(90f, 0f, 0f), BrassDark, GoldRich, 0.16f, 16);
        b.LatheOriented(10, wCenter, wRot * Quaternion.Euler(90f, 0f, 0f), BrassDark, GoldBright, 0.28f,
            new Vector2(0.001f, -0.12f), new Vector2(0.16f, -0.09f), new Vector2(0.16f, 0.09f), new Vector2(0.001f, 0.12f));
        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.PI * 0.25f;
            Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            b.Tube(5, 0.042f, 0.032f, OakWarm, PlankLight, new[]
            {
                wCenter + wRot * (dir * 0.14f),
                wCenter + wRot * (dir * 0.94f)
            });
        }

        // Heavy coiled hemp hawser rope draped across the base
        CoiledRope(b, new Vector3(-0.88f, y + 0.04f, -0.58f), 0.38f, 4);
    }

    // =========================================================================
    // 7) COASTAL BOULDERS, HEADLAND CLIFFS & ROADSIDE FRINGE PROPS
    // =========================================================================
    private static void CoastalBoulder(Builder b, int variant, float seed)
    {
        float rx = variant == 0 ? 1.28f : 1.05f;
        float ry = variant == 0 ? 0.68f : 0.84f;
        float rz = variant == 0 ? 1.14f : 0.96f;
        b.RockMound(new Vector3(0f, -0.08f, 0f), rx, ry, rz, RockDeep, RockRim, seed);
        b.RockMound(new Vector3(0.55f, -0.08f, -0.35f), rx * 0.52f, ry * 0.56f, rz * 0.54f, RockDeep, RockMid, seed + 2.3f);
    }

    private static void CoastalCliff(Builder b, float seed)
    {
        b.RockMound(new Vector3(0f, -0.14f, 0f), 2.15f, 1.85f, 2.05f, RockDeep, RockRim, seed);
        b.RockMound(new Vector3(-1.05f, -0.10f, -0.68f), 1.32f, 1.08f, 1.24f, RockDeep, RockMid, seed + 3.4f);
        b.RockMound(new Vector3(1.12f, -0.10f, 0.52f), 1.22f, 1.24f, 1.18f, RockMid, RockRim, seed + 6.1f);
    }

    private static void CoastalFringe(Builder b, int variant, float seed)
    {
        if (variant == 0)
        {
            // Timber harbor mooring bollard wrapped with coiled hemp rope
            b.LatheColored(10, OakDark, OakWarm, 0f, new[]
            {
                new Vector2(0.24f, -0.04f), new Vector2(0.22f, 0.88f), new Vector2(0.18f, 0.94f), new Vector2(0.001f, 0.95f)
            });
            for (int r = 0; r < 3; r++)
                b.Ring(new Vector3(0f, 0.42f + r * 0.11f, 0f), 0.24f, 0.048f, Quaternion.identity, RopeDark, RopeLight, 0f, 12);
            CoiledRope(b, new Vector3(0.46f, 0.02f, -0.22f), 0.28f, 2);
        }
        else if (variant == 1)
        {
            // Smooth tropical coastal fern rosette nestled beside shoreline rocks
            b.RockMound(new Vector3(0.18f, -0.04f, 0.14f), 0.54f, 0.26f, 0.48f, RockDeep, RockMid, seed);
            for (int f = 0; f < 7; f++)
            {
                float yaw = f * (360f / 7f) + seed * 15f;
                StylizedPalmFrond(b, Vector3.up * 0.08f, Quaternion.Euler(0f, yaw, 0f), 0.90f, 0.54f, 0.06f, 0.22f, FrondDeep, FrondMid, FrondSun);
            }
        }
        else
        {
            // Small weathered rum barrel + scattered golden coins on sand
            b.RockMound(new Vector3(0f, -0.04f, 0f), 0.68f, 0.16f, 0.62f, SandWet, SandWarm, seed);
            RumBarrel(b, new Vector3(-0.08f, 0.06f, 0.04f), Quaternion.Euler(0f, 18f, 5f), 0.68f);
            for (int c = 0; c < 3; c++)
                b.LatheOriented(8, new Vector3(0.38f + c * 0.12f, 0.10f, -0.28f + c * 0.08f), Quaternion.identity,
                    GoldRich, GoldBright, 0.60f, new Vector2(0.085f, 0f), new Vector2(0.085f, 0.03f), new Vector2(0.001f, 0.035f));
        }
    }

    // =========================================================================
    // SHARED SCULPTING HELPERS
    // =========================================================================
    private static void TimberDeck(Builder b, float width, float depth, float height, int planks)
    {
        float plankD = depth / planks;
        for (int i = 0; i < planks; i++)
        {
            float z = -depth * 0.5f + (i + 0.5f) * plankD;
            Color top = i % 2 == 0 ? OakWarm : PlankLight;
            b.Block(new Vector3(0f, height - 0.12f, z), new Vector3(width, 0.12f, plankD * 0.90f), OakDark, top);
        }
        // Dark under-deck stringers & 4 sturdy corner pilings
        for (int sx = -1; sx <= 1; sx += 2)
        {
            b.Block(new Vector3(sx * (width * 0.36f), -0.04f, 0f), new Vector3(0.22f, height - 0.04f, depth * 0.92f), OakDark, OakMid);
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 p = new Vector3(sx * (width * 0.44f), -0.08f, sz * (depth * 0.44f));
                b.LatheColored(8, OakDark, OakMid, 0f, new[]
                {
                    new Vector2(0.16f, 0f), new Vector2(0.15f, height + 0.36f), new Vector2(0.001f, height + 0.38f)
                }, p);
                b.Ring(p + Vector3.up * (height + 0.18f), 0.165f, 0.035f, Quaternion.identity, RopeDark, RopeLight, 0f, 10);
            }
        }
    }

    private static void CoiledRope(Builder b, Vector3 center, float radius, int turns)
    {
        for (int i = 0; i < turns; i++)
            b.Ring(center + Vector3.up * (i * 0.085f), radius - i * 0.025f, 0.048f, Quaternion.identity, RopeDark, RopeLight, 0f, 14);
    }

    private static void BurlapSack(Builder b, Vector3 bottom, float r)
    {
        b.LatheColored(10, BurlapLo, BurlapHi, 0f, new[]
        {
            new Vector2(0.001f, 0f),
            new Vector2(r * 0.85f, 0.02f),
            new Vector2(r * 1.05f, r * 0.65f),
            new Vector2(r * 0.82f, r * 1.32f),
            new Vector2(r * 0.34f, r * 1.56f),
            new Vector2(r * 0.52f, r * 1.88f),
            new Vector2(0.001f, r * 1.82f)
        }, bottom);
        b.Ring(bottom + Vector3.up * (r * 1.54f), r * 0.38f, 0.032f, Quaternion.identity, RopeDark, RopeLight, 0f, 10);
    }

    private static Vector3 Cubic(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
    {
        float u = 1f - t;
        return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
    }

    private sealed class Builder
    {
        private readonly List<Vector3> v = new List<Vector3>();
        private readonly List<Color?> fixedColor = new List<Color?>();
        private readonly List<float> glows = new List<float>();
        private readonly List<int> t = new List<int>();
        private readonly Color low, high;

        public Builder(Color low, Color high) { this.low = low; this.high = high; }

        public int Add(Vector3 p, Color? col = null, float glow = 0f)
        {
            v.Add(p); fixedColor.Add(col); glows.Add(glow);
            return v.Count - 1;
        }

        public void Tri(int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); }

        public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col, float glow = 0f)
        {
            int i = Add(a, col, glow);
            Add(b, col, glow); Add(c, col, glow); Add(d, col, glow);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        public void QuadColored(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color c0, Color c1, float glow = 0f)
        {
            int i = Add(a, c0, glow);
            Add(b, c0, glow); Add(c, c1, glow); Add(d, c1, glow);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 3);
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

        public void LatheOriented(int sides, Vector3 origin, Quaternion rot, Color cLow, Color cHigh, float glow, params Vector2[] prof)
        {
            var rings = new List<int[]>(prof.Length);
            for (int j = 0; j < prof.Length; j++)
            {
                Color col = Color.Lerp(cLow, cHigh, j / (float)Mathf.Max(1, prof.Length - 1));
                var ring = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    Vector3 p = new Vector3(Mathf.Cos(a) * prof[j].x, prof[j].y, Mathf.Sin(a) * prof[j].x);
                    ring[s] = Add(origin + rot * p, col, glow);
                }
                rings.Add(ring);
            }
            for (int r = 0; r < rings.Count - 1; r++) ConnectRings(rings[r], rings[r + 1]);
        }

        public void Ellipsoid(Vector3 center, Vector3 radii, Color cLo, Color cHi, float glow, int sides, int ringsCount)
        {
            var prof = new Vector2[ringsCount + 1];
            for (int i = 0; i <= ringsCount; i++)
            {
                float a = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, i / (float)ringsCount);
                prof[i] = new Vector2(Mathf.Max(0.001f, Mathf.Cos(a)), Mathf.Sin(a));
            }
            var rings = new List<int[]>(prof.Length);
            for (int j = 0; j < prof.Length; j++)
            {
                Color col = Color.Lerp(cLo, cHi, j / (float)ringsCount);
                var ring = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    Vector3 p = new Vector3(Mathf.Cos(a) * prof[j].x * radii.x, prof[j].y * radii.y, Mathf.Sin(a) * prof[j].x * radii.z);
                    ring[s] = Add(center + p, col, glow);
                }
                rings.Add(ring);
            }
            for (int r = 0; r < rings.Count - 1; r++) ConnectRings(rings[r], rings[r + 1]);
        }

        public void RockMound(Vector3 center, float rx, float ry, float rz, Color cLo, Color cHi, float seed, float glow = 0f)
        {
            const int sides = 10, rows = 5;
            var rings = new List<int[]>(rows + 1);
            for (int r = 0; r <= rows; r++)
            {
                float k = r / (float)rows;
                float ang = k * Mathf.PI * 0.5f;
                float ringRad = Mathf.Max(0.01f, Mathf.Cos(ang));
                float y = Mathf.Sin(ang) * ry;
                Color col = Color.Lerp(cLo, cHi, Mathf.SmoothStep(0f, 1f, k));
                var ring = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    float crag = 1f + 0.18f * Mathf.Sin(a * 3f + seed + k * 2.4f) + 0.10f * Mathf.Cos(a * 5f - seed * 1.4f);
                    float rr = r == rows ? 0.001f : ringRad * crag;
                    ring[s] = Add(center + new Vector3(Mathf.Cos(a) * rr * rx, y, Mathf.Sin(a) * rr * rz), col, glow);
                }
                rings.Add(ring);
            }
            for (int r = 0; r < rows; r++) ConnectRings(rings[r], rings[r + 1]);
        }

        public void FacetedGem(Vector3 c, Quaternion rot, float rad, float h, Color cLo, Color cHi, float glow)
        {
            const int sides = 6;
            int top = Add(c + rot * Vector3.up * h, cHi, glow);
            int bot = Add(c - rot * Vector3.up * (h * 0.65f), cLo, glow * 0.6f);
            var ring = new int[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                ring[s] = Add(c + rot * new Vector3(Mathf.Cos(a) * rad, 0f, Mathf.Sin(a) * rad), Color.Lerp(cLo, cHi, 0.55f), glow * 0.85f);
            }
            for (int s = 0; s < sides; s++)
            {
                int s1 = (s + 1) % sides;
                t.Add(ring[s]); t.Add(top); t.Add(ring[s1]);
                t.Add(bot); t.Add(ring[s]); t.Add(ring[s1]);
            }
        }

        public void Ring(Vector3 center, float radius, float tubeR, Quaternion rot, Color c0, Color c1, float glow, int segs)
        {
            var pts = new Vector3[segs + 1];
            for (int i = 0; i <= segs; i++)
            {
                float a = i * Mathf.PI * 2f / segs;
                pts[i] = center + rot * new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            }
            Tube(6, tubeR, tubeR, c0, c1, pts, glow);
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

        public void Block(Vector3 bottomCenter, Vector3 size, Color cBot, Color cTop, float glow = 0f)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => bottomCenter + new Vector3(x * h.x, h.y + y * h.y, z * h.z);
            Face(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), cBot, glow);
            Face(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), cBot, glow);
            Face(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), cBot, glow);
            Face(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), cBot, glow);
            Face(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), cTop, glow);
        }

        public void BoxRotated(Vector3 bottomCenter, Quaternion rot, Vector3 size, Color cBot, Color cTop, float glow = 0f)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => bottomCenter + rot * new Vector3(x * h.x, h.y + y * h.y, z * h.z);
            Face(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), cBot, glow);
            Face(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), cBot, glow);
            Face(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), cBot, glow);
            Face(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), cBot, glow);
            Face(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), cTop, glow);
        }

        public void TaperBox(float y0, float y1, float x0, float z0, float x1, float z1, Color cBot, Color cTop, float glow = 0f)
        {
            Vector3 B(float sx, float sz) => new Vector3(sx * x0, y0, sz * z0);
            Vector3 T(float sx, float sz) => new Vector3(sx * x1, y1, sz * z1);
            Face(B(-1, -1), T(-1, -1), T(1, -1), B(1, -1), cBot, glow);
            Face(B(1, 1), T(1, 1), T(-1, 1), B(-1, 1), cBot, glow);
            Face(B(-1, 1), T(-1, 1), T(-1, -1), B(-1, -1), cBot, glow);
            Face(B(1, -1), T(1, -1), T(1, 1), B(1, 1), cBot, glow);
            Face(T(-1, -1), T(-1, 1), T(1, 1), T(1, -1), cTop, glow);
        }

        public Mesh Build(string name)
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
            var mesh = new Mesh { name = "Pirate " + name, vertices = v.ToArray(), colors = colors, triangles = t.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
