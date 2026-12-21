using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tiny low-poly modelling kit for roadside props. Light is baked into vertex colours so props need no scene light
/// and one shared material. Vertex alpha = glow (see WallRushProp.shader).
/// </summary>
public class PropMesh
{
    private readonly List<Vector3> verts = new List<Vector3>();
    private readonly List<Color> colors = new List<Color>();
    private readonly List<int> tris = new List<int>();
    private List<Vector4> motion;
    private List<Vector2> cloth; // TEXCOORD0: 32-bit float wind weight (0 at pole -> 1 at free tip), never clamped like UNorm8 Color.a
    internal int VertexCount => verts.Count;

    // Store a root-relative bend and a common phase per cluster, not per triangle.
    internal void AnimateFrom(int first, float baseY, float height, float phase, float sway, float lift = 0, float gleam = 0)
    {
        motion ??= new List<Vector4>(verts.Count);
        while (motion.Count < verts.Count) motion.Add(Vector4.zero);
        for (int i = first; i < verts.Count; i++)
        {
            float weight = Mathf.SmoothStep(0, 1, (verts[i].y - baseY) / height);
            motion[i] = new Vector4(weight * sway, phase, weight * lift, weight * gleam);
        }
    }

    // Theme (5) Alien World: stores an XZ orbital spin pivot in TEXCOORD0 + (angularSpeed, phase, lift, gleam) in TEXCOORD1
    // so WallRushCauseway rotates & levitates monolith shards, orbital rings, relay cores, warp portals & floating rocks on GPU!
    internal void SpinFrom(int first, Vector3 pivot, float angularSpeed, float phase, float lift, float gleam = 0.25f)
    {
        cloth ??= new List<Vector2>(verts.Count);
        motion ??= new List<Vector4>(verts.Count);
        while (cloth.Count < verts.Count) cloth.Add(Vector2.zero);
        while (motion.Count < verts.Count) motion.Add(Vector4.zero);
        Vector2 pXZ = new Vector2(pivot.x, pivot.z);
        Vector4 mData = new Vector4(angularSpeed, phase, lift, gleam);
        for (int i = first; i < verts.Count; i++)
        {
            cloth[i] = pXZ;
            motion[i] = mData;
        }
    }
    private static readonly Vector3 LightDir = new Vector3(-0.35f, 0.75f, -0.55f).normalized;
    private static readonly Vector3 MoonDir = new Vector3(0.48f, 0.78f, 0.56f).normalized;
    private bool moonlit;
    private bool smooth;
    // Faces meeting at more than this angle keep a crisp edge (box corners, wall tops); rounder parts blend.
    private const float CreaseCos = 0.1f; // ~84 degrees
    // 0 = hard facets, 1 = fully round. In between keeps the faceted look but softens the edges.
    private const float Softness = 0.5f;
    private List<Color> plain;   // colour before light, per vertex (smooth meshes only)
    private List<Vector3> faceNormal;

    /// <summary>Theme (1) models: moonlit colours and smooth shading. Pass smooth=false for cut gems.</summary>
    internal static PropMesh Moonlit(bool smooth = true) => new PropMesh { moonlit = true, smooth = smooth };

    /// <summary>Soft edges with the normal light (used by Theme (6)).</summary>
    internal static PropMesh Smoothed() => new PropMesh { smooth = true };

    public Matrix4x4 at = Matrix4x4.identity; // where the next part goes

    public PropMesh Move(float x, float y, float z, float tiltZ = 0f, float tiltX = 0f, float scale = 1f)
    {
        at = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(tiltX, 0f, tiltZ), Vector3.one * scale);
        return this;
    }

    /// <summary>Surface of revolution. profile = (radius, height) from bottom to top.</summary>
    public PropMesh Lathe(int sides, Color bottom, Color top, float glow, params Vector2[] profile)
    {
        if (smooth) sides = Rounder(sides);
        for (int r = 0; r < profile.Length - 1; r++)
        {
            Color a = Color.Lerp(bottom, top, r / (float)(profile.Length - 1)), b = Color.Lerp(bottom, top, (r + 1f) / (profile.Length - 1));
            for (int s = 0; s < sides; s++)
                Quad(Spin(profile[r], s, sides), Spin(profile[r], s + 1, sides), Spin(profile[r + 1], s + 1, sides), Spin(profile[r + 1], s, sides), a, b, glow);
        }
        return this;
    }

    /// <summary>A tapering tube along a path (stalks, tentacles, ribs, canes).</summary>
    public PropMesh Tube(int sides, float r0, float r1, Color c0, Color c1, float glow, params Vector3[] path)
    {
        if (smooth) sides = Rounder(sides);
        for (int i = 0; i < path.Length - 1; i++)
        {
            float k0 = i / (float)(path.Length - 1), k1 = (i + 1f) / (path.Length - 1);
            Quaternion q0 = Along(path, i), q1 = Along(path, i + 1);
            float ra = Mathf.Lerp(r0, r1, k0), rb = Mathf.Lerp(r0, r1, k1);
            for (int s = 0; s < sides; s++)
            {
                Vector3 d0 = Circle(s, sides), d1 = Circle(s + 1, sides);
                Quad(path[i] + q0 * d1 * ra, path[i] + q0 * d0 * ra, path[i + 1] + q1 * d0 * rb, path[i + 1] + q1 * d1 * rb,
                     Color.Lerp(c0, c1, k0), Color.Lerp(c0, c1, k1), glow);
            }
        }
        return this;
    }

    public PropMesh Ball(float radius, Color bottom, Color top, float glow, int sides = 8, float squash = 1f)
    {
        var profile = new Vector2[7];
        for (int i = 0; i < 7; i++)
        {
            float a = Mathf.Lerp(-90f, 90f, i / 6f) * Mathf.Deg2Rad;
            profile[i] = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius * squash);
        }
        return Lathe(sides, bottom, top, glow, profile);
    }

    public PropMesh Box(Vector3 size, Color bottom, Color top, float glow)
    {
        Vector3 h = size * 0.5f;
        Vector3 P(int x, int y, int z) => new Vector3(x * h.x, y * h.y + h.y, z * h.z);
        Quad(P(-1, -1, -1), P(1, -1, -1), P(1, 1, -1), P(-1, 1, -1), bottom, top, glow);
        Quad(P(1, -1, 1), P(-1, -1, 1), P(-1, 1, 1), P(1, 1, 1), bottom, top, glow);
        Quad(P(-1, -1, 1), P(-1, -1, -1), P(-1, 1, -1), P(-1, 1, 1), bottom, top, glow);
        Quad(P(1, -1, -1), P(1, -1, 1), P(1, 1, 1), P(1, 1, -1), bottom, top, glow);
        Quad(P(-1, 1, -1), P(1, 1, -1), P(1, 1, 1), P(-1, 1, 1), top, top, glow);
        return this;
    }

    public Mesh Build(string name)
    {
        if (smooth) Smooth();
        var mesh = new Mesh { name = name };
        if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(verts);
        mesh.SetColors(colors);
        if (cloth != null)
        {
            while (cloth.Count < verts.Count) cloth.Add(Vector2.zero);
            mesh.SetUVs(0, cloth);
        }
        if (motion != null)
        {
            while (motion.Count < verts.Count) motion.Add(Vector4.zero);
            mesh.SetUVs(1, motion);
        }
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    /// <summary>
    /// Appends a ready-made mesh (raw vertex colours, alpha = glow) at the current frame,
    /// lit the same way as the built shapes. Used for the Theme (6) coral and kelp from ReefKit.
    /// </summary>
    internal void Imported(Mesh source, float brightness = 1f)
    {
        Vector3[] v = source.vertices, n = source.normals;
        Color[] c = source.colors;
        int[] t = source.triangles;
        int start = verts.Count;
        bool flip = at.determinant < 0;
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 normal = at.MultiplyVector(n[i]).normalized;
            Color raw = c.Length == v.Length ? c[i] : Color.white;
            float glow = raw.a;
            raw *= brightness;
            float light = Mathf.Lerp(0.5f + 0.5f * Vector3.Dot(normal, moonlit ? MoonDir : LightDir), 1f, glow * 0.7f) * 0.75f + 0.3f;
            verts.Add(at.MultiplyPoint3x4(v[i]));
            colors.Add(Lit(raw, light, glow));
            if (smooth)
            {
                plain ??= new List<Color>(); faceNormal ??= new List<Vector3>();
                Color keep = raw; keep.a = glow;
                plain.Add(keep); faceNormal.Add(normal);
            }
        }
        for (int i = 0; i < t.Length; i += 3)
        {
            tris.Add(start + t[i]);
            tris.Add(start + (flip ? t[i + 2] : t[i + 1]));
            tris.Add(start + (flip ? t[i + 1] : t[i + 2]));
        }
    }

    internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color low, Color high, float glow, float? edge = null)
    {
        a = at.MultiplyPoint3x4(a); b = at.MultiplyPoint3x4(b); c = at.MultiplyPoint3x4(c); d = at.MultiplyPoint3x4(d);
        Vector3 n = Vector3.Cross(c - a, b - a) + Vector3.Cross(d - a, c - a);
        Vector3 normal = n.normalized;
        Color rawLow = low, rawHigh = high;
        float endGlow = edge ?? glow;
        bool isCloth = glow < 0f || endGlow < 0f;
        float w0 = isCloth ? Mathf.Max(0f, -glow) : 0f;
        float w1 = isCloth ? Mathf.Max(0f, -endGlow) : 0f;
        float matGlow0 = Mathf.Max(0f, glow);
        float matGlow1 = Mathf.Max(0f, endGlow);

        float light = Mathf.Lerp(0.5f + 0.5f * Vector3.Dot(normal, moonlit ? MoonDir : LightDir), 1f, matGlow0 * 0.7f) * 0.75f + 0.3f;
        if (moonlit)
        {
            float rim = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(normal, MoonDir)), 4) * 0.34f * (1f - Mathf.Clamp01(matGlow0));
            Color rimCol = new Color32(170, 171, 250, 255);
            low = Color.Lerp(low, rimCol, rim);
            high = Color.Lerp(high, rimCol, rim);
        }
        int i = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
        if (isCloth)
        {
            cloth ??= new List<Vector2>(verts.Count);
            while (cloth.Count < i) cloth.Add(Vector2.zero);
            cloth.Add(new Vector2(w0, 0f));
            cloth.Add(new Vector2(w1, 0f));
            cloth.Add(new Vector2(w1, 1f));
            cloth.Add(new Vector2(w0, 1f));
        }
        if (smooth)
        {
            plain ??= new List<Color>(); faceNormal ??= new List<Vector3>();
            Color lo = rawLow, hi = rawHigh;
            lo.a = matGlow0; hi.a = matGlow0;
            plain.Add(lo); plain.Add(lo); plain.Add(hi); plain.Add(hi);
            for (int k = 0; k < 4; k++) faceNormal.Add(normal);
        }
        Color l = Lit(low, light, matGlow0), h = Lit(high, light, matGlow0);
        colors.Add(l);
        if (edge.HasValue) l.a = matGlow1;
        colors.Add(l);
        Color end = h;
        if (edge.HasValue) end.a = matGlow1;
        colors.Add(end); colors.Add(h);
        tris.Add(i); tris.Add(i + 2); tris.Add(i + 1); tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
    }

    // More sides on round parts so silhouettes stay round too (smooth meshes only)
    private static int Rounder(int sides) => sides < 5 ? sides : Mathf.Max(8, Mathf.CeilToInt(sides * 1.5f));

    /// <summary>Relight every vertex with the average normal of the faces that share its position (within the crease angle).</summary>
    private void Smooth()
    {
        var groups = new Dictionary<Vector3Int, List<int>>();
        for (int i = 0; i < verts.Count; i++)
        {
            var key = Vector3Int.RoundToInt(verts[i] * 2000f);
            if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<int>(6);
            list.Add(i);
        }
        foreach (var list in groups.Values)
            foreach (int i in list)
            {
                Vector3 own = faceNormal[i], sum = Vector3.zero;
                foreach (int j in list)
                    if (Vector3.Dot(own, faceNormal[j]) > CreaseCos) sum += faceNormal[j];
                Vector3 normal = sum.sqrMagnitude > 1e-8f ? Vector3.Lerp(own.normalized, sum.normalized, Softness).normalized : own;
                Color c = plain[i];
                float glow = c.a;
                float light = Mathf.Lerp(0.5f + 0.5f * Vector3.Dot(normal, moonlit ? MoonDir : LightDir), 1f, glow * 0.7f) * 0.75f + 0.3f;
                if (moonlit)
                {
                    float rim = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(normal, MoonDir)), 4) * 0.34f * (1f - Mathf.Clamp01(glow));
                    Color rimCol = new Color32(170, 171, 250, 255);
                    c = Color.Lerp(c, rimCol, rim);
                }
                Color lit = Lit(c, light, glow);
                lit.a = colors[i].a; // keeps edge alpha set by Quad
                colors[i] = lit;
            }
    }

    // Mesh colours are not converted by Unity, so do it here (the project uses linear colour space)
    private static Color Lit(Color c, float light, float glow) { c = (c * light).linear; c.a = glow; return c; }

    private static Vector3 Circle(int s, int sides) { float a = s * 2f * Mathf.PI / sides; return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f); }
    private static Vector3 Spin(Vector2 p, int s, int sides) { float a = s * 2f * Mathf.PI / sides; return new Vector3(Mathf.Cos(a) * p.x, p.y, Mathf.Sin(a) * p.x); }
    private static Quaternion Along(Vector3[] path, int i)
    {
        Vector3 d = path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)];
        return Quaternion.LookRotation(d, Mathf.Abs(d.normalized.z) > 0.9f ? Vector3.up : Vector3.forward);
    }
}
