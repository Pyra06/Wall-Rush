using System.Collections.Generic;
using UnityEngine;
using static ThemeFx;

/// <summary>One active world's rolling side terraces, distant constructions and free-moving inhabitants.</summary>
internal sealed class LivingVista
{
    private readonly World world;
    private readonly Transform root, belt;
    private readonly Transform habitat;
    private readonly HorizonModel horizon;
    private readonly Material paint;
    private readonly List<Mesh> meshes = new();
    private readonly List<Transform> actors = new();
    private static readonly int Seconds = Shader.PropertyToID("_Seconds");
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
            m = new PropMesh();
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
        // Even the undrawn third rolling section ends before Z=170. Keep flying
        // models behind it and the fixed architecture behind their swept volume.
        if (world != World.Reef)
            m = new PropMesh();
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
            CapForest();
            break;
        case World.Fossil:
            Mesas();
            break;
        case World.Sugar:
            SugarHills();
            break;
        case World.Hollow:
            Woods();
            break;
        }
        Transform highlands = null;
        if (world != World.Reef)
        {
            highlands = new GameObject("Highlands").transform;
            highlands.SetParent(root, false);
            highlands.localPosition = world == World.Bloom ? new(0, -1.06f, 252) : new Vector3(0, 4.36f, -50.5f) * (1f - 5.6f);
            highlands.localScale = Vector3.one * 5.6f;
            GameJuice.NewMesh(world + " skyline", highlands, Finish("Skyline"), paint, 0);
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
        case World.Sugar:
        case World.Hollow:
            Flock();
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
        switch (world)
        {
        case World.Alpine:
            float slide = Mathf.Sin(clock * 0.37f);
            // Reserve the cabin's half-diagonal at each support, including the roll.
            actors[0].localPosition = Vector3.Lerp(cableLeft, cableRight, 0.5f + 0.32f * slide);
            actors[0].localRotation = Quaternion.Euler(0, 18, 3 * slide);
            break;
        case World.Orbit:
            actors[0].localRotation = Quaternion.Euler(81, 8, clock * 6.4f);
            for (int i = 1; i <= 2; i++)
            {
                float a = clock * 0.26f + Mathf.PI * (i - 1);
                actors[i].localPosition =
                    new((i == 1 ? 1 : -1) * (11.7f + 3.2f * Mathf.Cos(a)), 10.5f + 2.7f * Mathf.Sin(a), -13 + Mathf.Sin(a));
                actors[i].localRotation = Quaternion.Euler(clock * 27, 21, 18 * Mathf.Cos(a));
            }
            break;
        case World.Bloom:
            for (int i = 0; i < actors.Count; i++)
            {
                float phase = clock * 0.61f + i * 2.91f;
                actors[i].localPosition = new((i == 0 ? 1 : -1) * (11.3f + 3.7f * Mathf.Cos(phase)), 9.37f + 1.47f * Mathf.Sin(phase * 1.57f),
                                              1 + 3 * Mathf.Sin(phase));
                actors[i].localRotation = Quaternion.Euler(10, clock * 61, 14 * Mathf.Sin(phase));
            }
            break;
        case World.Reef:
            Swim();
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
        case World.Alpine:
            for (int j = 0; j < 3; j++)
            {
                Vector3 foot = p + new Vector3((j - 1) * 0.78f, 0, j * 1.84f);
                float h = size * (j == variant ? 7.2f : 3.35f + j * 0.64f);
                if (world == World.Citadel)
                    MoonGrove.Pine(m, foot.x, foot.y - 0.13f, foot.z, h, j * 3 - 4);
                else
                    Fir(foot, h);
            }
            m.AnimateFrom(first, p.y + 0.49f, size * 6, z, 0.18f);
            if (world == World.Citadel)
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
        case World.Cove:
            Shelf(p, 2.38f * size, 1.17f, 0x3a1f36, 0x843b49);
            Palm(p + Vector3.up * 1.05f, 5.7f * size, Mathf.Sign(x));
            Palm(p + new Vector3(0.83f, 0.78f, -0.94f), 3.8f * size, -Mathf.Sign(x));
            m.AnimateFrom(first, p.y + 2, 5.12f, z, 0.35f, 0.13f);
            break;
        case World.Orbit:
            var frame = Matrix4x4.TRS(p, Quaternion.Euler(0, Mathf.Sign(x)*26, 0), Vector3.one*size);
            new OrbitalScenery(m, frame).Shelf(variant);
            break;
        case World.Bloom:
            Cap(p, (variant == 1 ? 5.1f : 6.42f) * size, variant);
            if (variant == 2)
                Cap(p + new Vector3(-0.74f, 0, 2.1f), 3.45f * size, 0);
            m.AnimateFrom(first, p.y + 1, 5, z, 0.19f, 0.24f, 0.22f);
            break;
        case World.Reef:
            Shelf(p, 2.1f * size, 1.18f * size, 0x164272, 0x236a82);
            for (int j = -2; j <= 2; j++)
                Fan(p + new Vector3(j * 0.47f, size * 1.02f, 0.22f * j), (4 - Mathf.Abs(j)) * size, j * 0.41f,
                    variant == 1 ? 0xf6896e : 0x44bda6);
            m.AnimateFrom(first, p.y + size, 3.5f * size, x + z, 0.28f);
            break;
        case World.Fossil:
            Bluff(p, 2.5f * size, variant == 1 ? 5.72f : 2.13f * size);
            if (variant == 2)
                Spine(p, Mathf.Sign(x), 1.17f);
            break;
        case World.Sugar:
            SugarBed(p, size, variant);
            m.AnimateFrom(first, p.y + 0.61f, 2.4f, z, 0.08f, 0.058f);
            break;
        case World.Hollow:
            Crooked(p, 6.92f * size, -Mathf.Sign(x));
            Crooked(p + new Vector3(0.72f, 0, 3.17f), 4.93f * size, Mathf.Sign(x));
            m.AnimateFrom(first, p.y + 1.35f, 6, z, 0.28f);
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

    private readonly Vector3 cableLeft = new(-18.3f, 14.2f, 5), cableRight = new(-8.9f, 10.56f, 14);
    private void Glacier()
    {
        for (int s = -1; s <= 1; s += 2)
        {
            for (int j = 0; j < 6; j++)
            {
                float x = s * (19.8f + 3.71f * j), z = 32 + Mathf.Sin(j * 7.1f + s) * 12 + 2 * j,
                      h = 8.6f + Mathf.Abs(Mathf.Sin(j * 4.83f + s)) * 9;
                m.Move(x, 0, z, j % 2 * 10 - 5);
                float r = 4.7f + j * 0.8f;
                m.Lathe(6, RGB(0x3b465b), RGB(0x9daac0), 0, new(r, -1), new(r * 1.2f, h * 0.29f), new(r * 0.81f, h * 0.72f), new(r * 0.61f, h));
                m.Lathe(6, RGB(0xd8e1ef), RGB(0xffffff), 0.19f, new(r * 0.84f, h * 0.73f), new(r * 0.46f, h * 1.02f), new(0, h * 1.21f));
                float foot = s * (13.27f + j * 1.96f);
                Fir(new(foot, -0.04f, 21 + j * 1.7f), 4.65f + 2.4f * Mathf.Sin(j * 2.11f));
            }
        }
        foreach (Vector3 p in new[] { cableLeft, cableRight })
        {
            Tube(0x324963, 0.37f, 0.18f, new(p.x, -0.07f, p.z), p + Vector3.up * 0.61f);
            m.Move(p.x, p.y, p.z).Box(new(1.54f, 0.36f, 0.84f), RGB(0x405579), RGB(0x476085), 0);
        }
        Tube(0x263c54, 0.054f, 0.054f, cableLeft, cableRight);
    }

    private void Gondola()
    {
        m = new PropMesh();
        Tube(0x263b4d, 0.08f, 0.08f, Vector3.zero, Vector3.down * 0.81f);
        m.Move(0, -2.71f, 0).Box(new(2.23f, 1, 1.65f), RGB(0xa02832), RGB(0xff4235), 0.22f);
        m.Move(0, -1.71f, 0).Box(new(2.19f, 0.82f, 1.54f), RGB(0x123453), RGB(0x4887a9), 0);
        m.Move(0, -0.94f, 0).Box(new(2.43f, 0.23f, 1.86f), RGB(0xc32a29), RGB(0xff4243), 0.22f);
        for (int i = -1; i <= 1; i++)
            m.Move(i * 0.64f, -1.59f, -0.81f).Box(new(0.49f, 0.56f, 0.09f), RGB(0xff9948), RGB(0xffdb9a), 0.6f);
        Actor("Crossing cabin", Finish("Mountain lift"), 1);
    }

    private void Palm(Vector3 p, float h, float lean)
    {
        Vector3 top = p + new Vector3(lean * h * 0.22f, h, 0);
        Tube(0x542537, h * 0.064f, h * 0.027f, p, Vector3.Lerp(p, top, 0.54f) - Vector3.right * lean * 0.42f, top);
        for (int j = 0; j < 7; j++)
        {
            m.at = Matrix4x4.TRS(top, Quaternion.Euler(0, 51 * j, j % 2 * 18), Vector3.one * h);
            var leaf = RGB(j % 2 == 0 ? 0x195658 : 0x296365);
            m.Quad(new(0, 0, 0), new(0.22f, 0.11f, 0.094f), new(0.51f, -0.14f, 0), new(0.24f, 0.16f, 0), leaf, leaf, 0);
            m.Quad(new(0, 0, 0), new(0.24f, 0.16f, 0), new(0.51f, -0.14f, 0), new(0.22f, 0.11f, -0.094f), leaf, RGB(0x132a46), 0);
        }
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
                m.Move(-14.7f, 5.05f, 20.6f);
                for (int j = 0; j < 4; j++)
                {
                    Color stripe = RGB(j % 2 == 0 ? 0x822b3a : 0xf7ba94);
                    m.Lathe(8, stripe, stripe, 0.08f, new(1.94f - j * 0.21f, j * 1.65f), new(1.73f - j * 0.21f, (j + 1) * 1.65f));
                }
                m.Lathe(8, RGB(0x2e1b3c), RGB(0x533255), 0, new(1.93f, 6.6f), new(1.93f, 7.06f), new(1, 7.21f));
                m.Lathe(8, RGB(0xff802c), RGB(0xffe07a), 1, new(1.03f, 7.19f), new(1.03f, 8.57f));
                m.Lathe(8, RGB(0x6f2840), RGB(0x291c3a), 0, new(1.61f, 8.57f), new(0.21f, 9.83f), new(0, 10.6f));
            }
            for (int j = 0; j < 4; j++)
            {
                Vector3 post = new(s * (8.77f + j * 1.96f), -0.8f, 34 - j * 2);
                float h = 4 + j * 0.47f;
                Tube(0x582c35, 0.42f, 0.32f, post, post + Vector3.up * h);
                m.Move(post.x, post.y + h, post.z).Ball(0.39f, RGB(0xff5529), RGB(0xffbd55), 0.98f, 6, 1.93f);
                if (j > 0)
                    Tube(0xb8764c, 0.081f, 0.081f, post + Vector3.up * (h - 0.81f), post + new Vector3(-1 * s, h - 1.65f, 1),
                         post + new Vector3(-1.96f * s, h - 1.28f, 2));
            }
        }
    }

    private void Satellite()
    {
        m = new PropMesh();
        for (int j = 0; j < 23; j++)
        {
            float a = j * 2.4f, r = 17.6f + 3.75f * Mathf.Sin(j * 4.4f), k = 0.6f + 0.55f * Mathf.Cos(j * 1.73f);
            m.Move(r * Mathf.Cos(a), r * Mathf.Sin(a), 1.38f * Mathf.Cos(j * 0.87f), j * 47, j * 27, 0.28f + 0.78f * k);
            m.Lathe(5, RGB(0x2e2243), RGB(0xc7634a), 0, new(0, -1.11f), new(1, -0.29f), new(0.76f, 0.61f), new(0, 1.43f));
        }
        Actor("Orbital rubble", Finish("Asteroid belt"), 0.69f).localPosition = new(0, 14.72f, 6.5f);
        m = new PropMesh();
        m.Move(0, -0.67f, 0).Box(new(1.4f, 1.34f, 1.27f), RGB(0xe57027), RGB(0xffb357), 0.36f);
        Tube(0xb0dbf9, 0.11f, 0.11f, new(-3, 0, 0), new(3, 0, 0));
        for (int s = -1; s <= 1; s += 2)
        {
            m.Move(s * 2.25f, -0.83f, 0).Box(new(2.53f, 1.66f, 0.24f), RGB(0x174364), RGB(0x3e7aa8), 0.21f);
            for (int j = 0; j < 4; j++)
                m.Move(s * (1.18f + j * 0.69f), -0.83f, -0.13f).Box(new(0.063f, 1.66f, 0.042f), RGB(0x51dbfe), RGB(0x93ecff), 0.55f);
        }
        Mesh satellite = Finish("Solar arrays");
        Actor("Survey satellite", satellite, 1);
        Actor("Relay satellite", satellite, 0.62f);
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
        m = new PropMesh();
        m.Lathe(9, RGB(0x203544), RGB(0x7350b1), 0, new(0, -0.46f), new(1.72f, 0), new(1.41f, 0.21f), new(0.71f, 0.42f), new(0, 0.51f));
        m.Lathe(9, RGB(0xd2ff59), RGB(0xcdfa51), 1, new(1.76f, 0), new(1.63f, 0.13f));
        m.Move(0, 0.37f, 0).Ball(0.74f, RGB(0x12808f), RGB(0x52ffff), 0.59f, 7, 0.8f);
        for (int i = 0; i < 5; i++)
            m.Move(0.41f * Mathf.Sin(i * 2), -i * 0.45f - 0.61f, 0).Ball(0.13f, RGB(0xbbfb55), RGB(0xbbfb55), 1, 5);
        Mesh model = Finish("Scout");
        Actor("Gatherer", model, 1);
        Actor("Scout", model, 0.72f);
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
            if (s < 0)
                Spine(new(s * 12.93f, 0.12f, 20), s, 1.56f);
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
        m = new PropMesh();
        bool sweet = world == World.Sugar, bat = world == World.Hollow;
        Color body = RGB(world == World.Cove ? 0xffecbe : sweet ? 0x823775 : 0x261a2a);
        m.Ball(0.32f, body, body, 0.08f, 5, 0.65f);
        for (int s = -1; s <= 1; s += 2)
        {
            if (sweet)
            {
                m.Quad(new(0.26f, 0, 0), new(0.91f, 0.54f, s * 1.21f), new(0.06f, 0.66f, s * 1.37f), new(-0.1f, 0, 0), RGB(0xff7c3f),
                       RGB(0xffec79), 0, -0.63f);
                m.Quad(new(0, 0, 0), new(-0.23f, 0.44f, s * 0.96f), new(-0.93f, 0.27f, s * 0.82f), new(-0.26f, 0, 0), RGB(0x1380a2),
                       RGB(0x56f0e1), 0, -0.61f);
            }
            else
            {
                float wing = bat ? 0.87f : 0.53f;
                m.Quad(new(0.31f, 0, 0), new(0.16f, 0.25f, s * 0.91f), new(-wing, 0.17f, s * 0.86f), new(-0.29f, 0, 0), body, body, 0, -0.32f);
                m.Quad(new(0.16f, 0.25f, s * 0.91f), new(-0.29f, 0.15f, s * 1.71f), new(-0.56f, 0.17f, s * 1.83f), new(-wing, 0.17f, s * 0.86f),
                       body, body, -0.32f, -0.77f);
            }
        }
        Mesh animal = Finish(sweet ? "Butterfly" : bat ? "Bat" : "Glider");
        for (int i = 0; i < (bat ? 5 : 3); i++)
            Actor(animal.name, animal, (sweet ? 0.71f : bat ? 1.05f : 0.91f) - 0.076f * i);
    }

    private void Fly()
    {
        bool sweet = world == World.Sugar;
        for (int i = 0; i < actors.Count; i++)
        {
            float t = clock * (sweet ? 0.77f : world == World.Hollow ? 0.64f : 0.38f) - 0.23f * i;
            float x = (i == 1 ? 1 : -1) * (sweet ? 10.8f : 14.7f) + 5.78f * Mathf.Sin(t);
            float y = (sweet ? 6.7f : 11.42f) + 1.38f * Mathf.Sin(t * 1.52f + i * 2.1f) + 0.63f * i;
            float z = (sweet ? -4 : 16) + 7.1f * Mathf.Cos(t) + i * 2.42f;
            if (world == World.Hollow)
            {
                x = 11.27f + 6.23f * Mathf.Cos(t + 1.14f);
                y = 16.9f + 1.28f * Mathf.Sin(t * 1.72f) + i * 0.77f;
            }
            actors[i].SetLocalPositionAndRotation(new(x*0.82f, y*0.87f, (z-9)*0.22f), Quaternion.Euler(22 + 12 * Mathf.Sin(t * 2), t * Mathf.Rad2Deg, 8 * Mathf.Cos(t)));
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
        m = new PropMesh();
        Color blue = RGB(0x243d79), lip = RGB(0x80edff);
        m.Move(0, 0, 0, -90);
        m.at *= Matrix4x4.Scale(new(0.52f, 1, 1.3f));
        m.Lathe(7, blue, RGB(0x479bc5), 0.18f, new(0, -1.64f), new(0.69f, 0.14f), new(0.45f, 0.96f), new(0, 1.28f));
        m.at = Matrix4x4.identity;
        m.Tube(5, 0.14f, 0.02f, blue, lip, 0, new(-1.14f, 0, 0), new(-2.68f, -0.1f, 0), new(-4.12f, 0.24f, 0));
        for (int s = -1; s <= 1; s += 2)
        {
            m.at = Matrix4x4.identity;
            m.Quad(new(1.04f, 0, 0), new(0.17f, 0.2f, s * 1.62f), new(-1.15f, 0.08f, s * 1.61f), new(-1.4f, 0, 0), RGB(0x389fc0), blue, 0,
                   -0.39f);
            m.Quad(new(0.17f, 0.2f, s * 1.62f), new(-1.07f, 0.47f, s * 3.08f), new(-1.33f, 0.43f, s * 3.23f), new(-1.15f, 0.08f, s * 1.61f),
                   blue, lip, -0.39f, -0.98f);
            m.Move(0.95f, 0.17f, s * 0.43f).Ball(0.092f, lip, lip, 1, 5);
        }
        Actor("Manta", Finish("Manta"), 1.27f);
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
        float a = clock * 0.27f - 1.28f;
        Vector3 center = new(24 * Mathf.Sin(a), 6.56f + 0.41f * Mathf.Cos(a * 2), -6 + 7.8f * Mathf.Cos(a));
        actors[7].SetLocalPositionAndRotation(
            new(center.x,center.y,center.z*0.13f), Quaternion.Euler(34 + 8 * Mathf.Sin(clock), Mathf.Atan2(7.8f * Mathf.Sin(a), 24 * Mathf.Cos(a)) * Mathf.Rad2Deg, 6));
    }
}
