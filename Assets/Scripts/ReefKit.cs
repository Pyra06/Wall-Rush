using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Theme (6) coral and kelp, generated in code (our own models). Style: chunky, fully smooth surfaces with rounded
/// tips, a soft vertical fade from a deep base colour to a pastel tip, and small yellow polyps as accents.
/// Each mesh is welded (shared vertices) so normals are smooth; colours are raw (unlit) and PropMesh.Imported lights them.
/// Names: "stag", "finger", "frond", "vase", "barrel", "table", "kelp" followed by a palette digit, e.g. "stag2".
/// </summary>
internal static class ReefKit
{
    // Deep base -> pastel tip
    private static readonly Color[,] Palettes =
    {
        { Hex(0xc23a52), Hex(0xffb4a2) }, // coral
        { Hex(0xa8357f), Hex(0xffc2ea) }, // pink
        { Hex(0x5b45b8), Hex(0xd9c8ff) }, // lilac
        { Hex(0xc8702a), Hex(0xffe39a) }, // gold
        { Hex(0x24879e), Hex(0xa9fff0) }, // aqua
        { Hex(0xd9573a), Hex(0xffd3ac) }, // peach
    };
    private static readonly Color Polyp = Hex(0xffe27a);
    private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

    private static Color Hex(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);
    private static float H(float n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.547f, 1f);

    public static Mesh Get(string name)
    {
        if (cache.TryGetValue(name, out Mesh mesh) && mesh != null) return mesh;
        int palette = name[name.Length - 1] - '0';
        string shape = name.Substring(0, name.Length - 1);
        var b = new Builder(Palettes[palette % 6, 0], Palettes[palette % 6, 1]);
        float seed = palette * 3.7f + shape.Length;
        switch (shape)
        {
        case "stag": Staghorn(b, seed); break;
        case "finger": Fingers(b, seed); break;
        case "frond": Fronds(b, seed); break;
        case "vase": Vases(b, seed); break;
        case "barrel": Barrels(b, seed); break;
        case "table": Table(b, seed); break;
        case "kelp": b = new Builder(Hex(0x174f45), Hex(0xa9d86e)); Kelp(b, seed); break;
        // Sunken ruins: weathered marble with an algae-green base
        case "column": b = new Builder(Hex(0x3d7a72), Hex(0xbad9d1)); Column(b, 2.6f, false, seed); break;
        case "broken": b = new Builder(Hex(0x3d7a72), Hex(0xb3d3cb)); Column(b, 1.1f + palette * 0.45f, true, seed); break;
        case "drum": b = new Builder(Hex(0x4f8a80), Hex(0xadcfc7)); Column(b, 0.9f, true, seed, plinth: false); break;
        case "lintel": b = new Builder(Hex(0x4f8a80), Hex(0xbad9d1)); b.Block(new Vector3(0, 0, 0), new Vector3(2.9f, 0.42f, 0.62f), 0.06f); break;
        case "block": b = new Builder(Hex(0x3d7a72), Hex(0xadcfc7)); b.Block(new Vector3(0, 0, 0), new Vector3(0.8f, 0.55f, 0.7f), 0.08f); break;
        case "trident": b = new Builder(Hex(0x7a5520), Hex(0xffd98a)); Trident(b); break;
        default: return null;
        }
        cache[name] = mesh = b.Build(name);
        return mesh;
    }

    // ---------- shapes ----------

    // Chunky branching coral: a short trunk forking into thick, gently curving arms with round tips.
    private static void Staghorn(Builder b, float seed)
    {
        void Arm(Vector3 from, Vector3 dir, float length, float r0, int depth, float s)
        {
            Vector3 bend = new Vector3(H(s) - 0.5f, 0.25f, H(s + 2) - 0.5f) * 0.5f;
            Vector3 mid = from + dir * length * 0.5f + bend * length * 0.25f;
            Vector3 end = from + Vector3.Lerp(dir + bend * 0.5f, Vector3.up, 0.25f).normalized * length;
            float r1 = r0 * 0.8f;
            b.Sweep(new[] { from - dir * r0 * 0.5f, mid, end }, r0, r1, 8, depth == 0);
            if (depth == 0) return;
            Vector3 d = (end - mid).normalized;
            int kids = depth == 2 ? 3 : 2;
            for (int k = 0; k < kids; k++)
            {
                float yaw = k * 360f / kids + s * 50f + 25f;
                Vector3 side = Quaternion.AngleAxis(yaw, d) * Vector3.Cross(d, Vector3.forward + Vector3.right * 0.3f).normalized;
                Vector3 nd = (d * 0.75f + side * 0.6f).normalized;
                Arm(end - d * r1, nd, length * 0.72f, r1 * 0.92f, depth - 1, s * 1.31f + k * 4.7f);
            }
        }
        Arm(Vector3.zero, Vector3.up, 0.75f, 0.17f, 2, seed);
    }

    // Upright finger coral: a tight bunch of thick fingers, the tallest in the middle.
    private static void Fingers(Builder b, float seed)
    {
        for (int i = 0; i < 7; i++)
        {
            float a = i * 2.4f + seed, r = i == 0 ? 0 : 0.13f + 0.07f * H(i + seed);
            Vector3 foot = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
            Vector3 lean = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (0.12f + 0.1f * H(i * 3 + seed));
            float h = (i == 0 ? 1.0f : 0.55f + 0.35f * H(i * 5 + seed));
            float rad = 0.085f + 0.02f * H(i + 9);
            b.Sweep(new[] { foot - Vector3.up * 0.05f, foot + lean * 0.4f + Vector3.up * h * 0.5f, foot + lean + Vector3.up * h }, rad * 1.1f, rad, 8, true);
            if (i % 2 == 0) b.Ball(foot + lean + Vector3.up * (h + rad * 0.6f), rad * 0.45f, Polyp);
        }
    }

    // Leaf coral: broad, flat, rounded fronds fanning up from one base.
    private static void Fronds(Builder b, float seed)
    {
        b.Sweep(new[] { Vector3.down * 0.05f, Vector3.up * 0.2f }, 0.12f, 0.1f, 8, false);
        for (int i = 0; i < 7; i++)
        {
            float yaw = i * 51f + seed * 20f, tilt = 18f + 22f * H(i + seed);
            Quaternion q = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, -tilt);
            float len = 0.65f + 0.35f * H(i * 2 + seed);
            Vector3 p0 = Vector3.up * 0.15f, p1 = p0 + q * new Vector3(0.05f, len * 0.55f, 0), p2 = p0 + q * new Vector3(0.12f, len, 0);
            // flat blade: wide in the plane facing out, thin across
            b.Sweep(new[] { p0, p1, p2 }, 0.06f, 0.05f, 8, true, flat: 0.3f, bulge: 2.8f, flatAxis: q * Vector3.forward);
        }
    }

    // Vase sponges: a tall hollow vase with a flared lip and polyps, and a smaller one leaning beside it.
    private static void Vases(Builder b, float seed)
    {
        void Vase(Vector3 at, float h, float w, float tilt, float yaw)
        {
            Quaternion q = Quaternion.Euler(0, yaw, tilt);
            var outer = new[] { new Vector2(w * 0.55f, 0), new Vector2(w * 0.75f, h * 0.3f), new Vector2(w * 0.85f, h * 0.7f), new Vector2(w * 1.1f, h), new Vector2(w * 1.05f, h * 1.05f) };
            var inner = new[] { new Vector2(w * 0.85f, h * 1.03f), new Vector2(w * 0.68f, h * 0.8f), new Vector2(w * 0.35f, h * 0.55f), new Vector2(0.001f, h * 0.5f) };
            b.Lathe(at, q, outer, inner, 12);
            for (int k = 0; k < 7; k++)
            {
                float a = k * Mathf.PI * 2 / 7 + seed;
                b.Ball(at + q * new Vector3(Mathf.Cos(a) * w * 1.07f, h * 1.05f, Mathf.Sin(a) * w * 1.07f), w * 0.16f, Polyp);
            }
        }
        Vase(Vector3.zero, 1.0f, 0.24f, 4f, seed * 30);
        Vase(new Vector3(0.36f, 0, 0.12f), 0.62f, 0.17f, -16f, seed * 30 + 90);
    }

    // Barrel sponges: three short, bulging, hollow barrels of different sizes huddled together.
    private static void Barrels(Builder b, float seed)
    {
        for (int i = 0; i < 3; i++)
        {
            float a = i * 2.1f + seed, r = 0.26f;
            float h = i == 0 ? 0.75f : 0.5f + 0.12f * i, w = i == 0 ? 0.3f : 0.22f;
            Vector3 at = new Vector3(Mathf.Cos(a) * r * (i == 0 ? 0 : 1), 0, Mathf.Sin(a) * r * (i == 0 ? 0 : 1));
            Quaternion q = Quaternion.Euler(0, a * 57f, i == 0 ? 0 : 10f);
            var outer = new[] { new Vector2(w * 0.8f, 0), new Vector2(w * 1.05f, h * 0.35f), new Vector2(w, h * 0.75f), new Vector2(w * 0.86f, h), new Vector2(w * 0.8f, h * 1.04f) };
            var inner = new[] { new Vector2(w * 0.62f, h * 1.02f), new Vector2(w * 0.6f, h * 0.7f), new Vector2(0.001f, h * 0.62f) };
            b.Lathe(at, q, outer, inner, 12);
            if (i == 1)
                for (int k = 0; k < 3; k++)
                    b.Ball(at + q * new Vector3(0.04f * (k - 1), h * 0.85f + 0.05f * k, 0.03f * k), 0.06f, Polyp);
        }
    }

    // Table coral: a short stem under a broad, gently rippled plate with a rounded rim.
    private static void Table(Builder b, float seed)
    {
        b.Sweep(new[] { Vector3.down * 0.05f, new Vector3(0.04f, 0.35f, 0), new Vector3(0.02f, 0.7f, 0.03f) }, 0.09f, 0.11f, 8, false);
        b.Plate(new Vector3(0.02f, 0.72f, 0.03f), 0.8f, 0.07f, seed);
    }

    // Kelp: a stalk carrying long, wavy, flat blades that fan upward.
    private static void Kelp(Builder b, float seed)
    {
        b.Sweep(new[] { Vector3.down * 0.05f, new Vector3(0.03f, 0.5f, 0), new Vector3(-0.02f, 1.0f, 0.02f) }, 0.045f, 0.035f, 6, false);
        for (int i = 0; i < 6; i++)
        {
            float y = 0.15f + i * 0.17f, yaw = i * 137f + seed * 40f, len = 1.3f + 0.9f * H(i + seed) - i * 0.08f;
            Quaternion q = Quaternion.Euler(0, yaw, 0);
            var path = new Vector3[6];
            for (int k = 0; k < 6; k++)
            {
                float t = k / 5f;
                path[k] = new Vector3(0, y, 0) + q * new Vector3(0.18f * t + 0.12f * Mathf.Sin(t * 5 + i), t * len, 0.08f * Mathf.Sin(t * 7 + i * 2));
            }
            b.Sweep(path, 0.045f, 0.025f, 6, true, flat: 0.16f, bulge: 3.4f, flatAxis: q * Vector3.forward);
        }
    }

    // Fluted marble column: square plinth, fluted shaft with a slight swell, flared capital; or broken with a jagged top.
    private static void Column(Builder b, float h, bool broken, float seed, bool plinth = true)
    {
        float r = 0.28f;
        if (plinth)
        {
            b.Block(new Vector3(0, 0, 0), new Vector3(r * 2.7f, 0.22f, r * 2.7f), 0.04f);
            b.Fluted(new Vector3(0, 0.22f, 0), new[] { new Vector3(r * 1.18f, 0, 0), new Vector3(r * 1.12f, 0.08f, 0), new Vector3(r, 0.16f, 0) }, 20, seed, 0);
        }
        float y0 = plinth ? 0.38f : 0f, shaft = broken ? h - y0 : h - y0 - 0.45f;
        var prof = new List<Vector3>();
        for (int i = 0; i <= 6; i++)
        {
            float k = i / 6f;
            prof.Add(new Vector3(r * (1.02f - 0.1f * k + 0.04f * Mathf.Sin(k * Mathf.PI)), y0 + shaft * k, 1));
        }
        b.Fluted(Vector3.zero, prof.ToArray(), 20, seed, broken ? 0.16f : 0);
        if (!broken)
        {
            float top = y0 + shaft;
            b.Fluted(Vector3.zero, new[] { new Vector3(r * 0.9f, top, 0), new Vector3(r * 1.05f, top + 0.1f, 0), new Vector3(r * 1.35f, top + 0.26f, 0), new Vector3(r * 1.42f, top + 0.3f, 0) }, 20, seed, 0);
            b.Block(new Vector3(0, top + 0.3f, 0), new Vector3(r * 3.1f, 0.16f, r * 3.1f), 0.03f);
        }
    }

    // A great trident: long shaft with a binding, crossbar and three barbed prongs.
    private static void Trident(Builder b)
    {
        b.Sweep(new[] { new Vector3(0, -0.1f, 0), new Vector3(0, 1.4f, 0), new Vector3(0, 2.6f, 0) }, 0.085f, 0.075f, 8, false);
        b.Sweep(new[] { new Vector3(0, 2.0f, 0), new Vector3(0, 2.18f, 0) }, 0.12f, 0.12f, 8, false); // binding
        b.Sweep(new[] { new Vector3(-0.42f, 2.62f, 0), new Vector3(0, 2.55f, 0), new Vector3(0.42f, 2.62f, 0) }, 0.075f, 0.075f, 8, false); // crossbar
        for (int i = -1; i <= 1; i++)
        {
            float x = i * 0.42f, len = i == 0 ? 0.95f : 0.75f;
            b.Sweep(new[] { new Vector3(x, 2.55f, 0), new Vector3(x * 1.05f, 2.55f + len * 0.6f, 0), new Vector3(x * 1.02f, 2.55f + len, 0) }, 0.075f, 0.015f, 8, true);
            // barb pointing back down and out
            b.Sweep(new[] { new Vector3(x * 1.04f, 2.55f + len * 0.7f, 0), new Vector3(x * 1.04f + (i == 0 ? 0.1f : i * 0.1f), 2.55f + len * 0.55f, 0) }, 0.045f, 0.01f, 6, true);
        }
    }

    // ---------- builder ----------

    private sealed class Builder
    {
        private readonly List<Vector3> v = new List<Vector3>();
        private readonly List<Color?> fixedColor = new List<Color?>();
        private readonly List<int> t = new List<int>();
        private readonly Color low, high;

        public Builder(Color low, Color high) { this.low = low; this.high = high; }

        private int Add(Vector3 p, Color? c) { v.Add(p); fixedColor.Add(c); return v.Count - 1; }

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

        /// <summary>Smooth tube along a curve (Catmull-Rom through the points). Optional rounded end cap.
        /// flat squashes the cross-section along flatAxis; bulge widens the middle (for blades).</summary>
        public void Sweep(Vector3[] pts, float r0, float r1, int sides, bool cap, float flat = 1f, float bulge = 0f, Vector3? flatAxis = null)
        {
            const int Steps = 7;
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
            Vector3 prevN = Vector3.zero;
            Vector3 tanEnd = Vector3.up;
            float rEnd = r1;
            for (int i = 0; i < count; i++)
            {
                Vector3 tan = (centers[Mathf.Min(i + 1, count - 1)] - centers[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 n = flatAxis.HasValue ? Vector3.ProjectOnPlane(flatAxis.Value, tan).normalized
                          : i == 0 ? Vector3.Cross(tan, Mathf.Abs(tan.y) < 0.9f ? Vector3.up : Vector3.right).normalized
                          : Vector3.ProjectOnPlane(prevN, tan).normalized;
                prevN = n;
                Vector3 bin = Vector3.Cross(n, tan); // around the tube so faces point outward
                float k = i / (float)(count - 1);
                float r = Mathf.Lerp(r0, r1, k) * (1 + bulge * Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.8f)));
                var ring = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2 / sides;
                    ring[s] = Add(centers[i] + n * Mathf.Cos(a) * r * flat + bin * Mathf.Sin(a) * r, null);
                }
                rings.Add(ring);
                tanEnd = tan; rEnd = r;
            }
            if (cap)
            {
                int[] last = rings[rings.Count - 1];
                Vector3 c = centers[count - 1];
                Vector3 n = Vector3.ProjectOnPlane(flatAxis ?? prevN, tanEnd).normalized;
                Vector3 bin = Vector3.Cross(n, tanEnd);
                for (int j = 1; j <= 3; j++)
                {
                    float phi = j / 4f * Mathf.PI * 0.5f, rr = rEnd * Mathf.Cos(phi);
                    Vector3 cc = c + tanEnd * rEnd * Mathf.Sin(phi) * 0.9f;
                    var ring = new int[sides];
                    for (int s = 0; s < sides; s++)
                    {
                        float a = s * Mathf.PI * 2 / sides;
                        ring[s] = Add(cc + n * Mathf.Cos(a) * rr * flat + bin * Mathf.Sin(a) * rr, null);
                    }
                    rings.Add(ring);
                }
                int apex = Add(c + tanEnd * rEnd * 0.9f, null);
                int[] top = rings[rings.Count - 1];
                for (int s = 0; s < sides; s++) { t.Add(top[s]); t.Add(apex); t.Add(top[(s + 1) % sides]); }
            }
            Rings(rings, false);
        }

        /// <summary>Hollow surface of revolution: outer profile up to the lip, then the inner wall back down (darker).</summary>
        public void Lathe(Vector3 at, Quaternion q, Vector2[] outer, Vector2[] inner, int sides)
        {
            var rings = new List<int[]>();
            void Ring(Vector2 p, Color? c)
            {
                var ring = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2 / sides;
                    ring[s] = Add(at + q * new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x), c);
                }
                rings.Add(ring);
            }
            foreach (var p in outer) Ring(p, null);
            for (int i = 0; i < inner.Length; i++) Ring(inner[i], Color.Lerp(high * 0.85f, low * 0.45f, (i + 1f) / inner.Length));
            Rings(rings, false);
        }

        /// <summary>Small round polyp (low-poly sphere) in a fixed colour.</summary>
        public void Ball(Vector3 c, float r, Color color)
        {
            const int Sides = 7, Rows = 4;
            var rings = new List<int[]>();
            int bottom = Add(c - Vector3.up * r, color);
            for (int j = 1; j < Rows; j++)
            {
                float phi = -Mathf.PI / 2 + j * Mathf.PI / Rows;
                var ring = new int[Sides];
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * Mathf.PI * 2 / Sides;
                    ring[s] = Add(c + new Vector3(Mathf.Cos(a) * Mathf.Cos(phi), Mathf.Sin(phi), Mathf.Sin(a) * Mathf.Cos(phi)) * r, color);
                }
                rings.Add(ring);
            }
            int top = Add(c + Vector3.up * r, color);
            for (int s = 0; s < Sides; s++)
            {
                t.Add(bottom); t.Add(rings[0][s]); t.Add(rings[0][(s + 1) % Sides]);
                t.Add(top); t.Add(rings[Rows - 2][(s + 1) % Sides]); t.Add(rings[Rows - 2][s]);
            }
            Rings(rings, false);
        }

        /// <summary>Broad rippled plate: top surface, rounded rim, underside.</summary>
        public void Plate(Vector3 c, float radius, float thick, float seed)
        {
            const int Sides = 16, Rows = 5;
            var rings = new List<int[]>();
            float Y(float r, float a) => 0.1f * r * r + 0.06f * Mathf.Sin(a * 5 + seed) * r * r;
            int centerTop = Add(c + Vector3.up * thick, null);
            for (int j = 1; j <= Rows; j++)
            {
                float r = j / (float)Rows;
                var ring = new int[Sides];
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * Mathf.PI * 2 / Sides, R = radius * r * (1 + 0.08f * Mathf.Sin(a * 3 + seed));
                    ring[s] = Add(c + new Vector3(Mathf.Cos(a) * R, thick + Y(r, a) * radius, Mathf.Sin(a) * R), Color.Lerp(low, high, 0.45f + 0.55f * r));
                }
                rings.Add(ring);
            }
            // rim and underside
            foreach (float r in new[] { 1.03f, 1f, 0.6f, 0.2f })
            {
                var ring = new int[Sides];
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * Mathf.PI * 2 / Sides, R = radius * Mathf.Min(r, 1.03f) * (1 + 0.08f * Mathf.Sin(a * 3 + seed));
                    float y = r > 1f ? thick * 0.5f + Y(1, a) * radius : Y(r, a) * radius * 0.8f;
                    ring[s] = Add(c + new Vector3(Mathf.Cos(a) * R, y, Mathf.Sin(a) * R), Color.Lerp(low, high, 0.3f * r));
                }
                rings.Add(ring);
            }
            for (int s = 0; s < Sides; s++) { t.Add(centerTop); t.Add(rings[0][(s + 1) % Sides]); t.Add(rings[0][s]); }
            Rings(rings, true); // rings run outward, so flip to face up on top and down underneath
        }

        /// <summary>Solid column-like body of revolution; profile = (radius, height, flute amount). Flutes are vertical grooves.
        /// jag > 0 breaks the top ring unevenly (a snapped column).</summary>
        public void Fluted(Vector3 at, Vector3[] profile, int sides, float seed, float jag)
        {
            var rings = new List<int[]>();
            for (int j = 0; j < profile.Length; j++)
            {
                var ring = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2 / sides;
                    float r = profile[j].x * (1 - profile[j].z * 0.07f * (s % 2));
                    float y = profile[j].y;
                    if (jag > 0 && j == profile.Length - 1) y -= jag * (0.5f + 0.5f * Mathf.Sin(a * 2 + seed) + 0.6f * H(s + seed));
                    ring[s] = Add(at + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), null);
                }
                rings.Add(ring);
            }
            Rings(rings, false);
            // close the top (a broken top sinks into a rough hollow)
            int[] top = rings[rings.Count - 1];
            float cy = profile[profile.Length - 1].y - (jag > 0 ? jag * 0.9f : 0);
            int c = Add(at + new Vector3(0, cy, 0), null);
            for (int s = 0; s < sides; s++) { t.Add(top[s]); t.Add(c); t.Add(top[(s + 1) % sides]); }
        }

        /// <summary>Bevelled block (separate faces so edges stay crisp).</summary>
        public void Block(Vector3 bottomCenter, Vector3 size, float bevel)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => bottomCenter + new Vector3(x * h.x, h.y + y * h.y, z * h.z);
            void Face(Vector3 a, Vector3 b2, Vector3 c, Vector3 d)
            {
                int i0 = Add(a, null), i1 = Add(b2, null), i2 = Add(c, null), i3 = Add(d, null);
                t.Add(i0); t.Add(i1); t.Add(i2); t.Add(i0); t.Add(i2); t.Add(i3);
            }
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
                Color c = fixedColor[i] ?? Color.Lerp(low, high, Mathf.SmoothStep(0, 1, Mathf.Pow(k, 0.85f)));
                c.a = fixedColor[i].HasValue && fixedColor[i].Value == Polyp ? 0.35f : 0f; // polyps glow softly
                colors[i] = c;
            }
            var verts = v.ToArray();
            for (int i = 0; i < verts.Length; i++) verts[i].y -= Mathf.Max(0, minY);
            var mesh = new Mesh { name = "Reef " + name, vertices = verts, colors = colors, triangles = t.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
