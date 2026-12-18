using UnityEngine;
using static ThemeFx;

/// <summary>One active world's batched roadside scenes, path lights and animated landmark.</summary>
internal sealed partial class WorldArt
{
    private readonly ThemeFx fx;
    private PropMesh m;
    private Matrix4x4 anchor;
    private Mesh landmark, moving;
    private Transform scene, detail;
    private Vector3 pivot;
    private float x = 6.8f;
    private const int Snow = 0xf5fcff, Gold = 0xffbd56, Wood = 0x874238, Ink = 0x1d1833;

    public WorldArt(ThemeFx fx) => this.fx = fx;

    // Theme (6): soft edges on every reef model (keeps the shapes, rounds the shading)
    private PropMesh NewMesh() => fx.world == World.Reef ? PropMesh.Smoothed() : new PropMesh();

    private void Place(float x, float y, float z, float scale = 1, float yaw = 0)
    {
        anchor = Matrix4x4.TRS(new(x, y, z), Quaternion.Euler(0, yaw, 0), Vector3.one * scale);
    }

    private void At(float x, float y, float z, float tilt = 0, float yaw = 0, float pitch = 0)
    {
        m.at = anchor * Matrix4x4.TRS(new(x, y, z), Quaternion.Euler(pitch, yaw, tilt), Vector3.one);
    }

    private void Box(int c, float w, float h, float d, float glow = 0) => m.Box(new(w, h, d), RGB(c), RGB(c), glow);

    private void Turn(int color, int sides, float glow, params Vector2[] profile) => m.Lathe(sides, RGB(color), RGB(color), glow, profile);

    private void Rod(int color, float r, float end, params Vector3[] path)
    {
        m.at = anchor;
        m.Tube(6, r, end, RGB(color), RGB(color), 0, path);
    }

    private void Gem(int color, float r, float h, float glow = 0)
    {
        Turn(color, 7, glow, new(0, -h), new(r * 0.88f, -h * 0.59f), new(r, h * 0.21f), new(r * 0.67f, h * 0.78f), new(0, h));
    }

    internal const int SectionLength = 72;
    internal const int RouteLength = SectionLength * 4;
    private readonly Mesh[] sections = new Mesh[4], shadows = new Mesh[4], glows = new Mesh[4];
    private readonly MeshFilter[] verges = new MeshFilter[3], contacts = new MeshFilter[3], highlights = new MeshFilter[3];
    private Material halo;
    private int sectionIndex = -1;

    public void CreateSections(Transform pass, Material stone, Material shadow, Texture dot)
    {
        halo = new Material(Resources.Load<Shader>("WallRushFx")) { mainTexture = dot };
        halo.SetFloat("_FadeNear", 18);
        halo.SetFloat("_FadeFar", 58);
        for (int i = 0; i < sections.Length; i++)
        {
            sections[i] = Build(i, out shadows[i], out glows[i]);
            sections[i].UploadMeshData(true);
            shadows[i].UploadMeshData(true);
            glows[i].UploadMeshData(true);
        }
        for (int i = 0; i < verges.Length; i++)
        {
            verges[i] = GameJuice.NewMesh("Waypoints", pass, sections[i], stone, 0).GetComponent<MeshFilter>();
            contacts[i] = GameJuice.NewMesh("Contact shadows", pass, shadows[i], shadow, 2).GetComponent<MeshFilter>();
            highlights[i] = GameJuice.NewMesh("Local lights", pass, glows[i], halo, 3).GetComponent<MeshFilter>();
            Vector3 origin = Vector3.forward * (SectionLength * i);
            verges[i].transform.localPosition = contacts[i].transform.localPosition = highlights[i].transform.localPosition = origin;
        }
    }

    private Mesh Build(int section, out Mesh shade, out Mesh glow)
    {
        m = NewMesh();
        var contact = new MoonGrove.Shadows();
        var lights = new LocalLights();
        void Group(float x, float z, float size, int kind, float yaw)
        {
            int first = m.VertexCount;
            Place(x, -0.07f, z, size, yaw);
            contact.Add(x, z, size * (kind == 0 ? 2.12f : 1.86f));
            LightScene(lights, kind);
            if (fx.world == World.Orbit)
            {
                new OrbitalScenery(m, anchor).Cluster(kind, z);
                return;
            }
            if (fx.world == World.Reef)
            {
                new ReefScenery(m, anchor * Matrix4x4.Scale(Vector3.one * 1.35f)).Cluster(kind, z); // organic reef models, all eight kinds
                return;
            }
            if (kind >= 3)
            {
                Vignette(kind);
                return;
            }
            switch (fx.world)
            {
            case World.Alpine:
                Alpine(kind);
                m.AnimateFrom(first, 0.28f, size * 2.9f, z, kind == 1 ? 0 : 0.11f, 0, kind == 1 ? 0.67f : 0.12f);
                break;
            case World.Cove:
                Cove(kind);
                if (kind == 0)
                    m.AnimateFrom(first, 1.44f, size * 2.65f, z, 0.26f, 0.087f);
                break;
            case World.Bloom:
                Bloom(kind);
                m.AnimateFrom(first, 0.4f, size * 2, z, 0.11f, kind == 2 ? 0.26f : 0.13f, 0.26f);
                break;
            case World.Reef:
                Reef(kind);
                if (kind != 1)
                    m.AnimateFrom(first, 0.31f, 2.63f * size, z, 0.23f, 0, 0.16f);
                break;
            case World.Fossil:
                Fossil(kind);
                for (int i = -2; i <= 2; i++)
                {
                    int blade = m.VertexCount;
                    At(-0.84f, 0, -0.85f, i * 24, 31 * i);
                    Turn(0xf4bb58, 4, 0, new(0.12f, 0), new(0.09f, 0.48f), new(0, 0.91f));
                    m.AnimateFrom(blade, 0, 0.78f, z + i * 0.2f, 0.21f);
                }
                break;
            case World.Sugar:
                Candy(kind);
                m.AnimateFrom(first, 0.61f, 2.51f, z, 0.18f, 0.084f, 0.18f);
                break;
            case World.Hollow:
                Hollow(kind);
                if (kind == 0)
                    m.AnimateFrom(first, 1.05f, 4.12f, z, 0.24f);
                break;
            }
        }
        for (int side = -1; side <= 1; side += 2)
        {
            // Two reserved bays coincide with the moving landmark (94 and 253 in the 288-unit cycle).
            int bay = section == 1 && side == 1 ? 22 : section == 3 && side == -1 ? 37 : -20;
            if (bay > 0)
            {
                contact.Add(7.85f * side, bay, 3.1f);
                LightLandmark(lights, side, bay);
            }
            int shift = (int)fx.world * 5 + section * 7 + side * 3;
            string order = Arrangement(section, side);
            for (int i = 0; i < order.Length; i++)
            {
                float z = 4.5f + 9 * i + 1.83f * Mathf.Sin(shift * 1.13f + i * 2.34f);
                int kind = order[i] - '0';
                if (Mathf.Abs(z - bay) < 7.1f)
                    continue;
                float lateral = 7.45f + 0.54f * Mathf.Sin(shift + i * 2.65f);
                float scale = 0.96f + 0.13f * Mathf.Cos(i * 3.84f + shift);
                if (fx.world == World.Orbit)
                {
                    lateral = (kind is 0 or 3 or 4 ? 7.81f : 7.25f) + 0.31f * Mathf.Sin(shift + i);
                    scale = Mathf.Min(scale, 1.02f);
                    z += 0.68f * Mathf.Sin(shift * 0.7f + i);
                }
                if (fx.world == World.Cove && kind == 0)
                {
                    lateral = 8.12f;
                    scale *= section == 0 ? 0.75f : 0.94f;
                }
                if (fx.world == World.Cove && kind >= 3)
                    lateral = Mathf.Max(lateral, 7.63f);
                Group(side * lateral, z, scale, kind, side * 21 + Mathf.Sin(i * 1.78f + shift) * 12);
            }
            // Low ground cover is offset from the larger groups so the near shoulder
            // reads in portrait even when the tall silhouette is outside the camera.
            for (int i = 0; i < 9; i++)
            {
                float z = 3.43f + i * 8 + 1.97f * Mathf.Cos(i * 3.04f + shift);
                if (Mathf.Abs(z - bay) < 3.7f)
                    continue;
                float x = side * (5.28f + 0.23f * Mathf.Sin(i * 2.81f + shift));
                Place(x, -0.071f, z, 0.72f + 0.18f * Mathf.Sin(shift + i * 4.1f), 12 * side);
                contact.Add(x, z, 0.94f);
                Fringe((shift + i * 3) % 5);
            }
            for (int i = 0; i < 6; i++)
            {
                float z = 5.71f + i * 12 + 2.71f * Mathf.Cos(i * 2.31f + shift);
                if (Mathf.Abs(z - bay) < 4.4f)
                    continue;
                Place(side * 10.18f, -0.09f, z, 0.83f + 0.15f * Mathf.Sin(i * 1.38f + shift));
                Bank(i + shift);
            }
        }
        shade = contact.Build();
        glow = lights.Build();
        Mesh result = m.Build(fx.world + " banks " + section);
        m = null;
        return result;
    }

    public Mesh Paths()
    {
        m = NewMesh();
        Color joint = fx.paving * 0.46f;
        for (int side = -1; side <= 1; side += 2)
        {
            for (int z = 0; z < 72; z += 3)
            {
                void Band(float x, float y, float u, float v, Color c, float from = 0, float to = 3)
                {
                    float a = z + (side > 0 ? to : from), b = z + (side > 0 ? from : to);
                    m.Quad(new(x * side, y, a), new(x * side, y, b), new(u * side, v, b), new(u * side, v, a), c, c, 0);
                }
                Band(3.12f, -0.15f, 3.12f, 0.14f, joint);
                Band(3.12f, 0.14f, 3.19f, 0.2f, fx.trim);
                Band(3.19f, 0.2f, 4, 0.2f, joint);
                Band(4, 0.2f, 4.05f, 0.1f, fx.trim);
                Band(4.05f, 0.1f, 4.05f, -0.2f, joint);
                if (fx.world == World.Sugar)
                {
                    Band(3.19f, 0.2f, 3.26f, 0.24f, RGB(0xffebd3));
                    Band(3.26f, 0.24f, 3.34f, 0.24f, RGB(0xffebd3));
                    Band(3.34f, 0.24f, 3.39f, 0.218f, RGB(0xe27d97));
                    Band(3.39f, 0.218f, 3.87f, 0.218f, RGB(0xffb890));
                    Band(3.87f, 0.218f, 3.92f, 0.24f, RGB(0xe78893));
                    Band(3.92f, 0.24f, 4, 0.2f, RGB(0xffeddc));
                    continue;
                }
                int tiles = fx.world switch { World.Cove => 5, World.Hollow or World.Fossil => 2,
                                              _ => 1 };
                for (int j = 0; j < tiles; j++)
                {
                    float start = 3f * j / tiles;
                    Color stone = fx.paving * (1f - (z + j) % 4 * 0.052f);
                    Band(3.22f, 0.21f, 3.97f, 0.21f, stone, start, start + 3f / tiles - 0.036f);
                }
                if (fx.world == World.Orbit)
                {
                    Band(3.3f, 0.22f, 3.39f, 0.22f, fx.trim, 0.1f, 2.55f);
                    Band(3.55f, 0.22f, 3.92f, 0.22f, fx.trim, 2.6f, 2.73f);
                }
                if (fx.world == World.Alpine || fx.world == World.Reef || fx.world == World.Fossil)
                    Band(3.85f, 0.22f, 3.9f, 0.22f, fx.trim, 0.1f, 2.89f);
            }
            for (float z = side < 0 ? 1.5f : 4.5f; z < 72; z += 12)
            {
                if (fx.world == World.Sugar)
                {
                    // Two halves of a small jam heart between the existing sugar lights.
                    Place(side * 3.63f, 0.223f, z + 6);
                    for (int j=-1; j<=1; j+=2)
                    {
                        At(0.071f*j, 0, 0.043f, 0, j*29);
                        m.at *= Matrix4x4.Scale(new(1,1,1.86f));
                        Turn(0xf46291, 7, 0.24f, new(0.107f,0),new(0.084f,0.031f),new(0,0.044f));
                    }
                }
                Place(side * (fx.world == World.Reef ? MoonlitCauseway.LampX : 3.72f), 0.21f, z); // Reef: centred on the strip
                int first = m.VertexCount;
                Beacon();
                if (fx.world == World.Cove)
                    m.AnimateFrom(first, 1, 0.55f, z * 2.13f, 0.11f, 0.09f, 0.61f);
                if (fx.world == World.Hollow)
                    m.AnimateFrom(first, 0.75f, 0.45f, z, 0, 0, 0.47f);
            }
            m.at = Matrix4x4.identity;
        }
        Mesh result = m.Build(fx.world + " promenade");
        m = null;
        return result;
    }

    private void Beacon()
    {
        At(0, 0, 0);
        switch (fx.world)
        {
        case World.Alpine:
            Turn(0x384457, 6, 0, new(0.29f, 0), new(0.23f, 0.12f), new(0.16f, 0.38f), new(0.28f, 0.49f));
            Turn(Snow, 6, 0.25f, new(0.29f, 0.48f), new(0.23f, 0.57f));
            At(0, 0.82f, 0);
            Gem(0x657e9e, 0.23f, 0.43f, 0.55f);
            At(0, 0.82f, -0.19f);
            Gem(0xe3ebff, 0.079f, 0.28f, 1);
            break;
        case World.Cove:
            Turn(Wood, 8, 0, new(0.16f, 0), new(0.13f, 0.69f));
            Turn(0x48243a, 8, 0, new(0.15f, 0.56f), new(0.26f, 0.77f));
            Turn(Gold, 8, 0.44f, new(0.27f, 0.75f), new(0.27f, 0.81f));
            At(0, 0.81f, 0, -9);
            Turn(0xff7623, 6, 1, new(0.13f, 0), new(0.17f, 0.16f), new(0, 0.61f));
            At(0, 0.84f, -0.09f, 7);
            Turn(0xffdf61, 5, 1, new(0.1f, 0), new(0.11f, 0.09f), new(0, 0.35f));
            break;
        case World.Orbit:
            Box(Ink, 0.58f, 0.19f, 0.73f);
            At(0, 0.19f, 0, 12);
            Box(0x42567a, 0.32f, 0.91f, 0.49f);
            At(-0.08f, 0.42f, -0.25f, 12);
            Box(0x44efff, 0.12f, 0.55f, 0.043f, 1);
            At(-0.19f, 1.04f, 0, 12);
            Box(0x75e8ff, 0.36f, 0.08f, 0.51f, 1);
            break;
        case World.Bloom:
            Turn(0x267561, 6, 0, new(0.26f, 0), new(0.12f, 0.26f), new(0.26f, 0.56f));
            At(0, 0.75f, 0);
            Gem(0xdbff52, 0.22f, 0.37f, 1);
            for (int i = 0; i < 3; i++)
            {
                At(0, 0.38f, 0, -22, i * 120);
                Turn(0x5aba59, 5, 0.2f, new(0.1f, 0), new(0.13f, 0.16f), new(0, 0.59f));
            }
            break;
        case World.Reef:
        {
            // Pearl shrine: a smooth carved damaru (hourglass) pedestal with thin gold bands, a fluted scallop
            // cup with a wavy rim, and a glowing pearl resting inside it. Only the pearl glows.
            Color stoneLow = RGB(0x2b6a78), stoneHigh = RGB(0x8cc4c2), gold = RGB(0xe3bf6c), goldDeep = RGB(0x9a7a34);
            m.Lathe(20, stoneLow, stoneHigh, 0, new(0.2f, 0), new(0.215f, 0.025f), new(0.2f, 0.06f), new(0.16f, 0.12f), new(0.115f, 0.2f),
                    new(0.08f, 0.28f), new(0.07f, 0.31f), new(0.08f, 0.34f), new(0.115f, 0.42f), new(0.16f, 0.5f), new(0.19f, 0.555f),
                    new(0.2f, 0.58f), new(0.17f, 0.6f), new(0.06f, 0.61f));
            m.Lathe(20, goldDeep, gold, 0.1f, new(0.074f, 0.295f), new(0.084f, 0.31f), new(0.074f, 0.325f));
            m.Lathe(20, goldDeep, gold, 0.05f, new(0.208f, 0.03f), new(0.214f, 0.045f), new(0.206f, 0.058f));
            // Scallop cup: nine flutes that fan out and lift the rim into soft points
            Color shellLow = RGB(0xc97f8b), shellHigh = RGB(0xffe4da);
            const int Lobes = 9, Around = Lobes * 6, Rows = 6;
            Vector3 Cup(int row, int s)
            {
                float k = row / (float)Rows, a = s * Mathf.PI * 2f / Around, f = Mathf.Cos(Lobes * a);
                float r = (0.06f + 0.27f * Mathf.Pow(Mathf.Sin(k * Mathf.PI * 0.5f), 0.8f)) * (1f + 0.07f * k * f);
                return new Vector3(Mathf.Cos(a) * r, 0.6f + 0.22f * k + 0.03f * k * k * f, Mathf.Sin(a) * r);
            }
            for (int row = 0; row < Rows; row++)
            {
                Color lo = Color.Lerp(shellLow, shellHigh, row / (float)Rows), hi = Color.Lerp(shellLow, shellHigh, (row + 1f) / Rows);
                for (int s = 0; s < Around; s++)
                    m.Quad(Cup(row, s), Cup(row, s + 1), Cup(row + 1, s + 1), Cup(row + 1, s), lo, hi, 0);
            }
            At(0, 0.78f, 0);
            m.Ball(0.14f, RGB(0x9eeeff), RGB(0xf2ffff), 1f, 12);
            break;
        }
        case World.Fossil:
            Turn(0x995134, 5, 0, new(0.34f, 0), new(0.24f, 0.16f), new(0.18f, 0.61f), new(0.29f, 0.69f));
            Turn(0x5c3030, 5, 0, new(0.26f, 0.56f), new(0.31f, 0.66f));
            Turn(0xffac30, 5, 1, new(0.23f, 0.66f), new(0.23f, 0.96f));
            Turn(0xffda95, 5, 0, new(0.31f, 0.96f), new(0.23f, 1.11f), new(0, 1.34f));
            break;
        case World.Sugar:
            Turn(0xe34a83, 7, 0, new(0.24f, 0), new(0.12f, 0.15f), new(0.068f, 0.7f));
            At(0, 0.76f, 0);
            Gem(0xfc447e, 0.32f, 0.32f, 0.38f);
            At(-0.09f, 0.85f, -0.28f);
            Gem(0xfff6c6, 0.086f, 0.08f, 1);
            At(0, 0.44f, 0);
            Turn(0xffda8e, 6, 0, new(0.18f, 0), new(0.34f, 0.12f), new(0.23f, 0.16f));
            break;
        case World.Hollow:
            Turn(0x202c38, 6, 0, new(0.26f, 0), new(0.11f, 0.18f), new(0.065f, 0.56f), new(0.21f, 0.63f));
            Turn(0xffb942, 4, 1, new(0.18f, 0.63f), new(0.28f, 1.13f));
            Turn(0x192636, 4, 0, new(0.39f, 1.13f), new(0.12f, 1.36f), new(0, 1.59f));
            for (int i = -1; i <= 1; i += 2)
                Rod(0x191b27, 0.024f, 0.027f, new(0.16f * i, 0.58f, -0.08f), new(0.27f * i, 1.15f, -0.08f));
            break;
        }
    }

    public void CreateLandmark(Transform root, Material stone)
    {
        m = NewMesh();
        Place(0, 0, 0);
        switch (fx.world)
        {
        case World.Alpine:
            Chalet();
            break;
        case World.Cove:
            Ship();
            break;
        case World.Orbit:
            new OrbitalScenery(m, anchor).Dock();
            Moving("Tidal engine", new(0, 2.8f, 0), () => new OrbitalScenery(m, anchor).Rotor());
            break;
        case World.Bloom:
            Flower();
            break;
        case World.Reef:
            Sanctuary();
            break;
        case World.Fossil:
            Skeleton();
            break;
        case World.Sugar:
            Windmill();
            break;
        case World.Hollow:
            Carriage();
            break;
        }
        landmark = m.Build(fx.world + " landmark");
        scene = GameJuice.NewMesh(landmark.name, root, landmark, stone, 0).transform;
        landmark.UploadMeshData(true);
        m = null;
        if (moving != null)
        {
            detail = GameJuice.NewMesh(moving.name, scene, moving, stone, 0).transform;
            moving.UploadMeshData(true);
        }
    }

    private void Moving(string name, Vector3 center, System.Action model)
    {
        pivot = center;
        var building = m;
        m = NewMesh();
        Place(0, 0, 0);
        model();
        moving = m.Build(name);
        m = building;
    }

    public void Animate(float distance, float t)
    {
        // Follow the exact phase of the original path. Only the already invisible
        // section beyond the hill changes its mesh when a section rolls over.
        int first = (int)(distance / SectionLength);
        if (first != sectionIndex)
        {
            sectionIndex = first;
            for (int j = 0; j < 3; j++)
            {
                int index = (first + j) % 4;
                verges[j].sharedMesh = sections[index];
                contacts[j].sharedMesh = shadows[index];
                highlights[j].sharedMesh = glows[index];
            }
        }
        // Bay centres: 72+22 on the right and 216+37 on the left. The far
        // return is always beyond the bank crest, the near one behind the camera.
        float z = 42 - distance;
        int side = 1;
        if (z < -62)
        {
            z += 159;
            side = -1;
        }
        if (z < -62)
        {
            z += 129;
            side = 1;
        }
        scene.localPosition = new(side * (x + 0.96f), MoonlitCauseway.BankHeight(x + 0.96f), z);
        scene.localRotation = Quaternion.Euler(0, side < 0 ? 24 : 0, 0);
        if (detail == null)
            return;
        detail.localPosition = pivot;
        switch (fx.world)
        {
        case World.Orbit:
            detail.localRotation = Quaternion.Euler(18, 22, t * 27);
            break;
        case World.Bloom:
            detail.localRotation = Quaternion.Euler(0, t * 19, 6);
            detail.localPosition += Vector3.up * (0.12f * Mathf.Sin(t * 1.82f));
            break;
        case World.Sugar:
            detail.localRotation = Quaternion.Euler(0, 0, t * 31f);
            break;
        case World.Hollow:
            detail.localPosition += new Vector3(0.93f * Mathf.Cos(t), 0.32f * Mathf.Sin(t * 2.11f), 0);
            detail.localRotation = Quaternion.Euler(0, 0, 12 * Mathf.Sin(t * 2.44f));
            break;
        }
    }

    public void Dispose()
    {
        foreach (Mesh mesh in sections)
            Object.Destroy(mesh);
        foreach (Mesh mesh in shadows)
            Object.Destroy(mesh);
        foreach (Mesh mesh in glows)
            Object.Destroy(mesh);
        Object.Destroy(halo);
        Object.Destroy(landmark);
        Object.Destroy(moving);
    }

    private void Alpine(int kind)
    {
        if (kind == 0)
        {
            Spruce(-0.33f, 0, 5.07f, 3);
            Spruce(1.33f, -0.92f, 2.74f, 6);
            Boulder(0xebfcff, 0, 0, -0.33f, 1.79f, 0.52f, 1.56f, 0, 0.74f);
        }
        if (kind == 1)
            for (int j = -1; j <= 1; j++)
            {
                float h = j == 0 ? 2.36f : 1.21f;
                At(j * 0.52f, 0, j * 0.28f, -j * 16);
                m.Lathe(5, RGB(0x526071), RGB(0xdbe4ef), 0.33f, new(0.45f, 0), new(0.36f, h * 0.72f), new(0, h));
            }
        At(-0.47f, 0, -0.52f);
        Gem(0x7f899c, 0.88f, 0.66f);
        At(-0.47f, 0.44f, -0.52f);
        Gem(Snow, 0.82f, 0.36f, 0.22f);
        if (kind == 2)
        {
            Spruce(0.93f, 0.81f, 2.76f, 4);
            Spruce(-1.21f, 1.02f, 3.63f, 7);
            for (int j = -1; j <= 1; j++)
            {
                Slab(0x6c4244, j * 1.15f, 0, -1.16f, 0.16f, 1.36f, 0.16f);
                Stud(0xffbf57, j * 1.15f, 1.42f, -1.16f, 0.13f, 0.21f, 1);
            }
            Slab(0xbd6741, 0, 0.71f, -1.12f, 2.81f, 0.21f, 0.14f);
            Slab(Snow, 0, 0.92f, -1.12f, 2.83f, 0.11f, 0.19f, 0, 0, 0.5f);
        }
    }

    private void Chalet()
    {
        Place(0, 0, 0, 1, -16);
        At(0, 0, 0);
        Box(0x3e5171, 4.01f, 0.63f, 3.12f);
        for (int j = 0; j < 5; j++)
        {
            At(0, 0.58f + 0.41f * j, 0);
            Box(j % 2 == 0 ? 0x974333 : 0xb85536, 3.81f, 0.42f, 2.88f);
        }
        At(0, 0.29f, -1.54f);
        Box(0x4c3345, 0.83f, 1.67f, 0.22f);
        At(0, 0, -1.71f);
        Box(0x91aec7, 1.43f, 0.29f, 0.72f);
        At(1.13f, 2.66f, 0.12f);
        Box(0x795264, 0.46f, 1.77f, 0.49f);
        At(1.13f, 4.39f, 0.12f);
        Box(Snow, 0.58f, 0.21f, 0.66f);
        for (int s = -1; s <= 1; s += 2)
        {
            At(s * 1.18f, 1.23f, -1.52f);
            Box(0xffb545, 0.82f, 0.91f, 0.12f, 0.81f);
            At(s * 1.18f, 1.23f, -1.61f);
            Box(0x613543, 0.09f, 0.91f, 0.05f);
            At(s * 1.18f, 1.13f, -1.63f);
            Box(Snow, 1.04f, 0.15f, 0.22f);
            At(s * 1.08f, 3.09f, 0, -s * 34);
            Box(0x344366, 2.85f, 0.19f, 3.59f);
            At(s * 1.08f, 3.27f, 0, -s * 34);
            Box(Snow, 2.87f, 0.31f, 3.54f, 0.18f);
            At(0, 0, 1.45f * s);
            m.Quad(new(-1.9f, 2.61f, 0), new(1.9f, 2.61f, 0), new(0, 3.97f, 0), new(0, 3.97f, 0), RGB(0x7c423b), RGB(0xa34330), 0);
        }
        At(0, 3.02f, -1.46f);
        Gem(0xffbd43, 0.25f, 0.25f, 0.81f);
        for (int s = -1; s <= 1; s += 2)
        {
            Slab(0x623538, s * 1.88f, 0.41f, -1.47f, 0.18f, 2.3f, 0.18f);
            Slab(0x64303d, s * 1.17f, 1.64f, -1.62f, 0.88f, 0.08f, 0.08f);
            Slab(0x743443, s * 1.85f, 0.98f, 0, 0.18f, 1.02f, 1.31f);
            Slab(0xffba52, s * 1.96f, 1.13f, 0, 0.08f, 0.77f, 0.98f, 0, 0, 0.72f);
            Slab(Wood, s * 2.02f, 1.13f, 0, 0.07f, 0.77f, 0.09f);
            Rod(0x4c3032, 0.086f, 0.086f, new(s * 0.32f, 2.63f, -1.58f), new(s * 1.27f, 3.03f, -1.58f));
            Rod(0x5b363b, 0.083f, 0.083f, new(s * 1.7f, 0.88f, -2.29f), new(s * 1.7f, 0.88f, -1.62f));
            Slab(0x743849, s * 1.72f, 0, -2.24f, 0.14f, 1.06f, 0.14f);
            Slab(0x613338, s * 1.16f, 0.68f, -2.26f, 0.99f, 0.12f, 0.16f);
            Stud(0xffb546, s * 1.72f, 1.16f, -2.24f, 0.16f, 0.24f, 1);
            for (int i = 0; i < 3; i++)
            {
                At(s * (1.57f + i * 0.28f), 3.13f - i * 0.19f, -1.76f);
                Turn(0xbff6ff, 5, 0.48f, new(0, -0.4f - i * 0.12f), new(0.09f, 0));
            }
        }
        Slab(0x683c39, 0, 2.54f, -1.55f, 3.93f, 0.16f, 0.21f);
        Slab(0xff6b37, 0, 0.57f, -1.71f, 0.56f, 1.28f, 0.12f);
        Slab(0x331f30, 0, 1.96f, -1.64f, 1.31f, 0.14f, 0.61f);
        Slab(Snow, 0, 2.09f, -1.64f, 1.33f, 0.13f, 0.62f);
        Stud(Gold, 0.17f, 1.11f, -1.8f, 0.071f, 0.079f, 1);
        Slab(0xa06343, 0, 0, -1.96f, 3.74f, 0.33f, 0.83f);
        Slab(0xd3edfc, 0, 0.29f, -1.81f, 1.47f, 0.17f, 0.83f);
        int puff = m.VertexCount;
        for (int i = 0; i < 3; i++)
            Boulder(0xc4dae3, 1.12f + 0.21f * i, 4.87f + i * 0.53f, 0.1f, 0.24f + i * 0.12f, 0.33f, 0.31f, 0, 0.42f);
        m.AnimateFrom(puff, 4.55f, 1.45f, 2.03f, 0.45f, 0.17f);
    }

    private void Cove(int kind)
    {
        if (kind == 0)
        {
            Rod(0x83432d, 0.31f, 0.17f, new(0, -0.1f, 0), new(-0.21f, 1.24f, 0), new(0.18f, 2.85f, 0), new(0.6f, 3.71f, 0));
            for (int i = 0; i < 8; i++)
            {
                float y = 0.37f + i * 0.41f;
                float u = y < 1.24f ? -0.17f * y : y < 2.85f ? -0.21f + (y - 1.24f) * 0.24f : 0.18f + (y - 2.85f) * 0.49f;
                At(u, y, 0, i < 3 ? 8 : -13);
                Turn(0xc27d49, 6, 0, new(0.36f - 0.018f * i, 0), new(0.33f - 0.018f * i, 0.09f));
            }
            for (int j = 0; j < 8; j++)
            {
                At(0.6f, 3.71f, 0, j % 2 * 19, j * 45);
                Color a = RGB(j % 2 == 0 ? 0x1e6263 : 0x2b8370), b = RGB(0x14515a);
                m.Quad(new(0, 0, 0), new(0.85f, 0.38f, -0.4f), new(1.36f, 0.22f, 0), new(0.78f, 0.54f, 0), a, b, 0);
                m.Quad(new(0, 0, 0), new(0.78f, 0.54f, 0), new(1.36f, 0.22f, 0), new(0.85f, 0.38f, 0.4f), a, a, 0);
                for (int s = -1; s <= 1; s += 2)
                {
                    m.Quad(new(0.85f, 0.38f, s * 0.4f), new(1.36f, 0.22f, 0), new(1.84f, -0.27f, 0), new(1.46f, 0, s * 0.33f), a, b, 0.14f);
                    m.Quad(new(1.46f, 0, s * 0.33f), new(1.84f, -0.27f, 0), new(2.33f, -0.74f, s * 0.04f), new(1.92f, -0.43f, s * 0.18f), b, a,
                           0.19f);
                }
            }
            At(0.54f, 3.51f, -0.13f);
            Gem(0x9e5530, 0.31f, 0.31f);
            At(0, 0, 0);
            Gem(0x864046, 1.04f, 0.53f);
            for (int i = -1; i <= 1; i++)
            {
                At(0.64f + i * 0.28f, 3.48f - i * i * 0.19f, -0.28f);
                Gem(0xcd7929, 0.24f, 0.31f, 0.17f);
            }
        }
        else if (kind == 1)
        {
            At(0, 0, 0);
            Box(Wood, 1.74f, 0.82f, 1.11f);
            At(0, 0.84f, 0, 0, 0, 90);
            Turn(0xba6530, 10, 0, new(0.55f, -0.56f), new(0.55f, 0.56f));
            At(0, 0.83f, 0);
            Box(0xbd6b34, 1.68f, 0.36f, 1.04f);
            for (int j = -1; j <= 1; j += 2)
            {
                At(j * 0.62f, 0, -0.01f);
                Box(Gold, 0.1f, 1.24f, 1.14f);
            }
            At(0, 0.7f, -0.59f);
            Box(Gold, 1.78f, 0.1f, 0.09f);
            At(0, 0.45f, -0.64f);
            Box(Gold, 0.3f, 0.41f, 0.1f, 0.35f);
            At(0, 0.55f, -0.7f);
            Box(Ink, 0.09f, 0.17f, 0.03f);
        }
        else
            for (int j = 0; j < 2; j++)
            {
                At(j * 0.9f, 0, j * 0.7f);
                Turn(0xb46336, 9, 0, new(0.43f, 0), new(0.56f, 0.72f), new(0.43f, 1.42f), new(0, 1.42f));
                for (int k = 0; k < 2; k++)
                    Turn(0x473048, 9, 0, new(0.513f, 0.17f + k * 0.96f), new(0.513f, 0.29f + k * 0.96f));
                Turn(0x4a3241, 9, 0, new(0.58f, 0.65f), new(0.58f, 0.77f));
                Turn(0xdd934d, 9, 0, new(0.46f, 1.36f), new(0.47f, 1.44f), new(0.37f, 1.45f));
                for (int k = 0; k < 4; k++)
                    Stud(Gold, j * 0.9f + 0.42f * Mathf.Sin(k - 1.5f), 0.72f, j * 0.7f - 0.57f * Mathf.Cos((k - 1.5f) * 0.62f), 0.045f, 0.052f,
                         0.52f);
            }
    }

    private void Ship()
    {
        x = 7.12f;
        Place(0, 0, 0, 1, -17);
        At(0, -0.08f, 0);
        m.at *= Matrix4x4.Scale(new(1.54f, 1, 1));
        Gem(0x7f4551, 1.89f, 0.46f);
        At(-1.2f, 0, -1.01f);
        Gem(0x603545, 0.55f, 0.39f);
        At(1.23f, 0, -1.07f);
        Gem(0x966053, 0.78f, 0.45f);
        int hull = m.VertexCount;
        At(0, 0, 0);
        m.at *= Matrix4x4.Scale(new(2.38f, 1, 1));
        Turn(0x632c33, 8, 0, new(0.66f, 0), new(1.07f, 1.2f), new(0, 1.2f));
        Turn(Gold, 8, 0.23f, new(1.07f, 1.12f), new(1.09f, 1.26f));
        Rod(0xd18a49, 0.024f, 0.024f, new(-2.43f, 1.21f, 0), new(-0.79f, 5.43f, 0), new(1.06f, 4.1f, 0), new(2.43f, 1.21f, 0));
        for (int s = -1; s <= 1; s += 2)
        {
            for (int j = 0; j < 7; j++)
                Slab(Wood, j * 0.51f - 1.53f, 1.21f, 0.83f * s, 0.079f, 0.43f, 0.077f);
            Slab(0xd99551, 0, 1.62f, 0.83f * s, 3.36f, 0.073f, 0.091f);
            Rod(0xe0ae78, 0.033f, 0.033f, new(-0.79f, 5.6f, 0), new(-1.71f, 1.28f, s * 0.69f));
            Rod(0xe0ae78, 0.033f, 0.033f, new(1.06f, 4.31f, 0), new(1.66f, 1.33f, s * 0.74f));
        }
        At(-0.79f, 5.19f, 0);
        Turn(Wood, 8, 0, new(0.22f, 0), new(0.39f, 0.24f), new(0.42f, 0.4f));
        Turn(Gold, 8, 0.24f, new(0.43f, 0.38f), new(0.43f, 0.44f));
        Rod(Wood, 0.083f, 0.053f, new(-1.71f, 1, 0), new(-3.17f, 1.87f, 0));
        Rod(0xe1ab68, 0.027f, 0.027f, new(-3.17f, 1.87f, 0), new(-0.79f, 5.54f, 0));
        for (int j = -2; j <= 2; j++)
        {
            At(j * 0.69f, 0.78f, -0.97f + 0.13f * Mathf.Abs(j));
            Gem(Gold, 0.11f, 0.12f, 0.85f);
        }
        for (int j = 0; j < 2; j++)
        {
            float a = j == 0 ? -0.79f : 1.06f, h = j == 0 ? 5.73f : 4.42f;
            At(a, 1.16f, 0);
            Turn(Wood, 6, 0, new(0.11f, 0), new(0.062f, h - 1.16f));
            for (int k = 0; k < 2; k++)
            {
                float y = h - 0.66f - k * (j == 0 ? 1.66f : 1.21f), w = k == 0 ? 0.7f : 0.93f;
                At(a, y, 0);
                Box(0x4e2731, 2 * w + 0.2f, 0.09f, 0.1f);
                Color sail = RGB(j == 0 ? 0xffdfa1 : 0xef6343);
                for (int p = 0; p < 4; p++)
                {
                    Vector3 V(float side, float f) =>
                        new(side * w * (1 - 0.12f * f), -(j == 0 ? 1.52f : 1.09f) * f, -0.4f * Mathf.Sin(Mathf.PI * f) - 0.11f);
                    m.Quad(V(-1, p / 4f), V(1, p / 4f), V(1, (p + 1) / 4f), V(-1, (p + 1) / 4f), sail, sail, 0.18f);
                }
            }
            At(a, h, 0);
            m.Quad(new(0, 0, 0), new(0.81f, -0.09f, 0), new(0.91f, -0.42f, 0), new(0, -0.37f, 0), RGB(0xfd473e), RGB(0xf38e45), 0, -1);
        }
        m.AnimateFrom(hull, 0.1f, 5.4f, 3.17f, 0.23f, 0.05f);
    }

    private void Loop(int c, float radius, float width, float glow, int count = 20)
    {
        var path = new Vector3[count + 1];
        for (int j = 0; j <= count; j++)
        {
            float a = 2 * Mathf.PI * j / count;
            path[j] = new(radius * Mathf.Cos(a), radius * Mathf.Sin(a), 0);
        }
        m.Tube(5, width, width, RGB(c), RGB(c), glow, path);
    }

    private void Bloom(int kind)
    {
        void Cap(float x, float z, float h, int c)
        {
            At(x, 0, z);
            m.Lathe(7, RGB(0x135758), RGB(0xa3ef8d), 0.15f, new(h * 0.24f, 0), new(h * 0.11f, h * 0.4f), new(h * 0.16f, h * 0.81f));
            Turn(0xd2ff75, 9, 0.71f, new(0, h * 0.79f), new(0.52f * h, h * 0.75f), new(0.56f * h, h * 0.82f));
            Turn(c, 9, 0.13f, new(0.56f * h, h * 0.82f), new(0.4f * h, h * 1.02f), new(0.21f * h, h * 1.08f), new(0, h * 1.11f));
            for (int k = 0; k < 9; k++)
            {
                At(x, 0, z, 0, 40 * k);
                m.Quad(new(0, 0.78f * h, 0.13f * h), new(0, 0.75f * h, 0.5f * h), new(0, 0.72f * h, 0.46f * h), new(0, 0.73f * h, 0.12f * h),
                       RGB(0x257d79), RGB(0x6cd875), 0.28f);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 0.68f;
                At(x + h * 0.45f * Mathf.Sin(a), h * 0.95f, z - h * 0.45f * Mathf.Cos(a));
                Gem(0xe8ff91, h * (i % 2 == 0 ? 0.06f : 0.085f), h * 0.047f, 0.81f);
            }
        }
        if (kind == 0)
        {
            Cap(0, 0, 3.15f, 0x1da778);
            Cap(0.92f, -1.01f, 1.41f, 0x6b79e4);
            Cap(-0.8f, -0.57f, 0.87f, 0x9acb45);
        }
        else if (kind == 1)
        {
            for (int j = -1; j <= 1; j++)
            {
                float h = 2.51f - Mathf.Abs(j) * 0.94f;
                Rod(0x26875a, 0.21f, 0.09f, new(0, 0, 0), new(j * 0.75f, h * 0.48f, 0), new(j * 0.83f, h, j * 0.32f));
                At(j * 0.83f, h, j * 0.32f);
                Gem(j == 0 ? 0xceff3c : 0x52ffc3, 0.33f, 0.49f, 0.93f);
            }
            At(0, 0, 0);
            Gem(0x4f973d, 1.15f, 0.64f);
        }
        else
        {
            At(0, 0, 0);
            Gem(0x277355, 1.41f, 0.59f);
            At(0, 2.13f, 0, 8);
            Turn(0x3b3162, 9, 0, new(0.24f, -0.28f), new(1.14f, -0.02f), new(1.12f, 0.15f), new(0.5f, 0.32f));
            Turn(0xcaff5c, 9, 1, new(1.15f, 0), new(1.15f, 0.08f));
            Turn(0x48ecd1, 9, 0.24f, new(0.51f, 0.31f), new(0.41f, 0.56f), new(0, 0.72f));
        }
    }

    private void Reef(int kind)
    {
        At(0, 0, 0);
        Gem(0x225d71, 1.18f, 0.46f);
        if (kind == 1)
        {
            At(0, 0, 0, 13);
            Column(2.81f);
            At(0.87f, 0, 0);
            Column(1.16f);
            return;
        }
        if (kind == 2)
        {
            for (int j = -2; j <= 2; j++)
            {
                float h = 1.28f + j * 0.24f;
                At(j * 0.32f, 0.23f, j % 2 * 0.4f, -j * 11);
                Turn(j % 2 == 0 ? 0xb24489 : 0xea648b, 7, 0, new(0.21f, 0), new(0.15f, h * 0.75f), new(0.26f, h));
                Turn(0xffb58c, 7, 0.2f, new(0.26f, h), new(0.16f, h + 0.07f));
                Turn(0x682252, 7, 0, new(0.16f, h + 0.07f), new(0, h - 0.09f));
            }
            return;
        }
        for (int j = -2; j <= 2; j++)
        {
            float h = 3.15f - Mathf.Abs(j) * 0.54f, u = j * 0.59f, v = j % 2 * 0.31f;
            int color = j % 2 == 0 ? 0xf66575 : 0xff915d;
            Rod(color, 0.24f, 0.095f, new(0, 0.22f, 0), new(u, 1.06f, v), new(u - 0.13f, h * 0.78f, v), new(u, h, v));
            Rod(color, 0.13f, 0.086f, new(u, h * 0.64f, v), new(u + 0.33f, h * 0.79f, v), new(u + 0.36f, h * 0.92f, v));
            At(u, h, v);
            Gem(0xffb37c, 0.118f, 0.14f, 0.34f);
            At(u + 0.36f, h * 0.92f, v);
            Gem(0xffbd8c, 0.095f, 0.13f, 0.27f);
        }
    }

    private void Column(float h)
    {
        Matrix4x4 frame = m.at;
        Turn(0x5cb9c3, 8, 0, new(0.55f, 0), new(0.55f, 0.31f), new(0.34f, 0.48f), new(0.29f, h - 0.3f), new(0.53f, h - 0.15f), new(0.54f, h),
             new(0, h));
        Turn(0xf6c687, 8, 0.2f, new(0.4f, h - 0.38f), new(0.4f, h - 0.26f));
        for (int i = 0; i < 8; i++)
        {
            m.at = frame * Matrix4x4.Rotate(Quaternion.Euler(0, i * 45, 0)) * Matrix4x4.Translate(new Vector3(0, 0.38f, -0.31f));
            Box(0x8ddbd3, 0.103f, h - 0.69f, 0.092f, 0.16f);
        }
        m.at = frame;
    }

    private void Sanctuary()
    {
        At(0, 0, 0);
        Box(0x2f778c, 4.27f, 0.41f, 1.97f);
        for (int s = -1; s <= 1; s += 2)
        {
            At(s * 1.43f, 0.4f, 0);
            Column(3.17f);
            At(s * 1.43f, 3.57f, 0);
            Gem(0x73ffe2, 0.23f, 0.33f, 1);
        }
        Vector3[] arch = new Vector3[13];
        for (int i = 0; i < arch.Length; i++)
            arch[i] = new(1.42f * Mathf.Cos(i * Mathf.PI / 12), 3.54f + 1.29f * Mathf.Sin(i * Mathf.PI / 12), 0);
        Rod(0x7bd4cd, 0.27f, 0.27f, arch);
        for (int i = 1; i < 12; i++)
        {
            Vector3 o = arch[i];
            At(o.x, o.y, -0.2f, i * 15);
            Gem(i % 2 == 0 ? 0xebc184 : 0x4b83a0, 0.176f, 0.23f, 0.16f);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Slab(0x8dceb7, s * 1.52f, 0.39f, 0, 1.09f, 0.17f, 1.43f);
            Starfish(s * 1.29f, 0.56f, -0.86f, 0.56f, 1.3f * s);
            Rosette(0x3ac899, s * 1.7f, 0, -0.86f, 0.85f, s);
        }
        At(0, 4.77f, -0.18f);
        Gem(0xffcf80, 0.39f, 0.48f, 0.47f);
    }

    private const int Bone = 0xffebc0;

    private void Fossil(int kind)
    {
        At(0, 0, 0);
        Gem(0xe79c51, 1.23f, 0.41f);
        if (kind == 0)
        {
            At(0, 0, 0);
            Turn(0x387957, 8, 0, new(0.32f, 0), new(0.41f, 1.43f), new(0.33f, 3.24f), new(0.21f, 3.49f), new(0, 3.57f));
            for (int s = -1; s <= 1; s += 2)
            {
                float y = 1.3f + s * 0.31f;
                Rod(0x488750, 0.23f, 0.18f, new(0, y, 0), new(s * 0.74f, y, 0), new(s * 0.97f, y + 0.25f, 0), new(s * 0.98f, y + 1.03f, 0));
                At(s * 0.98f, y + 1.02f, 0);
                Gem(0x488750, 0.184f, 0.19f);
                At(s * 0.98f, y + 1.23f, 0);
                Gem(0xff5443, 0.15f, 0.13f, 0.12f);
                for (int i = -1; i <= 1; i++)
                    Stud(0xffb455, s * 0.98f + 0.112f * i, y + 1.35f - 0.051f * i * i, -0.04f, 0.078f, 0.136f, 0.36f);
            }
            for (int i = 0; i < 4; i++)
            {
                At(0.22f * Mathf.Sin(i * 2), 0.69f + i * 0.64f, -0.34f);
                Gem(0xa6bf60, 0.05f, 0.09f);
            }
        }
        else if (kind == 1)
        {
            for (int i = -1; i <= 1; i++)
            {
                float h = 2.84f - i * 0.52f;
                float d = anchor.m03 > 0 ? 1 : -1;
                Rod(Bone, 0.23f, 0.032f, new(0, 0, i * 1.29f), new(d * 0.31f, h * 0.46f, i * 1.29f), new(d * 0.11f, h * 0.76f, i * 1.29f),
                    new(-d * 0.82f, h, i * 1.29f));
            }
        }
        else
        {
            for (int i = 0; i < 3; i++)
            {
                At(0.08f * i, 0.48f * i, 0, 0, 14 * i);
                float r = 1.18f - i * 0.21f;
                Turn(i == 1 ? 0xc06539 : 0xe48a46, 6, 0, new(r, 0), new(r + 0.08f, 0.33f), new(r - 0.14f, 0.54f), new(0, 0.54f));
            }
        }
    }

    private void Skeleton()
    {
        x = 7.26f;
        At(0, 0, 0);
        Gem(0xe8a251, 2.33f, 0.82f);
        for (int i = 0; i < 5; i++)
        {
            float h = 4.39f - i * 0.46f, z = i * 1.1f;
            for (int s = -1; s <= 1; s += 2)
                Rod(Bone, 0.19f, 0.13f, new(0, h, z), new(s * 1.34f, h - 0.6f, z), new(s * 1.83f, h * 0.56f, z), new(s * 1.45f, 0, z));
            At(0, h, z);
            Gem(0xf5cf94, 0.33f, 0.39f);
        }
        Rod(Bone, 0.22f, 0.16f, new(0, 4.34f, -1), new(0, 4.39f, 0), new(0, 2.45f, 4.68f));
        At(0, 3.96f, -1.23f);
        Gem(Bone, 1.22f, 1.04f);
        At(0, 3.18f, -1.85f);
        Gem(0xf5d091, 0.71f, 0.73f);
        for (int s = -1; s <= 1; s += 2)
        {
            Rod(Bone, 0.34f, 0.025f, new(s * 0.74f, 4.3f, -1.25f), new(s * 1.53f, 4.57f, -1.38f), new(s * 2.13f, 5.55f, -1.43f));
            At(s * 0.51f, 3.96f, -2.19f, -s * 22);
            Gem(0x673827, 0.34f, 0.27f);
            At(s * 0.2f, 3.02f, -2.44f, 12 * s);
            Gem(0x89452c, 0.115f, 0.16f);
            for (int j = 0; j < 3; j++)
                Rod(Bone, 0.14f, 0.023f, new(s * (0.18f + 0.21f * j), 2.82f, -2.12f), new(s * (0.17f + 0.25f * j), 2.5f - 0.12f * j, -2.17f));
            Rod(0xf8cb86, 0.21f, 0.045f, new(s * 0.84f, 3.54f, -1.33f), new(s * 1.51f, 3.14f, -1.61f), new(s * 1.33f, 2.44f, -1.93f));
        }
    }

    private void Candy(int kind)
    {
        if (kind == 0)
        {
            At(0, 0, 0, 8);
            Turn(0xffe4a1, 8, 0, new(0.14f, 0), new(0.1f, 2.87f));
            At(-0.37f, 2.85f, 0, 0, 0, 90);
            Turn(0xf23375, 18, 0.28f, new(0, -0.24f), new(0.93f, -0.22f), new(1.12f, 0), new(0.93f, 0.22f), new(0, 0.24f));
            At(-0.37f, 2.85f, -0.263f);
            var swirl = new Vector3[49];
            for (int j = 0; j < swirl.Length; j++)
            {
                float a = j * 0.325f, r = 0.054f + j * 0.017f;
                swirl[j] = new(r * Mathf.Cos(a), r * Mathf.Sin(a), 0);
            }
            m.Tube(5, 0.088f, 0.11f, RGB(0xfff5cc), RGB(Snow), 0.4f, swirl);
        }
        else if (kind == 1)
        {
            for (int i = 0; i < 2; i++)
            {
                At(-0.37f + i, 0, i * 0.28f, 13 - i * 26);
                for (int j = 0; j < 8; j++)
                    Turn(j % 2 == 0 ? 0xfff6cd : 0xff744c, 6, 0.2f, new(0.26f, j * 0.32f), new(0.26f, (j + 1) * 0.32f));
                Turn(0xc07651, 6, 0, new(0.26f, 2.56f), new(0, 2.56f));
            }
        }
        for (int i = -1; i <= 1; i++)
        {
            At(i * 0.67f, 0, 0.38f * Mathf.Abs(i) - 0.8f);
            float h = i == 0 ? 1.26f : 0.84f;
            int c = i == 0 ? 0x46dabb : i == -1 ? 0xf15591 : 0xc083ec;
            Turn(c, 8, 0.16f, new(0.61f, 0), new(0.49f, h * 0.72f), new(0.32f, h * 0.93f), new(0, h));
            At(i * 0.67f - 0.12f, h * 0.78f, 0.38f * Mathf.Abs(i) - 1.22f);
            Gem(0xffedd6, 0.071f, 0.058f, 0.91f);
        }
    }

    private void Windmill()
    {
        At(0, 0, 0);
        Turn(0xffcc7a, 9, 0, new(1.32f, 0), new(0.78f, 3.92f));
        Turn(0xd02d75, 9, 0.08f, new(1.38f, 3.87f), new(0.83f, 4.27f), new(0, 5.52f));
        Turn(0xfff1d3, 9, 0.24f, new(1.31f, 3.68f), new(1.4f, 3.91f));
        Turn(0xff7292, 9, 0, new(1.4f, 0), new(1.34f, 0.32f));
        At(0, 0, -1.18f);
        Box(0xb5366b, 0.86f, 1.22f, 0.31f);
        At(0, 1.19f, -1.18f);
        Gem(0xb5366b, 0.42f, 0.47f);
        At(0, 5.44f, 0);
        Gem(0xff3861, 0.29f, 0.31f, 0.42f);
        for (int j = 0; j < 14; j++)
        {
            float a = 2 * Mathf.PI * j / 14;
            At(1.23f * Mathf.Cos(a), 3.76f, 1.23f * Mathf.Sin(a));
            Gem(Snow, 0.27f, 0.33f + (j % 3) * 0.073f, 0.33f);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Slab(0x903864, s * 0.87f, 1.26f, -0.73f, 0.42f, 0.72f, 0.36f, 0, -s * 27);
            Slab(0xffec82, s * 0.93f, 1.36f, -0.86f, 0.26f, 0.51f, 0.19f, 0, -s * 27, 0.89f);
            Boulder(s == 1 ? 0xf75a95 : 0x36d8c9, s * 1.16f, 0, -0.99f, 0.47f, 0.76f, 0.61f);
        }
        Stud(0xffdf76, 0.21f, 0.82f, -1.37f, 0.081f, 0.09f, 1);
        Moving("Wafer sails", new(0, 3.41f, -1.55f),
               () =>
               {
                   for (int i = 0; i < 4; i++)
                   {
                       At(0, 0, 0, i * 90);
                       Box(0xb85652, 0.17f, 2.39f, 0.21f);
                       var frame = m.at;
                       for (int j = 0; j < 5; j++)
                       {
                           m.at = frame * Matrix4x4.Translate(new(0.28f, 0.71f + j * 0.33f, 0));
                           Box(j % 2 == 0 ? 0xfff7d2 : 0xf24681, 0.59f, 0.33f, 0.16f, 0.12f);
                       }
                   }
                   At(0, 0, -0.13f);
                   Gem(0xdc2568, 0.41f, 0.41f, 0.16f);
                   At(0, 0, -0.41f);
                   Gem(0xfff9bd, 0.18f, 0.2f, 0.8f);
               });
    }

    private void Hollow(int kind)
    {
        const int bark = 0x251f2c;
        if (kind == 0)
        {
            Rod(bark, 0.43f, 0.072f, new(0, 0, 0), new(-0.33f, 1.53f, 0), new(0.39f, 2.65f, 0), new(0.13f, 3.91f, 0), new(0.98f, 5.18f, 0));
            Rod(bark, 0.26f, 0.038f, new(-0.18f, 1.46f, 0), new(-1.18f, 2.47f, 0), new(-1.06f, 3.43f, 0), new(-1.81f, 4.22f, 0));
            Rod(bark, 0.22f, 0.024f, new(0.32f, 2.61f, 0), new(1.14f, 2.84f, 0), new(1.92f, 3.71f, 0));
            Rod(bark, 0.12f, 0.03f, new(0.24f, 3.96f, 0), new(-0.6f, 4.66f, 0), new(-0.39f, 5.42f, 0));
            Rod(bark, 0.11f, 0.025f, new(-1.13f, 2.41f, 0), new(-1.7f, 2.63f, 0), new(-2.04f, 3.28f, 0));
            Rod(bark, 0.13f, 0.017f, new(1.12f, 2.79f, 0), new(1.03f, 3.81f, 0));
            At(0, 0, 0);
            Gem(0x324236, 1.33f, 0.39f);
            At(-0.71f, 0.63f, -0.64f);
            Gem(0x42583d, 0.65f, 0.55f);
        }
        else if (kind == 1)
        {
            for (int i = -1; i <= 1; i += 2)
            {
                At(0.59f * i, 0, 0.43f * i, 9 * i);
                Box(0x677470, 0.96f, 1.43f, 0.48f);
                At(0.36f * i, 1.36f, 0.43f * i, 0, 0, 90);
                Turn(0x677470, 10, 0, new(0, -0.24f), new(0.48f, -0.24f), new(0.48f, 0.24f), new(0, 0.24f));
                At(0.44f * i, 1.09f, 0.43f * i - 0.26f);
                Gem(0xc3ed6b, 0.12f, 0.24f, 0.42f);
                for (int j = 0; j < 3; j++)
                    Slab(0x334043, 0.52f * i, 0.44f + j * 0.14f, 0.43f * i - 0.25f, 0.43f - 0.05f * j, 0.052f, 0.061f, 9 * i);
                Boulder(0x45543b, i * 0.72f, 0, 0.43f * i - 0.11f, 0.76f, 0.31f, 0.56f);
            }
            return;
        }
        else
        {
            for (int i = -3; i <= 3; i++)
            {
                At(i * 0.47f, 0, 0);
                Box(0x171e25, 0.073f, 1.64f, 0.074f);
                At(i * 0.47f, 1.66f, 0);
                Gem(0x556669, 0.11f, 0.21f);
            }
            for (int j = 0; j < 2; j++)
            {
                At(0, 0.42f + j * 0.88f, 0);
                Box(0x1d2630, 3.1f, 0.11f, 0.1f);
            }
        }
        float a = kind == 2 ? -0.5f : 0.68f;
        for (int j = 0; j < 7; j++)
        {
            float b = j * 2 * Mathf.PI / 7;
            At(a + 0.31f * Mathf.Sin(b), 0.55f, 0.31f * Mathf.Cos(b) - 0.91f);
            Gem(j % 2 == 0 ? 0xf07621 : 0xcb4916, 0.36f, 0.53f, 0.15f);
        }
        At(a, 1.02f, -0.91f, -15);
        Box(0x618340, 0.13f, 0.28f, 0.15f);
        for (int s = -1; s <= 1; s += 2)
        {
            At(a + s * 0.24f, 0.67f, -1.49f, s * 26);
            Gem(0xffdb4c, 0.14f, 0.09f, 1);
        }
        At(a, 0.4f, -1.55f);
        Gem(0xffb62e, 0.24f, 0.062f, 1);
    }

    private void Carriage()
    {
        const int iron = 0x292537;
        Place(0, 0, 0, 1, -14);
        At(0, 0.83f, 0);
        Box(iron, 4.27f, 0.46f, 1.86f);
        At(0, 1.27f, 0);
        Box(0x622e44, 3.18f, 2.29f, 1.57f);
        At(0, 3.51f, 0);
        Box(iron, 3.68f, 0.29f, 1.94f);
        At(0, 3.78f, 0);
        m.at *= Matrix4x4.Scale(new(1.72f, 1, 0.87f));
        Gem(0x40304d, 1, 0.61f);
        Slab(0xac7751, 0, 3.45f, 0, 3.61f, 0.11f, 1.89f);
        Slab(0x643850, 0, 0.63f, -1.24f, 1.34f, 0.19f, 0.77f);
        Slab(0x302733, 0, 0.33f, -1.47f, 1.23f, 0.14f, 0.62f);
        Slab(0x311f35, 0, 1.29f, -0.81f, 0.97f, 0.74f, 0.14f);
        Stud(Gold, 0, 1.66f, -0.97f, 0.17f, 0.24f, 0.62f);
        for (int j = -1; j <= 1; j++)
        {
            At(j * 0.97f, 2.09f, -0.81f);
            Box(0xffad41, 0.68f, 1.1f, 0.09f, 0.92f);
            At(j * 0.97f, 2.09f, -0.94f);
            Box(iron, 0.083f, 1.11f, 0.06f);
            Slab(iron, 0.97f * j, 2.69f, -0.93f, 0.75f, 0.081f, 0.078f);
            Slab(0xaa6850, 0.97f * j, 1.96f, -0.91f, 0.79f, 0.093f, 0.11f);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            At(s * 1.43f, 0.85f, -1.06f);
            Loop(0x171821, 0.78f, 0.12f, 0);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 4;
                Vector3 center = new(s * 1.43f, 0.85f, -1.06f), r = new(0.77f * Mathf.Cos(a), 0.77f * Mathf.Sin(a), 0);
                Rod(0x8c6555, 0.046f, 0.046f, center - r, center + r);
            }
            At(s * 1.43f, 0.85f, -1.09f);
            Gem(Gold, 0.17f, 0.17f, 0.14f);
            At(s * 1.86f, 1.79f, -0.86f);
            Gem(0xffb042, 0.21f, 0.32f, 1);
            Slab(iron, s * 1.86f, 1.27f, -0.86f, 0.097f, 0.41f, 0.09f);
            At(s * 1.86f, 2.03f, -0.86f);
            Turn(0xb2794b, 5, 0, new(0.29f, 0), new(0, 0.37f));
            At(s * 1.43f, 0.85f, -1.08f);
            Loop(0xc89455, 0.69f, 0.042f, 0.29f, 15);
            At(s * 1.52f, 3.71f, 0);
            Turn(0xd49b4f, 5, 0.21f, new(0.18f, 0), new(0.19f, 0.45f), new(0, 0.78f));
            Slab(0xd89640, s * 1.61f, 1.34f, -0.79f, 0.068f, 2.11f, 0.14f);
        }
        Moving("Marsh lights", new(0, 4.83f, 0),
               () =>
               {
                   for (int j = -1; j <= 1; j++)
                   {
                       At(j * 1.16f, 0.41f * j * j, 0);
                       Gem(0xadff80, 0.12f, 0.24f, 1);
                   }
               });
    }

    private void Flower()
    {
        At(0, 0, 0);
        Turn(0x227959, 7, 0, new(1.22f, 0), new(0.49f, 0.64f), new(0.26f, 2.44f), new(0.69f, 2.99f));
        for (int j = 0; j < 8; j++)
        {
            float a = j * Mathf.PI / 4;
            Rod(0x509d62, 0.24f, 0.042f, new(0, 0.78f, 0), new(1.26f * Mathf.Cos(a), 0.36f, 1.26f * Mathf.Sin(a)),
                new(1.89f * Mathf.Cos(a), 0, 1.89f * Mathf.Sin(a)));
            Stud(0xcdff55, 1.26f * Mathf.Cos(a), 0.49f, 1.26f * Mathf.Sin(a), 0.13f, 0.23f, 1);
        }
        for (int i = 0; i < 7; i++)
        {
            At(0, 0.16f, 0, -42, i * 360f / 7);
            Turn(0x5ac54a, 5, 0, new(0.36f, 0), new(0.51f, 0.93f), new(0, 2.25f));
        }
        Moving("Spore blossom", new(0, 2.89f, 0),
               () =>
               {
                   for (int i = 0; i < 10; i++)
                   {
                       At(0, 0, 0, i % 2 == 0 ? -37 : -65, i * 36);
                       m.Lathe(5, RGB(0x61368c), RGB(i % 2 == 0 ? 0xfe81cd : 0xe85cc1), 0.31f, new(0.28f, 0), new(0.52f, 1.34f), new(0, 2.41f));
                   }
                   At(0, 1.71f, 0);
                   Gem(0xd6ff57, 0.59f, 0.81f, 0.85f);
                   for (int j = 0; j < 5; j++)
                   {
                       At(Mathf.Sin(j * 2.5f), 2.31f + j * 0.21f, Mathf.Cos(j * 2.5f));
                       Gem(0xbefc67, 0.093f, 0.12f, 1);
                   }
               });
    }
}
