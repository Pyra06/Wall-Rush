using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static ThemeFx;

/// <summary>One active world's rolling side terraces, distant constructions and free-moving inhabitants.</summary>
internal sealed class LivingVista
{
    private readonly World world;
    private readonly Transform root, belt;
    private readonly Transform habitat;
    private readonly HorizonModel horizon;
    private readonly Material paint;
    private Material scoutBeamMat, lighthouseBeamMat;
    private Transform lighthouseBeam;
    private readonly List<Mesh> meshes = new();
    private readonly List<Transform> actors = new();
    private static readonly int Seconds = Shader.PropertyToID("_Seconds");
    private static readonly int BeatId  = Shader.PropertyToID("_Beat");
    private float clock, distance;
    private readonly Transform[] shelves;
    private PropMesh m;

    public LivingVista(ThemeFx fx, Transform parent, Material rolling)
    {
        world = fx.world;
        root = new GameObject(world + " vista").transform;
        root.SetParent(parent, false);
        belt = new GameObject("Outer terraces").transform;
        belt.SetParent(root, false);
        if (world == World.Citadel)
        {
            m = new PropMesh();
            for (int side = -1; side <= 1; side += 2)
            {
                const float inner = 24.94f, outer = 29.2f;
                Cluster(side * inner, side < 0 ? 8 : 19, 1.05f, 0);
                Cluster(side * outer, side < 0 ? 25 : 9, 1.26f, 1);
                Cluster(side * (inner + 0.48f), side < 0 ? 38 : 52, 0.9f, 2);
                Cluster(side * (outer - 0.39f), side < 0 ? 57 : 41, 1.12f, 0);
                Cluster(side * inner, side < 0 ? 64 : 68, 0.76f, 1);
            }
            Mesh strip = Finish("Outer shelf");
            for (int i = 0; i < 3; i++)
                GameJuice.NewMesh("Shelf", belt, strip, rolling, 0).transform.localPosition = Vector3.forward * (72 * i);
            return;
        }

        shelves = new Transform[3];
        for (int i = 0; i < shelves.Length; i++)
        {
            m = world is World.Alpine or World.Cove or World.Orbit or World.Bloom or World.Reef or World.Fossil or World.Sugar or World.Hollow ? PropMesh.Smoothed() : new PropMesh();
            for (int side = -1; side <= 1; side += 2)
            {
                int k = (i + (side > 0 ? 1 : 0) + (int)world) % 3;
                Cluster(side * 16.9f, 6 + 5*k, 1.02f - 0.08f*k, k);
                Cluster(side * 24.45f, 16 + 6*i, 1.11f, (k+2)%3);
                Cluster(side * 17.41f, 32 + 6*((k+2)%3), 1.07f, (k+1)%3);
                Cluster(side * 23.74f, 46 + 4*k, 1.18f, (i+1)%3);
                Cluster(side * 16.72f, 59 + 4*((i+k)%3), 0.8f, (k+2)%3);
            }
            shelves[i] = GameJuice.NewMesh("Shelf", belt, Finish("Outer shelf " + i), rolling, 0).transform;
        }
        paint = new Material(Resources.Load<Shader>("WallRushVista"));
        paint.SetColor("_Mist", fx.mist);
        if (world == World.Orbit) paint.SetFloat("_Grain", 0.56f); // crisp chiseled volcanic rock texture on swirling planetary boulders
        if (world == World.Hollow) paint.SetFloat("_Haze", 0.14f); // keep ink-black Gothic bats razor-crisp against the silver Full Moon!
        // Even the undrawn third rolling section ends before Z=170. Keep flying
        // models behind it and the fixed architecture behind their swept volume.
        if (world != World.Reef && world != World.Bloom && world != World.Sugar && world != World.Hollow)
            m = world == World.Cove ? PropMesh.Smoothed() : new PropMesh();
        switch (world)
        {
        case World.Alpine:
            Glacier();
            break;
        case World.Cove:
            Headlands();
            break;
        case World.Orbit:
            OrbitalScenery.Horizon(m);
            break;
        case World.Bloom:
            // Restored Background(5) parallax jungle silhouettes, spiral sanctuary huts & alien palms own the skyline (ZERO giant mushrooms!)
            break;
        case World.Fossil:
            Mesas();
            break;
        case World.Sugar:
            // Removed jagged SugarHills() skyline ribbons so Background(8)'s illustrated cotton-candy hills & Giant Heart Tree shine cleanly!
            break;
        case World.Hollow:
            // Removed ugly polygonal Woods() skyline so Background(9)'s monochrome Haunted Manor, bleached Moon & dead trees shine!
            break;
        }
        Transform highlands = null;
        if (world != World.Reef && world != World.Bloom && world != World.Sugar && world != World.Hollow)
        {
            highlands = new GameObject("Highlands").transform;
            highlands.SetParent(root, false);
            highlands.localPosition = new Vector3(0, 4.36f, -50.5f) * (1f - 5.6f);
            highlands.localScale = Vector3.one * 5.6f;
            GameJuice.NewMesh(world + " skyline", highlands, Finish("Skyline"), paint, 0);
            if (world == World.Cove)
                MountLighthouseBeam(highlands);
        }
        if (world == World.Bloom)
            horizon = new HorizonModel(fx, root);
        if (world == World.Alpine) habitat = highlands;
        else
        {
            habitat = new GameObject("Open air").transform;
            habitat.SetParent(root, false);
            habitat.localPosition = new(0,-17.44f,205);
            habitat.localScale = new Vector3(5,5,world == World.Orbit ? 1.56f : 5);
        }
        switch (world)
        {
        case World.Alpine:
            Gondola();
            break;
        case World.Orbit:
            Satellite();
            break;
        case World.Bloom:
            Scouts();
            break;
        case World.Reef:
            Schools();
            break;
        case World.Cove:
        case World.Fossil:
        case World.Hollow:
            Flock();
            break;
        case World.Sugar:
            // Theme (8) uses CandyFx's illustrated hinged Gossamer Fairytale Butterflies instead of clunky low-poly birds!
            break;
        }
    }

    private Mesh Finish(string name)
    {
        Mesh mesh = m.Build(name);
        var bounds = mesh.bounds;
        bounds.Expand(2);
        mesh.bounds = bounds;
        mesh.UploadMeshData(true);
        meshes.Add(mesh);
        m = null;
        return mesh;
    }

    private Transform Actor(string name, Mesh model, float scale)
    {
        var t = GameJuice.NewMesh(name, habitat, model, paint, 0).transform;
        t.localScale = Vector3.one * scale;
        actors.Add(t);
        return t;
    }

    public void Dispose()
    {
        foreach (Mesh mesh in meshes)
            Object.Destroy(mesh);
        horizon?.Dispose();
        if (scoutBeamMat != null) Object.Destroy(scoutBeamMat);
        if (lighthouseBeamMat != null) Object.Destroy(lighthouseBeamMat);
        Object.Destroy(paint);
    }

    public void Tick(float step)
    {
        clock += Time.deltaTime;
        if (world == World.Citadel)
        {
            distance = Mathf.Repeat(distance + step * 0.48f, 72);
            belt.localPosition = Vector3.back * (52 + distance);
            return;
        }
        distance = Mathf.Repeat(distance + step * 0.48f, 216);
        belt.localPosition = Vector3.back * (52 + distance % 72);
        int first = (int)(distance / 72);
        for (int i = 0; i < shelves.Length; i++)
            shelves[(i+first)%3].localPosition = Vector3.forward * (72*i);
        paint.SetFloat(Seconds, clock);
        horizon?.Tick(clock);
        if (lighthouseBeam != null)
        {
            // Twin opposing volumetric golden lighthouse beams sweeping steadily across the twilight harbor sky & Skull Cave!
            lighthouseBeam.localRotation = Quaternion.Euler(4f, 18f + clock * 26f, -2.5f);
            lighthouseBeamMat.SetFloat(BeatId, BeatClock.Pulse);
        }
        switch (world)
        {
        case World.Alpine:
            float slide = Mathf.Sin(clock * 0.37f);
            // Reserve the cabin's half-diagonal at each support, including the roll.
            actors[0].localPosition = Vector3.Lerp(cableLeft, cableRight, 0.5f + 0.32f * slide);
            actors[0].localRotation = Quaternion.Euler(0, 18, 3 * slide);
            break;
        case World.Orbit:
            // All three nested planetary debris rings swirl around the Z-axis (facing the camera, matching the Black Hole vortex plane),
            // spinning faster closer to the event horizon (real Keplerian orbital pull — no horizontal-axis carousel or floating atoms).
            actors[0].localRotation = Quaternion.Euler(4f, 0f, clock * 5.8f);
            actors[1].localRotation = Quaternion.Euler(6f, 0f, clock * 11.2f);
            actors[2].localRotation = Quaternion.Euler(8f, 0f, clock * 18.5f);
            break;
        case World.Bloom:
            if (scoutBeamMat != null) scoutBeamMat.SetFloat(BeatId, BeatClock.Pulse);
            for (int i = 0; i < actors.Count; i++)
            {
                float phase = clock * 0.72f + i * 3.14f;
                float dir = i == 0 ? 1f : -1f;
                actors[i].localPosition = new Vector3(
                    dir * (12.2f + 4.2f * Mathf.Cos(phase)),
                    10.6f + 1.95f * Mathf.Sin(phase * 1.55f),
                    1.2f + 3.6f * Mathf.Sin(phase));
                actors[i].localRotation = Quaternion.Euler(10f * Mathf.Cos(phase), clock * 84f * dir, 16f * Mathf.Sin(phase));
            }
            break;
        case World.Reef:
            Swim();
            break;
        case World.Sugar:
            break;
        default:
            Fly();
            break;
        }
    }

    private void Cluster(float x, float z, float size, int variant)
    {
        Vector3 p = new(x, MoonlitCauseway.BankHeight(x), z);
        int first = m.VertexCount;
        switch (world)
        {
        case World.Citadel:
            for (int j = 0; j < 3; j++)
            {
                Vector3 foot = p + new Vector3((j - 1) * 0.78f, 0, j * 1.84f);
                float h = size * (j == variant ? 7.2f : 3.35f + j * 0.64f);
                MoonGrove.Pine(m, foot.x, foot.y - 0.13f, foot.z, h, j * 3 - 4);
            }
            m.AnimateFrom(first, p.y + 0.49f, size * 6, z, 0.18f);
            {
                Vector3 rock = p - Vector3.forward * 2.23f;
                Shelf(rock, 2.4f * size, 1.4f * size, 0x271b4c, 0x574983);
                Shelf(rock + new Vector3(-Mathf.Sign(x) * 0.8f, 0, -1.47f), 1.53f * size, 0.74f * size, 0x231839, 0x645080);
                for (int j = 0; j < 4; j++)
                {
                    m.Move(rock.x + j * 0.37f - 0.5f, rock.y + 1.26f * size, rock.z - 0.32f, j * 15 - 23);
                    m.Lathe(5, RGB(0x534d91), RGB(0xd6c6ff), 0.54f, new(0.2f, -0.19f), new(0.12f, 0.56f + j * 0.18f), new(0, 0.84f + j * 0.18f));
                }
            }
            break;
        case World.Alpine:
            // Smooth snow-laden Alpine pine groves & glacier ice outcrops sunk cleanly into the outer snow terrace
            new AlpineScenery(m, Matrix4x4.TRS(p + Vector3.down * 0.28f * size, Quaternion.Euler(0, x * 7 + z * 11, 0), Vector3.one * 1.78f * size))
                .Cluster(variant == 1 ? 1 : 0, x + z);
            break;
        case World.Cove:
            new PirateScenery(m, Matrix4x4.TRS(p, Quaternion.Euler(0, x * 7f + z * 9f, 0), Vector3.one * size))
                .Shelf(variant, x + z);
            break;
        case World.Orbit:
            var frame = Matrix4x4.TRS(p, Quaternion.Euler(0, Mathf.Sign(x)*26, 0), Vector3.one*size);
            new OrbitalScenery(m, frame).Shelf(variant);
            break;
        case World.Bloom:
            new AlienScenery(m, Matrix4x4.TRS(p, Quaternion.Euler(0, x * 9f + z * 7f, 0), Vector3.one * size))
                .Shelf(variant, x + z);
            break;
        case World.Reef:
            // Same reef models as the verge, larger and sunk into the slope so nothing floats
            new ReefScenery(m, Matrix4x4.TRS(p + Vector3.down * 0.35f * size, Quaternion.Euler(0, x * 7 + z * 13, 0), Vector3.one * 2.1f * size))
                .Cluster(variant == 0 ? 0 : variant == 1 ? 4 : 1, x + z);
            break;
        case World.Fossil:
            // Larger sun-carved desert ruins, rune obelisks & arches sunk into the outer dune terrace
            new DesertScenery(m, Matrix4x4.TRS(p + Vector3.down * 0.32f * size, Quaternion.Euler(0, x * 7 + z * 11, 0), Vector3.one * 2.05f * size))
                .Cluster(variant == 0 ? 1 : variant == 1 ? 6 : 0, x + z);
            break;
        case World.Sugar:
            new CandyScenery(m, Matrix4x4.TRS(p, Quaternion.Euler(0f, x * 7f + z * 9f, 0f), Vector3.one * size))
                .Shelf(variant, x + z);
            break;
        case World.Hollow:
            new NoirScenery(m, Matrix4x4.TRS(p, Quaternion.Euler(0f, x * 7f + z * 9f, 0f), Vector3.one * size))
                .Shelf(variant, x + z);
            break;
        }
    }

    private void Tube(int color, float r, float end, params Vector3[] points)
    {
        m.at = Matrix4x4.identity;
        m.Tube(5, r, end, RGB(color), RGB(color), 0, points);
    }

    private void Fir(Vector3 p, float h)
    {
        m.Move(p.x, p.y - 0.1f, p.z, 0, 0, h);
        m.Lathe(5, RGB(0x373855), RGB(0x313c50), 0, new(0.035f, 0), new(0.031f, 0.32f));
        for (int j = 0; j < 3; j++)
        {
            float r = 0.265f - 0.05f * j, y = 0.16f + j * 0.196f;
            m.Lathe(6, RGB(0x283443), RGB(0x405061), 0, new(r, y), new(r * 0.83f, y + 0.08f));
            m.Lathe(6, RGB(0x9da8ba), RGB(0xeff3ff), 0.16f, new(r * 0.95f, y + 0.065f), new(0, y + 0.49f));
        }
    }

    private readonly Vector3 cableLeft = new(-18.5f, 13.8f, 5), cableRight = new(-9.4f, 10.2f, 14);
    private void Glacier()
    {
        // Leave the user's painted snowy Alpine mountains unobstructed (no flat far shelf or floating distant cones).
        // Keep the sleek Alpine cable-car pylons rooted deep behind the rolling foreground snow banks.
        foreach (Vector3 p in new[] { cableLeft, cableRight })
        {
            Tube(0x2d4157, 0.28f, 0.12f, new(p.x, -10.0f, p.z), p + Vector3.up * 0.55f);
            m.Move(p.x, p.y, p.z).Box(new(1.36f, 0.28f, 0.70f), RGB(0x3a4f69), RGB(0x5a738f), 0);
            m.Move(p.x, p.y + 0.28f, p.z).Box(new(1.38f, 0.12f, 0.72f), RGB(0xcfe0f2), RGB(0xf7fbff), 0.2f);
        }
        Tube(0x22364a, 0.044f, 0.044f, cableLeft, cableRight);
    }

    private void Gondola()
    {
        m = PropMesh.Smoothed();
        Tube(0x263b4d, 0.07f, 0.07f, Vector3.zero, Vector3.down * 0.81f);
        m.Move(0, -2.71f, 0).Box(new(2.23f, 1, 1.65f), RGB(0xa02832), RGB(0xff4235), 0.22f);
        m.Move(0, -1.71f, 0).Box(new(2.19f, 0.82f, 1.54f), RGB(0x163a5c), RGB(0x4b8eb5), 0);
        m.Move(0, -0.94f, 0).Box(new(2.43f, 0.23f, 1.86f), RGB(0xc32a29), RGB(0xff4243), 0.22f);
        m.Move(0, -0.71f, 0).Box(new(2.38f, 0.14f, 1.80f), RGB(0xcfe0f2), RGB(0xf7fbff), 0.22f); // snow dusting on gondola roof
        for (int i = -1; i <= 1; i++)
            m.Move(i * 0.64f, -1.59f, -0.81f).Box(new(0.49f, 0.56f, 0.09f), RGB(0xffb454), RGB(0xffe6a8), 0.68f);
        Actor("Crossing cabin", Finish("Mountain lift"), 1);
    }

    private void Palm(Vector3 p, float h, float lean)
    {
        // Sculpted feathered-frond twilight coastal palm (from PirateKit) replacing the old 2-quad triangular palms!
        Mesh mesh = PirateKit.Get(lean > 0f ? "palmBg0" : "palmBg1");
        if (mesh == null) return;
        float refH = lean > 0f ? 4.55f : 3.65f;
        float scale = h / refH;
        float yaw = lean > 0f ? 14f : -18f;
        m.at = Matrix4x4.TRS(p, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale);
        m.Imported(mesh, 1f);
        m.at = Matrix4x4.identity;
    }

    private void Headlands()
    {
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 p = new(17.9f * s, 0, 29 + s * 7);
            Shelf(p, 8.1f, 5.72f, 0x251b38, 0x953b43);
            Shelf(p + new Vector3(5 * s, 0, 6), 6.73f, 9.21f, 0x291331, 0x753454);
            Palm(p + new Vector3(4.4f * s, 8.7f, 5.9f), s < 0 ? 10.8f : 12.4f, -s);
            if (s > 0)
            {
                Palm(p + new Vector3(-1.56f * s, 5.4f, 0), 6.75f, s);
                Palm(p + new Vector3(1.3f * s, 5.4f, -1), 4.1f, -s);
            }
            else
            {
                // Sculpted 14-sided red-and-cream coastal lighthouse with wrought-iron gallery & glowing golden lantern room
                m.Move(-14.7f, 5.05f, 20.6f);
                for (int j = 0; j < 4; j++)
                {
                    Color stripe = RGB(j % 2 == 0 ? 0x9c2c3c : 0xf9cda0);
                    m.Lathe(14, stripe, stripe, 0.08f, new(1.96f - j * 0.21f, j * 1.65f), new(1.75f - j * 0.21f, (j + 1) * 1.65f));
                }
                m.Lathe(14, RGB(0x2b1936), RGB(0x523154), 0, new(1.98f, 6.60f), new(2.04f, 7.06f), new(1.12f, 7.22f));
                m.Lathe(14, RGB(0xff9228), RGB(0xfff1a8), 1f, new(1.06f, 7.20f), new(1.06f, 8.60f));
                m.Lathe(14, RGB(0x7c2a3f), RGB(0x2b1b36), 0, new(1.68f, 8.60f), new(0.24f, 9.88f), new(0f, 10.75f));
            }
            // Low outer timber harbor mooring posts with rope swag (ZERO floating orange lollipop blobs behind Skull Cave!)
            for (int j = 2; j < 4; j++)
            {
                Vector3 post = new(s * (10.2f + j * 1.95f), -0.8f, 34 - j * 2);
                float h = 2.8f + j * 0.32f;
                Tube(0x4c242c, 0.34f, 0.26f, post, post + Vector3.up * h);
                if (j == 3)
                    Tube(0xc88d58, 0.075f, 0.075f, post + Vector3.up * (h - 0.55f), post + new Vector3(-0.98f * s, h - 1.25f, 1f),
                         post + new Vector3(-1.95f * s, h - 0.85f, 2f));
            }
        }
    }

    private void MountLighthouseBeam(Transform highlands)
    {
        Shader pirateShader = Resources.Load<Shader>("WallRushPirate");
        if (pirateShader == null) return;
        lighthouseBeamMat = new Material(pirateShader) { name = "Pirate lighthouse volumetric beam" };
        lighthouseBeamMat.SetFloat("_Mode", 1f);
        lighthouseBeamMat.SetFloat("_Strength", 0.36f);
        lighthouseBeamMat.SetColor("_Tint", RGB(0xffd070));
        lighthouseBeamMat.SetColor("_Accent", RGB(0xfff6d2));
        lighthouseBeamMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        lighthouseBeamMat.SetFloat("_DstBlend", (float)BlendMode.One);

        // Twin opposing soft volumetric spotlight cones emerging directly from the lighthouse lantern room (-14.7, 12.95, 20.6)
        Mesh beamMesh = BuildTwinLighthouseCone(16, 0.82f, 4.45f, 28.0f);
        beamMesh.UploadMeshData(true);
        meshes.Add(beamMesh);

        lighthouseBeam = GameJuice.NewMesh("Lighthouse spotlight beam", highlands, beamMesh, lighthouseBeamMat, 5).transform;
        lighthouseBeam.localPosition = new Vector3(-14.7f, 12.95f, 20.6f);
    }

    private static Mesh BuildTwinLighthouseCone(int segs, float rNear, float rFar, float length)
    {
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs   = new List<Vector2>();
        var tris  = new List<int>();
        const int rows = 6;
        for (int dir = -1; dir <= 1; dir += 2)
        {
            int baseIdx = verts.Count;
            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows;
                float x = dir * Mathf.Lerp(0.85f, length, v);
                float rad = Mathf.Lerp(rNear, rFar, v);
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float a = u * Mathf.PI * 2f;
                    float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    verts.Add(new Vector3(x, ca * rad, sa * rad));
                    norms.Add(new Vector3(-dir * 0.14f, ca, sa).normalized);
                    uvs.Add(new Vector2(u, v));
                }
            }
            int stride = segs + 1;
            for (int r = 0; r < rows; r++)
                for (int s = 0; s < segs; s++)
                {
                    int i = baseIdx + r * stride + s;
                    tris.Add(i); tris.Add(i + stride); tris.Add(i + 1);
                    tris.Add(i + 1); tris.Add(i + stride); tris.Add(i + stride + 1);
                }
        }
        var mesh = new Mesh { name = "Lighthouse twin volumetric beam" };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private void Satellite()
    {
        // Three nested Z-axis swirling rings of high-detail sculpted planetary volcanic boulders (from BlackHoleKit)
        // orbiting cleanly around the outer cosmic sky complementing Asset 3@2x's inner painted swirling rocks!
        Vector3 vortexCenter = new(0f, 6.8f, 4.5f);
        void BuildRockRing(string label, int count, float rMin, float rMax, float sMin, float sMax, float seed, float zOff)
        {
            m = PropMesh.Smoothed();
            for (int j = 0; j < count; j++)
            {
                float a = j * (Mathf.PI * 2f / count) + 0.35f * Mathf.Sin(j * 3.1f + seed);
                float t = 0.5f + 0.5f * Mathf.Sin(j * 4.3f + seed * 1.7f);
                float r = Mathf.Lerp(rMin, rMax, t);
                float sz = Mathf.Lerp(sMin, sMax, 0.5f + 0.5f * Mathf.Cos(j * 2.7f + seed));
                float rx = r * Mathf.Cos(a), ry = r * Mathf.Sin(a), rz = 1.6f * Mathf.Sin(j * 1.9f + seed);
                Vector3 nonUniform = new(sz * (0.85f + 0.30f * Mathf.Abs(Mathf.Sin(j * 2.1f + seed))),
                                         sz * (0.80f + 0.32f * Mathf.Abs(Mathf.Cos(j * 3.3f + seed))),
                                         sz * (0.85f + 0.25f * Mathf.Abs(Mathf.Sin(j * 4.7f + seed))));
                m.at = Matrix4x4.TRS(new Vector3(rx, ry, rz),
                                     Quaternion.Euler(j * 43f + seed * 19f, j * 67f, j * 31f - seed * 11f),
                                     nonUniform);
                float brightness = 0.86f + 0.26f * (0.5f + 0.5f * Mathf.Sin(j * 5.1f + seed));
                Mesh boulder = BlackHoleKit.Get("boulder" + (j % 3));
                if (boulder != null) m.Imported(boulder, brightness);
            }
            Actor(label, Finish(label), 0.78f).localPosition = vortexCenter + Vector3.forward * zOff;
        }
        BuildRockRing("Outer vortex rocks", 22, 18.4f, 24.4f, 0.48f, 1.08f, 1.1f, 3.5f);
        BuildRockRing("Mid vortex rocks",   18, 13.4f, 17.6f, 0.38f, 0.84f, 2.7f, 1.2f);
        BuildRockRing("Inner vortex rocks", 14,  9.4f, 12.6f, 0.28f, 0.56f, 4.3f, -1.0f);
    }

    private void Cap(Vector3 p, float h, int variant)
    {
        m.Move(p.x, p.y, p.z, 0, 0, h);
        m.Lathe(7, RGB(0x103244), RGB(0x46a980), 0, new(0.24f, -0.04f), new(0.11f, 0.36f), new(0.16f, 0.81f));
        Color cap = RGB(variant == 1 ? 0x7d56b4 : 0x159a87);
        m.Lathe(9, RGB(0x255861), cap, 0.08f, new(0.09f, 0.8f), new(0.49f, 0.72f), new(0.39f, 0.91f), new(0.18f, 1), new(0, 1.02f));
        m.Lathe(9, RGB(0xa7ff4b), RGB(0xb9ff79), 0.93f, new(0.49f, 0.715f), new(0.49f, 0.756f));
        for (int j = -1; j <= 1; j++)
        {
            m.Move(p.x + j * h * 0.22f, p.y + h * 0.84f, p.z - h * (j == 0 ? 0.42f : 0.34f));
            m.Ball(h * 0.038f, RGB(0xd0fb64), RGB(0xddffa1), 0.73f, 5);
        }
    }

    private void CapForest()
    {
        for (int s = -1; s <= 1; s += 2)
        {
            Cap(new(s * 21.3f, 0, 35 + s * 6), s > 0 ? 18.4f : 15.2f, 1);
            Cap(new(s * 16.2f, 0.05f, 42), s > 0 ? 8 : 10.9f, 2);
            for (int j = 1; j < 4; j++)
            {
                Vector3 p = new(s * (8.6f + j * 3), -0.18f, 24 + j);
                Fan(p, 5.53f + j * 1.02f, -s * 0.91f, 0x71dc76);
                m.Move(p.x - s * 1.3f, p.y + 5.53f + j * 1.02f, p.z).Ball(0.54f, RGB(0x52d19c), RGB(0xeeff5f), 0.97f, 6, 1.44f);
            }
        }
    }

    private void Scouts()
    {
        // Sleek obsidian-black & brushed jade-titanium Alien Scout UFO interceptors matching the Mothership
        // (continuous glowing emerald-cyan slit bands — ZERO dotted spheres, ZERO hanging balls!)
        m = PropMesh.Smoothed();
        m.Lathe(20, RGB(0x0a1014), RGB(0x1e3238), 0.04f,
            new(0f, -0.44f), new(0.84f, -0.34f), new(1.80f, -0.04f), new(1.86f, 0.06f));
        m.Lathe(20, RGB(0x4a686c), RGB(0x92b8b4), 0.10f,
            new(1.86f, 0.06f), new(1.78f, 0.14f), new(1.24f, 0.34f), new(0f, 0.44f));
        m.Lathe(20, RGB(0x36ff84), RGB(0xdcffef), 0.96f, new(1.88f, 0.00f), new(1.86f, 0.10f));
        m.Lathe(20, RGB(0x36ff84), RGB(0x6effa8), 0.78f, new(1.44f, 0.24f), new(1.36f, 0.30f));
        m.Lathe(16, RGB(0x36ff84), RGB(0xd8ffee), 1f, new(0f, -0.50f), new(0.68f, -0.44f), new(0.76f, -0.32f));
        m.Move(0f, 0.32f, 0f).Ball(0.76f, RGB(0x0f5c58), RGB(0xa8fff2), 0.72f, 14, 0.72f);
        Mesh model = Finish("Scout saucer");

        // Pure Alien Emerald-Green scanner cone attached beneath each Scout UFO (ZERO purple!)
        Shader alienShader = Resources.Load<Shader>("WallRushAlien");
        scoutBeamMat = new Material(alienShader) { name = "Scout UFO scanner beam" };
        scoutBeamMat.SetFloat("_Mode", 2f);
        scoutBeamMat.SetFloat("_Strength", 0.54f);
        scoutBeamMat.SetColor("_Tint", RGB(0x36ff84));
        scoutBeamMat.SetColor("_Accent", RGB(0x28efc4));
        scoutBeamMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        scoutBeamMat.SetFloat("_DstBlend", (float)BlendMode.One);
        Mesh beamMesh = BuildScoutBeamCone(18, 1.92f, 0.62f, -4.35f, -0.44f);
        beamMesh.UploadMeshData(true);
        meshes.Add(beamMesh);

        Transform west = Actor("Scout West", model, 1.04f);
        Transform east = Actor("Scout East", model, 0.78f);
        GameJuice.NewMesh("Scout beam W", west, beamMesh, scoutBeamMat, 1);
        GameJuice.NewMesh("Scout beam E", east, beamMesh, scoutBeamMat, 1);
    }

    private static Mesh BuildScoutBeamCone(int segs, float rBottom, float rTop, float yBottom, float yTop)
    {
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs   = new List<Vector2>();
        var tris  = new List<int>();
        const int rows = 6;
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
                norms.Add(new Vector3(ca, 0.24f, sa).normalized);
                uvs.Add(new Vector2(u, v));
            }
        }
        int stride = segs + 1;
        for (int r = 0; r < rows; r++)
            for (int s = 0; s < segs; s++)
            {
                int i = r * stride + s;
                tris.Add(i); tris.Add(i + stride); tris.Add(i + 1);
                tris.Add(i + 1); tris.Add(i + stride); tris.Add(i + stride + 1);
            }
        var mesh = new Mesh { name = "Scout volumetric scanner beam" };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private void Shelf(Vector3 p, float r, float h, int low, int high)
    {
        m.Move(p.x, p.y, p.z);
        m.Lathe(7, RGB(low), RGB(high), 0, new(r * 0.86f, -1.4f), new(r, 0.28f * h), new(r * 0.82f, h * 0.87f), new(r * 0.64f, h), new(0, h));
    }

    private void Fan(Vector3 p, float h, float lean, int color)
    {
        m.Move(p.x, p.y, p.z);
        m.Tube(5, h * 0.096f, h * 0.035f, RGB(0x1c677d), RGB(color), 0.21f, new(0, -0.16f, 0), new(lean, 0.53f * h, 0),
               new(lean * 0.82f, 0.8f * h, 0.22f), new(lean * 1.43f, h, 0));
        m.Tube(4, h * 0.061f, h * 0.027f, RGB(color), RGB(0xffbe9e), 0.21f, new(lean, 0.53f * h, 0), new(lean + 0.42f, 0.75f * h, 0),
               new(lean + 0.39f, 0.91f * h, 0));
    }

    private void Bluff(Vector3 p, float r, float h)
    {
        m.Move(p.x, p.y, p.z);
        m.Lathe(7, RGB(0x9f432d), RGB(0xe78c4c), 0, new(r, -1), new(r * 0.94f, h * 0.24f), new(r * 0.63f, h * 0.47f), new(r * 0.57f, h * 0.84f),
                new(r * 0.63f, h * 0.86f), new(r * 0.58f, h), new(0, h));
        m.Lathe(7, RGB(0xffb067), RGB(0xfec174), 0.15f, new(r * 0.61f, h * 0.73f), new(r * 0.61f, h * 0.79f));
        m.Lathe(7, RGB(0xffbd6c), RGB(0xffd891), 0.11f, new(r * 0.595f, h * 0.97f), new(r * 0.61f, h * 1.01f), new(0, h * 1.013f));
    }

    private void Spine(Vector3 p, float side, float scale)
    {
        for (int j = 0; j < 4; j++)
        {
            float h = (4.67f - j * 0.59f) * scale;
            Vector3 o = p + new Vector3(0, -0.22f, (j - 2) * 1.53f);
            Tube(0xffdc9c, 0.32f * scale, 0.087f, o, o + new Vector3(0.55f * side, h * 0.53f, 0), o + new Vector3(0.08f * side, h * 0.86f, 0),
                 o + new Vector3(-1.28f * side, h, 0));
        }
    }

    private void Mesas()
    {
        for (int s = -1; s <= 1; s += 2)
        {
            for (int j = 0; j < 4; j++)
            {
                float h = (s > 0 ? 7 : 9) + j * 2.4f + 3.72f * Mathf.Sin(2 * j + s);
                Bluff(new(s * (16 + 5.1f * j), 0, 27 + j * 6.3f), 5.7f + j * 0.75f, h);
            }
            Bluff(new(s * 10.42f, -0.7f, 41), 4.1f, 6.6f);
        }
    }

    private void SugarBed(Vector3 p, float size, int variant)
    {
        // Low piped rosettes and paired mint leaves, below the heart-tree canopy.
        m.Move(p.x, p.y, p.z, 0, 0, size);
        var baseFrame = m.at;
        m.at *= Matrix4x4.Scale(new(1.7f, 1, 3.06f));
        m.Lathe(9, RGB(0xd86697), RGB(0xffb8cd), 0.32f, new(1, -0.2f), new(1, 0.53f), new(0.68f, 1.1f), new(0, 1.35f));
        for (int j = 0; j < 3; j++)
        {
            float h = 1.38f - Mathf.Abs(j - 1) * 0.39f;
            Vector3 o = new(0, h, 1.39f * (j - 1));
            for (int k = 0; k < 5; k++)
            {
                var c = RGB(variant == 0 ? 0xff77ac : variant == 1 ? 0xffb1a4 : 0xd295e3);
                m.at = baseFrame * Matrix4x4.TRS(o, Quaternion.Euler(0, k * 72, -52), new(1, 1, 0.86f));
                m.Lathe(5, c, Color.Lerp(c, Color.white, 0.42f), 0.39f, new(0.14f, -0.25f), new(0.33f, 0.44f), new(0, 0.82f));
            }
            m.at = baseFrame * Matrix4x4.Translate(o);
            m.Lathe(6, RGB(0xffb56a), RGB(0xffefa3), 0.46f, new(0.26f, 0), new(0.24f, 0.32f), new(0, 0.51f));
            for (int s = -1; s <= 1; s += 2)
            {
                m.at = baseFrame * Matrix4x4.TRS(o - Vector3.up * 0.58f, Quaternion.Euler(0, j * 14, s * 53), new(1, 1, 0.75f));
                m.Lathe(5, RGB(0x49b9a8), RGB(0xa6efd0), 0.26f, new(0.13f, 0), new(0.34f, 0.94f), new(0, 1.68f));
            }
        }
    }

    private void SugarHills()
    {
        // Curving ribbons of icing recede away from the illustration's open centre.
        for (int s = -1; s <= 1; s += 2)
        {
            for (int layer = 0; layer < 2; layer++)
            {
                Vector3 Point(int j, float v, float depth)
                {
                    float x = 8.72f + j * 1.83f + layer * 2.45f;
                    float rise = Mathf.SmoothStep(0, 1, j / 5f);
                    float h = 0.27f + rise * (2.53f + layer * 2.26f + 0.91f * Mathf.Cos(j * 0.41f + s) + 0.51f * Mathf.Sin(j * 0.63f + s));
                    return new(s * x, h * v - 0.43f, 21 + j * 0.89f + layer * 16 + 2 * Mathf.Sin(j * 0.57f + s) + depth);
                }
                m.at = Matrix4x4.identity;
                for (int j = 0; j < 24; j++)
                {
                    var berry = RGB(layer == 0 ? 0xf392ba : 0xd990d6);
                    var cream = RGB(layer == 0 ? 0xffced9 : 0xffbcdb);
                    void Ribbon(float y0, float z0, float y1, float z1, Color bottom, Color top)
                    {
                        int a = s > 0 ? j : j + 1, b = s > 0 ? j + 1 : j;
                        m.Quad(Point(a, y0, z0), Point(b, y0, z0), Point(b, y1, z1), Point(a, y1, z1), bottom, top, 0.59f);
                    }
                    Ribbon(0, 0, 0.68f, 1.33f, berry * 0.86f, berry);
                    Ribbon(0.68f, 1.33f, 0.79f, 1.48f, berry, cream);
                    Ribbon(0.79f, 1.48f, 0.87f, 1.66f, cream, cream);
                    Ribbon(0.87f, 1.66f, 1, 3.79f, cream, Color.Lerp(cream, Color.white, 0.52f));
                    Ribbon(1,3.79f,0,8.9f,cream,berry);
                }
            }
        }
    }

    private void Crooked(Vector3 p, float h, float side)
    {
        Vector3 Joint(float x, float y) => p + new Vector3(x * h * side, y * h, 0);
        const int bark = 0x101722;
        Tube(bark, 0.082f * h, 0.009f * h, Joint(0, -0.05f), Joint(0.041f, 0.32f), Joint(-0.063f, 0.62f), Joint(0.071f, 0.83f), Joint(0.04f, 1));
        Tube(bark, 0.044f * h, 0.01f, Joint(0.04f, 0.32f), Joint(0.24f, 0.46f), Joint(0.29f, 0.64f), Joint(0.46f, 0.72f));
        Tube(bark, 0.031f * h, 0.02f, Joint(-0.043f, 0.6f), Joint(-0.25f, 0.72f), Joint(-0.31f, 0.92f));
        Tube(bark, 0.019f * h, 0.015f, Joint(0.07f, 0.83f), Joint(0.22f, 0.88f), Joint(0.27f, 1.02f));
        Tube(bark, 0.021f * h, 0.012f, Joint(0.29f, 0.64f), Joint(0.27f, 0.78f), Joint(0.34f, 0.85f));
        Tube(bark, 0.016f * h, 0.02f, Joint(0.24f, 0.46f), Joint(0.42f, 0.5f), Joint(0.49f, 0.58f));
    }

    private void Woods()
    {
        for (int s = -1; s <= 1; s += 2)
        {
            for (int j = 0; j < 5; j++)
            {
                float x = s * (16.52f + j * 2.4f), z = 19 + j * 7.3f;
                Shelf(new(x, 0, z), 4.41f, 3.6f, 0x102320, 0x23403a);
                Crooked(new(x, 3.46f, z), j == 1 ? 17.8f : 11 + 5.3f * Mathf.Sin(j * 2.4f + s), -s);
            }
            float tx = s * 11.87f;
            m.Move(tx, -0.48f, 33);
            m.Lathe(6, RGB(0x151727), RGB(0x35323b), 0, new(3.1f, -1), new(2.76f, 8.18f), new(3.72f, 8.73f));
            m.Lathe(6, RGB(0x121922), RGB(0x30323b), 0, new(4, 8.7f), new(1.89f, 10.74f), new(0, 15.16f));
            for (int j = -1; j <= 1; j++)
            {
                m.Move(tx + j * 1.12f, 4.53f, 30.47f);
                m.Lathe(5, RGB(0xef9532), RGB(0xffe87b), 0.89f, new(0.34f, 0), new(0.34f, 1.72f), new(0, 2.33f));
            }
        }
    }

    private void Flock()
    {
        m = world is World.Fossil or World.Cove or World.Sugar or World.Hollow ? PropMesh.Smoothed() : new PropMesh();
        bool sweet = world == World.Sugar, bat = world == World.Hollow;
        Color body = RGB(world == World.Cove ? 0xf7e7cc : sweet ? 0x7b2254 : world == World.Fossil ? 0x452515 : 0x050506);
        Color wingTip = world == World.Fossil ? RGB(0x6e3d22) : world == World.Cove ? RGB(0xd2bba6) : world == World.Hollow ? RGB(0x111114) : body;

        if (sweet)
        {
            // Sculpted Luminous Fairytale Sugar-Blossom Butterfly (+X forward, matching Fly()'s velocity alignment!):
            // High-glow gossamer sakura-pink, soft-lavender & cream-gold wings so they stay bright & pastel even from underneath!
            Color bodyLo = RGB(0xc24888), bodyHi = RGB(0xff96c8);
            Color foreInner = RGB(0xff529c), foreMid = RGB(0xff9cd0), foreTip = RGB(0xfffbe6);
            Color hindInner = RGB(0xd684ff), hindTip = RGB(0xffdaf2);
            Color antCol = RGB(0xffe0a8);

            m.Move(0f, 0f, 0f, -90f);
            m.Lathe(8, bodyLo, bodyHi, 0.56f,
                new(0.02f, -0.40f), new(0.075f, -0.18f), new(0.10f, 0.04f), new(0.115f, 0.20f), new(0.07f, 0.32f), new(0f, 0.38f));
            m.at = Matrix4x4.identity;

            for (int s = -1; s <= 1; s += 2)
            {
                // Delicate sweeping rose-gold antennae
                m.Tube(4, 0.016f, 0.009f, bodyHi, antCol, 0.65f,
                    new(0.32f, 0.05f, s * 0.04f), new(0.50f, 0.14f, s * 0.14f), new(0.60f, 0.19f, s * 0.24f));

                // Luminous 3-segment gracefully curved scalloped forewings (bright gossamer glow 0.72..0.92!)
                Vector3 f0a = new( 0.28f, 0.04f, s * 0.06f), f0b = new(-0.04f, 0.02f, s * 0.06f);
                Vector3 f1a = new( 0.66f, 0.16f, s * 0.56f), f1b = new(-0.08f, 0.11f, s * 0.50f);
                Vector3 f2a = new( 0.84f, 0.28f, s * 1.10f), f2b = new(-0.02f, 0.20f, s * 0.98f);
                Vector3 f3a = new( 0.52f, 0.34f, s * 1.48f), f3b = new( 0.10f, 0.28f, s * 1.32f);
                m.Quad(f0a, f1a, f1b, f0b, foreInner, foreMid, 0.72f, -0.28f);
                m.Quad(f1a, f2a, f2b, f1b, foreMid,   foreTip, 0.82f, -0.62f);
                m.Quad(f2a, f3a, f3b, f2b, foreTip,   foreTip, 0.92f, -0.94f);

                // Rounded delicate pastel-lavender & blush hindwings tucked gracefully behind the forewings
                Vector3 h0a = new(-0.02f, 0.02f, s * 0.06f), h0b = new(-0.34f, 0.00f, s * 0.05f);
                Vector3 h1a = new(-0.06f, 0.10f, s * 0.52f), h1b = new(-0.62f, 0.07f, s * 0.46f);
                Vector3 h2a = new(-0.14f, 0.18f, s * 0.96f), h2b = new(-0.66f, 0.14f, s * 0.82f);
                m.Quad(h0a, h1a, h1b, h0b, hindInner, hindTip, 0.72f, -0.26f);
                m.Quad(h1a, h2a, h2b, h1b, hindTip,   foreTip, 0.86f, -0.64f);
            }
        }
        else if (bat)
        {
            // Sleek Sculpted Gothic Vampire Bat (+X forward, matching Fly()'s velocity alignment — ZERO swan neck or beak!):
            // Compact streamlined torso, tiny twin pointed ears, diamond tail membrane & 4-panel scalloped arched bat wings!
            m.Move(0f, 0f, 0f, -90f);
            m.at *= Matrix4x4.Scale(new(0.68f, 1f, 0.68f));
            m.Lathe(7, body, wingTip, 0.02f,
                new(0.02f, -0.34f), new(0.16f, -0.18f), new(0.20f, 0.02f), new(0.16f, 0.18f), new(0.11f, 0.27f), new(0f, 0.34f));
            m.at = Matrix4x4.identity;
            // Diamond bat tail membrane (uropatagium)
            m.Quad(new(-0.22f, 0.01f, -0.10f), new(-0.46f, 0.01f, 0f), new(-0.22f, 0.01f, 0.10f), new(-0.26f, 0.02f, 0f), body, wingTip, 0f, -0.06f);
            for (int s = -1; s <= 1; s += 2)
            {
                // Sharp pointed bat ears
                m.Quad(new(0.16f, 0.09f, s * 0.05f), new(0.24f, 0.10f, s * 0.06f),
                       new(0.21f, 0.25f, s * 0.12f), new(0.14f, 0.21f, s * 0.11f), body, body, 0f);
                // 4-panel arched scalloped bat wings: shoulder -> arched carpal + notch -> finger spur -> outer notch -> swept wingtip
                Vector3 p0L = new( 0.22f, 0.03f, s * 0.10f), p0T = new(-0.30f, 0.00f, s * 0.10f);
                Vector3 p1L = new( 0.42f, 0.16f, s * 0.54f), p1T = new(-0.08f, 0.08f, s * 0.48f);
                Vector3 p2L = new( 0.38f, 0.22f, s * 0.92f), p2T = new(-0.44f, 0.12f, s * 0.84f);
                Vector3 p3L = new( 0.14f, 0.18f, s * 1.28f), p3T = new(-0.22f, 0.12f, s * 1.20f);
                Vector3 p4L = new(-0.34f, 0.10f, s * 1.66f), p4T = new(-0.42f, 0.09f, s * 1.60f);
                m.Quad(p0L, p1L, p1T, p0T, body,    body,    0f,     -0.26f);
                m.Quad(p1L, p2L, p2T, p1T, body,    wingTip, -0.26f, -0.52f);
                m.Quad(p2L, p3L, p3T, p2T, wingTip, wingTip, -0.52f, -0.78f);
                m.Quad(p3L, p4L, p4T, p3T, wingTip, wingTip, -0.78f, -0.98f);
            }
        }
        else
        {
            // Streamlined hawk/gull torso (+X forward), tapered head/beak, fanned tail and 3-joint articulated wings.
            m.Move(0, 0, 0, -90);
            m.at *= Matrix4x4.Scale(new(0.72f, 1f, 0.62f));
            m.Lathe(7, body, wingTip, 0.06f, new(0.04f, -0.46f), new(0.22f, -0.14f), new(0.25f, 0.14f), new(0.15f, 0.36f), new(0f, 0.54f));
            m.at = Matrix4x4.identity;
            // Fanned hawk/gull tail feathers trailing smoothly behind (-X)
            m.Quad(new(-0.34f, 0.02f, -0.07f), new(-0.82f, 0.06f, -0.26f), new(-0.86f, 0.06f, 0f), new(-0.34f, 0.02f, 0f), body, wingTip, 0, -0.12f);
            m.Quad(new(-0.34f, 0.02f, 0f), new(-0.86f, 0.06f, 0f), new(-0.82f, 0.06f, 0.26f), new(-0.34f, 0.02f, 0.07f), body, wingTip, 0, -0.12f);
            const float sweep = 0.48f;
            for (int s = -1; s <= 1; s += 2)
            {
                // Inner shoulder -> mid carpal -> swept primary wingtip (3 smooth flex stages: 0 -> 0.24 -> 0.58 -> 0.94)
                Vector3 r0 = new(0.28f, 0.02f, s * 0.10f), t0 = new(-0.26f, 0.01f, s * 0.10f);
                Vector3 r1 = new(0.20f, 0.14f, s * 0.72f), t1 = new(-0.32f, 0.10f, s * 0.68f);
                Vector3 r2 = new(-0.04f, 0.16f, s * 1.38f), t2 = new(-sweep, 0.12f, s * 1.30f);
                Vector3 r3 = new(-0.36f, 0.12f, s * 1.92f), t3 = new(-sweep - 0.16f, 0.10f, s * 1.78f);
                m.Quad(r0, r1, t1, t0, body, wingTip, 0f, -0.24f);
                m.Quad(r1, r2, t2, t1, body, wingTip, -0.24f, -0.58f);
                m.Quad(r2, r3, t3, t2, wingTip, wingTip, -0.58f, -0.94f);
            }
        }
        Mesh animal = Finish(sweet ? "Butterfly" : bat ? "Bat" : "Glider");
        for (int i = 0; i < (bat ? 5 : sweet ? 4 : 3); i++)
            Actor(animal.name, animal, (sweet ? 0.80f : bat ? 0.80f : 0.92f) - 0.055f * i);
    }

    private void Fly()
    {
        bool sweet = world == World.Sugar;
        float speed = sweet ? 0.54f : world == World.Hollow ? 0.42f : 0.34f;
        for (int i = 0; i < actors.Count; i++)
        {
            float t = clock * speed - 1.15f * i;
            Vector3 Pos(float u)
            {
                float x = (i % 2 == 1 ? 1 : -1) * (sweet ? 11.4f : 13.6f) + 6.4f * Mathf.Sin(u);
                float y = (sweet ? 8.2f : 11.4f) + 1.15f * Mathf.Sin(u * 1.5f + i * 2.1f) + 0.75f * i;
                float z = (sweet ? -4f : 15f) + 9.5f * Mathf.Cos(u) + i * 2.4f;
                if (world == World.Hollow)
                {
                    // Five graceful nocturnal Gothic bats soaring on staggered organic orbits across the Full Moon & upper sky!
                    float dir = (i % 2 == 0) ? 1f : -1f;
                    float ang = u * (0.78f + 0.08f * (i % 3)) + i * 1.38f;
                    x = dir * (2.6f + 1.15f * i) + (9.6f - 0.6f * i) * Mathf.Sin(ang);
                    y = 10.6f + 0.85f * i + 1.15f * Mathf.Sin(ang * 1.45f + i * 1.7f);
                    z = 8.0f + 9.5f * Mathf.Cos(ang);
                }
                return new Vector3(x * 0.82f, y * 0.87f, (z - 9f) * 0.28f);
            }

            // Orient the bird's +X forward axis directly along its true flight velocity and bank smoothly into turns.
            Vector3 p = Pos(t);
            Vector3 vNow = Pos(t + 0.04f) - Pos(t - 0.04f);
            Vector3 vNext = Pos(t + 0.12f) - Pos(t + 0.04f);
            float planar = Mathf.Max(0.001f, Mathf.Sqrt(vNow.x * vNow.x + vNow.z * vNow.z));
            float yaw = Mathf.Atan2(-vNow.z, vNow.x) * Mathf.Rad2Deg;
            float nextYaw = Mathf.Atan2(-vNext.z, vNext.x) * Mathf.Rad2Deg;
            float pitch = Mathf.Clamp(Mathf.Atan2(vNow.y, planar) * Mathf.Rad2Deg * 0.75f, -18f, 18f);
            float bank = Mathf.Clamp(Mathf.DeltaAngle(yaw, nextYaw) * 2.4f, -24f, 24f);
            actors[i].SetLocalPositionAndRotation(p, Quaternion.Euler(bank, yaw, pitch));
        }
    }

    private void Schools()
    {
        for (int group = 0; group < 3; group++)
        {
            m = new PropMesh();
            Color back = RGB(group == 0 ? 0xff6534 : group == 1 ? 0xffbf23 : 0xcb6ffe);
            Color fin = RGB(group == 0 ? 0xe83640 : group == 1 ? 0xff7840 : 0x624fca);
            Color pearl = RGB(0xfff2ca);
            m.Move(0, 0, 0, -90);
            m.at *= Matrix4x4.Scale(new(1, 1, 0.56f));
            m.Lathe(8, fin, back, 0.32f, new(0.075f, -0.64f), new(0.31f, -0.28f), new(0.38f, 0.06f), new(0.3f, 0.36f), new(0, 0.68f));
            m.Lathe(8, pearl, pearl, 0.29f, new(0.335f, -0.24f), new(0.369f, -0.08f));
            m.at = Matrix4x4.identity;
            m.Quad(new(-0.58f, 0.09f, 0), new(-1.04f, 0.38f, 0), new(-0.94f, 0, 0), new(-0.62f, -0.08f, 0), fin, back, 0, -2);
            m.Quad(new(-0.62f, 0.08f, 0), new(-0.94f, 0, 0), new(-1.04f, -0.38f, 0), new(-0.58f, -0.09f, 0), fin, back, 0, -2);
            m.Quad(new(-0.33f, 0.23f, 0), new(-0.41f, 0.54f, 0), new(0, 0.44f, 0), new(0.12f, 0.29f, 0), fin, back, 0.25f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.at = Matrix4x4.identity;
                m.Quad(new(0.18f, 0, s * 0.18f), new(-0.22f, -0.35f, s * 0.37f), new(0, -0.31f, s * 0.33f), new(0.21f, -0.11f, s * 0.15f), back,
                       fin, 0, -1.21f);
                m.Move(0.355f, 0.081f, s * 0.16f).Ball(0.094f, pearl, pearl, 0.33f, 5);
                m.Move(0.373f, 0.081f, s * 0.217f).Ball(0.065f, RGB(0x101c31), RGB(0x101c31), 0, 5);
            }
            var fish = Finish("Reef fish");
            for (int k = 0; k < (group == 2 ? 3 : 2); k++)
                Actor("Swimmer", fish, (group == 2 ? 0.96f : 1.08f) - k * 0.2f);
        }
    }


    private void Swim()
    {
        for (int i = 0; i < 7; i++)
        {
            int g = Mathf.Min(2, i / 2), k = i - g * 2;
            float t = clock * (g == 2 ? 0.29f : 0.44f) + g * 2.38f - k * 0.31f;
            float span = g == 2 ? 13.5f : 5.3f;
            float x = (g == 2 ? 0 : g == 0 ? -8.2f : 8.2f) + span * Mathf.Cos(t);
            float y = (g == 2 ? 7.1f : 5.6f + g * 1.09f) + 0.49f * Mathf.Sin(clock * 1.43f + i) - k * 0.51f;
            float z = (g == 2 ? 11 : -16 + g * 6) + 4.25f * Mathf.Sin(t) + k * 0.82f;
            float yaw = Mathf.Atan2(-4.25f * Mathf.Cos(t), -span * Mathf.Sin(t)) * Mathf.Rad2Deg;
            actors[i].SetLocalPositionAndRotation(new(x, y, z*0.21f), Quaternion.Euler(0, yaw, 8 * Mathf.Cos(clock * 1.43f + i)));
        }
    }
}
