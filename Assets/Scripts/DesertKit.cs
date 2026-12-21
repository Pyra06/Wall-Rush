using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Theme (7) ancient sun-carved desert ruins, rune obelisks, hoodoos, amphorae and desert cacti, generated in code.
/// Style: weathered sun-baked sandstone fading from warm canyon terracotta at the base to sun-bleached gold at the top,
/// accented with carved glowing amber sun-runes, aged gold/bronze relic trim and oasis turquoise inlays.
/// Meshes are cached by name and appended via PropMesh.Imported.
/// </summary>
internal static class DesertKit
{
    // Sampled directly from the background canyon skull (7_Layer_1.png: #723915 -> #b5652a -> #e59647) so 3D stone matches the 2D art
    private static readonly Color StoneDeep = Hex(0x753a15), StoneMid = Hex(0xad5e25), StoneSun = Hex(0xd6843a);
    private static readonly Color HoodooDeep = Hex(0x6b3011), HoodooSun = Hex(0xc67130);
    private static readonly Color ClayDeep = Hex(0x662413), ClayHigh = Hex(0xbf5526);
    private static readonly Color GoldDeep = Hex(0x874f12), GoldBright = Hex(0xe69b28);
    private static readonly Color RuneGlow = Hex(0xffc633);
    private static readonly Color Turquoise = Hex(0xff941a); // warm molten sun-amber inlay matching the skull's glowing mouth & runes
    private static readonly Color CactusDeep = Hex(0x365e32), CactusHigh = Hex(0x78a346), Bloom = Hex(0xff6e30);

    private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

    private static Color Hex(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
    private static float H(float n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.547f, 1f);

    public static Mesh Get(string name)
    {
        if (cache.TryGetValue(name, out Mesh mesh) && mesh != null) return mesh;
        int variant = char.IsDigit(name[name.Length - 1]) ? name[name.Length - 1] - '0' : 0;
        string shape = char.IsDigit(name[name.Length - 1]) ? name.Substring(0, name.Length - 1) : name;
        float seed = variant * 4.13f + shape.Length * 1.7f;

        Builder b;
        switch (shape)
        {
            case "obelisk":
                b = new Builder(StoneDeep, StoneSun);
                Obelisk(b, variant == 0 ? 3.2f : 1.85f, broken: variant != 0, seed);
                break;
            case "pillar":
                b = new Builder(StoneDeep, StoneSun);
                Pillar(b, 2.65f, broken: false, seed, plinth: true);
                break;
            case "broken":
                b = new Builder(StoneDeep, StoneSun);
                Pillar(b, 1.05f + variant * 0.42f, broken: true, seed, plinth: true);
                break;
            case "drum":
                b = new Builder(StoneMid * 0.8f, StoneSun);
                Pillar(b, 0.85f, broken: true, seed, plinth: false);
                break;
            case "lintel":
                b = new Builder(StoneMid * 0.82f, StoneSun);
                Lintel(b);
                break;
            case "block":
                b = new Builder(StoneDeep, StoneSun);
                b.Block(Vector3.zero, new Vector3(0.86f, 0.56f, 0.72f));
                break;
            case "stele":
                b = new Builder(StoneDeep, StoneSun);
                Stele(b, seed);
                break;
            case "urn":
                b = new Builder(ClayDeep, ClayHigh);
                Urn(b, tall: variant == 0, seed);
                break;
            case "hoodoo":
                b = new Builder(HoodooDeep, HoodooSun);
                Hoodoo(b, variant, seed);
                break;
            case "saguaro":
                b = new Builder(CactusDeep, CactusHigh);
                Saguaro(b, variant, seed);
                break;
            case "idol":
                b = new Builder(GoldDeep, GoldBright);
                SunIdol(b);
                break;
            default:
                return null;
        }
        cache[name] = mesh = b.Build(name);
        return mesh;
    }

    // Tapered four-sided sandstone obelisk with stepped pedestal, pyramidion cap (or broken top) and carved glowing sun-runes.
    private static void Obelisk(Builder b, float h, bool broken, float seed)
    {
        b.Block(Vector3.zero, new Vector3(0.96f, 0.20f, 0.96f));
        b.Block(new Vector3(0, 0.20f, 0), new Vector3(0.78f, 0.16f, 0.78f));

        float y0 = 0.36f, w0 = 0.31f, w1 = broken ? 0.24f : 0.19f;
        float topY = h;
        Vector3 C(float x, float y, float z, float w) => new Vector3(x * w, y, z * w);

        // Four tapered shaft faces (crispy edges)
        Vector3 bl0 = C(-1, y0, -1, w0), br0 = C(1, y0, -1, w0), fr0 = C(1, y0, 1, w0), fl0 = C(-1, y0, 1, w0);
        float j0 = broken ? -0.14f : 0f, j1 = broken ? 0.08f : 0f, j2 = broken ? -0.06f : 0f;
        Vector3 bl1 = C(-1, topY + j0, -1, w1), br1 = C(1, topY + j1, -1, w1), fr1 = C(1, topY, 1, w1), fl1 = C(-1, topY + j2, 1, w1);

        b.Face(bl0, bl1, br1, br0); // front (-Z faces camera)
        b.Face(fr0, fr1, fl1, fl0); // back (+Z)
        b.Face(fl0, fl1, bl1, bl0); // left (-X)
        b.Face(br0, br1, fr1, fr0); // right (+X)

        if (!broken)
        {
            // Golden collar band + sun-gilded pyramidion apex
            b.Band(topY - 0.06f, topY + 0.02f, w1 * 1.04f, GoldBright, glow: 0.25f);
            Vector3 apex = new Vector3(0, topY + 0.48f, 0);
            b.Tri(bl1, apex, br1, GoldBright, 0.3f);
            b.Tri(br1, apex, fr1, GoldBright, 0.3f);
            b.Tri(fr1, apex, fl1, GoldBright, 0.3f);
            b.Tri(fl1, apex, bl1, GoldBright, 0.3f);
        }
        else
        {
            b.Face(bl1, fl1, fr1, br1);
        }

        // Carved glowing sun-runes on all four faces so any yaw angle catches the eye
        int glyphs = broken ? 2 : 4;
        for (int face = 0; face < 4; face++)
        {
            Quaternion q = Quaternion.Euler(0, face * 90f, 0);
            for (int g = 0; g < glyphs; g++)
            {
                float t = (g + 0.65f) / (glyphs + 0.4f);
                float gy = Mathf.Lerp(y0 + 0.22f, topY - 0.22f, t);
                float gw = Mathf.Lerp(w0, w1, (gy - y0) / Mathf.Max(0.1f, topY - y0)) + 0.012f;
                CarveRune(b, q, gy, gw, (g + face + (int)seed) % 4);
            }
        }
    }

    // Draws an angular sun-carved rune glyph flush onto a Z=-gw face rotated by q.
    private static void CarveRune(Builder b, Quaternion q, float y, float zOut, int glyph)
    {
        void Bar(Vector2 a, Vector2 c, float thick, Color col, float glow = 0.92f)
        {
            Vector2 dir = (c - a).normalized;
            Vector2 n = new Vector2(-dir.y, dir.x) * (thick * 0.5f);
            Vector3 P(Vector2 uv) => q * new Vector3(uv.x, y + uv.y, -zOut);
            b.Face(P(a - n), P(c - n), P(c + n), P(a + n), col, glow);
        }

        const float s = 0.11f, th = 0.032f;
        switch (glyph)
        {
            case 0: // Sun-diamond + centre turquoise dot
                Bar(new Vector2(0, s), new Vector2(s, 0), th, RuneGlow);
                Bar(new Vector2(s, 0), new Vector2(0, -s), th, RuneGlow);
                Bar(new Vector2(0, -s), new Vector2(-s, 0), th, RuneGlow);
                Bar(new Vector2(-s, 0), new Vector2(0, s), th, RuneGlow);
                Bar(new Vector2(0, -0.025f), new Vector2(0, 0.025f), 0.045f, Turquoise, 0.95f);
                break;
            case 1: // Angular canyon chevron + vertical staff (matches skull-gate rune)
                Bar(new Vector2(-s, -s * 0.4f), new Vector2(0, s * 0.85f), th, RuneGlow);
                Bar(new Vector2(0, s * 0.85f), new Vector2(s, -s * 0.4f), th, RuneGlow);
                Bar(new Vector2(0, -s * 1.05f), new Vector2(0, s * 0.35f), th, RuneGlow);
                break;
            case 2: // Forked sun-trident rune
                Bar(new Vector2(-s * 0.85f, s * 0.9f), new Vector2(-s * 0.85f, 0), th, RuneGlow);
                Bar(new Vector2(s * 0.85f, s * 0.9f), new Vector2(s * 0.85f, 0), th, RuneGlow);
                Bar(new Vector2(-s * 0.85f, 0), new Vector2(s * 0.85f, 0), th, RuneGlow);
                Bar(new Vector2(0, -s), new Vector2(0, s * 0.95f), th, RuneGlow);
                break;
            default: // Hourglass sun-altar glyph
                Bar(new Vector2(-s * 0.9f, s * 0.85f), new Vector2(s * 0.9f, s * 0.85f), th, RuneGlow);
                Bar(new Vector2(s * 0.85f, s * 0.85f), new Vector2(-s * 0.85f, -s * 0.85f), th, RuneGlow);
                Bar(new Vector2(-s * 0.9f, -s * 0.85f), new Vector2(s * 0.9f, -s * 0.85f), th, RuneGlow);
                break;
        }
    }

    // Carved sandstone temple column: stepped plinth, fluted swollen shaft with glowing gold/rune collar, lotus-stepped capital.
    private static void Pillar(Builder b, float h, bool broken, float seed, bool plinth)
    {
        float r = 0.30f;
        if (plinth)
        {
            b.Block(Vector3.zero, new Vector3(r * 2.8f, 0.22f, r * 2.8f));
            b.Fluted(new Vector3(0, 0.22f, 0), new[]
            {
                new Vector3(r * 1.22f, 0f, 0f),
                new Vector3(r * 1.14f, 0.09f, 0f),
                new Vector3(r * 1.02f, 0.17f, 0f)
            }, 16, seed, 0f);
        }
        float y0 = plinth ? 0.39f : 0f;
        float shaft = broken ? h - y0 : h - y0 - 0.50f;
        var prof = new List<Vector3>();
        for (int i = 0; i <= 6; i++)
        {
            float k = i / 6f;
            prof.Add(new Vector3(r * (1.03f - 0.09f * k + 0.05f * Mathf.Sin(k * Mathf.PI)), y0 + shaft * k, 1f));
        }
        b.Fluted(Vector3.zero, prof.ToArray(), 16, seed, broken ? 0.18f : 0f);

        // Carved golden rune collar band mid-shaft
        if (shaft > 0.75f)
        {
            float ry = y0 + shaft * 0.58f;
            b.RingBand(ry, 0.10f, r * 1.05f, 16, GoldBright, 0.45f);
            b.RingBand(ry + 0.03f, 0.04f, r * 1.07f, 16, RuneGlow, 0.9f);
        }

        if (!broken)
        {
            float top = y0 + shaft;
            b.RingBand(top - 0.03f, 0.07f, r * 1.06f, 16, GoldBright, 0.3f);
            b.Fluted(Vector3.zero, new[]
            {
                new Vector3(r * 0.95f, top + 0.04f, 0.4f),
                new Vector3(r * 1.24f, top + 0.22f, 0.5f),
                new Vector3(r * 1.44f, top + 0.34f, 0.2f),
                new Vector3(r * 1.36f, top + 0.38f, 0f)
            }, 16, seed, 0f);
            b.Block(new Vector3(0, top + 0.36f, 0), new Vector3(r * 3.15f, 0.16f, r * 3.15f));
        }
    }

    // Carved temple lintel beam with stepped cornice and glowing sun-disc crest on front & back.
    private static void Lintel(Builder b)
    {
        b.Block(Vector3.zero, new Vector3(2.95f, 0.36f, 0.64f));
        b.Block(new Vector3(0, 0.36f, 0), new Vector3(3.18f, 0.13f, 0.74f));
        for (int s = -1; s <= 1; s += 2)
        {
            Quaternion q = s < 0 ? Quaternion.identity : Quaternion.Euler(0, 180f, 0);
            CarveRune(b, q, 0.19f, 0.332f, 0);
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 o = new Vector3(k * 0.68f, 0.19f, s * 0.332f);
                b.Ball(o, 0.055f, RuneGlow, 0.9f);
            }
        }
    }

    // Thick arched ancient rune stele tablet with carved sun-disc and angular glyphs.
    private static void Stele(Builder b, float seed)
    {
        b.Block(Vector3.zero, new Vector3(1.18f, 0.20f, 0.52f));
        b.Block(new Vector3(0, 0.20f, 0), new Vector3(0.96f, 1.35f, 0.34f));
        // Rounded crest top
        const int Segs = 8;
        for (int i = 0; i < Segs; i++)
        {
            float a0 = Mathf.PI * i / Segs, a1 = Mathf.PI * (i + 1) / Segs;
            Vector3 A0 = new Vector3(Mathf.Cos(a0) * 0.48f, 1.55f + Mathf.Sin(a0) * 0.34f, -0.17f);
            Vector3 A1 = new Vector3(Mathf.Cos(a1) * 0.48f, 1.55f + Mathf.Sin(a1) * 0.34f, -0.17f);
            Vector3 B0 = new Vector3(A0.x, A0.y, 0.17f), B1 = new Vector3(A1.x, A1.y, 0.17f);
            Vector3 C0 = new Vector3(0, 1.55f, -0.17f), C1 = new Vector3(0, 1.55f, 0.17f);
            b.Tri(C0, A1, A0);
            b.Tri(C1, B0, B1);
            b.Face(A0, A1, B1, B0);
        }
        for (int face = 0; face < 2; face++)
        {
            Quaternion q = Quaternion.Euler(0, face * 180f, 0);
            CarveRune(b, q, 1.42f, 0.182f, 0);
            CarveRune(b, q, 1.00f, 0.182f, 1 + ((int)seed % 2));
            CarveRune(b, q, 0.58f, 0.182f, 3);
        }
    }

    // Smooth terracotta desert amphora / relic urn with golden rim band and curved handles.
    private static void Urn(Builder b, bool tall, float seed)
    {
        float h = tall ? 1.15f : 0.82f, w = tall ? 0.34f : 0.40f;
        var outer = tall
            ? new[]
            {
                new Vector2(w * 0.48f, 0f), new Vector2(w * 0.95f, h * 0.28f), new Vector2(w * 1.04f, h * 0.52f),
                new Vector2(w * 0.52f, h * 0.78f), new Vector2(w * 0.46f, h * 0.90f), new Vector2(w * 0.64f, h),
                new Vector2(w * 0.60f, h * 1.03f)
            }
            : new[]
            {
                new Vector2(w * 0.56f, 0f), new Vector2(w * 1.05f, h * 0.36f), new Vector2(w * 0.98f, h * 0.66f),
                new Vector2(w * 0.62f, h * 0.88f), new Vector2(w * 0.76f, h), new Vector2(w * 0.70f, h * 1.04f)
            };
        var inner = new[] { new Vector2(w * 0.48f, h * 1.01f), new Vector2(w * 0.34f, h * 0.75f), new Vector2(0.001f, h * 0.68f) };
        b.Lathe(Vector3.zero, Quaternion.identity, outer, inner, 14);
        b.RingBand(h * 0.54f, 0.06f, w * (tall ? 1.04f : 1.01f), 14, GoldBright, 0.25f);
        if (tall)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                b.Sweep(new[]
                {
                    new Vector3(s * w * 0.88f, h * 0.56f, 0),
                    new Vector3(s * w * 1.22f, h * 0.76f, 0),
                    new Vector3(s * w * 0.52f, h * 0.92f, 0)
                }, 0.036f, 0.030f, 6, false);
            }
        }
    }

    // Layered flat-topped canyon sandstone spire / wind-eroded red-rock hoodoo (matches the flat-topped mesas in the background).
    private static void Hoodoo(Builder b, int variant, float seed)
    {
        int tiers = variant == 0 ? 4 : 3;
        float y = 0f;
        for (int i = 0; i < tiers; i++)
        {
            float th = (variant == 0 ? 0.62f : 0.56f) * (1f - i * 0.08f);
            // Narrower wind-scoured middle tier, wider flat sandstone cap tier above it
            float rx = (i == 1 ? 0.58f : 0.88f - i * 0.14f) * (variant == 0 ? 0.92f : 1.06f);
            float rz = rx * (0.78f + 0.14f * H(seed + i));
            Vector3 off = new Vector3((H(seed * 1.7f + i) - 0.5f) * 0.16f, y, (H(seed * 2.3f + i) - 0.5f) * 0.14f);
            b.FlatMesaTier(off, rx, rz, th, 9, seed + i * 2.1f, i, tiers);
            y += th * 0.92f;
        }
    }

    // Smooth sculpted desert saguaro cactus with curved upward arms and small desert blooms.
    private static void Saguaro(Builder b, int variant, float seed)
    {
        float h = variant == 0 ? 2.55f : 2.05f;
        b.Sweep(new[] { new Vector3(0, -0.05f, 0), new Vector3(0.03f, h * 0.5f, 0), new Vector3(0, h, 0) }, 0.20f, 0.17f, 10, true);
        b.Ball(new Vector3(0, h + 0.17f, 0), 0.075f, Bloom, 0.22f);

        int arms = variant == 0 ? 2 : 1;
        for (int i = 0; i < arms; i++)
        {
            float side = i == 0 ? 1f : -1f;
            float ay = h * (i == 0 ? 0.44f : 0.56f);
            float reach = 0.52f + 0.08f * i;
            float top = ay + (i == 0 ? 0.92f : 0.72f);
            Quaternion q = Quaternion.Euler(0, i * 28f + seed * 8f, 0);
            b.Sweep(new[]
            {
                q * new Vector3(side * 0.10f, ay, 0),
                q * new Vector3(side * reach * 0.88f, ay + 0.04f, 0),
                q * new Vector3(side * reach, ay + 0.34f, 0),
                q * new Vector3(side * reach, top, 0)
            }, 0.145f, 0.13f, 9, true);
            if (i == 0)
                b.Ball(q * new Vector3(side * reach, top + 0.13f, 0), 0.065f, Bloom, 0.22f);
        }
    }

    // Gleaming golden Sun-Disc Relic Idol with turquoise jewel heart & radiating sun-points.
    private static void SunIdol(Builder b)
    {
        b.Block(Vector3.zero, new Vector3(0.68f, 0.16f, 0.46f));
        b.Sweep(new[] { new Vector3(0, 0.14f, 0), new Vector3(0, 0.52f, 0) }, 0.14f, 0.10f, 8, false);
        // Sun-disc ring
        const int Segs = 14;
        Vector3 center = new Vector3(0, 0.92f, 0);
        for (int i = 0; i < Segs; i++)
        {
            float a0 = i * Mathf.PI * 2f / Segs, a1 = (i + 1) * Mathf.PI * 2f / Segs;
            Vector3 d0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0), d1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0);
            b.Face(center + d0 * 0.24f - Vector3.forward * 0.06f, center + d1 * 0.24f - Vector3.forward * 0.06f,
                   center + d1 * 0.44f - Vector3.forward * 0.04f, center + d0 * 0.44f - Vector3.forward * 0.04f, GoldBright, 0.45f);
            b.Face(center + d1 * 0.24f + Vector3.forward * 0.06f, center + d0 * 0.24f + Vector3.forward * 0.06f,
                   center + d0 * 0.44f + Vector3.forward * 0.04f, center + d1 * 0.44f + Vector3.forward * 0.04f, GoldBright, 0.45f);
            if (i % 2 == 0)
            {
                float am = (a0 + a1) * 0.5f;
                Vector3 tip = center + new Vector3(Mathf.Cos(am), Mathf.Sin(am), 0) * 0.64f;
                b.Tri(center + d0 * 0.43f, tip, center + d1 * 0.43f, RuneGlow, 0.85f);
                b.Tri(center + d1 * 0.43f, tip, center + d0 * 0.43f, RuneGlow, 0.85f);
            }
        }
        b.Ball(center, 0.21f, Turquoise, 0.95f);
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

        private int Add(Vector3 p, Color? c = null, float glow = 0f)
        {
            v.Add(p);
            fixedColor.Add(c);
            glows.Add(glow);
            return v.Count - 1;
        }

        public void Tri(Vector3 a, Vector3 b2, Vector3 c, Color? col = null, float glow = 0f)
        {
            t.Add(Add(a, col, glow));
            t.Add(Add(b2, col, glow));
            t.Add(Add(c, col, glow));
        }

        public void Face(Vector3 a, Vector3 b2, Vector3 c, Vector3 d, Color? col = null, float glow = 0f)
        {
            int i0 = Add(a, col, glow), i1 = Add(b2, col, glow), i2 = Add(c, col, glow), i3 = Add(d, col, glow);
            t.Add(i0); t.Add(i1); t.Add(i2);
            t.Add(i0); t.Add(i2); t.Add(i3);
        }

        public void Band(float y0, float y1, float halfW, Color col, float glow = 0f)
        {
            Vector3 P(float x, float y, float z) => new Vector3(x * halfW, y, z * halfW);
            Face(P(-1, y0, -1), P(-1, y1, -1), P(1, y1, -1), P(1, y0, -1), col, glow);
            Face(P(1, y0, 1), P(1, y1, 1), P(-1, y1, 1), P(-1, y0, 1), col, glow);
            Face(P(-1, y0, 1), P(-1, y1, 1), P(-1, y1, -1), P(-1, y0, -1), col, glow);
            Face(P(1, y0, -1), P(1, y1, -1), P(1, y1, 1), P(1, y0, 1), col, glow);
        }

        public void RingBand(float yCenter, float height, float radius, int sides, Color col, float glow = 0f)
        {
            float y0 = yCenter - height * 0.5f, y1 = yCenter + height * 0.5f;
            var r0 = new int[sides];
            var r1 = new int[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                r0[s] = Add(new Vector3(Mathf.Cos(a) * radius, y0, Mathf.Sin(a) * radius), col, glow);
                r1[s] = Add(new Vector3(Mathf.Cos(a) * radius, y1, Mathf.Sin(a) * radius), col, glow);
            }
            Rings(new List<int[]> { r0, r1 }, false);
        }

        private void Rings(List<int[]> rings, bool flip)
        {
            for (int r = 0; r < rings.Count - 1; r++)
            {
                int[] a = rings[r], c = rings[r + 1];
                int n = a.Length;
                for (int s = 0; s < n; s++)
                {
                    int s1 = (s + 1) % n;
                    if (flip) { t.Add(a[s]); t.Add(c[s1]); t.Add(c[s]); t.Add(a[s]); t.Add(a[s1]); t.Add(c[s1]); }
                    else { t.Add(a[s]); t.Add(c[s]); t.Add(c[s1]); t.Add(a[s]); t.Add(c[s1]); t.Add(a[s1]); }
                }
            }
        }

        public void Sweep(Vector3[] pts, float r0, float r1, int sides, bool cap)
        {
            const int Steps = 6;
            var centers = new List<Vector3>();
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 p0 = pts[Mathf.Max(i - 1, 0)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(i + 2, pts.Length - 1)];
                for (int k = 0; k < Steps; k++)
                {
                    float u = k / (float)Steps;
                    centers.Add(0.5f * (2 * p1 + (-p0 + p2) * u + (2 * p0 - 5 * p1 + 4 * p2 - p3) * u * u + (-p0 + 3 * p1 - 3 * p2 + p3) * u * u * u));
                }
            }
            centers.Add(pts[pts.Length - 1]);
            int count = centers.Count;
            var rings = new List<int[]>();
            Vector3 prevN = Vector3.zero, tanEnd = Vector3.up;
            float rEnd = r1;
            for (int i = 0; i < count; i++)
            {
                Vector3 tan = (centers[Mathf.Min(i + 1, count - 1)] - centers[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 n = i == 0
                    ? Vector3.Cross(tan, Mathf.Abs(tan.y) < 0.9f ? Vector3.up : Vector3.right).normalized
                    : Vector3.ProjectOnPlane(prevN, tan).normalized;
                prevN = n;
                Vector3 bin = Vector3.Cross(n, tan);
                float k = i / (float)(count - 1);
                float r = Mathf.Lerp(r0, r1, k);
                var ring = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    ring[s] = Add(centers[i] + (n * Mathf.Cos(a) + bin * Mathf.Sin(a)) * r);
                }
                rings.Add(ring);
                tanEnd = tan;
                rEnd = r;
            }
            if (cap)
            {
                Vector3 c = centers[count - 1];
                Vector3 n = prevN, bin = Vector3.Cross(n, tanEnd);
                for (int j = 1; j <= 3; j++)
                {
                    float phi = j / 4f * Mathf.PI * 0.5f, rr = rEnd * Mathf.Cos(phi);
                    Vector3 cc = c + tanEnd * rEnd * Mathf.Sin(phi) * 0.9f;
                    var ring = new int[sides];
                    for (int s = 0; s < sides; s++)
                    {
                        float a = s * Mathf.PI * 2f / sides;
                        ring[s] = Add(cc + (n * Mathf.Cos(a) + bin * Mathf.Sin(a)) * rr);
                    }
                    rings.Add(ring);
                }
                int apex = Add(c + tanEnd * rEnd * 0.9f);
                int[] top = rings[rings.Count - 1];
                for (int s = 0; s < sides; s++) { t.Add(top[s]); t.Add(apex); t.Add(top[(s + 1) % sides]); }
            }
            Rings(rings, false);
        }

        public void Lathe(Vector3 at, Quaternion q, Vector2[] outer, Vector2[] inner, int sides)
        {
            var rings = new List<int[]>();
            void Ring(Vector2 p, Color? c)
            {
                var ring = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    ring[s] = Add(at + q * new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x), c);
                }
                rings.Add(ring);
            }
            foreach (var p in outer) Ring(p, null);
            for (int i = 0; i < inner.Length; i++) Ring(inner[i], Color.Lerp(high * 0.8f, low * 0.45f, (i + 1f) / inner.Length));
            Rings(rings, false);
        }

        public void Ball(Vector3 c, float r, Color color, float glow = 0f)
        {
            const int Sides = 8, Rows = 4;
            var rings = new List<int[]>();
            int bottom = Add(c - Vector3.up * r, color, glow);
            for (int j = 1; j < Rows; j++)
            {
                float phi = -Mathf.PI * 0.5f + j * Mathf.PI / Rows;
                var ring = new int[Sides];
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * Mathf.PI * 2f / Sides;
                    ring[s] = Add(c + new Vector3(Mathf.Cos(a) * Mathf.Cos(phi), Mathf.Sin(phi), Mathf.Sin(a) * Mathf.Cos(phi)) * r, color, glow);
                }
                rings.Add(ring);
            }
            int top = Add(c + Vector3.up * r, color, glow);
            for (int s = 0; s < Sides; s++)
            {
                t.Add(bottom); t.Add(rings[0][s]); t.Add(rings[0][(s + 1) % Sides]);
                t.Add(top); t.Add(rings[Rows - 2][(s + 1) % Sides]); t.Add(rings[Rows - 2][s]);
            }
            Rings(rings, false);
        }

        public void Fluted(Vector3 at, Vector3[] profile, int sides, float seed, float jag)
        {
            var rings = new List<int[]>();
            for (int j = 0; j < profile.Length; j++)
            {
                var ring = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    float r = profile[j].x * (1f - profile[j].z * 0.065f * (s % 2));
                    float y = profile[j].y;
                    if (jag > 0 && j == profile.Length - 1)
                        y -= jag * (0.5f + 0.5f * Mathf.Sin(a * 2f + seed) + 0.55f * H(s + seed));
                    ring[s] = Add(at + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r));
                }
                rings.Add(ring);
            }
            Rings(rings, false);
            int[] top = rings[rings.Count - 1];
            float cy = profile[profile.Length - 1].y - (jag > 0 ? jag * 0.85f : 0f);
            int c = Add(at + new Vector3(0, cy, 0));
            for (int s = 0; s < sides; s++) { t.Add(top[s]); t.Add(c); t.Add(top[(s + 1) % sides]); }
        }

        public void FlatMesaTier(Vector3 at, float rx, float rz, float height, int sides, float seed, int tier, int totalTiers)
        {
            Color bandLo = Color.Lerp(HoodooDeep, HoodooSun, tier / (float)totalTiers);
            Color bandHi = Color.Lerp(HoodooSun, StoneSun, Mathf.Clamp01((tier + 0.7f) / totalTiers));
            var r0 = new int[sides];
            var r1 = new int[sides];
            var rTop = new int[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                float jag = 0.88f + 0.16f * Mathf.Sin(a * 3f + seed) + 0.08f * Mathf.Cos(a * 5f - seed);
                float x0 = Mathf.Cos(a) * rx * jag, z0 = Mathf.Sin(a) * rz * jag;
                float taper = tier == 1 ? 0.86f : 0.93f;
                r0[s] = Add(at + new Vector3(x0, 0f, z0), bandLo);
                r1[s] = Add(at + new Vector3(x0 * taper, height * 0.86f, z0 * taper), bandHi);
                rTop[s] = Add(at + new Vector3(x0 * taper * 0.92f, height, z0 * taper * 0.92f), StoneSun);
            }
            Rings(new List<int[]> { r0, r1, rTop }, false);
            int c = Add(at + new Vector3(0f, height + 0.015f, 0f), StoneSun);
            for (int s = 0; s < sides; s++)
            {
                t.Add(rTop[s]); t.Add(c); t.Add(rTop[(s + 1) % sides]);
            }
        }

        public void Block(Vector3 bottomCenter, Vector3 size)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => bottomCenter + new Vector3(x * h.x, h.y + y * h.y, z * h.z);
            Face(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1));
            Face(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1));
            Face(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1));
            Face(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));
            Face(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
        }

        public Mesh Build(string name)
        {
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var p in v) { minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
            var colors = new Color[v.Count];
            for (int i = 0; i < v.Count; i++)
            {
                float k = Mathf.Clamp01((v[i].y - minY) / Mathf.Max(0.01f, maxY - minY));
                Color c = fixedColor[i] ?? Color.Lerp(low, high, Mathf.SmoothStep(0f, 1f, Mathf.Pow(k, 0.82f)));
                c.a = glows[i];
                colors[i] = c;
            }
            var verts = v.ToArray();
            for (int i = 0; i < verts.Length; i++) verts[i].y -= Mathf.Max(0f, minY);
            var mesh = new Mesh { name = "Desert " + name, vertices = verts, colors = colors, triangles = t.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
