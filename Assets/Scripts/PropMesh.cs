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
    internal int VertexCount => verts.Count;

    // Store a root-relative bend and a common phase per cluster, not per triangle.
    internal void AnimateFrom(int first, float baseY, float height, float phase, float sway, float lift = 0, float gleam = 0)
    {
        motion ??= new List<Vector4>(verts.Count);
        while (motion.Count < first) motion.Add(Vector4.zero);
        for (int i = first; i < verts.Count; i++)
        {
            float weight = Mathf.SmoothStep(0, 1, (verts[i].y - baseY) / height);
            motion.Add(new Vector4(weight * sway, phase, weight * lift, weight * gleam));
        }
    }
    private static readonly Vector3 LightDir = new Vector3(-0.35f, 0.75f, -0.55f).normalized;
    private static readonly Vector3 MoonDir = new Vector3(0.48f, 0.78f, 0.56f).normalized;
    private bool moonlit;

    internal static PropMesh Moonlit() => new PropMesh { moonlit = true };

    public Matrix4x4 at = Matrix4x4.identity; // where the next part goes

    public PropMesh Move(float x, float y, float z, float tiltZ = 0f, float tiltX = 0f, float scale = 1f)
    {
        at = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(tiltX, 0f, tiltZ), Vector3.one * scale);
        return this;
    }

    /// <summary>Surface of revolution. profile = (radius, height) from bottom to top.</summary>
    public PropMesh Lathe(int sides, Color bottom, Color top, float glow, params Vector2[] profile)
    {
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
        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetColors(colors);
        if (motion != null)
        {
            while (motion.Count < verts.Count) motion.Add(Vector4.zero);
            mesh.SetUVs(1, motion);
        }
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    internal void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color low, Color high, float glow, float? edge = null)
    {
        a = at.MultiplyPoint3x4(a); b = at.MultiplyPoint3x4(b); c = at.MultiplyPoint3x4(c); d = at.MultiplyPoint3x4(d);
        Vector3 n = Vector3.Cross(c - a, b - a) + Vector3.Cross(d - a, c - a);
        Vector3 normal = n.normalized;
        float light = Mathf.Lerp(0.5f + 0.5f * Vector3.Dot(normal, moonlit ? MoonDir : LightDir), 1f, glow * 0.7f) * 0.75f + 0.3f;
        if (moonlit)
        {
            float rim = Mathf.Pow(Mathf.Clamp01(Vector3.Dot(normal, MoonDir)), 4) * 0.34f * (1f - Mathf.Clamp01(glow));
            Color silver = new Color32(170, 171, 250, 255);
            low = Color.Lerp(low, silver, rim);
            high = Color.Lerp(high, silver, rim);
        }
        int i = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
        Color l = Lit(low, light, glow), h = Lit(high, light, glow);
        colors.Add(l);
        if (edge.HasValue) l.a = edge.Value;
        colors.Add(l);
        Color end = h;
        if (edge.HasValue) end.a = edge.Value;
        colors.Add(end); colors.Add(h);
        tris.Add(i); tris.Add(i + 2); tris.Add(i + 1); tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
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
