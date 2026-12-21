using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Theme (2) crisp Alpine snow-pass models generated in code (cached once and appended via PropMesh.Imported):
/// snow-laden evergreens, glowing glacial ice crystals, frost-rimmed stone portal waymarkers (echoing the center stone arch),
/// carved snow runestones, snow-capped alpine granite crags and wooden skis.
/// </summary>
internal static class AlpineKit
{
    private static readonly Color SnowShade = Hex(0xcbe0f4), SnowPure = Hex(0xf7fcff);
    private static readonly Color PineDeep = Hex(0x295462), PineHigh = Hex(0x467b87);
    private static readonly Color BarkDeep = Hex(0x472e24), BarkHigh = Hex(0x754b38);
    private static readonly Color StoneDeep = Hex(0x3a4c5e), StoneHigh = Hex(0x7e96ae);
    private static readonly Color IceDeep = Hex(0x1f68a6), IceMid = Hex(0x5ac4f0), IceBright = Hex(0xd8f8ff);
    private static readonly Color RuneGlow = Hex(0x74ecff);
    private static readonly Color SkiWood = Hex(0xa65832), SkiTrim = Hex(0x20689c);

    private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

    private static Color Hex(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
    private static float H(float n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.547f, 1f);

    public static Mesh Get(string name)
    {
        if (cache.TryGetValue(name, out Mesh mesh) && mesh != null) return mesh;
        int variant = char.IsDigit(name[name.Length - 1]) ? name[name.Length - 1] - '0' : 0;
        string shape = char.IsDigit(name[name.Length - 1]) ? name.Substring(0, name.Length - 1) : name;
        float seed = variant * 3.71f + shape.Length * 1.9f;

        Builder b;
        switch (shape)
        {
            case "pine":
                b = new Builder(PineDeep, PineHigh);
                Pine(b, variant == 0 ? 4.4f : variant == 1 ? 3.1f : 1.75f, seed);
                break;
            case "crystal":
                b = new Builder(IceDeep, IceBright);
                IceCluster(b, variant == 0 ? 2.25f : 1.25f, seed);
                break;
            case "waymarker":
                b = new Builder(StoneDeep, StoneHigh);
                StoneArch(b);
                break;
            case "runestone":
                b = new Builder(StoneDeep, StoneHigh);
                Runestone(b, seed);
                break;
            case "rock":
                b = new Builder(StoneDeep, StoneHigh);
                SnowRock(b, variant, seed);
                break;
            case "ski":
                b = new Builder(SkiWood, SkiWood);
                SkiPair(b);
                break;
            default:
                return null;
        }
        cache[name] = mesh = b.Build(name);
        return mesh;
    }

    // Lush snow-laden Alpine evergreen: tapered trunk + 4 scalloped boreal bough skirts bowed under plump rounded snow cushions.
    private static void Pine(Builder b, float h, float seed)
    {
        // Trunk
        b.LatheColored(8, BarkDeep, BarkHigh, 0f, new[]
        {
            new Vector2(h * 0.068f, -0.05f),
            new Vector2(h * 0.052f, h * 0.25f),
            new Vector2(h * 0.025f, h * 0.72f)
        });

        int tiers = h > 2.2f ? 4 : 3;
        for (int k = 0; k < tiers; k++)
        {
            float frac = k / (float)tiers;
            float y0 = h * (0.14f + frac * 0.58f);
            float th = h * (0.34f - frac * 0.03f);
            float r = h * (0.31f - frac * 0.055f);
            float yaw = k * 0.63f + seed;
            const int Lobes = 7, Segs = Lobes * 3;

            // Dark frosted evergreen bough skirt underneath
            var bot = new int[Segs];
            var mid = new int[Segs];
            var snowRim = new int[Segs];
            var snowCrown = new int[Segs];
            var topCol = Color.Lerp(PineDeep, PineHigh, 0.4f + 0.5f * frac);

            for (int s = 0; s < Segs; s++)
            {
                float a = s * Mathf.PI * 2f / Segs + yaw;
                float lobe = 0.86f + 0.18f * Mathf.Cos(Lobes * a);
                float droop = -0.06f * th * Mathf.Cos(Lobes * a);
                float rb = r * lobe;
                bot[s] = b.Add(new Vector3(Mathf.Cos(a) * rb, y0 + droop, Mathf.Sin(a) * rb), PineDeep);
                mid[s] = b.Add(new Vector3(Mathf.Cos(a) * rb * 0.90f, y0 + th * 0.17f + droop * 0.6f, Mathf.Sin(a) * rb * 0.90f), topCol);
                // Thick rounded snow cushion draped generously over the bough top
                float rs = rb * 0.97f;
                snowRim[s] = b.Add(new Vector3(Mathf.Cos(a) * rs, y0 + th * 0.18f + droop * 0.65f, Mathf.Sin(a) * rs), SnowShade, 0.16f);
                snowCrown[s] = b.Add(new Vector3(Mathf.Cos(a) * rs * 0.60f, y0 + th * 0.60f, Mathf.Sin(a) * rs * 0.60f), SnowPure, 0.24f);
            }
            b.ConnectRings(bot, mid);
            b.ConnectRings(mid, snowRim);
            b.ConnectRings(snowRim, snowCrown);
            int apex = b.Add(new Vector3(0f, y0 + th * (k == tiers - 1 ? 1.18f : 0.98f), 0f), SnowPure, 0.26f);
            b.CapRing(snowCrown, apex);
        }
    }

    // Translucent glowing Glacial Ice-Crystal cluster rising out of a snow collar.
    private static void IceCluster(Builder b, float h, float seed)
    {
        // Soft snow base collar
        b.LatheColored(10, SnowShade, SnowPure, 0.16f, new[]
        {
            new Vector2(h * 0.42f, -0.04f),
            new Vector2(h * 0.34f, h * 0.12f),
            new Vector2(h * 0.16f, h * 0.20f)
        });

        // Main central ice spire + 4 angled companion quartz shards
        int count = h > 1.6f ? 5 : 3;
        for (int i = 0; i < count; i++)
        {
            float sh = i == 0 ? h : h * (0.48f + 0.26f * H(seed + i * 2.3f));
            float sr = sh * (i == 0 ? 0.18f : 0.15f);
            float ang = i * 2.399f + seed;
            float dist = i == 0 ? 0f : h * 0.17f;
            Vector3 basePos = new Vector3(Mathf.Cos(ang) * dist, 0.04f, Mathf.Sin(ang) * dist);
            Quaternion q = i == 0
                ? Quaternion.Euler(4f, seed * 25f, -5f)
                : Quaternion.Euler((H(seed + i) - 0.5f) * 32f, ang * Mathf.Rad2Deg, (i % 2 == 0 ? 1 : -1) * (16f + 10f * H(seed + i * 3f)));
            IceShard(b, basePos, q, sr, sh);
        }
    }

    private static void IceShard(Builder b, Vector3 at, Quaternion q, float r, float h)
    {
        const int Sides = 6;
        var r0 = new int[Sides];
        var r1 = new int[Sides];
        var r2 = new int[Sides];
        for (int s = 0; s < Sides; s++)
        {
            float a = s * Mathf.PI * 2f / Sides;
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            r0[s] = b.Add(at + q * (d * r * 0.92f), IceDeep, 0.28f);
            r1[s] = b.Add(at + q * (d * r * 1.06f + Vector3.up * (h * 0.64f)), IceMid, 0.58f);
            r2[s] = b.Add(at + q * (d * r * 0.55f + Vector3.up * (h * 0.86f)), IceBright, 0.85f);
        }
        b.ConnectRings(r0, r1);
        b.ConnectRings(r1, r2);
        int tip = b.Add(at + q * (Vector3.up * h), IceBright, 0.96f);
        b.CapRing(r2, tip);
    }

    // Carved slate-blue Alpine Stone Portal Archway echoing the user's big center stone arch, topped with fresh snow & icicles.
    private static void StoneArch(Builder b)
    {
        // Twin stepped stone piers
        for (int s = -1; s <= 1; s += 2)
        {
            b.Block(new Vector3(s * 0.96f, 0f, 0f), new Vector3(0.66f, 0.28f, 0.68f), StoneDeep, StoneHigh * 0.85f);
            b.Block(new Vector3(s * 0.96f, 0.28f, 0f), new Vector3(0.54f, 1.38f, 0.56f), StoneDeep, StoneHigh);
            // Capital collar block (exact motif of Layer_2@2x.png)
            b.Block(new Vector3(s * 0.96f, 1.66f, 0f), new Vector3(0.72f, 0.26f, 0.70f), StoneHigh * 0.85f, StoneHigh);
            // Snow drift piled against pier base
            b.Dome(new Vector3(s * 1.18f, 0f, -0.18f), 0.44f, 0.30f, 0.40f, SnowShade, SnowPure, 0.16f);
        }

        // Semicircular segmented stone arch (7 voussoirs from 0..180 deg)
        const int Segs = 8;
        float radius = 0.96f, thick = 0.24f, depth = 0.26f, cy = 1.90f;
        for (int i = 0; i < Segs; i++)
        {
            float a0 = Mathf.PI * i / Segs, a1 = Mathf.PI * (i + 1) / Segs;
            Vector3 P(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r, z);
            Color cIn = StoneDeep * 1.15f, cOut = StoneHigh;
            // Front (-Z) & Back (+Z) arch faces
            b.Face(P(a0, radius - thick, -depth), P(a0, radius + thick, -depth), P(a1, radius + thick, -depth), P(a1, radius - thick, -depth), cOut);
            b.Face(P(a1, radius - thick, depth), P(a1, radius + thick, depth), P(a0, radius + thick, depth), P(a0, radius - thick, depth), cOut);
            // Inner soffit & clean carved stone extrados (no snow cap on top of the gate head, matching the center stone arch)
            b.Face(P(a0, radius - thick, depth), P(a0, radius - thick, -depth), P(a1, radius - thick, -depth), P(a1, radius - thick, depth), cIn);
            b.Face(P(a0, radius + thick, -depth), P(a0, radius + thick, depth), P(a1, radius + thick, depth), P(a1, radius + thick, -depth), cOut);
        }

        // Translucent frost icicles hanging naturally under the arch soffit
        for (int k = -2; k <= 2; k++)
        {
            float ix = k * 0.28f;
            float iy = cy + Mathf.Sqrt(Mathf.Max(0.05f, (radius - thick) * (radius - thick) - ix * ix));
            float ilen = 0.22f + (k % 2 == 0 ? 0.14f : 0.06f);
            IceShard(b, new Vector3(ix, iy, -depth * 0.55f), Quaternion.Euler(180f, k * 37f, 0f), 0.038f, ilen);
        }

        // Glowing frost-blue keystone rune crystal at arch crown
        b.Ball(new Vector3(0f, cy + radius, -depth - 0.04f), 0.13f, RuneGlow, 0.95f);
    }

    // Carved Alpine stone milestone with chiseled cornice top and glowing cyan snowflake-diamond rune (no puffy dome cap).
    private static void Runestone(Builder b, float seed)
    {
        b.Block(Vector3.zero, new Vector3(0.92f, 0.20f, 0.62f), StoneDeep, StoneHigh * 0.85f);
        b.Block(new Vector3(0f, 0.20f, 0f), new Vector3(0.68f, 1.48f, 0.40f), StoneDeep, StoneHigh);
        b.Block(new Vector3(0f, 1.68f, 0f), new Vector3(0.76f, 0.11f, 0.48f), StoneDeep, StoneHigh);
        b.Block(new Vector3(0f, 1.79f, 0f), new Vector3(0.52f, 0.08f, 0.32f), StoneHigh * 0.9f, StoneHigh);

        // Glowing frost-blue vertical diamond rune on front & back
        for (int face = -1; face <= 1; face += 2)
        {
            float z = face * 0.215f;
            b.Face(new Vector3(0f, 1.30f, z), new Vector3(0.14f, 1.02f, z), new Vector3(0f, 0.74f, z), new Vector3(-0.14f, 1.02f, z), RuneGlow, 0.92f);
            b.Ball(new Vector3(0f, 1.02f, z + face * 0.01f), 0.055f, IceBright, 1f);
        }
    }

    // Smooth weathered Alpine granite rock draped with a thick sculpted snow blanket.
    private static void SnowRock(Builder b, int variant, float seed)
    {
        float rx = variant == 0 ? 0.88f : 0.62f;
        float ry = variant == 0 ? 0.68f : 0.48f;
        float rz = rx * 0.84f;
        const int Sides = 9;
        var r0 = new int[Sides];
        var r1 = new int[Sides];
        var r2 = new int[Sides];
        for (int s = 0; s < Sides; s++)
        {
            float a = s * Mathf.PI * 2f / Sides;
            float j = 0.88f + 0.16f * Mathf.Sin(a * 3f + seed);
            r0[s] = b.Add(new Vector3(Mathf.Cos(a) * rx * j, -0.05f, Mathf.Sin(a) * rz * j), StoneDeep);
            r1[s] = b.Add(new Vector3(Mathf.Cos(a) * rx * 0.92f * j, ry * 0.56f, Mathf.Sin(a) * rz * 0.92f * j), StoneHigh);
            r2[s] = b.Add(new Vector3(Mathf.Cos(a) * rx * 0.74f * j, ry * 0.86f, Mathf.Sin(a) * rz * 0.74f * j), SnowShade, 0.16f);
        }
        b.ConnectRings(r0, r1);
        b.ConnectRings(r1, r2);
        int apex = b.Add(new Vector3(0f, ry * 1.04f, 0f), SnowPure, 0.24f);
        b.CapRing(r2, apex);
    }

    // Pair of carved wooden Alpine skis & poles planted at a jaunty angle in the snow.
    private static void SkiPair(Builder b)
    {
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 off = new Vector3(s * 0.14f, 0f, 0f);
            b.Block(off, new Vector3(0.11f, 1.48f, 0.035f), SkiWood, SkiTrim);
            // Curved ski tip
            b.Face(off + new Vector3(-0.055f, 1.48f, -0.018f), off + new Vector3(0.055f, 1.48f, -0.018f),
                   off + new Vector3(0.02f, 1.66f, -0.09f), off + new Vector3(-0.02f, 1.66f, -0.09f), SkiTrim, 0.12f);
            // Dark binding block
            b.Block(off + new Vector3(0f, 0.64f, -0.025f), new Vector3(0.10f, 0.18f, 0.05f), StoneDeep, StoneDeep);
        }
        // Crossed ski pole
        b.Block(new Vector3(0.32f, 0f, 0.08f), new Vector3(0.03f, 1.26f, 0.03f), StoneHigh, SnowPure);
        b.Dome(new Vector3(0.32f, 0.14f, 0.08f), 0.10f, 0.03f, 0.10f, StoneDeep, StoneDeep, 0f);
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

        public void LatheColored(int sides, Color cLow, Color cHigh, float glow, Vector2[] prof)
        {
            var rings = new List<int[]>();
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

        public void Dome(Vector3 at, float rx, float ry, float rz, Color cLow, Color cHigh, float glow)
        {
            const int Sides = 10;
            var r0 = new int[Sides];
            var r1 = new int[Sides];
            for (int s = 0; s < Sides; s++)
            {
                float a = s * Mathf.PI * 2f / Sides;
                r0[s] = Add(at + new Vector3(Mathf.Cos(a) * rx, 0f, Mathf.Sin(a) * rz), cLow, glow * 0.7f);
                r1[s] = Add(at + new Vector3(Mathf.Cos(a) * rx * 0.62f, ry * 0.72f, Mathf.Sin(a) * rz * 0.62f), cHigh, glow);
            }
            ConnectRings(r0, r1);
            int apex = Add(at + new Vector3(0f, ry, 0f), cHigh, glow);
            CapRing(r1, apex);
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
            for (int rIdx = 0; rIdx < rings.Count - 1; rIdx++) ConnectRings(rings[rIdx], rings[rIdx + 1]);
        }

        public void Block(Vector3 bottomCenter, Vector3 size, Color? cBot = null, Color? cTop = null)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => bottomCenter + new Vector3(x * h.x, h.y + y * h.y, z * h.z);
            Color sideCol = cBot ?? low;
            Color topCol = cTop ?? high;
            Face(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), sideCol);
            Face(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), sideCol);
            Face(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), sideCol);
            Face(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), sideCol);
            Face(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), topCol);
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
            var verts = v.ToArray();
            for (int i = 0; i < verts.Length; i++) verts[i].y -= Mathf.Max(0f, minY);
            var mesh = new Mesh { name = "Alpine " + name, vertices = verts, colors = colors, triangles = t.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
