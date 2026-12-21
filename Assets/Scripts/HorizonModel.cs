using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static ThemeFx;

/// <summary>
/// Theme (5) Alien World — Sleek Dynamic Living 3D Obsidian &amp; Emerald Mothership + Sweeping Volumetric Tractor Beam:
/// Ultra-clean aerodynamic disc hull (ZERO dotted spheres, ZERO landing legs!) encircled by a floating glowing
/// alien-emerald outer orbital halo ring &amp; counter-rotating lower recessed propulsion ring.
/// Patrols dynamically in a wide sweeping figure-8 flight path with expressive banking turns synced 1:1 to the road horizon!
/// </summary>
internal sealed class HorizonModel
{
    public static float BeamTrackX { get; private set; }

    private readonly Transform root, mobile, outerHalo, lowerRing;
    private readonly Material paint, beamMat;
    private readonly Mesh hullMesh, haloMesh, ringMesh, beamMesh;
    private static readonly int Seconds = Shader.PropertyToID("_Seconds");
    private static readonly int BeatId  = Shader.PropertyToID("_Beat");

    public HorizonModel(ThemeFx fx, Transform parent)
    {
        BeamTrackX = 0f;
        root = new GameObject(fx.world + " mothership").transform;
        root.SetParent(parent, false);
        root.localPosition = new Vector3(0f, -31.06f, 700f);
        root.localScale = Vector3.one * 7.8f;

        paint = new Material(Resources.Load<Shader>("WallRushHorizon"));
        paint.SetColor("_Mist", fx.mist);

        // 1) Sleek obsidian-black & brushed jade-titanium Mothership hull + recessed energy slits (ZERO dotted spheres!)
        hullMesh = BuildHull();
        mobile = GameJuice.NewMesh("Alien Mothership", root, hullMesh, paint, 0).transform;
        hullMesh.UploadMeshData(true);

        // 2) Floating glowing emerald-cyan outer orbital stabilizer halo ring (pure aerodynamic horizontal bridge struts — ZERO legs!)
        haloMesh = BuildOuterOrbitalHalo();
        outerHalo = GameJuice.NewMesh("Mothership orbital halo", mobile, haloMesh, paint, 0).transform;
        haloMesh.UploadMeshData(true);

        // 3) Counter-rotating sleek lower propulsion ring (continuous luminous plasma channel — ZERO spheres!)
        ringMesh = BuildPropulsionRing();
        lowerRing = GameJuice.NewMesh("Mothership propulsion ring", mobile, ringMesh, paint, 0).transform;
        ringMesh.UploadMeshData(true);

        // 4) Pure Alien Emerald-Green -> Aqua-Mint Volumetric Tractor Beam (crisp & sleek so flanking background huts stay clearly visible!)
        Shader alienShader = Resources.Load<Shader>("WallRushAlien");
        beamMat = new Material(alienShader) { name = "Mothership tractor beam" };
        beamMat.SetFloat("_Mode", 2f);
        beamMat.SetFloat("_Strength", 0.54f);
        beamMat.SetColor("_Tint", RGB(0x36ff84));
        beamMat.SetColor("_Accent", RGB(0x28ecc4));
        beamMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        beamMat.SetFloat("_DstBlend", (float)BlendMode.One);

        beamMesh = BuildBeamCone(32, 5.4f, 2.25f, -14.0f, -1.25f);
        GameJuice.NewMesh("Tractor beam", mobile, beamMesh, beamMat, 1);
        beamMesh.UploadMeshData(true);
    }

    public void Tick(float t)
    {
        paint.SetFloat(Seconds, t);
        if (mobile == null) return;

        float sweepPhase = t * 0.44f;
        float normX = Mathf.Sin(sweepPhase);
        float vx    = Mathf.Cos(sweepPhase);
        BeamTrackX = normX;

        float x = normX * 4.35f;
        float y = 7.45f + 0.62f * Mathf.Sin(sweepPhase * 2f) + 0.16f * Mathf.Cos(t * 1.45f);
        float z = 2.40f * Mathf.Cos(sweepPhase);
        mobile.localPosition = new Vector3(x, y, z);

        // Keep yaw = 0 on the banked carrier so roll never rotates into upward pitch (prevents belly hiding the dome!);
        // pitch slightly forward (-6 deg) so the sculpted upper deck, emerald slits & glowing dome stay gloriously visible!
        float roll  = -vx * 8.2f + 1.8f * Mathf.Sin(t * 1.15f);
        float pitch = -6.0f + 1.8f * Mathf.Sin(sweepPhase * 2f + 0.4f);
        mobile.localRotation = Quaternion.Euler(pitch, 0f, roll);

        if (outerHalo != null)
            outerHalo.localRotation = Quaternion.Euler(3.5f * Mathf.Sin(t * 0.9f), -t * 22f, 3.0f * Mathf.Cos(t * 0.8f));
        if (lowerRing != null)
            lowerRing.localRotation = Quaternion.Euler(0f, t * 44f, 0f);

        beamMat.SetFloat(BeatId, BeatClock.Pulse);
    }

    public void Dispose()
    {
        BeamTrackX = 0f;
        Object.Destroy(hullMesh);
        Object.Destroy(haloMesh);
        Object.Destroy(ringMesh);
        Object.Destroy(beamMesh);
        Object.Destroy(beamMat);
        Object.Destroy(paint);
    }

    private static Mesh BuildHull()
    {
        var m = PropMesh.Smoothed();
        Color obsidian   = RGB(0x0b1217), slateMid = RGB(0x1f353d);
        Color alloyShade = RGB(0x487074), alloyHi  = RGB(0xa4d6cc);
        Color emerald    = RGB(0x36ff84), aquaHot  = RGB(0xd8ffee);
        Color violetRim  = RGB(0x28efc4), domeLow  = RGB(0x126862);

        // Sleek dark obsidian-black underside hull
        m.Lathe(32, obsidian, slateMid, 0.04f,
            new(0f, -1.40f), new(3.30f, -1.22f), new(5.90f, -0.60f), new(8.25f, -0.04f), new(8.44f, 0.14f));

        // Brushed dark jade-titanium upper stealth deck
        m.Lathe(32, alloyShade, alloyHi, 0.10f,
            new(8.44f, 0.14f), new(8.02f, 0.46f), new(6.20f, 1.06f), new(4.15f, 1.58f), new(0f, 1.64f));

        // Continuous sleek glowing emerald-green recessed deck slit channels (ZERO polka-dot spheres!)
        m.Lathe(32, emerald, aquaHot, 0.96f, new(8.48f, 0.08f), new(8.52f, 0.20f), new(8.36f, 0.28f));
        m.Lathe(32, emerald, aquaHot, 0.82f, new(6.98f, 0.80f), new(6.74f, 0.90f));
        m.Lathe(28, violetRim, aquaHot, 0.56f, new(5.86f, 1.14f), new(5.68f, 1.22f));

        // Glowing underside emerald tractor-beam emitter aperture
        m.Lathe(24, emerald, aquaHot, 1.0f, new(0f, -1.54f), new(2.45f, -1.44f), new(2.86f, -1.18f));
        m.Lathe(24, violetRim, emerald, 0.72f, new(3.20f, -1.20f), new(3.48f, -1.08f));

        // Luminous emerald-aqua glass command dome + dark obsidian collar
        m.Lathe(24, domeLow, aquaHot, 0.64f,
            new(3.75f, 1.52f), new(3.48f, 2.36f), new(2.50f, 3.16f), new(1.12f, 3.58f), new(0f, 3.72f));
        m.Lathe(24, obsidian, emerald, 0.48f, new(4.02f, 1.46f), new(3.90f, 1.70f), new(3.76f, 1.76f));

        return m.Build("Alien Mothership");
    }

    private static Mesh BuildOuterOrbitalHalo()
    {
        // Pure sleek floating horizontal outer orbital ring + 4 horizontal bridge struts (ZERO legs/fangs!)
        var m = PropMesh.Smoothed();
        Color obsidian = RGB(0x0b1216), alloyHi = RGB(0x88b0aa);
        Color emerald  = RGB(0x36ff84), aquaHot = RGB(0xdcffef), violet = RGB(0x28efc4);

        m.Lathe(36, obsidian, alloyHi, 0.12f,
            new(10.55f, -0.20f), new(11.65f, -0.16f), new(11.86f, 0.04f),
            new(11.65f,  0.22f), new(10.55f,  0.18f), new(10.42f, 0.00f), new(10.55f, -0.20f));
        m.Lathe(36, emerald, aquaHot, 0.98f, new(11.82f, -0.05f), new(11.98f, 0.04f), new(11.82f, 0.13f));
        m.Lathe(36, violet, emerald, 0.62f, new(10.42f, -0.05f), new(10.32f, 0.02f), new(10.42f, 0.09f));

        for (int k = 0; k < 4; k++)
        {
            float a = (k * 90f + 45f) * Mathf.Deg2Rad;
            Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            m.at = Matrix4x4.identity;
            m.Tube(5, 0.36f, 0.22f, obsidian, alloyHi, 0.16f, d * 7.80f, d * 10.65f);
        }
        return m.Build("Mothership orbital halo");
    }

    private static Mesh BuildPropulsionRing()
    {
        // Sleek continuous recessed emerald-to-violet thruster halo ring (ZERO dotted spheres!)
        var m = PropMesh.Smoothed();
        Color ringDark = RGB(0x0c171b), ringEdge = RGB(0x3a7068);
        Color emerald  = RGB(0x36ff84), aquaHot  = RGB(0xe2fff2);

        m.Lathe(28, ringDark, ringEdge, 0.12f,
            new(4.95f, -0.82f), new(5.42f, -0.72f), new(5.32f, -0.56f), new(4.85f, -0.64f));
        m.Lathe(28, emerald, aquaHot, 0.94f,
            new(5.38f, -0.73f), new(5.47f, -0.66f), new(5.36f, -0.60f));
        return m.Build("Mothership propulsion ring");
    }

    private static Mesh BuildBeamCone(int segs, float rBottom, float rTop, float yBottom, float yTop)
    {
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs   = new List<Vector2>();
        var tris  = new List<int>();
        const int rows = 8;

        for (int r = 0; r <= rows; r++)
        {
            float v = r / (float)rows;
            float y = Mathf.Lerp(yBottom, yTop, v);
            float rad = Mathf.Lerp(rBottom, rTop, v);
            for (int s = 0; s <= segs; s++)
            {
                float u = s / (float)segs;
                float a = u * Mathf.PI * 2f;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                verts.Add(new Vector3(ca * rad, y, sa * rad));
                norms.Add(new Vector3(ca, 0.22f, sa).normalized);
                uvs.Add(new Vector2(u, v));
            }
        }
        int stride = segs + 1;
        for (int r = 0; r < rows; r++)
        {
            for (int s = 0; s < segs; s++)
            {
                int i = r * stride + s;
                tris.Add(i); tris.Add(i + stride); tris.Add(i + 1);
                tris.Add(i + 1); tris.Add(i + stride); tris.Add(i + stride + 1);
            }
        }
        var mesh = new Mesh { name = "Volumetric tractor beam" };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
