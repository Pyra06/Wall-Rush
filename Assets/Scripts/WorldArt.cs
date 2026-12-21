using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static ThemeFx;

/// <summary>One active world's batched roadside scenes, path lights and animated landmark.</summary>
internal sealed partial class WorldArt
{
    private readonly ThemeFx fx;
    private PropMesh m;
    private Matrix4x4 anchor;
    private Mesh landmark, moving, gyroGimbalMesh, gyroCoreMesh, landmarkBeamMesh;
    private Material landmarkBeamMat;
    private Transform scene, detail, gyroGimbal, gyroCore, landmarkBeam;
    private Vector3 pivot;
    private float x = 6.8f;
    private const int Snow = 0xf5fcff, Gold = 0xffbd56, Wood = 0x874238, Ink = 0x1d1833;

    public WorldArt(ThemeFx fx) => this.fx = fx;

    // Themes (2)..(9): soft edges on organic/stylized models (crisp >84 deg masonry corners are preserved)
    private PropMesh NewMesh() => fx.world is World.Alpine or World.Cove or World.Orbit or World.Bloom or World.Reef or World.Fossil or World.Sugar or World.Hollow ? PropMesh.Smoothed() : new PropMesh();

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
    private readonly Mesh[] sections = new Mesh[4], shadows = new Mesh[4], glows = new Mesh[4], banners = new Mesh[4];
    private readonly MeshFilter[] verges = new MeshFilter[3], contacts = new MeshFilter[3], highlights = new MeshFilter[3], flagSlots = new MeshFilter[3];
    private Material halo, flagMat;
    private Texture2D smokeTex, flagTex;
    private Material smokeMat;
    private Transform chimneySmoke;
    private static readonly Vector3 ChimneyOffset = Quaternion.Euler(0f, -16f, 0f) * new Vector3(1.13f, 4.60f, 0.12f);
    private int sectionIndex = -1;

    public void CreateSections(Transform pass, Material stone, Material shadow, Texture dot)
    {
        halo = new Material(Resources.Load<Shader>("WallRushFx")) { mainTexture = dot };
        halo.SetFloat("_FadeNear", 18);
        halo.SetFloat("_FadeFar", 58);
        if (fx.world == World.Cove)
        {
            flagTex = PirateScenery.BuildJollyRogerTexture();
            flagMat = new Material(Resources.Load<Shader>("WallRushPirate")) { name = "Pirate Jolly Roger flags", mainTexture = flagTex };
            flagMat.SetFloat("_Mode", 4f);
            flagMat.SetColor("_MistColor", fx.mist.linear);
            flagMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            flagMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        }
        for (int i = 0; i < sections.Length; i++)
        {
            sections[i] = Build(i, out shadows[i], out glows[i], out banners[i]);
            sections[i].UploadMeshData(true);
            shadows[i].UploadMeshData(true);
            glows[i].UploadMeshData(true);
            if (banners[i] != null) banners[i].UploadMeshData(true);
        }
        for (int i = 0; i < verges.Length; i++)
        {
            verges[i] = GameJuice.NewMesh("Waypoints", pass, sections[i], stone, 0).GetComponent<MeshFilter>();
            contacts[i] = GameJuice.NewMesh("Contact shadows", pass, shadows[i], shadow, 2).GetComponent<MeshFilter>();
            highlights[i] = GameJuice.NewMesh("Local lights", pass, glows[i], halo, 3).GetComponent<MeshFilter>();
            Vector3 origin = Vector3.forward * (SectionLength * i);
            verges[i].transform.localPosition = contacts[i].transform.localPosition = highlights[i].transform.localPosition = origin;
            if (flagMat != null && banners[i] != null)
            {
                flagSlots[i] = GameJuice.NewMesh("Pirate flags", pass, banners[i], flagMat, 1).GetComponent<MeshFilter>();
                flagSlots[i].transform.localPosition = origin;
            }
        }
    }

    private Mesh Build(int section, out Mesh shade, out Mesh glow, out Mesh banner)
    {
        m = NewMesh();
        var contact = new MoonGrove.Shadows();
        var lights = new LocalLights();
        var flagBatch = fx.world == World.Cove ? new PirateScenery.FlagBatch() : null;
        void Group(float x, float z, float size, int kind, float yaw)
        {
            int first = m.VertexCount;
            Place(x, -0.07f, z, size, yaw);
            contact.Add(x, z, size * (kind == 0 ? 2.12f : 1.86f));
            LightScene(lights, kind);
            if (fx.world == World.Orbit)
            {
                new OrbitalScenery(m, anchor * Matrix4x4.Scale(Vector3.one * 1.12f)).Cluster(kind, z); // smooth high-detail planetary collapse models
                return;
            }
            if (fx.world == World.Bloom)
            {
                new AlienScenery(m, anchor * Matrix4x4.Scale(Vector3.one * 0.96f)).Cluster(kind, z); // clean uncluttered pure-emerald animated alien scenery
                return;
            }
            if (fx.world == World.Alpine)
            {
                new AlpineScenery(m, anchor * Matrix4x4.Scale(Vector3.one * 1.24f)).Cluster(kind, z); // smooth Alpine snow-pass models, all eight kinds
                return;
            }
            if (fx.world == World.Cove)
            {
                new PirateScenery(m, anchor, flagBatch).Cluster(kind, z); // clean collision-free Pirate Cove harbor props & curved palms
                return;
            }
            if (fx.world == World.Reef)
            {
                new ReefScenery(m, anchor * Matrix4x4.Scale(Vector3.one * 1.35f)).Cluster(kind, z); // organic reef models, all eight kinds
                return;
            }
            if (fx.world == World.Fossil)
            {
                new DesertScenery(m, anchor * Matrix4x4.Scale(Vector3.one * 1.32f)).Cluster(kind, z); // sun-carved desert ruins, all eight kinds
                return;
            }
            if (fx.world == World.Sugar)
            {
                new CandyScenery(m, anchor).Cluster(kind, z); // smooth collision-free Sugarheart Grove fairytale props, all eight kinds
                return;
            }
            if (fx.world == World.Hollow)
            {
                new NoirScenery(m, anchor).Cluster(kind, z); // strict pure B&W Film Noir Victorian Gothic Horror props, all eight kinds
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
            // Track Cove, Sugar & Hollow footprints on this verge side so zero Fringe or Bank props ever intersect a Group, Landmark, or seam!
            bool strictClear = fx.world is World.Cove or World.Sugar or World.Hollow;
            List<(float x, float z, float r)> placed = strictClear ? new List<(float, float, float)>() : null;
            if (placed != null && bay > 0)
                placed.Add((side * 8.58f, bay, 3.7f));
            bool FootprintClear(float cx, float cz, float cr, float pad)
            {
                if (placed == null) return true;
                for (int k = 0; k < placed.Count; k++)
                {
                    var p = placed[k];
                    float dz = Mathf.Abs(cz - p.z);
                    dz = Mathf.Min(dz, SectionLength - dz);
                    float dx = cx - p.x;
                    if (dx * dx + dz * dz < (cr + p.r + pad) * (cr + p.r + pad))
                        return false;
                }
                return true;
            }
            for (int i = 0; i < order.Length; i++)
            {
                float z = 4.5f + 9 * i + 1.83f * Mathf.Sin(shift * 1.13f + i * 2.34f);
                int kind = order[i] - '0';
                float lateral = 7.45f + 0.54f * Mathf.Sin(shift + i * 2.65f);
                float scale = 0.96f + 0.13f * Mathf.Cos(i * 3.84f + shift);
                if (fx.world == World.Orbit)
                {
                    lateral = (kind is 0 or 3 or 4 or 7 ? 7.95f : 7.45f) + 0.31f * Mathf.Sin(shift + i);
                    scale = Mathf.Min(scale, 1.04f);
                    z += 0.68f * Mathf.Sin(shift * 0.7f + i);
                }
                else if (fx.world == World.Bloom)
                {
                    // Spacious open canyon framing so every hero prop breathes cleanly and background huts stay crystal clear!
                    lateral = (kind is 0 or 3 or 4 or 7 ? 8.35f : 7.85f) + 0.28f * Mathf.Sin(shift + i);
                    scale = Mathf.Min(scale, 0.98f);
                    z += 0.65f * Mathf.Sin(shift * 0.7f + i);
                }
                else if (fx.world == World.Cove)
                {
                    // Strict collision-free coastal wharf rhythm (>= 7.3m longitudinal spacing, clean lateral band 7.6..8.25)!
                    z = 4.5f + 9f * i + 0.85f * Mathf.Sin(shift * 1.13f + i * 2.34f);
                    lateral = (kind is 0 or 4 or 6 ? 8.05f : 7.65f) + 0.22f * Mathf.Sin(shift + i);
                    scale = Mathf.Min(0.94f + 0.08f * Mathf.Cos(i * 3.84f + shift), 0.98f);
                }
                else if (fx.world == World.Sugar)
                {
                    // Strict collision-free fairytale patisserie lane rhythm (>= 7.3m longitudinal spacing, clean lateral band 7.75..8.35)!
                    z = 4.5f + 9f * i + 0.85f * Mathf.Sin(shift * 1.13f + i * 2.34f);
                    lateral = (kind is 0 or 4 or 6 or 7 ? 8.15f : 7.75f) + 0.22f * Mathf.Sin(shift + i);
                    scale = Mathf.Min(0.95f + 0.07f * Mathf.Cos(i * 3.84f + shift), 0.99f);
                }
                else if (fx.world == World.Hollow)
                {
                    // Strict collision-free Film Noir Gothic cemetery lane framing (>= 7.3m longitudinal spacing, clean lateral band 7.75..8.25)!
                    z = 4.5f + 9f * i + 0.85f * Mathf.Sin(shift * 1.13f + i * 2.34f);
                    lateral = (kind is 0 or 2 or 4 or 7 ? 8.15f : 7.75f) + 0.22f * Mathf.Sin(shift + i);
                    scale = Mathf.Min(0.95f + 0.07f * Mathf.Cos(i * 3.84f + shift), 0.99f);
                }
                if (Mathf.Abs(z - bay) < (strictClear ? 10.2f : fx.world is World.Orbit or World.Bloom ? 9.6f : 7.1f))
                    continue;
                if (placed != null)
                {
                    float gr = (kind is 1 or 4 or 6 or 7 ? 2.15f : kind == 5 ? 2.00f : 1.82f) * scale;
                    placed.Add((side * lateral, z, gr));
                }
                Group(side * lateral, z, scale, kind, side * 21 + Mathf.Sin(i * 1.78f + shift) * 12);
            }
            // Low ground cover is offset from the larger groups so the near shoulder
            // reads in portrait even when the tall silhouette is outside the camera.
            for (int i = 0; i < 9; i++)
            {
                if (fx.world == World.Bloom && i % 2 == 1)
                    continue; // Half-density fringe for Theme (5): sleek uncluttered roadside shoulder!
                float z = strictClear
                    ? 3.43f + i * 8f + 1.50f * Mathf.Cos(i * 3.04f + shift)
                    : 3.43f + i * 8 + 1.97f * Mathf.Cos(i * 3.04f + shift);
                if (Mathf.Abs(z - bay) < (strictClear ? 6.4f : fx.world is World.Orbit or World.Bloom ? 5.2f : 3.7f))
                    continue;
                float x = strictClear
                    ? side * (5.08f + 0.16f * Mathf.Sin(i * 2.81f + shift))
                    : side * (5.28f + 0.23f * Mathf.Sin(i * 2.81f + shift));
                float fScale = strictClear
                    ? 0.74f + 0.12f * Mathf.Sin(shift + i * 4.1f)
                    : 0.72f + 0.18f * Mathf.Sin(shift + i * 4.1f);
                if (placed != null && !FootprintClear(x, z, 0.68f * fScale, 0.45f))
                    continue;
                placed?.Add((x, z, 0.68f * fScale));
                Place(x, -0.071f, z, fScale, 12 * side);
                contact.Add(x, z, fx.world is World.Fossil or World.Alpine or World.Orbit or World.Bloom or World.Cove or World.Sugar or World.Hollow ? 0.44f : 0.94f);
                Fringe(fx.world is World.Sugar or World.Hollow ? (i + section * 2 + (side > 0 ? 3 : 0)) % 5 : (shift + i * 3) % 5);
            }
            for (int i = 0; i < 6; i++)
            {
                if (fx.world == World.Bloom && i % 2 == 1)
                    continue; // Half-density outer bank for Theme (5): keeps vista spacious & background huts unobstructed!
                float z = strictClear
                    ? 5.71f + i * 12f + 2.20f * Mathf.Cos(i * 2.31f + shift)
                    : 5.71f + i * 12 + 2.71f * Mathf.Cos(i * 2.31f + shift);
                if (Mathf.Abs(z - bay) < (fx.world == World.Bloom ? 10.8f : strictClear ? 10.5f : fx.world == World.Orbit ? 9.5f : 4.4f))
                    continue;
                float bx = strictClear ? side * (12.20f + 0.25f * Mathf.Sin(i * 1.9f + shift)) : side * 10.18f;
                float bScale = strictClear
                    ? 0.82f + 0.08f * Mathf.Sin(i * 1.38f + shift)
                    : 0.83f + 0.15f * Mathf.Sin(i * 1.38f + shift);
                if (placed != null && !FootprintClear(bx, z, 1.78f * bScale, 0.55f))
                    continue;
                placed?.Add((bx, z, 1.78f * bScale));
                Place(bx, -0.09f, z, bScale);
                Bank(i + shift);
            }
        }
        shade = contact.Build();
        glow = lights.Build();
        banner = flagBatch != null ? flagBatch.Build(fx.world + " flags " + section) : null;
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
                if (fx.world == World.Cove)
                {
                    // Hand-crafted Caribbean Pirate Timber Pier Boardwalk (ZERO generic yellow curb!):
                    // Weathered dark-oak inner & outer pier bumper beams + 6 varied cedar/mahogany timber planks with
                    // crisp dark recessed plank gaps + forged wrought-iron tie-brackets & antique-brass deck bolts!
                    Color timberDark = RGB(0x2e1518), railLo = RGB(0x522822), railHi = RGB(0x7c412c);
                    Color ironBolt = RGB(0x1b1a26), brassStud = RGB(0xc88d3a);
                    Band(3.12f, -0.18f, 3.12f, 0.17f, timberDark);
                    Band(3.12f,  0.17f, 3.15f, 0.245f, railLo);   // raised dark weathered-oak inner pier curb beam
                    Band(3.15f,  0.245f, 3.24f, 0.245f, railHi);
                    Band(3.24f,  0.245f, 3.25f, 0.185f, timberDark);
                    Band(3.25f,  0.185f, 3.95f, 0.185f, timberDark); // dark shadowy pier stringers visible through plank gaps
                    Band(3.95f,  0.185f, 3.96f, 0.245f, railLo);   // raised outer timber pier edge beam
                    Band(3.96f,  0.245f, 4.04f, 0.245f, railHi);
                    Band(4.04f,  0.245f, 4.06f, 0.12f, railLo);
                    Band(4.06f,  0.12f, 4.06f, -0.22f, timberDark);

                    int[] plankPalette = { 0x86472f, 0x9c5737, 0x733a28, 0xa8613d, 0x7d412b, 0x924f34 };
                    const int planks = 6;
                    for (int j = 0; j < planks; j++)
                    {
                        float p0 = 3f * j / planks;
                        float p1 = p0 + (3f / planks) - 0.062f;
                        int hash = (z * 7 + j * 13 + (side > 0 ? 5 : 0)) % plankPalette.Length;
                        Color plankTop = RGB(plankPalette[hash]);
                        // Individual aged wooden pier deck plank resting on the dark stringer base
                        Band(3.25f, 0.215f, 3.95f, 0.215f, plankTop, p0, p1);
                        // Forged dark-iron nail heads & antique-brass deck bolts driven near both plank ends!
                        if ((j + z) % 2 == 0)
                        {
                            float pm = 0.5f * (p0 + p1);
                            Band(3.31f, 0.222f, 3.36f, 0.222f, ironBolt, pm - 0.030f, pm + 0.030f);
                            Band(3.84f, 0.222f, 3.89f, 0.222f, ironBolt, pm - 0.030f, pm + 0.030f);
                        }
                    }
                    // Heavy forged wrought-iron tie-brackets with burnished brass rivets clamping both pier rails every 1.5 units!
                    for (int b = 0; b < 2; b++)
                    {
                        float bz = 0.75f + b * 1.5f;
                        Band(3.13f, 0.250f, 3.25f, 0.250f, ironBolt, bz - 0.068f, bz + 0.068f);
                        Band(3.165f, 0.255f, 3.215f, 0.255f, brassStud, bz - 0.025f, bz + 0.025f);
                        Band(3.95f, 0.250f, 4.05f, 0.250f, ironBolt, bz - 0.068f, bz + 0.068f);
                        Band(3.98f, 0.255f, 4.02f, 0.255f, brassStud, bz - 0.025f, bz + 0.025f);
                    }
                    continue;
                }
                if (fx.world == World.Sugar)
                {
                    // Hand-crafted Sugarheart Patisserie Wafer-Biscuit Boardwalk (ZERO flat generic strip!):
                    // Soft rose-plum drop lip -> pillowy segmented cream marshmallow inner curb blocks ->
                    // golden honey-wafer biscuit deck (paired with diagonal waffle grid in WallRushCauseway.shader!) ->
                    // raised scalloped vanilla-buttercream outer piping studded with glossy ruby-berry & cream pearls!
                    Color berryShadow = RGB(0xa83668), roseSeam = RGB(0xd86694);
                    Color creamLo = RGB(0xf0d6c2), creamHi = RGB(0xfffaf2);
                    Color waferDeck = RGB(0xebb880), waferEdge = RGB(0xd0925c);

                    Band(3.12f, -0.18f, 3.12f, 0.15f, berryShadow);
                    Band(3.12f,  0.15f, 3.31f, 0.19f, roseSeam); // recessed rosy glaze beneath pillowy marshmallow bricks
                    // Flat golden honey-wafer biscuit walkway (3.31..3.91) with crisp caramelized edge bevels
                    Band(3.31f,  0.212f, 3.34f, 0.212f, waferEdge);
                    Band(3.34f,  0.212f, 3.87f, 0.212f, waferDeck);
                    Band(3.87f,  0.212f, 3.90f, 0.212f, waferEdge);
                    // Raised scalloped vanilla-buttercream outer frosting border
                    Band(3.90f,  0.212f, 3.93f, 0.252f, creamLo);
                    Band(3.93f,  0.252f, 4.03f, 0.252f, creamHi);
                    Band(4.03f,  0.252f, 4.06f, 0.13f, creamLo);
                    Band(4.06f,  0.13f, 4.06f, -0.22f, berryShadow);

                    // 6 pillowy cream-marshmallow curb blocks per 3m section with alternating pastel-rose glaze seams!
                    for (int j = 0; j < 6; j++)
                    {
                        float p0 = j * 0.50f + 0.025f;
                        float p1 = (j + 1) * 0.50f - 0.025f;
                        Color mallow = (j + z) % 2 == 0 ? creamHi : RGB(0xffebf3);
                        Band(3.13f, 0.242f, 3.29f, 0.242f, mallow, p0, p1);
                        Band(3.12f, 0.165f, 3.13f, 0.242f, creamLo, p0, p1);
                        Band(3.29f, 0.242f, 3.31f, 0.212f, creamLo, p0, p1);
                    }
                    // Glossy piped ruby-berry & pastel-mint sugar pearls running neatly along the outer buttercream border!
                    for (int b = 0; b < 4; b++)
                    {
                        float bz = 0.375f + b * 0.75f;
                        Color pearl = b % 2 == 0 ? RGB(0xd8286e) : RGB(0x88dfc8);
                        Band(3.95f, 0.262f, 4.01f, 0.262f, pearl, bz - 0.048f, bz + 0.048f);
                    }
                    continue;
                }
                if (fx.world == World.Hollow)
                {
                    // Sleek Weathered Film-Noir Carved Flagstone Promenade (ZERO black split trench, ZERO stark white checkerboard!):
                    // Clean beveled dark-slate inner curb + continuous subtle dark-charcoal granite flagstones with fine mortar seams
                    // + subtle forged iron outer railing edge!
                    Color gutter = RGB(0x0b0b0c), curbDark = RGB(0x28282b), curbSilver = RGB(0x6e6e74), mortar = RGB(0x161618);
                    Band(3.12f, -0.18f, 3.12f, 0.16f, gutter);
                    Band(3.12f,  0.16f, 3.16f, 0.232f, curbDark);   // smooth beveled inner curb face
                    Band(3.16f,  0.232f, 3.24f, 0.232f, curbSilver); // clean continuous moonlight-kissed stone curb lip
                    Band(3.24f,  0.232f, 3.26f, 0.214f, curbDark);
                    Band(3.26f,  0.214f, 3.96f, 0.214f, mortar);     // tight subtle stone mortar bed flush underneath flagstones
                    Band(3.96f,  0.214f, 3.98f, 0.236f, curbDark);
                    Band(3.98f,  0.236f, 4.04f, 0.236f, RGB(0x525258)); // outer carved granite rim
                    Band(4.04f,  0.236f, 4.06f, 0.11f, curbDark);
                    Band(4.06f,  0.11f, 4.06f, -0.22f, gutter);

                    // 4 wide weathered dark-granite flagstone slabs per 3m section (clean cohesive Gothic promenade!)
                    int[] stone = { 0x2a2a2e, 0x333338, 0x26262a, 0x38383e };
                    for (int j = 0; j < 4; j++)
                    {
                        float p0 = j * 0.75f + 0.018f, p1 = (j + 1) * 0.75f - 0.018f;
                        Color sCol = RGB(stone[(z * 3 + j) % stone.Length]);
                        Band(3.27f, 0.220f, 3.95f, 0.220f, sCol, p0, p1);
                    }
                    // Subtle recessed iron drain/stud accent along the inner curb every 1.5m
                    for (int b = 0; b < 2; b++)
                    {
                        float bz = 0.75f + b * 1.5f;
                        Band(3.17f, 0.236f, 3.23f, 0.236f, RGB(0x9a9aa2), bz - 0.035f, bz + 0.035f);
                    }
                    continue;
                }
                Band(3.12f, -0.15f, 3.12f, 0.14f, joint);
                Band(3.12f, 0.14f, 3.19f, 0.2f, fx.trim);
                Band(3.19f, 0.2f, 4, 0.2f, joint);
                Band(4, 0.2f, 4.05f, 0.1f, fx.trim);
                Band(4.05f, 0.1f, 4.05f, -0.2f, joint);
                int tiles = fx.world switch { World.Hollow or World.Fossil or World.Orbit or World.Bloom => 2,
                                              _ => 1 };
                for (int j = 0; j < tiles; j++)
                {
                    float start = 3f * j / tiles;
                    Color stone = fx.paving * (1f - (z + j) % 4 * 0.052f);
                    Band(3.22f, 0.21f, 3.97f, 0.21f, stone, start, start + 3f / tiles - 0.036f);
                }
                if (fx.world == World.Alpine || fx.world == World.Reef || fx.world == World.Fossil || fx.world == World.Bloom)
                    Band(3.85f, 0.22f, 3.9f, 0.22f, fx.trim, 0.1f, 2.89f);
            }
            for (float z = side < 0 ? 1.5f : 4.5f; z < 72; z += 12)
            {
                if (fx.world == World.Sugar)
                {
                    // Sculpted glazed strawberry-rose sugar-heart inlay centred cleanly on the waffle-wafer boardwalk between lamps!
                    Place(side * MoonlitCauseway.LampX, 0.218f, z + 6);
                    for (int j = -1; j <= 1; j += 2)
                    {
                        At(0.068f * j, 0f, 0.042f, 0f, j * 29f);
                        m.at *= Matrix4x4.Scale(new(1f, 1f, 1.82f));
                        m.Lathe(8, RGB(0xd6266c), RGB(0xff84b8), 0.26f, new(0.110f, 0f), new(0.088f, 0.028f), new(0f, 0.042f));
                    }
                }
                float lampX = fx.world is World.Fossil or World.Alpine or World.Cove or World.Orbit or World.Bloom or World.Hollow ? MoonlitCauseway.FossilLampX
                            : fx.world is World.Reef or World.Sugar ? MoonlitCauseway.LampX : 3.72f;
                Place(side * lampX, 0.21f, z);
                int first = m.VertexCount;
                Beacon();
                if (fx.world == World.Cove)
                    m.AnimateFrom(first, 0.76f, 0.24f, z * 2.13f, 0f, 0f, 0.52f); // warm glowing coal shimmer inside the wrought-iron fire torch basket!
                if (fx.world is World.Fossil or World.Alpine)
                    m.AnimateFrom(first, 0.50f, 0.50f, z * 1.91f, 0f, 0f, 0.45f);
                if (fx.world == World.Orbit)
                    m.AnimateFrom(first, 0.96f, 0.46f, z * 1.91f, 0f, 0f, 0.30f); // subtle filament shimmer on the lamppost lantern only
                if (fx.world == World.Bloom)
                    m.AnimateFrom(first, 1.00f, 0.36f, z * 1.91f, 0f, 0f, 0.32f); // subtle plasma shimmer on the arched teardrop crystal lantern only
                if (fx.world == World.Sugar)
                    m.AnimateFrom(first, 0.98f, 0.42f, z * 1.91f, 0f, 0f, 0.28f); // gentle fairytale pearl shimmer on the Sugarheart crystal lantern!
                if (fx.world == World.Hollow)
                    m.AnimateFrom(first, 1.08f, 0.42f, z * 1.73f, 0f, 0f, 0.36f); // eerie subtle flickering gas-lamp white glow!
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
        {
            // Centred 4-sided Frost-Stone & Dark-Iron Alpine Trail Lantern (x = 3.52):
            // Carved slate-blue stone plinth -> cool icy frost-blue glowing glass chamber framed by 4 wrought-iron bars
            // -> dark-iron roof topped with a plump pillow of fresh snow & 4 tiny hanging frost-blue icicles.
            Color stoneLow = RGB(0x3a4c5e), stoneHigh = RGB(0x829bb3);
            Color ironDark = RGB(0x1f2b38), ironMid = RGB(0x41566b);
            Color snowShade = RGB(0xc8dcf0), snowPure = RGB(0xf7fbff);
            Color frostLow = RGB(0x28b8f2), frostHigh = RGB(0xdcffff);

            Matrix4x4 frame = m.at;
            Matrix4x4 sq = frame * Matrix4x4.Rotate(Quaternion.Euler(0f, 45f, 0f));

            // 1) Carved frost-stone pedestal with snow ledge collar (radius 0.22 -> centred cleanly inside 3.22..3.85)
            m.at = sq;
            m.Lathe(4, stoneLow, stoneHigh, 0f,
                    new(0.220f, 0f), new(0.210f, 0.09f), new(0.140f, 0.16f),
                    new(0.130f, 0.35f), new(0.210f, 0.44f), new(0.220f, 0.49f));
            m.Lathe(4, snowShade, snowPure, 0.16f, new(0.226f, 0.46f), new(0.232f, 0.50f));

            // 2) Enclosed cool icy frost-blue glowing glass core (y = 0.49 .. 0.89)
            m.Lathe(4, frostLow, frostHigh, 1f, new(0.148f, 0.49f), new(0.172f, 0.69f), new(0.154f, 0.89f));

            // 3) Dark-iron overhang roof + plump fresh snow cap & icy crystal finial
            m.Lathe(4, ironDark, ironMid, 0f, new(0.268f, 0.88f), new(0.274f, 0.93f), new(0.205f, 1.00f));
            m.Lathe(4, snowShade, snowPure, 0.24f, new(0.264f, 0.93f), new(0.212f, 1.04f), new(0.120f, 1.14f), new(0f, 1.21f));
            m.Lathe(4, frostLow, frostHigh, 0.80f, new(0.036f, 1.19f), new(0.068f, 1.25f), new(0f, 1.33f));

            // 4) Four slender wrought-iron corner bars & four tiny hanging translucent icicles
            for (int i = 0; i < 4; i++)
            {
                m.at = frame * Matrix4x4.Rotate(Quaternion.Euler(0f, 45f + 90f * i, 0f));
                m.Tube(4, 0.021f, 0.019f, ironDark, ironDark, 0f,
                       new(0.156f, 0.48f, 0f), new(0.178f, 0.69f, 0f), new(0.162f, 0.90f, 0f));
                m.at = frame * Matrix4x4.Rotate(Quaternion.Euler(0f, 45f + 90f * i, 0f)) * Matrix4x4.Translate(new Vector3(0.245f, 0.88f, 0f));
                m.Lathe(4, frostLow, frostHigh, 0.65f, new(0f, -0.14f), new(0.028f, 0f));
            }
            m.at = frame;
            break;
        }
        case World.Cove:
        {
            // Pirate Harbor Wrought-Iron Fire Torch Bollard (centred cleanly at x = 3.52 on the wooden boardwalk):
            // Weathered timber dock post + coiled golden-hemp mooring rope wrap + forged wrought-iron & burnished-brass
            // pirate fire-brazier basket cradling glowing incandescent coals (topped by live shader fire flames!).
            Color oakLo = RGB(0x462022), oakHi = RGB(0x9a5430);
            Color ropeLo = RGB(0x9a653c), ropeHi = RGB(0xe6b576);
            Color ironDark = RGB(0x181722), ironMid = RGB(0x424256);
            Color brassLo = RGB(0x88521a), brassHi = RGB(0xf5bc48);
            Color coalLo = RGB(0xb82406), coalHi = RGB(0xffaa28);

            Matrix4x4 frame = m.at;

            // 1) Heavy forged-iron base collar + weathered cylindrical timber torch post (y = 0 .. 0.64)
            m.Lathe(10, ironDark, ironMid, 0f, new(0.228f, 0f), new(0.224f, 0.06f), new(0.208f, 0.08f));
            m.Lathe(10, oakLo, oakHi, 0f, new(0.198f, 0.06f), new(0.184f, 0.34f), new(0.162f, 0.62f), new(0.140f, 0.65f));

            // 2) 3-turn coiled golden-hemp mooring rope collar wrapped snugly around the post waist (y = 0.19 .. 0.41)
            for (int r = 0; r < 3; r++)
            {
                float ry = 0.20f + r * 0.084f;
                float rr = 0.204f - r * 0.005f;
                m.Lathe(12, ropeLo, ropeHi, 0f,
                    new(rr - 0.018f, ry - 0.035f), new(rr + 0.022f, ry), new(rr - 0.018f, ry + 0.035f));
            }

            // 3) Sculpted flared dark wrought-iron pirate fire-brazier bowl + antique brass trim collar (y = 0.60 .. 0.88)
            m.Lathe(12, ironDark, ironMid, 0f,
                new(0.125f, 0.60f), new(0.165f, 0.66f), new(0.238f, 0.80f), new(0.228f, 0.87f), new(0.195f, 0.87f), new(0.168f, 0.78f));
            m.Lathe(12, brassLo, brassHi, 0.20f,
                new(0.234f, 0.78f), new(0.244f, 0.81f), new(0.236f, 0.84f));

            // 4) Glowing incandescent red-orange ember coal mound & charred fire-logs seated deep inside the basket!
            m.Lathe(10, coalLo, coalHi, 0.94f,
                new(0.178f, 0.78f), new(0.165f, 0.86f), new(0.112f, 0.92f), new(0.001f, 0.95f));
            for (int l = 0; l < 3; l++)
            {
                m.at = frame * Matrix4x4.TRS(new Vector3(0f, 0.84f, 0f), Quaternion.Euler(26f, l * 120f + 18f, 18f), Vector3.one);
                m.Box(new Vector3(0.055f, 0.16f, 0.055f), ironDark, coalLo, 0.42f);
            }

            // 5) Six curved wrought-iron fire-basket cage prongs cradling the burning embers & shader flame!
            for (int i = 0; i < 6; i++)
            {
                m.at = frame * Matrix4x4.Rotate(Quaternion.Euler(0f, 30f + 60f * i, 0f));
                m.Tube(4, 0.020f, 0.013f, ironDark, ironMid, 0f,
                    new(0.168f, 0.68f, 0f), new(0.248f, 0.84f, 0f), new(0.268f, 0.98f, 0f), new(0.235f, 1.06f, 0f));
            }
            // Forged iron upper basket ring binding the 6 prongs cleanly around the coals
            m.at = frame * Matrix4x4.Translate(new Vector3(0f, 0.95f, 0f)) * Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f));
            Loop(0x242334, 0.258f, 0.016f, 0f, 14);
            m.at = frame;
            break;
        }
        case World.Orbit:
        {
            // Tall sculpted dark-iron & weathered-bronze planetary mountain-road observatory lamppost (x = 3.52, leaning subtly +4.5 deg toward Black Hole):
            // Stepped octagonal dark-basalt plinth -> slender tapered wrought-iron shaft with aged bronze collars
            // -> domed vintage lantern cage enclosing a refined pale silver-cyan filament orb.
            Color baseLo = RGB(0x1b1924), baseHi = RGB(0x3a3240);
            Color ironDark = RGB(0x161822), ironMid = RGB(0x363d4d);
            Color bronzeDark = RGB(0x5c402c), bronzeWarm = RGB(0xb28458);
            Color glassLo = RGB(0x3cb4d4), glassHi = RGB(0xe8fcff);

            Matrix4x4 frame = m.at;
            // Subtle +4.5 deg forward lean (+Z) as if straining gently toward the Black Hole
            Matrix4x4 lean = frame * Matrix4x4.Rotate(Quaternion.Euler(4.5f, 0f, 0f));

            // 1) Stepped octagonal carved basalt & iron base (y = 0 .. 0.34, cleanly centred on the stone flagstone curb)
            m.at = frame;
            m.Lathe(8, baseLo, baseHi, 0f,
                    new(0.210f, 0f), new(0.200f, 0.08f), new(0.155f, 0.13f),
                    new(0.145f, 0.24f), new(0.105f, 0.32f), new(0.092f, 0.35f));

            // 2) Slender tapered dark-iron column shaft + antique bronze neck collars & scalloped lantern gallery bowl (y = 0.32 .. 0.98)
            m.at = lean;
            m.Lathe(10, ironDark, ironMid, 0f,
                    new(0.092f, 0.32f), new(0.076f, 0.62f), new(0.066f, 0.86f),
                    new(0.115f, 0.92f), new(0.172f, 0.97f), new(0.162f, 0.99f));
            m.Lathe(10, bronzeDark, bronzeWarm, 0.14f, new(0.100f, 0.34f), new(0.108f, 0.37f), new(0.096f, 0.40f));
            m.Lathe(10, bronzeDark, bronzeWarm, 0.16f, new(0.168f, 0.96f), new(0.178f, 0.98f), new(0.166f, 1.00f));

            // 3) Refined pale silver-cyan curved glass filament lantern orb (y = 0.99 .. 1.26)
            m.Lathe(12, glassLo, glassHi, 0.96f,
                    new(0.092f, 0.99f), new(0.122f, 1.08f), new(0.124f, 1.17f), new(0.094f, 1.26f));
            // Delicate antique bronze equatorial belt around the lantern glass
            m.Lathe(12, bronzeDark, bronzeWarm, 0.14f, new(0.129f, 1.115f), new(0.134f, 1.13f), new(0.129f, 1.145f));

            // 4) Domed dark-iron observatory lantern hood + antique bronze finial spire (y = 1.25 .. 1.48)
            m.Lathe(12, ironDark, ironMid, 0f,
                    new(0.195f, 1.24f), new(0.188f, 1.28f), new(0.142f, 1.35f),
                    new(0.072f, 1.40f), new(0.032f, 1.42f));
            m.Lathe(10, bronzeDark, bronzeWarm, 0.22f,
                    new(0.194f, 1.24f), new(0.200f, 1.26f), new(0.190f, 1.275f));
            m.Lathe(8, bronzeDark, bronzeWarm, 0.28f,
                    new(0.034f, 1.41f), new(0.048f, 1.44f), new(0f, 1.50f));

            // 5) Four curved slender dark-iron meridian ribs enclosing the glass lantern
            for (int i = 0; i < 4; i++)
            {
                m.at = lean * Matrix4x4.Rotate(Quaternion.Euler(0f, 45f + 90f * i, 0f));
                m.Tube(4, 0.015f, 0.014f, ironDark, ironMid, 0f,
                       new(0.142f, 0.97f, 0f), new(0.144f, 1.125f, 0f), new(0.140f, 1.26f, 0f));
            }
            m.at = frame;
            break;
        }
        case World.Bloom:
        {
            // Extraterrestrial Anti-Gravity Lamp Pylon (`t5_v7_xeno_monuments_lamp` Asset A):
            // Grounded armored octagonal obsidian-titanium emitter pad -> blazing pinched-waist emerald anti-gravity
            // plasma column -> disconnected floating beveled stealth-saucer beacon head with glowing emerald equator slit!
            // ZERO thin sticks, ZERO fantasy claws, 100% unmistakable UFO-era extraterrestrial tech!
            Color obsidian = RGB(0x0a1014), slate = RGB(0x1f3238), gunmetal = RGB(0x4c6b6e), hiAlloy = RGB(0x88b0aa);
            Color emerald  = RGB(0x28f07c), lime  = RGB(0x64ffa2), hot      = RGB(0xe8fff4);

            Matrix4x4 frame = m.at;

            // 1) Grounded heavy armored octagonal emitter base pad bolted cleanly onto the footpath
            m.Lathe(8, obsidian, gunmetal, 0.04f,
                new(0.255f, 0.00f), new(0.248f, 0.09f), new(0.222f, 0.18f), new(0.188f, 0.25f), new(0.145f, 0.25f), new(0.135f, 0.19f), new(0.01f, 0.19f));
            // 4 chunky angled radial obsidian-titanium buttress ribs locking the octagonal base pad
            for (int k = 0; k < 4; k++)
            {
                float a = (k * 90f + 45f) * Mathf.Deg2Rad;
                m.at = frame * Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * 0.215f, 0.09f, Mathf.Sin(a) * 0.215f),
                    Quaternion.Euler(0f, -(k * 90f + 45f), 20f), Vector3.one);
                m.Box(new Vector3(0.085f, 0.18f, 0.072f), obsidian, hiAlloy, 0.06f);
            }
            m.at = frame;
            // Blazing recessed emerald plasma emitter dish inside the base pad
            m.Lathe(12, emerald, hot, 1.0f, new(0.001f, 0.20f), new(0.110f, 0.21f), new(0.148f, 0.25f));

            // 2) Pinched-waist glowing alien emerald-white anti-gravity plasma energy column (ZERO metal sticks!)
            m.Lathe(10, lime, hot, 1.0f,
                new(0.074f, 0.22f), new(0.036f, 0.46f), new(0.032f, 0.62f), new(0.068f, 0.90f));
            m.Lathe(10, emerald, lime, 0.88f,
                new(0.118f, 0.22f), new(0.058f, 0.48f), new(0.054f, 0.64f), new(0.104f, 0.90f));

            // 3) Disconnected Hovering Sharp-Beveled Stealth-Saucer Beacon Head floating cleanly at y = 0.86..1.31!
            //    Wide flat-topped armored octagonal stealth silhouette (matches UFO concept — NOT a round dome!)
            m.Lathe(8, obsidian, slate, 0.04f,
                new(0.01f, 0.85f), new(0.110f, 0.87f), new(0.185f, 0.96f), new(0.278f, 1.08f), new(0.258f, 1.10f));
            // Glowing emerald underside energy receiver dish
            m.Lathe(8, emerald, hot, 0.96f, new(0.01f, 0.84f), new(0.105f, 0.86f));
            // Wide blazing wrap-around recessed emerald plasma slit circling the hovering beacon equator!
            m.Lathe(8, emerald, hot, 1.0f, new(0.252f, 1.095f), new(0.286f, 1.135f), new(0.252f, 1.175f));
            // Crisp sharp-beveled FLAT-TOPPED gunmetal-obsidian stealth octagonal cap!
            m.Lathe(8, slate, gunmetal, 0.08f,
                new(0.282f, 1.175f), new(0.276f, 1.210f), new(0.172f, 1.295f), new(0.155f, 1.305f), new(0.001f, 1.308f));

            m.at = frame;
            break;
        }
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
        {
            // Chiseled 4-sided Ancient Sandstone Sun-Temple Lantern centred on the brick path (x = 3.52):
            // Square stepped sandstone plinth & waist aligned with the brick tiles -> warm glowing enclosed amber chamber
            // framed by 4 slender bronze corner bars -> stepped sandstone pyramidion cap & golden sun-finial.
            Color stoneLow = RGB(0x783c16), stoneHigh = RGB(0xd6853c), capHigh = RGB(0xe0954b);
            Color bronzeDark = RGB(0x4a2910), gold = RGB(0xeba32e);
            Color glassLow = RGB(0xe66d14), glassHigh = RGB(0xffd966);

            Matrix4x4 frame = m.at;
            Matrix4x4 sq = frame * Matrix4x4.Rotate(Quaternion.Euler(0f, 45f, 0f));

            // 1) Square stepped sandstone pedestal with burnished gold collar (radius 0.22 -> spans 3.30..3.74 inside 3.22..3.85)
            m.at = sq;
            m.Lathe(4, stoneLow, stoneHigh, 0f,
                    new(0.225f, 0f), new(0.215f, 0.09f), new(0.145f, 0.16f),
                    new(0.135f, 0.35f), new(0.215f, 0.44f), new(0.225f, 0.49f));
            m.Lathe(4, bronzeDark, gold, 0.28f, new(0.146f, 0.24f), new(0.154f, 0.27f), new(0.146f, 0.30f));
            m.Lathe(4, bronzeDark, gold, 0.20f, new(0.228f, 0.46f), new(0.236f, 0.50f));

            // 2) Enclosed warm glowing sun-amber chamber seated inside the sandstone tray (y = 0.49 .. 0.89)
            m.Lathe(4, glassLow, glassHigh, 1f, new(0.150f, 0.49f), new(0.172f, 0.69f), new(0.156f, 0.89f));

            // 3) Stepped 4-sided sandstone pyramidion cap & golden sun-finial (matches the carved sandstone obelisks)
            m.Lathe(4, stoneLow, capHigh, 0f,
                    new(0.265f, 0.88f), new(0.272f, 0.94f), new(0.195f, 1.03f),
                    new(0.185f, 1.07f), new(0.055f, 1.20f));
            m.Lathe(4, bronzeDark, gold, 0.26f, new(0.274f, 0.89f), new(0.278f, 0.93f));
            m.Lathe(4, gold, RGB(0xffe482), 0.72f, new(0.038f, 1.19f), new(0.075f, 1.25f), new(0f, 1.33f));

            // 4) Four slender dark-bronze corner mullions framing the enclosed amber glass
            for (int i = 0; i < 4; i++)
            {
                m.at = frame * Matrix4x4.Rotate(Quaternion.Euler(0f, 45f + 90f * i, 0f));
                m.Tube(4, 0.022f, 0.020f, bronzeDark, bronzeDark, 0f,
                       new(0.158f, 0.48f, 0f), new(0.180f, 0.69f, 0f), new(0.165f, 0.90f, 0f));
            }
            m.at = frame;
            break;
        }
        case World.Sugar:
        {
            // Ornate Fairytale Sugarheart Street Lamp (Concept Sheet #6, centred cleanly at x = 3.60 on the Waffle Boardwalk!):
            // Fluted burnished rose-gold pedestal -> striped strawberry-and-cream candy-cane post -> scalloped rose-gold
            // lantern gallery -> glowing frosted pink-pearl crystal lantern framed by 4 slender rose-gold filigree ribs
            // -> domed rose-gold bonnet crowned with a glossy ruby-pink Sugarheart finial!
            Color goldLo  = RGB(0xa8604c), goldHi  = RGB(0xf8cfa2);
            Color berryLo = RGB(0xc81c62), berryHi = RGB(0xff629a);
            Color creamLo = RGB(0xf0d6c2), creamHi = RGB(0xfffbf4);
            Color glowLo  = RGB(0xffc6e8), glowHi  = RGB(0xffffff);

            Matrix4x4 frame = m.at;

            // 1) Fluted burnished rose-gold & cream pedestal base (y = 0 .. 0.34, radius 0.22 fits cleanly inside wafer deck!)
            m.Lathe(12, goldLo, goldHi, 0.16f,
                new(0.222f, 0.00f), new(0.214f, 0.07f), new(0.152f, 0.13f),
                new(0.138f, 0.24f), new(0.095f, 0.32f), new(0.080f, 0.35f));
            m.Lathe(12, creamLo, creamHi, 0.12f, new(0.156f, 0.11f), new(0.166f, 0.14f), new(0.154f, 0.17f));

            // 2) Striped Strawberry-and-Cream Candy-Cane Post (y = 0.32 .. 1.00, 8 alternating smooth segments!)
            for (int k = 0; k < 8; k++)
            {
                float y0 = 0.32f + k * 0.085f;
                float y1 = y0 + 0.088f;
                float r0 = Mathf.Lerp(0.078f, 0.058f, k / 8f);
                float r1 = Mathf.Lerp(0.078f, 0.058f, (k + 1) / 8f);
                bool red = k % 2 == 0;
                m.Lathe(10, red ? berryLo : creamLo, red ? berryHi : creamHi, red ? 0.10f : 0.14f,
                    new(r0, y0), new(r1, y1));
            }

            // 3) Flared burnished rose-gold lantern calyx & gallery cup (y = 0.96 .. 1.09)
            m.Lathe(12, goldLo, goldHi, 0.22f,
                new(0.062f, 0.96f), new(0.118f, 1.01f), new(0.178f, 1.06f), new(0.164f, 1.09f));

            // 4) Glowing faceted frosted sakura-pink pearl crystal lantern chamber (y = 1.08 .. 1.38)
            m.Lathe(12, glowLo, glowHi, 0.98f,
                new(0.092f, 1.08f), new(0.148f, 1.18f), new(0.154f, 1.28f), new(0.106f, 1.38f));

            // 5) Domed burnished rose-gold lantern bonnet + pearl collar + glossy ruby-berry crown finial (y = 1.36 .. 1.58)
            m.Lathe(12, goldLo, goldHi, 0.24f,
                new(0.198f, 1.36f), new(0.204f, 1.39f), new(0.152f, 1.45f), new(0.072f, 1.50f), new(0.028f, 1.53f));
            m.Lathe(10, berryLo, berryHi, 0.42f,
                new(0.032f, 1.52f), new(0.066f, 1.56f), new(0.044f, 1.60f), new(0.001f, 1.63f));

            // 6) Four slender curved rose-gold filigree ribs embracing the glowing pink crystal lantern!
            for (int i = 0; i < 4; i++)
            {
                m.at = frame * Matrix4x4.Rotate(Quaternion.Euler(0f, 45f + 90f * i, 0f));
                m.Tube(4, 0.015f, 0.013f, goldLo, goldHi, 0.18f,
                    new(0.152f, 1.06f, 0f), new(0.182f, 1.22f, 0f), new(0.165f, 1.37f, 0f));
            }
            m.at = frame;
            break;
        }
        case World.Hollow:
        {
            // Sleek Curved Victorian Shepherd's-Crook / Gooseneck Wrought-Iron Streetlamp (matching ref_noir_scene_v4!):
            // Fluted cast-iron pedestal -> tall slender iron lamppost curving gracefully inward over the promenade
            // -> hanging tapered hexagonal pure-white glowing gas lantern with black iron cage ribs & Gothic spire cap!
            // (ZERO ugly cone mesh — paired with soft circular radial bloom centered dead-on the lantern glass!)
            Color ironBlack = RGB(0x09090a), ironMid = RGB(0x26262a), ironSilver = RGB(0x74747c);
            Color glassLo   = RGB(0xdcdce0), glassHi = RGB(0xffffff);

            Matrix4x4 frame = m.at;
            float inward = frame.m03 > 0f ? -1f : 1f; // curves cleanly inward toward the boulevard!

            // 1) Stepped fluted cast-iron Victorian pedestal base (y = 0 .. 0.38)
            m.Lathe(8, ironBlack, ironSilver, 0.04f,
                new(0.205f, 0.00f), new(0.195f, 0.08f), new(0.135f, 0.16f),
                new(0.120f, 0.28f), new(0.075f, 0.38f), new(0.058f, 0.42f));

            // 2) Tall slender wrought-iron pole rising cleanly to y = 1.56 then arcing inward in a classic Gothic crook!
            m.Lathe(8, ironBlack, ironMid, 0.04f,
                new(0.058f, 0.38f), new(0.048f, 1.05f), new(0.042f, 1.48f));
            m.Lathe(8, ironMid, ironSilver, 0.10f, new(0.068f, 1.02f), new(0.074f, 1.06f), new(0.058f, 1.10f));

            // Graceful curved gooseneck crook arching up to y = 1.88 and hanging the lantern at x = inward * 0.18!
            m.at = frame;
            m.Tube(6, 0.036f, 0.024f, ironBlack, ironSilver, 0.04f,
                new(0f, 1.44f, 0f),
                new(-inward * 0.04f, 1.72f, 0f),
                new( inward * 0.07f, 1.89f, 0f),
                new( inward * 0.18f, 1.83f, 0f),
                new( inward * 0.18f, 1.66f, 0f));

            // Delicate Victorian wrought-iron S-scroll under-brace joining pole & crook
            m.Tube(4, 0.014f, 0.012f, ironBlack, ironSilver, 0.04f,
                new(0f, 1.28f, 0f), new(inward * 0.12f, 1.46f, 0f), new(inward * 0.04f, 1.68f, 0f));

            // 3) Hanging Gothic Hexagonal Pure-White Gas Lantern centered at (inward * 0.18, y = 1.14 .. 1.66)
            Matrix4x4 lan = frame * Matrix4x4.Translate(new Vector3(inward * 0.18f, 0f, 0f)) * Matrix4x4.Rotate(Quaternion.Euler(0f, 45f, 0f));
            m.at = lan;
            // Forged iron pagoda hood & needle finial
            m.Lathe(4, ironBlack, ironSilver, 0.06f,
                new(0.215f, 1.45f), new(0.220f, 1.48f), new(0.125f, 1.56f), new(0.045f, 1.63f), new(0.008f, 1.69f));
            // Blinding pure bone-white frosted gas-mantle glass chamber (y = 1.16 .. 1.46 -> halo centered at y = 1.23 + 0.21 = 1.44!)
            m.Lathe(4, glassLo, glassHi, 1.0f, new(0.105f, 1.16f), new(0.165f, 1.46f));
            // Bottom cast-iron finial drop cap
            m.Lathe(4, ironBlack, ironSilver, 0.05f, new(0.006f, 1.05f), new(0.062f, 1.12f), new(0.122f, 1.16f));

            // Four crisp black iron mullions framing the white lantern glass
            for (int i = 0; i < 4; i++)
            {
                m.at = frame * Matrix4x4.Translate(new Vector3(inward * 0.18f, 0f, 0f)) * Matrix4x4.Rotate(Quaternion.Euler(0f, 45f + 90f * i, 0f));
                m.Tube(4, 0.015f, 0.015f, ironBlack, ironMid, 0f,
                    new(0.112f, 1.15f, 0f), new(0.172f, 1.46f, 0f));
            }
            m.at = frame;
            break;
        }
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
            x = 7.62f;
            Place(0, 0, 0, 1, -18);
            new PirateScenery(m, anchor).GalleonBase();
            Moving("Pirate galleon", new(0, 0.12f, 0), () => new PirateScenery(m, anchor).GalleonHull());
            break;
        case World.Orbit:
            new OrbitalScenery(m, anchor).Dock();
            Moving("Celestial chronometer", new(0, 3.90f, 0), () => new OrbitalScenery(m, anchor).Rotor());
            break;
        case World.Bloom:
            new AlienScenery(m, anchor).LandingPad();
            Moving("Hovering scout saucer", new(0, 2.58f, 0), () => new AlienScenery(m, anchor).HoverSaucer());
            break;
        case World.Reef:
            Sanctuary();
            break;
        case World.Fossil:
            SunSanctuary();
            break;
        case World.Sugar:
            x = 7.72f;
            Place(0, 0, 0, 1, -15);
            new CandyScenery(m, anchor).WindmillBase();
            Moving("Sugarheart wafer sails", new(0, 3.55f, -1.38f), () => new CandyScenery(m, anchor).WindmillSails());
            break;
        case World.Hollow:
            x = 7.72f;
            Place(0, 0, 0, 1, -15);
            new NoirScenery(m, anchor).HearseBase();
            Moving("Hearse hanging lantern", new(-1.95f, 2.75f, -0.78f), () => new NoirScenery(m, anchor).HearseSwingingLantern());
            break;
        }
        landmark = m.Build(fx.world + " landmark");
        scene = GameJuice.NewMesh(landmark.name, root, landmark, stone, 0).transform;
        landmark.UploadMeshData(true);
        m = null;
        if (fx.world == World.Alpine)
            CreateChimneySmoke(scene);
        if (moving != null)
        {
            detail = GameJuice.NewMesh(moving.name, scene, moving, stone, 0).transform;
            moving.UploadMeshData(true);
            if (fx.world == World.Orbit)
            {
                gyroGimbalMesh = BuildPart("Gyroscope gimbal", () => new OrbitalScenery(m, anchor).RotorGimbal());
                gyroGimbal = GameJuice.NewMesh(gyroGimbalMesh.name, detail, gyroGimbalMesh, stone, 0).transform;
                gyroGimbalMesh.UploadMeshData(true);

                gyroCoreMesh = BuildPart("Gyroscope singularity core", () => new OrbitalScenery(m, anchor).RotorCore());
                gyroCore = GameJuice.NewMesh(gyroCoreMesh.name, detail, gyroCoreMesh, stone, 0).transform;
                gyroCoreMesh.UploadMeshData(true);
            }
            if (fx.world == World.Bloom)
            {
                Shader alienShader = Resources.Load<Shader>("WallRushAlien");
                landmarkBeamMat = new Material(alienShader) { name = "Landmark saucer warp beam" };
                landmarkBeamMat.SetFloat("_Mode", 2f);
                landmarkBeamMat.SetFloat("_Strength", 0.44f);
                landmarkBeamMat.SetColor("_Tint", RGB(0x36ff84));
                landmarkBeamMat.SetColor("_Accent", RGB(0x28efc4));
                landmarkBeamMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                landmarkBeamMat.SetFloat("_DstBlend", (float)BlendMode.One);
                landmarkBeamMesh = BuildLandmarkBeamCone(18, 1.54f, 0.56f, -1.94f, -0.34f);
                landmarkBeamMesh.UploadMeshData(true);
                landmarkBeam = GameJuice.NewMesh("Landmark warp beam", scene, landmarkBeamMesh, landmarkBeamMat, 1).transform;
                landmarkBeam.localPosition = pivot;
            }
        }
    }

    private static Mesh BuildLandmarkBeamCone(int segs, float rBottom, float rTop, float yBottom, float yTop)
    {
        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var uvs   = new List<Vector2>();
        var tris  = new List<int>();
        const int rows = 5;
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
        var mesh = new Mesh { name = "Landmark warp beam" };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    private Mesh BuildPart(string name, System.Action model)
    {
        var prev = m;
        m = NewMesh();
        Place(0, 0, 0);
        model();
        Mesh built = m.Build(name);
        m = prev;
        return built;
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
                if (flagSlots[j] != null) flagSlots[j].sharedMesh = banners[index];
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
        if (chimneySmoke != null)
        {
            // Match CitadelDistance.cginc BankDrop(worldZ) so the smoke emitter stays locked to the rendered chimney mouth at every distance.
            Vector3 worldFlue = scene.TransformPoint(ChimneyOffset);
            float d = Mathf.Max(0f, worldFlue.z - 7f);
            chimneySmoke.localPosition = ChimneyOffset - Vector3.up * (d * d * 0.0068f);
        }
        if (detail == null)
            return;
        detail.localPosition = pivot;
        switch (fx.world)
        {
        case World.Cove:
            // Rigged 3-masted Pirate Galleon gently rocking & heaving on coastal harbor swells!
            detail.localPosition += Vector3.up * (0.12f * Mathf.Sin(t * 1.55f));
            detail.localRotation = Quaternion.Euler(2.6f * Mathf.Sin(t * 1.25f), 0f, 3.4f * Mathf.Cos(t * 1.55f));
            break;
        case World.Orbit:
            // True 3-axis counter-rotating Celestial Chronometer Gyroscope hovering above the crater chasm!
            detail.localPosition += Vector3.up * (0.24f * Mathf.Sin(t * 1.45f));
            detail.localRotation = Quaternion.Euler(6f + 4f * Mathf.Sin(t * 1.1f), (side > 0 ? -20f : 20f) + t * 28f, t * 20f);
            if (gyroGimbal != null)
                gyroGimbal.localRotation = Quaternion.Euler(t * 86f, -t * 52f, 24f);
            if (gyroCore != null)
                gyroCore.localRotation = Quaternion.Euler(-t * 68f, t * 116f, -t * 54f);
            break;
        case World.Bloom:
            // Sleek Alien Scout Saucer hovering smoothly above the glowing circular warp pad!
            detail.localRotation = Quaternion.Euler(4f * Mathf.Sin(t * 1.1f), t * 42f, 6f * Mathf.Cos(t * 0.9f));
            detail.localPosition += Vector3.up * (0.20f * Mathf.Sin(t * 1.95f));
            if (landmarkBeam != null)
            {
                Vector3 worldPivot = scene.TransformPoint(detail.localPosition);
                float d = Mathf.Max(0f, worldPivot.z - 7f);
                landmarkBeam.localPosition = detail.localPosition - Vector3.up * (d * d * 0.0068f);
            }
            break;
        case World.Fossil:
            detail.localRotation = Quaternion.Euler(0, t * 34f, 8f * Mathf.Sin(t * 1.4f));
            detail.localPosition += Vector3.up * (0.14f * Mathf.Sin(t * 2.05f));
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
        foreach (Mesh mesh in banners)
            if (mesh != null) Object.Destroy(mesh);
        Object.Destroy(halo);
        if (flagMat != null) Object.Destroy(flagMat);
        if (flagTex != null) Object.Destroy(flagTex);
        if (smokeMat != null) Object.Destroy(smokeMat);
        if (smokeTex != null) Object.Destroy(smokeTex);
        Object.Destroy(landmark);
        Object.Destroy(moving);
        if (gyroGimbalMesh != null) Object.Destroy(gyroGimbalMesh);
        if (gyroCoreMesh != null) Object.Destroy(gyroCoreMesh);
        if (landmarkBeamMesh != null) Object.Destroy(landmarkBeamMesh);
        if (landmarkBeamMat != null) Object.Destroy(landmarkBeamMat);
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
        // Dark inner chimney flue mouth (real billowing particle smoke VFX is attached in CreateChimneySmoke)
        At(1.13f, 4.58f, 0.12f);
        Box(0x1f1924, 0.34f, 0.04f, 0.38f);
    }

    private void CreateChimneySmoke(Transform chaletRoot)
    {
        smokeTex = BuildSmokePuffTexture();
        Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
        smokeMat = new Material(sh) { name = "AlpineChimneySmoke", mainTexture = smokeTex };

        var go = new GameObject("ChimneySmokeVfx");
        go.transform.SetParent(chaletRoot, false);
        go.transform.localPosition = ChimneyOffset;
        go.transform.localRotation = Quaternion.identity;
        chimneySmoke = go.transform;

        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 4f;
        main.loop = true;
        main.prewarm = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 3.4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 0.82f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.92f, 1.32f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        // Pure-white gaussian puff tinted once in Linear space to soft misty woodsmoke slate-blue so it reads against both white snow pines & sky
        Color smokeLo = RGB(0x60748a); smokeLo.a = 0.74f;
        Color smokeHi = RGB(0x889eb5); smokeHi.a = 0.86f;
        main.startColor = new ParticleSystem.MinMaxGradient(smokeLo, smokeHi);
        main.gravityModifier = -0.06f;
        main.maxParticles = 84;

        var em = ps.emission;
        em.enabled = true;
        em.rateOverTime = 22f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 8f;
        shape.radius = 0.08f;
        shape.rotation = new Vector3(-90f, 0f, 0f); // emit upward (+Y) out of the chimney flue

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(0.24f, 0.46f);
        vel.y = new ParticleSystem.MinMaxCurve(0.45f, 0.78f);
        vel.z = new ParticleSystem.MinMaxCurve(0.05f, 0.20f);

        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0.00f, 0.44f),
            new Keyframe(0.28f, 0.92f),
            new Keyframe(0.68f, 1.48f),
            new Keyframe(1.00f, 2.00f)));

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-0.55f, 0.55f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.28f;
        noise.frequency = 0.48f;
        noise.scrollSpeed = 0.35f;
        noise.damping = true;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[]
            {
                new GradientAlphaKey(0.00f, 0.00f),
                new GradientAlphaKey(0.95f, 0.10f),
                new GradientAlphaKey(0.75f, 0.48f),
                new GradientAlphaKey(0.32f, 0.80f),
                new GradientAlphaKey(0.00f, 1.00f)
            });
        col.color = new ParticleSystem.MinMaxGradient(grad);

        var psr = go.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Billboard;
        psr.sharedMaterial = smokeMat;
        psr.sortingOrder = 5;
        psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        psr.receiveShadows = false;

        ps.Play();
    }

    // Ultra-smooth Gaussian smoke puff sprite (pure Color.white RGB so overlapping puffs merge into a continuous billowing smoke ribbon).
    private static Texture2D BuildSmokePuffTexture()
    {
        const int N = 64;
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false)
        {
            name = "AlpineSmokePuff",
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var px = new Color32[N * N];
        float half = (N - 1) * 0.5f;
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                float u = (x - half) / half;
                float v = (y - half) / half;
                float r = Mathf.Sqrt(u * u + v * v);
                float puff = Mathf.Exp(-3.1f * (u * u + v * v)) * Mathf.Clamp01((1f - r) * 2.4f);
                px[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(puff) * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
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

    private void SunSanctuary()
    {
        // Ancient half-buried Sun-Rune Temple Sanctuary with twin carved obelisks, corbelled sandstone arch,
        // flame braziers and a levitating rotating golden & turquoise Sun-Astrolabe Relic.
        x = 7.26f;
        Place(0, 0, 0, 1, -14);

        // Wind-drifted sand dune base + two stepped sandstone temple terraces matched to skull palette (#753a15 .. #d6843a)
        At(0, -0.08f, 0);
        m.at *= Matrix4x4.Scale(new(2.7f, 1f, 2.1f));
        m.Lathe(12, RGB(0xb5652a), RGB(0xe09143), 0f, new(1.05f, 0f), new(0.84f, 0.22f), new(0.45f, 0.38f), new(0f, 0.44f));

        for (int k = 0; k < 2; k++)
        {
            At(0, 0.14f + k * 0.34f, 0);
            m.Box(new(4.35f - k * 0.55f, 0.36f, 2.45f - k * 0.40f), RGB(0x753a15), RGB(0xd6843a), 0f);
        }

        // Twin carved rune obelisks + flanking temple pillars & arched lintel crown
        Mesh obelisk = DesertKit.Get("obelisk0");
        Mesh pillar = DesertKit.Get("pillar0");
        Mesh urn = DesertKit.Get("urn0");
        for (int s = -1; s <= 1; s += 2)
        {
            if (obelisk != null)
            {
                At(s * 1.82f, 0.80f, -0.45f, 0, s * 18f);
                m.at *= Matrix4x4.Scale(Vector3.one * (3.55f / Mathf.Max(0.01f, obelisk.bounds.size.y)));
                m.Imported(obelisk);
            }
            if (pillar != null)
            {
                At(s * 1.24f, 0.84f, 0.28f, 0, -s * 12f);
                m.at *= Matrix4x4.Scale(Vector3.one * (3.15f / Mathf.Max(0.01f, pillar.bounds.size.y)));
                m.Imported(pillar);
            }
            if (urn != null)
            {
                At(s * 1.48f, 0.84f, -0.96f, s * 6f, s * 35f);
                m.at *= Matrix4x4.Scale(Vector3.one * 0.92f);
                m.Imported(urn);
            }
            // Enclosed bronze sun-lanterns at the front corners (ember core nestled deep inside the basin, capped roof)
            At(s * 0.98f, 0.84f, -0.88f);
            m.Lathe(8, RGB(0x5c3412), RGB(0xd68d30), 0.12f, new(0.22f, 0f), new(0.15f, 0.18f), new(0.25f, 0.32f));
            m.Lathe(6, RGB(0xe06814), RGB(0xffd257), 1f, new(0.16f, 0.30f), new(0.18f, 0.52f));
            m.Lathe(6, RGB(0x472810), RGB(0xc97b1e), 0.15f, new(0.26f, 0.51f), new(0.14f, 0.62f), new(0f, 0.72f));
        }

        // Corbelled sandstone arch spanning the inner pillars with golden sun-keystone
        Vector3[] arch = new Vector3[13];
        for (int i = 0; i < arch.Length; i++)
            arch[i] = new(1.24f * Mathf.Cos(i * Mathf.PI / 12f), 3.92f + 1.18f * Mathf.Sin(i * Mathf.PI / 12f), 0.28f);
        m.at = anchor;
        m.Tube(7, 0.28f, 0.28f, RGB(0x7c3e18), RGB(0xd6843a), 0f, arch);
        At(0, 5.14f, 0.08f);
        Gem(0xffb830, 0.36f, 0.46f, 0.85f);

        // Central carved relic pedestal
        At(0, 0.84f, 0.05f);
        m.Lathe(8, RGB(0x753a15), RGB(0xd28239), 0f, new(0.68f, 0f), new(0.54f, 0.28f), new(0.42f, 0.86f), new(0.56f, 1.05f), new(0f, 1.08f));
        m.Lathe(8, RGB(0xe69b28), RGB(0xffc633), 0.85f, new(0.45f, 0.56f), new(0.45f, 0.66f));

        // Levitating rotating golden Sun-Astrolabe Relic with molten sun-amber core (matches skull's glowing mouth)
        Moving("Sun astrolabe", new(0, 2.95f, 0.05f), () =>
        {
            Loop(0xe69b28, 0.84f, 0.075f, 0.45f, 18);
            At(0, 0, 0, 0, 90f);
            Loop(0xc97b1e, 0.64f, 0.055f, 0.35f, 16);
            for (int i = 0; i < 8; i++)
            {
                At(0, 0, 0, i * 45f);
                m.Lathe(5, RGB(0xe88a1e), RGB(0xffcf48), 0.85f, new(0f, 0.84f), new(0.09f, 0.96f), new(0f, 1.18f));
            }
            At(0, 0, 0);
            m.Ball(0.32f, RGB(0xd9480f), RGB(0xffc436), 1f, 10);
        });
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
