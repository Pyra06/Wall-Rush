using System.Collections.Generic;
using UnityEngine;

/// <summary>Fixed mountain banks and ridges, scrolling stone paths and occasional landmarks.</summary>
public sealed class MoonlitCauseway
{
    private const int Length = WorldArt.SectionLength;
    private const int TravelPeriod = Length * 3;
    private readonly Transform root, pass, observatory, orbit, heart;
    private readonly FestivalValley skyline;
    private readonly LivingVista vista;
    private readonly ThemeFx theme;
    private readonly WorldArt art;
    private readonly Material masonry, landscape, ground, haze, contact;
    private readonly Material radiance, amber, torchFlameMat;
    private readonly Mesh scenery, arch, rings, gem, banks, paths, veil, shade, halo, lampLight, torchFlames;
    private readonly Mesh streaks;
    private readonly Material air;
    private readonly GameObject wind;
    private static readonly int Travel = Shader.PropertyToID("_Travel");
    private static readonly int Flow = Shader.PropertyToID("_Flow");
    private static readonly int Seconds = Shader.PropertyToID("_Seconds");
    private float travel;
    private float airflow, lift, gust;
    private static readonly Color Ink = new Color32(26, 19, 56, 255);
    private static readonly Color Stone = new Color32(81, 70, 127, 255);
    private static readonly Color Iris = new Color32(96, 75, 168, 255);
    private static readonly Color Silver = new Color32(177, 175, 228, 255);
    private static readonly Color Ice = new Color32(220, 219, 255, 255);
    // Same warm orange as FestivalValley's paper lanterns (Candle) and castle windows, so all lights match.
    private static readonly Color Flame = new Color32(255, 184, 94, 255), Ember = new Color32(232, 112, 48, 255);

    public MoonlitCauseway(Transform parent, Texture softDot, ThemeFx theme)
    {
        this.theme = theme;
        bool moonlit = theme.world == World.Citadel;
        root = new GameObject(moonlit ? "Moonlit Causeway" : theme.world + " route").transform;
        root.SetParent(parent, false);
        if (moonlit) skyline = new FestivalValley(root, softDot);
        else art = new WorldArt(theme);
        pass = new GameObject("Mountain pass").transform;
        pass.SetParent(root, false);
        masonry = new Material(Resources.Load<Shader>("WallRushCauseway"));
        if (!moonlit)
        {
            masonry.SetVector("_Mist", theme.mist.linear);
            masonry.SetVector("_Lamp", theme.lamp.linear * 0.33f);
            masonry.SetVector("_Trim", theme.trim.linear);
        }
        // Themes (1)..(9): lamps centred on the paved strip, glow on the lamp only (no light pool on the ground)
        bool glassGlow = moonlit || theme.world is World.Alpine or World.Cove or World.Orbit or World.Bloom or World.Reef or World.Fossil or World.Sugar or World.Hollow;
        if (theme.world == World.Reef)
        {
            masonry.SetFloat("_Caustics", 0.2f); // water light on all ground and scenery
            masonry.SetFloat("_Grain", 0.22f);   // subtle weathered surface on stone, coral and seabed
        }
        else if (theme.world == World.Alpine)
        {
            masonry.SetFloat("_Grain", 0.16f);   // fine snow powder texture on stone and timber
            masonry.SetFloat("_Snow", 0.62f);    // wind-sculpted snowdrifts & twinkling diamond-dust sparkles scrolling 1:1
        }
        else if (theme.world == World.Cove)
        {
            masonry.SetFloat("_Grain", 0.24f);   // weathered ship timber, coastal rock & beach sand grain
            masonry.SetFloat("_Cove", 0.68f);    // damp twilight coastal sand ripples & warm boardwalk timber scrolling 1:1
        }
        else if (theme.world == World.Orbit)
        {
            masonry.SetFloat("_Grain", 0.40f);   // crisp matte volcanic rock & weathered stone texture on terrain, crags and ruins
            masonry.SetFloat("_Void", 0.72f);    // cracked dark planetary earth & deep gravity chasms scrolling 1:1
        }
        else if (theme.world == World.Bloom)
        {
            masonry.SetFloat("_Grain", 0.24f);   // subtle nocturnal basalt & dark-titanium sheen
            masonry.SetFloat("_Alien", 0.74f);   // bioluminescent alien moss swells & glowing mineral glints scrolling 1:1
        }
        else if (theme.world == World.Fossil)
        {
            masonry.SetFloat("_Grain", 0.28f);   // weathered sandstone and scrolling fine desert sand grain
            masonry.SetFloat("_Dunes", 0.56f);   // wind-blown sand ripples scrolling 1:1 with roadside props
        }
        else if (theme.world == World.Sugar)
        {
            masonry.SetFloat("_Grain", 0.14f);   // velvety pastel buttercream & crisp biscuit texture
            masonry.SetFloat("_Sugar", 0.78f);   // golden diagonal waffle-wafer boardwalk + pastel cotton-candy hill swirls & sugar glints scrolling 1:1
        }
        else if (theme.world == World.Hollow)
        {
            masonry.SetFloat("_Grain", 0.22f);   // crisp weathered gothic stone & cast-iron surface grain
            masonry.SetFloat("_Noir", 0.58f);    // clean dark monochrome cemetery ground & stone promenade scrolling 1:1
        }
        if (glassGlow) masonry.SetFloat("_LampX", theme.world is World.Alpine or World.Cove or World.Orbit or World.Bloom or World.Fossil or World.Hollow ? FossilLampX : LampX); // before the copies, so path, bank and ground all drop the light pool
        landscape = new Material(masonry);
        landscape.SetFloat("_Landscape", 1f);
        ground = new Material(masonry);
        ground.SetFloat("_Landscape", 2f);
        vista = new LivingVista(theme, root, masonry);
        if (theme.world == World.Reef) underwater = new UnderwaterFx(root);      // caustics and light shafts
        else if (theme.world == World.Fossil) desert = new DesertFx(root);       // wind-blown road sand, sunbeams and gusts
        else if (theme.world == World.Alpine) alpine = new AlpineFx(root);       // frosted snow road drifts, snowflakes & spindrift
        else if (theme.world == World.Cove) pirate = new PirateFx(root);         // wet moonlit harbor road glow, coastal sea-mist & drifting embers
        else if (theme.world == World.Orbit) blackHole = new BlackHoleFx(root);  // cosmic clock sky, gravitational road pulse & floating hollow clocks
        else if (theme.world == World.Bloom) alien = new AlienFx(root);          // alien aurora sky curtains, road scan ring & rising anti-gravity plasma orbs
        else if (theme.world == World.Sugar) candy = new CandyFx(root);          // tumbling sakura heart petals, live twinkling sugar glints, sunbeams & curb frost
        else if (theme.world == World.Hollow) noir = new NoirFx(root);           // wet noir cobblestones, storm lightning, low fog, hinged bats & crows, silver rain & ash!
        haze = new Material(Resources.Load<Shader>("WallRushFx"));
        haze.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        contact = new Material(haze);
        contact.SetFloat("_FadeNear", 28f);
        contact.SetFloat("_FadeFar", 68f);
        air = new Material(Resources.Load<Shader>("WallRushAir"));
        if (!moonlit) air.SetColor("_Tint", theme.trailColor);
        streaks = Streaks();
        wind = GameJuice.NewMesh("Festival slipstream", root, streaks, air, 10);
        wind.SetActive(false);

        banks = Banks(theme);
        veil = ValleyMist(theme);
        GameJuice.NewMesh("Continuous hills", root, banks, ground, 0);
        GameJuice.NewMesh("Valley mist", root, veil, haze, 4);

        if (moonlit) scenery = MoonGrove.Build(out shade);
        else art.CreateSections(pass, masonry, contact, softDot);
        paths = moonlit ? Footpaths() : art.Paths();
        amber = new Material(Resources.Load<Shader>("WallRushFx")) { mainTexture = softDot };
        amber.SetFloat("_FadeNear", 19f);
        amber.SetFloat("_FadeFar", 65f);
        lampLight = moonlit ? LampHalos(LampX, 0.93f, 0.48f, 0.52f)
                  : theme.world == World.Reef ? LampHalos(LampX, 0.99f, 0.44f, 0.44f) // soft glow around the shrine pearl
                  : theme.world == World.Alpine ? LampHalos(FossilLampX, 0.86f, 0.44f, 0.46f) // cool icy frost-blue glow centred on the snow lantern glass
                  : theme.world == World.Cove ? LampHalos(FossilLampX, 1.28f, 0.46f, 0.48f, -0.04f) // subtle warm firelight bloom around burning harbor torch basket
                  : theme.world == World.Orbit ? LampHalos(FossilLampX, 1.33f, 0.28f, 0.28f, -0.04f) // centred dead-on the leaning lamppost glass orb (z+0.088, front glass at z-0.036 -> zero perspective drift!)
                  : theme.world == World.Bloom ? LampHalos(FossilLampX, 0.92f, 0.48f, 0.60f, -0.05f) // luminous emerald plasma aura washing across the anti-gravity lamp beam & hovering saucer slit!
                  : theme.world == World.Fossil ? LampHalos(FossilLampX, 0.86f, 0.42f, 0.44f) // warm glow centred on the sandstone temple lantern chamber
                  : theme.world == World.Sugar ? LampHalos(LampX, 1.43f, 0.68f, 0.70f, -0.22f) // radiant pearl-pink fairy shine halo cleanly in front of every Sugarheart Street Lamp!
                  : theme.world == World.Hollow ? LampHalos(FossilLampX - 0.18f, 1.44f, 0.52f, 0.52f, -0.12f) // clean soft radial gas-lamp bloom dead-on the hanging gooseneck lantern glass (ZERO ugly cones!)
                  : LampHalos(3.72f, 0.96f, 1.09f, 1.19f); // Theme (1): small glow on the glass
        if (theme.world == World.Cove)
        {
            torchFlameMat = new Material(Resources.Load<Shader>("WallRushPirate")) { name = "Pirate boardwalk fire torch flames" };
            torchFlameMat.SetFloat("_Mode", 3f);
            torchFlameMat.SetFloat("_Strength", 1.0f);
            torchFlameMat.SetColor("_MistColor", theme.mist.linear);
            torchFlameMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            torchFlameMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            torchFlames = TorchFlames(FossilLampX, 1.42f, 0.34f, 0.46f, 0.0f);
            torchFlames.UploadMeshData(true);
        }
        for (int i = 0; i < 3; i++)
        {
            Vector3 start = Vector3.forward * (i * Length);
            GameJuice.NewMesh("Footpaths", pass, paths, landscape, 0).transform.localPosition = start;
            GameJuice.NewMesh("Lantern halos", pass, lampLight, amber, 3).transform.localPosition = start;
            if (torchFlames != null)
                GameJuice.NewMesh("Torch flames", pass, torchFlames, torchFlameMat, 4).transform.localPosition = start;
            if (moonlit)
            {
                GameJuice.NewMesh("Waypoints", pass, scenery, masonry, 0).transform.localPosition = start;
                GameJuice.NewMesh("Contact shadows", pass, shade, contact, 2).transform.localPosition = start;
            }
        }

        if (!moonlit)
        {
            art.CreateLandmark(root, masonry);
            foreach (Mesh mesh in new[] { lampLight, banks, paths, veil, streaks }) mesh.UploadMeshData(true);
            Scroll(0f);
            return;
        }
        arch = Observatory();
        observatory = GameJuice.NewMesh("Moon observatory", root, arch, masonry, 0).transform;
        rings = Armillary();
        orbit = GameJuice.NewMesh("Orbit", observatory, rings, masonry, 0).transform;
        orbit.localPosition = new Vector3(0, 2.83f, -0.53f);
        var crystal = PropMesh.Moonlit(false);
        crystal.Lathe(6, Iris, Iris, 0.66f, V(0f, -0.87f), V(0.4f, 0.08f));
        crystal.Lathe(6, Ice, Ice, 0.96f, V(0.4f, 0.08f), V(0f, 0.83f));
        gem = crystal.Build("Suspended star");
        heart = GameJuice.NewMesh("Heartstone", observatory, gem, masonry, 0).transform;
        radiance = new Material(Resources.Load<Shader>("WallRushFx")) { mainTexture = softDot };
        radiance.SetFloat("_FadeNear", 29f);
        radiance.SetFloat("_FadeFar", 71f);
        halo = GameJuice.QuadMesh(Vector3.right * 1.84f, Vector3.up * 1.82f);
        GameJuice.NewMesh("Astral light", observatory, halo, radiance, 3).transform.localPosition = new Vector3(0, 2.83f, -0.98f);
        foreach (Mesh mesh in new[] { scenery, shade, arch, rings, gem, halo, lampLight, banks, paths, veil, streaks }) mesh.UploadMeshData(true);
        Scroll(0f);
    }

    public void ResetAir()
    {
        airflow = lift = gust = 0f;
        wind.SetActive(false);
        air.SetVector(Flow, Vector4.zero);
        landscape.SetVector(Flow, Vector4.zero);
    }

    public void GatePulse() => gust = 1f;

    public void Airflow(float speed01, bool running, bool rush)
    {
        if (!running)
        {
            if (wind.activeSelf) ResetAir();
            return;
        }
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        if (!wind.activeSelf) wind.SetActive(true);
        airflow = Mathf.MoveTowards(airflow, speed01, dt * 3.5f);
        lift = Mathf.MoveTowards(lift, rush ? 1f : 0f, dt * 3.25f);
        gust = Mathf.MoveTowards(gust, 0f, dt * 2.25f);
        air.SetVector(Flow, new Vector4((art == null ? travel : travel % TravelPeriod) / TravelPeriod, airflow, lift, gust));
        landscape.SetVector(Flow, new Vector4(travel, airflow, lift, 0.38f + airflow * 0.48f + lift * 0.6f + gust * 0.57f));
    }

    // The shader moves tapered quads only along the viewport edges; no full-screen effect.
    private static Mesh Streaks()
    {
        const int count = 48;
        var verts = new Vector3[count * 4];
        var data = new List<Vector4>(verts.Length);
        var tris = new List<int>(count * 6);
        for (int i = 0; i < count; i++)
        {
            int b = i * 4;
            float sign = i % 2 == 0 ? -1f : 1f;
            verts[b] = new(-1, 0, sign);
            verts[b + 1] = new(1, 0, sign);
            verts[b + 2] = new(1, 1, sign);
            verts[b + 3] = new(-1, 1, sign);
            Vector4 seed = new(Mathf.Repeat(i * 0.618f, 1f), -0.12f - Mathf.Repeat(i * 0.381f + i * i * 0.021f, 1.24f),
                i / (float)count, Mathf.Repeat(i * 0.731f, 1f));
            for (int j = 0; j < 4; j++) data.Add(seed);
            tris.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
        }
        var mesh = new Mesh { name = "Peripheral airflow", vertices = verts };
        mesh.SetUVs(0, data);
        mesh.SetTriangles(tris, 0);
        mesh.bounds = new Bounds(new Vector3(0, 0, -30), Vector3.one * 20f);
        return mesh;
    }

    private UnderwaterFx underwater;
    private DesertFx desert;
    private AlpineFx alpine;
    private PirateFx pirate;
    private BlackHoleFx blackHole;
    private AlienFx alien;
    private CandyFx candy;
    private NoirFx noir;

    public void Scroll(float step)
    {
        skyline?.Tick(step);
        // 864 is a whole number of both 216-unit wind cycles and 288-unit scene cycles.
        travel = Mathf.Repeat(travel + step, art == null ? TravelPeriod : 864f);
        landscape.SetFloat(Travel, travel);
        underwater?.Tick(travel);
        desert?.Tick(travel);
        alpine?.Tick(travel);
        candy?.Tick(travel, BeatClock.Pulse);
        noir?.Tick(travel, BeatClock.Pulse);
        if (pirate != null || blackHole != null || alien != null)
        {
            float px = GameManager.Instance != null && GameManager.Instance.player != null ? GameManager.Instance.player.position.x : 0f;
            pirate?.Tick(travel, px, BeatClock.Pulse);
            blackHole?.Tick(travel, px, BeatClock.Pulse);
            alien?.Tick(travel, px, BeatClock.Pulse);
        }
        ground.SetFloat(Travel, travel);
        pass.localPosition = new Vector3(0f, -1f, -52f - Mathf.Repeat(travel, Length));
        // Recycle the landmark only once it has completely cleared the camera.
        float landmarkZ = 140f - Mathf.Repeat(travel + 98f, TravelPeriod);
        float t = Time.time;
        masonry.SetFloat(Seconds, t);
        landscape.SetFloat(Seconds, t);
        vista.Tick(step);
        if (art != null)
        {
            Color light = theme.world == World.Sugar ? new Color(1.00f, 0.94f, 0.98f, 0.92f + Mathf.Sin(t * 2.6f) * 0.08f)
                        : theme.world == World.Hollow ? new Color(1.00f, 1.00f, 1.00f, 0.76f + Mathf.Sin(t * 3.1f) * 0.08f)
                        : theme.lamp;
            if (theme.world is not (World.Sugar or World.Hollow)) light.a = 0.44f + Mathf.Sin(t * 2.3f) * 0.04f;
            amber.color = light;
            art.Animate(travel % WorldArt.RouteLength, t);
            return;
        }
        observatory.localPosition = new Vector3(7.74f, -1f, landmarkZ);
        amber.color = new Color(1f, 0.51f, 0.2f, 0.9f + Mathf.Sin(t * 2.3f) * 0.04f); // castle window glow colour
        orbit.localRotation = Quaternion.Euler(15f, t * 50f, 24f);
        heart.localPosition = orbit.localPosition + Vector3.up * (0.11f * Mathf.Sin(t * 2.4f));
        heart.localRotation = Quaternion.Euler(0f, -t * 64f, 0f);
        radiance.color = new Color(0.61f, 0.49f, 1f, 0.52f + 0.15f * Mathf.Sin(t * 2.4f));
    }

    public void Dispose()
    {
        if (root != null)
        {
            root.gameObject.SetActive(false);
            Object.Destroy(root.gameObject);
        }
        skyline?.Dispose();
        underwater?.Dispose();
        desert?.Dispose();
        alpine?.Dispose();
        pirate?.Dispose();
        blackHole?.Dispose();
        alien?.Dispose();
        candy?.Dispose();
        noir?.Dispose();
        vista.Dispose();
        art?.Dispose();
        Object.Destroy(masonry);
        Object.Destroy(landscape);
        Object.Destroy(ground);
        Object.Destroy(contact);
        Object.Destroy(haze);
        Object.Destroy(air);
        Object.Destroy(radiance);
        Object.Destroy(amber);
        Object.Destroy(lampLight);
        if (torchFlameMat != null) Object.Destroy(torchFlameMat);
        if (torchFlames != null) Object.Destroy(torchFlames);
        Object.Destroy(halo);
        Object.Destroy(streaks);
        Object.Destroy(banks);
        Object.Destroy(paths);
        Object.Destroy(veil);
        Object.Destroy(shade);
        Object.Destroy(scenery);
        Object.Destroy(arch);
        Object.Destroy(rings);
        Object.Destroy(gem);
    }

    private static Vector2 V(float x, float y) => new Vector2(x, y);

    public static Mesh GateTrim(string tag)
    {
        // Front cutouts measured on the three FBXs before the wall's 100x scale and half turn.
        Vector2[] hole = tag switch
        {
            "SquareWall" => new[] { V(0, 0.625f), V(0.625f, 0), V(0, -0.625f), V(-0.625f, 0) },
            "TriangleWall" => new[] { V(0, 0.55f), V(0.606f, -0.5f), V(-0.606f, -0.5f) },
            "PentagonWall" => new[] { V(0, 0.6f), V(0.618f, 0.151f), V(0.382f, -0.576f),
                V(-0.382f, -0.576f), V(-0.618f, 0.151f) },
            _ => throw new System.ArgumentException("Unexpected wall shape: " + tag)
        };
        var verts = new List<Vector3>();
        var uv = new List<Vector2>();
        var tris = new List<int>();
        Vector3 Front(Vector2 p) => new Vector3(-p.x, -p.y, -1.02f) * 0.01f;
        // Three concentric loops. The lit core begins at the actual aperture and the
        // penumbra falls off outwards on the stone, never into the playable opening.
        for (int band = 0; band < 3; band++)
        {
            float radius = band == 0 ? 1f : band == 1 ? 1.125f : 1.52f;
            for (int i = 0; i < hole.Length; i++)
            {
                verts.Add(Front(hole[i] * radius));
                uv.Add(new Vector2(band, 0));
                if (band == 0) continue;
                int a = (band - 1) * hole.Length + i, b = (band - 1) * hole.Length + (i + 1) % hole.Length;
                tris.Add(a); tris.Add(b); tris.Add(b + hole.Length);
                tris.Add(a); tris.Add(b + hole.Length); tris.Add(a + hole.Length);
            }
        }
        var mesh = new Mesh { name = tag + " gate" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(tris, 0);
        return mesh;
    }

    // Level benches support the two moving belts at any Z. The sloping joins carry no props.
    internal static float BankHeight(float x)
    {
        x = Mathf.Abs(x);
        return -1.06f + 1.16f * Mathf.InverseLerp(11.5f, 14, x) + 1.63f * Mathf.InverseLerp(19, 22, x);
    }

    private static Mesh Banks(ThemeFx theme)
    {
        // A single opaque surface independent of the moving strips. It rises into the valley
        // behind the props and extends well beyond both lane views, including the RUSH FOV.
        float[] widths = { 3.12f, 4.05f, 5.5f, 7f, 9f, 11.5f, 12f, 13f, 14f, 16f, 19f, 20f, 22f, 24f, 27f, 31f, 38f, 45f, 56f, 68f, 80f, 110f, 160f, 280f, 600f };
        var verts = new List<Vector3>();
        var colors = new List<Color>();
        var tris = new List<int>();
        Color verge = theme.ground, ridge = theme.ridge;
        Color nearRidge = theme.world == World.Citadel ? ThemeFx.RGB(0x221c47)
                        : Color.Lerp(verge, ridge, 0.32f);
        Color farRidge = theme.world == World.Citadel ? ThemeFx.RGB(0x3f306a)
                       : theme.mist;
        float distantFloor = theme.world is World.Orbit or World.Bloom or World.Sugar or World.Hollow or World.Alpine or World.Reef ? -145f : -56f;
        int farEnd = 756;
        float FloorAt(int z) => distantFloor;
        for (int side = -1; side <= 1; side += 2)
        {
            for (int z = -56; z <= farEnd; z += z < 72 ? 2 : 36)
            {
                float far = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-28f, 0f, z));
                float outer = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0f, 12f, z));
                for (int i = 0; i < widths.Length; i++)
                {
                    float x = widths[i], slope = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(31f, 45f, x));
                    float crest = Mathf.Sin(0.23f * x + z * 0.18f + side) + 0.46f * Mathf.Sin(z * 0.33f - side * x * 0.6f);
                    float rise = theme.world is World.Sugar or World.Hollow ? 0.38f + 0.16f * far
                               : theme.world is World.Orbit or World.Bloom ? 1.35f + 0.55f * far
                               : 2.7f + 1.3f * far;
                    float drop = Mathf.Max(0, Mathf.Min(z,72) - 7);
                    float dropK = theme.world is World.Sugar or World.Hollow ? 0.0086f : 0.0068f;
                    float y = BankHeight(x) + slope * (rise + (theme.world is World.Sugar or World.Hollow ? 0.45f : 1.53f) * crest) - dropK * drop * drop;
                    if (z > 72)
                    {
                        // A separate high bank under the fixed architecture; keep the
                        // centre low so it does not cut across the original illustration.
                        float shelf = theme.world is World.Orbit or World.Bloom or World.Sugar or World.Hollow or World.Alpine or World.Reef ? -145f : -20.056f;
                        float ledge = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.081f, 0.12f, x / (z + 50.5f)));
                        float farY = Mathf.Lerp(FloorAt(z), shelf, ledge);
                        y = Mathf.Lerp(y, farY, Mathf.InverseLerp(72, 240, z));
                    }
                    verts.Add(new Vector3(x * side, y, z));
                    float rock = theme.world is World.Fossil or World.Alpine or World.Orbit or World.Bloom
                        ? (x == 12f || x == 20f ? 0.38f : 0.08f + 0.40f * Mathf.InverseLerp(7f, 26f, x) + 0.18f * crest * slope)
                        : (x == 12f || x == 20f ? 0.93f : 0.2f + 0.51f * Mathf.InverseLerp(6, 24, x) + 0.21f * crest);
                    Color earth = Color.Lerp(verge, ridge, rock);
                    Color tint = Color.Lerp(earth, Color.Lerp(nearRidge, farRidge, outer), far * 0.67f).linear;
                    tint.a = 0f;
                    colors.Add(tint);
                    if (i == 0 || z == -56) continue;
                    int b = verts.Count - 1, a = b - widths.Length;
                    tris.Add(a - 1); tris.Add(a); tris.Add(b);
                    tris.Add(a - 1); tris.Add(b); tris.Add(b - 1);
                }
            }
        }
        // Close the distant gap beyond the existing track sprite.
        for(int z=24;z<=farEnd;z+=z<72?2:36)
        {
            int b=verts.Count;
            float d=Mathf.Min(z,72)-7;
            float y=Mathf.Lerp(-1.06f-0.0068f*d*d,FloorAt(z),Mathf.InverseLerp(72,240,z));
            for(int s=-1;s<=1;s+=2)
            {
                verts.Add(new(s*3.12f,y,z));
                colors.Add(theme.mist.linear);
            }
            if(z>24) tris.AddRange(new[] { b-2,b-1,b,b-1,b+1,b });
        }
        var mesh = new Mesh { name = "Valley floor" };
        mesh.SetVertices(verts);
        mesh.SetColors(colors);
        mesh.SetTriangles(tris, 0);
        return mesh;
    }

    private static Mesh Footpaths()
    {
        var m = PropMesh.Moonlit();
        Color lip = new Color32(163, 160, 212, 255), stone = new Color32(61, 54, 88, 255);
        Color shadow = new Color32(28, 22, 48, 255);
        for (int side = -1; side <= 1; side += 2)
        {
            for (int z = 0; z < Length; z += 3)
            {
                void Band(float x, float y, float u, float v, Color c, float start = 0f, float end = 3f)
                {
                    float a = z + (side > 0 ? end : start), b = z + (side > 0 ? start : end);
                    m.Quad(new(x * side, y, a), new(x * side, y, b), new(u * side, v, b), new(u * side, v, a), c, c, 0);
                }
                Band(3.12f, -0.15f, 3.12f, 0.14f, shadow);
                Band(3.12f, 0.14f, 3.19f, 0.2f, lip);
                Band(3.19f, 0.2f, 3.23f, 0.2f, shadow, 0f, 2.96f);
                Band(3.23f, 0.2f, 3.26f, 0.2f, lip, 0f, 2.96f);
                Band(3.26f, 0.2f, 3.94f, 0.2f, stone, 0f, 2.96f);
                Band(3.19f, 0.2f, 3.94f, 0.2f, shadow, 2.96f, 3f);
                Band(3.94f, 0.2f, 4.02f, 0.13f, lip);
                Band(4.02f, 0.13f, 4.02f, -0.15f, shadow);
            }
            for (float z = side < 0 ? 1.5f : 4.5f; z < Length; z += 12f)
            {
                Lamp(m, LampX * side, z); // centred on the stone strip (3.26..3.94)
                m.at = Matrix4x4.TRS(new Vector3(3.59f * side, 0.208f, Mathf.Repeat(z + 6f, Length)),
                    Quaternion.identity, new Vector3(1f, 1f, 1.86f));
                Vector3 Arc(float a, float radius) => new(radius * Mathf.Sin(a) - 0.055f, 0f, 0.18f * Mathf.Cos(a));
                for (int i = 0; i < 10; i++)
                {
                    float a = Mathf.PI * i / 10, b = Mathf.PI * (i + 1) / 10;
                    m.Quad(Arc(a, 0.23f), Arc(b, 0.23f), Arc(b, 0.13f), Arc(a, 0.13f), Silver, Silver, 0.35f);
                }
            }
            m.at = Matrix4x4.identity;
        }
        return m.Build("Beveled footpaths");
    }

    internal const float LampX = 3.6f; // keep in sync with WallRushCauseway.shader
    internal const float FossilLampX = 3.52f; // exact visual centre between inner brick curb (3.19) and outer golden trim (3.85)

    private static void Lamp(PropMesh m, float x, float z)
    {
        m.Move(x, 0.2f, z);
        m.Lathe(6, Stone, Stone, 0, V(0.31f, 0), V(0.27f, 0.12f), V(0.16f, 0.17f), V(0.12f, 0.36f), V(0.27f, 0.47f));
        m.Lathe(6, Silver, Silver, 0.2f, V(0.27f, 0.47f), V(0.29f, 0.51f));
        m.Lathe(6, Flame, Ember, 1f, V(0.17f, 0.51f), V(0.21f, 0.95f));
        m.Lathe(6, Ink, Ink, 0, V(0.33f, 0.95f), V(0.21f, 1.04f), V(0.04f, 1.28f));
        m.Lathe(6, Silver, Silver, 0.24f, V(0.34f, 0.94f), V(0.34f, 0.98f));
        m.Lathe(5, Ice, Ice, 0.3f, V(0.036f, 1.24f), V(0.067f, 1.31f), V(0f, 1.42f));
        Matrix4x4 frame = m.at;
        for (int i = 0; i < 6; i++)
        {
            m.at = frame * Matrix4x4.Rotate(Quaternion.Euler(0, 60f * i, 0));
            m.Tube(4, 0.027f, 0.025f, Ink, Ink, 0, new(0.174f, 0.5f, 0f), new(0.224f, 0.965f, 0f));
            m.Tube(3, 0.014f, 0.008f, Silver, Silver, 0.23f, new(0.334f, 0.965f, 0f), new(0.21f, 1.06f, 0f), new(0.045f, 1.28f, 0f));
        }

    }

    private static Mesh LampHalos(float x, float y, float width, float height, float zOffset = -0.28f)
    {
        var vertices = new List<Vector3>();
        var colors = new List<Color>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        for (int side = -1; side <= 1; side += 2)
            for (float z = side < 0 ? 1.5f : 4.5f; z < Length; z += 12f)
            {
                Vector3 center = new(x * side, y, z + zOffset);
                Vector3 r = Vector3.right * width, u = Vector3.up * height;
                int i = vertices.Count;
                vertices.Add(center - r - u); vertices.Add(center - r + u);
                vertices.Add(center + r + u); vertices.Add(center + r - u);
                uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.one); uv.Add(Vector2.right);
                for (int j = 0; j < 4; j++) colors.Add(Color.white);
                triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
        var mesh = new Mesh { name = "Amber lantern halos" };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        return mesh;
    }

    private static Mesh TorchFlames(float x, float y, float width, float height, float zOffset)
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var colors = new List<Color>();
        var uv = new List<Vector2>();
        var triangles = new List<int>();
        int idx = 0;
        for (int side = -1; side <= 1; side += 2)
            for (float z = side < 0 ? 1.5f : 4.5f; z < Length; z += 12f)
            {
                Vector3 center = new(x * side, y, z + zOffset);
                Vector3 r = Vector3.right * width, u = Vector3.up * height;
                int i = vertices.Count;
                vertices.Add(center - r - u); vertices.Add(center - r + u);
                vertices.Add(center + r + u); vertices.Add(center + r - u);
                uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.one); uv.Add(Vector2.right);
                Color seed = new Color(Mathf.Repeat(idx * 0.371f + (side > 0 ? 0.5f : 0f), 1f), 1f, 1f, 1f);
                for (int j = 0; j < 4; j++) { colors.Add(seed); normals.Add(Vector3.back); }
                triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                idx++;
            }
        var mesh = new Mesh { name = "Pirate torch flames" };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetColors(colors);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(triangles, 0);
        return mesh;
    }

    // One bank of mist in front of the sprite ends. The entire envelope sits above the
    // ground and clears the slopes at its sides, so no cards slice through either hillside.
    private static Mesh ValleyMist(ThemeFx theme)
    {
        Color mist = theme.world == World.Sugar ? ThemeFx.RGB(0xffcfe6)
                   : theme.world == World.Hollow ? ThemeFx.RGB(0x46464a)
                   : theme.mist;
        float[] xs = { -28f, -20f, -16f, -13f, -10f, -8f, -5f, 0f, 5f, 8f, 10f, 13f, 16f, 20f, 28f };
        var verts = new List<Vector3>();
        var colors = new List<Color>();
        var tris = new List<int>();
        void Row(float z, float y, float alpha)
        {
            for (int i = 0; i < xs.Length; i++)
            {
                float x = xs[i], side = Mathf.SmoothStep(0, 1, (Mathf.Abs(x) - 6f) / 18f);
                float lift = Mathf.SmoothStep(0, 1, (Mathf.Abs(x) - 6f) / 14f);
                verts.Add(new(x, y + lift * (theme.world is World.Sugar or World.Hollow ? 3.0f : 6.8f), z));
                Color c = mist.linear;
                float edgeKeep = theme.world == World.Bloom ? Mathf.Lerp(1f, 0.72f, Mathf.InverseLerp(3.3f, 12f, Mathf.Abs(x)))
                               : theme.world is World.Sugar or World.Hollow ? Mathf.Lerp(1f, 0.78f, Mathf.InverseLerp(3.3f, 16f, Mathf.Abs(x)))
                               : theme.world == World.Cove  ? Mathf.Lerp(1f, 0.52f, Mathf.InverseLerp(3.3f, 12f, Mathf.Abs(x)))
                                                            : Mathf.Lerp(1f, 0.19f, Mathf.InverseLerp(3.3f, 7f, Mathf.Abs(x)));
                c.a = alpha * (1f - side) * edgeKeep;
                colors.Add(c);
                int b = verts.Count - 1, a = b - xs.Length;
                if (a < 0 || i == 0) continue;
                tris.Add(a - 1); tris.Add(a); tris.Add(b);
                tris.Add(a - 1); tris.Add(b); tris.Add(b - 1);
            }
        }
        if (theme.world == World.Orbit)
        {
            // Hide the far downward BankDrop bend of the flanking footpaths cleanly in dark cosmic mist (just like
            // Themes 1, 2, 6 & 7!) while stopping cleanly at the horizon so Group 386's black swirling road stub
            // emerges seamlessly from the end of the flat highway into the Black Hole!
            Row(-18f, -0.715f, 0f);
            Row(-6f,  -0.715f, 0.14f);
            Row( 5f,  -0.715f, 0.68f);
            Row(12f,  -0.715f, 0.98f);
            Row(17.5f,-0.32f,  0.64f);
            Row(19.5f, 0.58f,  0.16f);
            Row(20f,   1.65f,  0f);
        }
        else if (theme.world == World.Bloom)
        {
            // Seamless emerald-obsidian valley mist bridging the full horizon width so foreground terrain melts
            // smoothly into the glowing sanctuary huts & UFO landing zone (zero sharp horizon cutoff!)
            Row(-20f, -0.715f, 0f);
            Row(-8f,  -0.715f, 0.14f);
            Row( 4f,  -0.715f, 0.68f);
            Row(13f,  -0.715f, 0.98f);
            Row(18.5f,-0.25f,  0.86f);
            Row(20f,   0.78f,  0.42f);
            Row(20f,   2.15f,  0.10f);
            Row(20f,   3.35f,  0f);
        }
        else
        {
            Row(-20f, -0.715f, 0f);
            Row(-8f, -0.715f, 0.12f);
            Row(3f, -0.715f, 0.61f);
            Row(12f, -0.715f, 1f);
            if (theme.world == World.Cove)
            {
                // Lighter, lower horizon mist for Pirate Cove so Skull Cave & its shining doorway read crisply!
                Row(18f, -0.46f, 0.72f);
                Row(20f, 0.24f, 0.20f);
                Row(20f, 1.08f, 0.04f);
                Row(20f, 2.0f, 0f);
            }
            else if (theme.world == World.Fossil)
            {
                Row(18f, -0.35f, 0.91f);
                Row(20f, 0.61f, 0.38f);
                Row(20f, 1.84f, 0.12f);
                Row(20f, 3.4f, 0f);
            }
            else if (theme.world == World.Hollow)
            {
                // Seamless atmospheric Film-Noir cemetery mist floating smoothly over the curved horizon drop-off
                // into the Haunted Manor doorstep (ZERO vertical quad slicing into the ground plane!)
                Row(18.5f, -0.18f, 0.84f);
                Row(20.0f,  0.86f, 0.34f);
                Row(20.0f,  2.15f, 0.08f);
                Row(20.0f,  3.50f, 0f);
            }
            else if (theme.world == World.Sugar)
            {
                // Tiny soft ribbon of pinkish-white horizon mist gently softening ONLY the road/land join without hiding any bushes or the Heart Tree!
                Row(18f, -0.42f, 0.54f);
                Row(20f,  0.22f, 0.22f);
                Row(20f,  0.90f, 0.04f);
                Row(20f,  1.65f, 0f);
            }
            else
            {
                Row(18f, 1.51f, 1f);
                Row(20f, 2.68f, 0.46f);
                Row(20f, 3.8f, 0.17f);
                Row(20f, 6.4f, 0f);
            }
        }
        var mesh = new Mesh { name = "Mountain mist" };
        mesh.SetVertices(verts);
        mesh.SetColors(colors);
        mesh.SetTriangles(tris, 0);
        return mesh;
    }

    private static Mesh Observatory()
    {
        var m = PropMesh.Moonlit();
        for (int i = 0; i < 3; i++)
        {
            float r = 2.48f - i * 0.16f;
            m.Move(0, -0.16f + i * 0.32f, 0).Lathe(10, Stone, Stone, 0, V(r, 0), V(r, 0.26f), V(r - 0.06f, 0.32f), V(0, 0.32f));
            m.Lathe(10, Silver, Silver, 0.15f, V(r + 0.01f, 0.22f), V(r + 0.01f, 0.26f));
        }
        m.Move(0, 0.8f, -0.53f).Lathe(8, Ink, Ink, 0, V(0.85f, 0), V(0.52f, 0.27f), V(0.65f, 0.42f), V(0, 0.43f));
        m.Lathe(8, Ice, Ice, 0.8f, V(0.66f, 0.42f), V(0.66f, 0.49f), V(0, 0.5f));
        for (int d = -1; d <= 1; d += 2)
        {
            m.Move(1.72f * d, 0.8f, 0.38f);
            m.Lathe(8, Stone, Stone, 0, V(0.49f, 0), V(0.45f, 0.43f), V(0.3f, 0.68f), V(0.31f, 2.68f),
                V(0.51f, 2.9f), V(0.31f, 3.19f), V(0.22f, 4.39f), V(0.37f, 4.57f), V(0, 5.98f));
            m.Lathe(8, Silver, Silver, 0.36f, V(0.51f, 2.83f), V(0.51f, 2.93f));
            m.Lathe(8, Silver, Silver, 0.4f, V(0.38f, 4.5f), V(0.39f, 4.6f));
            m.Lathe(5, Ice, Ice, 1f, V(0.02f, 5.91f), V(0.087f, 6.03f), V(0f, 6.26f));
            m.Move(1.72f * d, 1.25f, 0.04f).Box(new(0.13f, 2.25f, 0.14f), Silver, Silver, 0.12f);
            m.Move(1.72f * d, 4.21f, 0.087f).Box(new(0.1f, 0.7f, 0.11f), Ice, Ice, 0.6f);
            m.at = Matrix4x4.identity;
            Vector3 Edge(float t) => new(1.72f * d * (1f - t * t), 3.6f + 2.53f * t, 0.38f);
            Vector3[] curve = new Vector3[10], bead = new Vector3[10];
            for (int i = 0; i < curve.Length; i++)
            {
                curve[i] = Edge(i / 9f);
                bead[i] = curve[i] - Vector3.forward * 0.194f;
            }
            m.Tube(6, 0.26f, 0.2f, Stone, Stone, 0, curve);
            m.Tube(4, 0.051f, 0.039f, Ice, Ice, 0.62f, bead);
            m.Tube(5, 0.14f, 0.06f, Iris, Iris, 0, new(d * 1.67f, 5.28f, 0.38f), new(d * 0.74f, 5.86f, 0.38f), new(0, 6.79f, 0.38f));
            m.Move(1.44f * d, 0.76f, -1.09f).Lathe(5, Stone, Stone, 0, V(0.29f, 0), V(0.16f, 0.33f), V(0.22f, 0.99f), V(0, 1.83f));
        }
        m.Move(0, 4.91f, 0.38f).Lathe(6, Silver, Silver, 0.48f, V(0, 0), V(0.18f, 0.46f), V(0.045f, 0.68f), V(0.03f, 1.8f), V(0, 2.54f));
        return m.Build("Pointed observatory arch");
    }

    private static Mesh Armillary()
    {
        var m = PropMesh.Moonlit();
        for (int i = 0; i < 3; i++)
        {
            float r = 1.23f - 0.14f * i;
            m.at = Matrix4x4.Rotate(Quaternion.Euler(i == 0 ? 90 : 30, i * 73f, i * 47f));
            Color metal = i == 0 ? Ice : Silver;
            m.Lathe(28, metal, metal, 0.85f, V(r, -0.04f), V(r + 0.036f, 0), V(r, 0.04f), V(r - 0.036f, 0), V(r, -0.04f));
            m.at *= Matrix4x4.Translate(new Vector3(r, 0, 0));
            m.Lathe(5, Ice, Ice, 1f, V(0, -0.15f), V(0.095f, 0), V(0, 0.15f));
        }
        return m.Build("Silver armillary");
    }
}
