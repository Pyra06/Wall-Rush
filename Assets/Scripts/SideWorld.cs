using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Fills the area beside the road: a flowing surface, procedural props that pop up and move with the road,
/// ambient particles, and a light on the horizon that pulses with the music. Looks come from ThemeFx.
/// Purely visual. Created and driven by GameJuice.
/// </summary>
public class SideWorld
{
    private const float GroundY = -1.02f, SpawnZ = 24f, DespawnZ = -50f, Spacing = 5.5f;
    private const int PerSide = 14;

    private static readonly int PropScroll = Shader.PropertyToID("_Scroll"), PropT = Shader.PropertyToID("_T"), PropBeat = Shader.PropertyToID("_Beat"),
        PropColA = Shader.PropertyToID("_ColA"), PropColB = Shader.PropertyToID("_ColB"), PropColC = Shader.PropertyToID("_ColC"),
        PropMode = Shader.PropertyToID("_Mode"), PropWave = Shader.PropertyToID("_Wave"), PropSparkle = Shader.PropertyToID("_Sparkle"), PropFog = Shader.PropertyToID("_Fog");

    private class Item { public Transform t; public MeshFilter mf; public float size, phase, hover; public int side; }

    private readonly Material surfaceMat, propMat, horizonMat, particleMat, beamMat;
    private readonly Transform horizon;
    private readonly ParticleSystem ambient, beam;
    private readonly List<Item> items = new List<Item>();
    private ThemeFx fx;
    private Color horizonColor;
    private float scroll, time;
    private int nextProp;
    private bool light, wasRush;

    public SideWorld(Transform parent, Shader fxShader, Texture2D dot)
    {
        Transform root = new GameObject("SideWorld").transform;
        root.SetParent(parent, false);

        surfaceMat = new Material(Resources.Load<Shader>("WallRushSide")) { mainTexture = Resources.Load<Texture2D>("SideNoise") };
        propMat = new Material(Resources.Load<Shader>("WallRushProp"));
        horizonMat = new Material(fxShader) { mainTexture = dot };
        particleMat = new Material(fxShader) { mainTexture = dot };
        beamMat = new Material(fxShader) { mainTexture = dot };

        // Same sorting order as the Track sprite but an earlier render queue, so the road is always drawn over it
        GameJuice.NewMesh("Surface", root, BuildSurface(), surfaceMat, 2).transform.position = new Vector3(0f, GroundY, 0f);
        horizon = GameJuice.NewMesh("HorizonGlow", root, GameJuice.QuadMesh(Vector3.right * 0.5f, Vector3.up * 0.5f), horizonMat, 1).transform;

        for (int i = 0; i < PerSide * 2; i++)
        {
            GameObject go = GameJuice.NewMesh("Prop", root, null, propMat, 0);
            items.Add(new Item { t = go.transform, mf = go.GetComponent<MeshFilter>(), side = i < PerSide ? -1 : 1 });
        }

        ambient = GameJuice.NewParticles("Ambient", root, particleMat, 9, 160, 6f, 1f, 0.15f);
        beam = GameJuice.NewParticles("Beam", root, beamMat, 1, 60, 2.6f, 7f, 0.9f);
        beam.transform.SetPositionAndRotation(new Vector3(0f, 1f, 40f), Quaternion.Euler(-90f, 0f, 0f));
        GameJuice.SetBox(beam, new Vector3(9f, 4f, 1f));
        GameJuice.FadeInOut(beam);
    }

    public void SetTheme(ThemeFx theme, Color accent, bool isLight)
    {
        fx = theme;
        light = isLight;
        surfaceMat.SetColor(PropColA, fx.deep);
        surfaceMat.SetColor(PropColB, fx.surface);
        surfaceMat.SetColor(PropColC, fx.glow);
        surfaceMat.SetFloat(PropMode, (float)fx.side);
        surfaceMat.SetFloat(PropWave, fx.wave);
        surfaceMat.SetFloat(PropSparkle, fx.sparkle);
        Color fog = Color.Lerp(fx.deep, fx.surface, 0.5f);
        fog.a = isLight ? 0.45f : 0.6f;
        propMat.SetColor(PropFog, fog);

        horizonColor = fx.horizonColor.a > 0f ? fx.horizonColor : accent;
        horizon.position = new Vector3(0f, fx.horizonY, 60f);
        horizon.localScale = new Vector3(fx.horizonSize.x, fx.horizonSize.y, 1f);
        particleMat.SetFloat("_DstBlend", (float)(isLight ? BlendMode.OneMinusSrcAlpha : BlendMode.One));

        SetupAmbient();
        var beamEmission = beam.emission;
        beamEmission.rateOverTime = fx.beam ? 12f : 0f;
        beam.Clear();
        GameJuice.SetColor(beam, new Color(horizonColor.r, horizonColor.g, horizonColor.b, 0.5f));

        nextProp = 0;
        for (int i = 0; i < items.Count; i++)
        {
            Place(items[i], i);
            Vector3 p = items[i].t.position;
            items[i].t.position = new Vector3(p.x, p.y, SpawnZ - (i % PerSide) * Spacing - (items[i].side > 0 ? Spacing * 0.5f : 0f));
        }
    }

    public void Tick(float speed, float beat, bool rush)
    {
        if (fx == null) return;
        float dt = Time.deltaTime, move = speed * dt;
        scroll = Mathf.Repeat(scroll + move, 96f); // every texture tile divides 96
        time += dt * (rush ? 2.2f : 1f);

        surfaceMat.SetFloat(PropScroll, scroll);
        surfaceMat.SetFloat(PropT, time);
        surfaceMat.SetFloat(PropBeat, rush ? Mathf.Max(beat, 0.6f) : beat);
        propMat.SetFloat(PropBeat, rush ? Mathf.Max(beat, 0.7f) : beat);
        if (rush || wasRush)
            surfaceMat.SetColor(PropColC, rush ? Color.Lerp(fx.glow, Color.HSVToRGB(Mathf.Repeat(time * 0.35f, 1f), 0.6f, 1f), 0.75f) : fx.glow);
        wasRush = rush;

        Color h = horizonColor;
        h.a = fx.horizonGlow * (0.65f + beat * 0.5f) * (rush ? 1.5f : 1f);
        horizonMat.color = h;

        for (int i = 0; i < items.Count; i++)
        {
            Item it = items[i];
            Vector3 p = it.t.position;
            p.z -= move;
            if (p.z < DespawnZ)
            {
                Place(it, i);
                Vector3 q = it.t.position;
                p = new Vector3(q.x, q.y, p.z + PerSide * Spacing);
            }
            // Grow out of the ground on arrival, then bounce softly on the beat
            float grow = FxFactory.OutBack(Mathf.Clamp01((SpawnZ + 3f - p.z) / 12f), 1.2f);
            float bounce = beat * 0.07f;
            if (it.hover > 0f)
            {
                p.y = it.hover + Mathf.Sin(time * 1.6f + it.phase) * 0.35f;
                it.t.rotation = Quaternion.Euler(Mathf.Sin(time + it.phase) * 8f, time * 40f + it.phase * 60f, Mathf.Sin(time * 1.3f + it.phase) * 10f);
                bounce = 0f;
            }
            it.t.position = p;
            it.t.localScale = new Vector3(1f - bounce * 0.5f, 1f + bounce, 1f - bounce * 0.5f) * (grow * it.size);
        }
    }

    private void Place(Item it, int index)
    {
        bool hover = !string.IsNullOrEmpty(fx.floating) && index % 5 == 2;
        string prop = hover ? fx.floating : fx.props[nextProp++ % fx.props.Length];
        Color main = fx.propMain;
        if (nextProp % 3 == 1) // a slightly different hue now and then, so a row does not look copied
        {
            Color.RGBToHSV(main, out float h, out float s, out float v);
            main = Color.HSVToRGB(Mathf.Repeat(h + 0.035f, 1f), s, Mathf.Min(1f, v * 1.15f));
        }
        it.mf.sharedMesh = PropLibrary.Get(prop, main, fx.propGlow);
        it.hover = hover ? Random.Range(2.2f, 4.2f) : 0f;
        it.phase = Random.value * 6.28f;
        it.size = Random.Range(0.8f, 1.25f);
        float x = Random.Range(5f, 8f) + (Random.value < 0.35f ? Random.Range(1.5f, 5f) : 0f);
        it.t.position = new Vector3(it.side * x, hover ? it.hover : GroundY, SpawnZ);
        it.t.rotation = Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f);
    }

    private void SetupAmbient()
    {
        ambient.Clear();
        var main = ambient.main;
        var emission = ambient.emission;
        var noise = ambient.noise;
        noise.enabled = true;
        noise.frequency = 0.35f;
        GameJuice.FadeInOut(ambient);
        Color c = fx.ambientColor;
        c.a = light ? 0.85f : 0.75f;
        GameJuice.SetColor(ambient, c);

        void Setup(float rate, Vector3 pos, Vector3 box, Vector3 direction, float speedMin, float speedMax, float sizeMin, float sizeMax, float life, float wobble)
        {
            emission.rateOverTime = rate;
            ambient.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(direction, Mathf.Abs(direction.y) > 0.9f ? Vector3.forward : Vector3.up));
            GameJuice.SetBox(ambient, box);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startLifetime = life;
            noise.strength = wobble;
        }

        switch (fx.ambient)
        {
            case Ambient.Snow: Setup(26f, new Vector3(0f, 9f, -12f), new Vector3(22f, 44f, 1f), new Vector3(0.1f, -1f, -0.5f), 2.5f, 4.5f, 0.08f, 0.24f, 4f, 0.6f); break;
            case Ambient.Embers: Setup(16f, new Vector3(0f, -1f, -12f), new Vector3(22f, 40f, 1f), new Vector3(0f, 1f, -0.4f), 1.2f, 3f, 0.06f, 0.17f, 4f, 0.8f); break;
            case Ambient.Bubbles: Setup(18f, new Vector3(0f, -1.2f, -12f), new Vector3(22f, 40f, 1f), new Vector3(0f, 1f, -0.25f), 1.2f, 2.8f, 0.1f, 0.34f, 4.5f, 0.5f); break;
            case Ambient.Petals: Setup(14f, new Vector3(0f, 8f, -10f), new Vector3(20f, 40f, 1f), new Vector3(0.45f, -1f, -0.5f), 1.6f, 3f, 0.14f, 0.3f, 5f, 1.1f); break;
            case Ambient.Spores: Setup(14f, new Vector3(0f, -0.6f, -12f), new Vector3(24f, 44f, 1f), new Vector3(0f, 1f, -0.3f), 0.4f, 1.4f, 0.1f, 0.28f, 5.5f, 0.9f); break;
            case Ambient.Sand: Setup(22f, new Vector3(-9f, 0.6f, -10f), new Vector3(40f, 4f, 1f), new Vector3(1f, 0.08f, -0.5f), 6f, 10f, 0.05f, 0.13f, 2.6f, 0.8f); break;
            default: emission.rateOverTime = 0f; break;
        }
    }

    /// <summary>Two flat strips, finely divided near the road so the waves and the distance fade stay smooth.</summary>
    private static Mesh BuildSurface()
    {
        float[] xs = { 3.18f, 3.9f, 5f, 6.5f, 9f, 13f, 20f, 34f };
        const int rows = 50;
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int side = -1; side <= 1; side += 2)
        {
            int start = verts.Count;
            for (int r = 0; r <= rows; r++)
                foreach (float x in xs) verts.Add(new Vector3(side * x, 0f, Mathf.Lerp(-53f, 27f, r / (float)rows)));
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < xs.Length - 1; c++)
                {
                    int a = start + r * xs.Length + c, b = a + xs.Length;
                    tris.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
        }
        var mesh = new Mesh { name = "SideSurface" };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }
}
