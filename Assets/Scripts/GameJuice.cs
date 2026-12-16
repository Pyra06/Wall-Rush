using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// All world-space "game feel": scrolling road markings, speed lines, player glow/tilt/squash, wall trims,
/// bursts, camera kick and the pass/smash sounds. Purely cosmetic: it never changes score or collisions.
/// Added automatically by GameManager, builds everything in code (see FxFactory) and recolours itself per theme.
/// </summary>
public class GameJuice : MonoBehaviour
{
    public static GameJuice Instance { get; private set; }

    [Header("Player")]
    public float maxTilt = 22f;
    [Header("Camera")]
    public float speedFov = 5f;      // extra FOV at top speed
    public float rushFov = 7f;       // extra FOV during a rush
    public float deathShake = 0.45f;

    private const float TrackY = -0.985f;      // just above the Track sprite (y = -1)
    private const float DashSpacing = 6f;
    private const float TrackNear = -52f, TrackFar = 27f;

    private static readonly int PropDstBlend = Shader.PropertyToID("_DstBlend");
    private static readonly int PropFadeNear = Shader.PropertyToID("_FadeNear");
    private static readonly int PropFadeFar = Shader.PropertyToID("_FadeFar");
    private static readonly int PropCenter = Shader.PropertyToID("_Center"), PropWidth = Shader.PropertyToID("_Width"), PropRadius = Shader.PropertyToID("_Radius");

    /// <summary>Bright theme colour used for effects and HUD accents.</summary>
    public Color Accent { get; private set; } = Color.white;
    /// <summary>True for pale themes, where additive glow would be invisible.</summary>
    public bool IsLight { get; private set; }

    private GameManager gm;
    private FeverSystem fever;
    private Camera cam;
    private CameraFollow camFollow;
    private float baseFov;

    [Header("Player look")]
    [Tooltip("Auto = the style chosen for the theme in ThemeFx. Change it while playing to compare.")]
    public TrailStyle trailStyle = TrailStyle.Auto;
    public float outlineWidth = 0.13f;

    private Material softMat, trackMat, trimHoleMat, trimSolidMat, ringMat, glowMat, haloMat, trailMat, outlineMat, rimMat;
    private Mesh holeTrim, solidTrim;
    private Transform trackFx, glow, shadow, ring, halo;
    private ParticleSystem linesLeft, linesRight, motes, sparks, debrisSolid, debrisHole;
    private PlayerTrail trail;
    private SideWorld sides;
    private readonly DepthParallax parallax = new DepthParallax();
    private ThemeFx themeFx;
    private PlayerController controller;
    private Color outline;

    private Transform body;
    private Renderer bodyRenderer;
    private Vector3 bodyScale;
    private float bodyAge, beat;
    private float lastX, tilt, squash, squashVel, scroll, shake, fovKick, pulse;
    private int noteIndex, diamondIndex, smashCount;
    private float lastDiamondTime;
    private Coroutine ringRoutine;

    private void Awake()
    {
        Instance = this;
        gm = GetComponent<GameManager>();
        fever = GetComponent<FeverSystem>();
        controller = gm.player.GetComponent<PlayerController>();
        cam = Camera.main;
        if (cam != null)
        {
            baseFov = cam.fieldOfView;
            camFollow = cam.GetComponent<CameraFollow>();
        }
        Build();
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    #region Events from gameplay

    public void OnThemeChanged(Theme theme)
    {
        if (theme == null || theme.solidWallMaterial == null || theme.holeWallMaterial == null) return;

        Color solid = theme.solidWallMaterial.color, hole = theme.holeWallMaterial.color;
        IsLight = solid.grayscale > 0.5f;

        Color.RGBToHSV(hole, out float h, out float s, out _);
        Accent = Color.HSVToRGB(h, IsLight ? Mathf.Min(s, 0.25f) : Mathf.Clamp(s, 0.35f, 0.65f), 1f);

        float dst = IsLight ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.One;
        softMat.SetFloat(PropDstBlend, dst);
        trackMat.SetFloat(PropDstBlend, dst);
        ringMat.SetFloat(PropDstBlend, dst);
        glowMat.SetFloat(PropDstBlend, dst);
        haloMat.SetFloat(PropDstBlend, dst);
        trailMat.SetFloat(PropDstBlend, dst);

        trail.pale = IsLight;
        themeFx = ThemeFx.For(theme.themeID);
        ThemeSfx.Load(theme.themeID);
        sides.SetTheme(themeFx, Accent, IsLight);
        Transform holder = ThemeManager.Instance.themeBackgroundObject.transform;
        parallax.SetBackground(holder.childCount > 0 ? holder.GetChild(holder.childCount - 1) : null);

        // Dark themes get a white-hot outline; pale themes need a deep one to stand out from the road
        Color.RGBToHSV(hole, out float ph, out float ps, out _);
        outline = IsLight ? Color.HSVToRGB(ph, Mathf.Clamp(ps * 1.3f, 0.55f, 0.9f), 0.5f) : Color.Lerp(Accent, Color.white, 0.65f);
        rimMat.color = IsLight ? Color.white : Color.Lerp(Accent, Color.white, 0.55f);

        trackMat.color = WithAlpha(Accent, IsLight ? 0.6f : 0.35f);
        trimHoleMat.color = Color.Lerp(Accent, Color.white, 0.35f);
        trimSolidMat.color = IsLight ? Color.Lerp(solid, Color.white, 0.55f) : Color.Lerp(solid, Accent, 0.45f);

        SetColor(linesLeft, WithAlpha(Accent, 0.5f));
        SetColor(linesRight, WithAlpha(Accent, 0.5f));
        SetColor(motes, WithAlpha(Accent, 0.7f));
        SetColor(sparks, Color.Lerp(Accent, Color.white, 0.3f));

        debrisSolid.GetComponent<ParticleSystemRenderer>().sharedMaterial = theme.solidWallMaterial;
        debrisHole.GetComponent<ParticleSystemRenderer>().sharedMaterial = theme.holeWallMaterial;
    }

    public void OnRunStart()
    {
        noteIndex = smashCount = 0;
        lastX = gm.player.position.x;
        tilt = squash = squashVel = shake = fovKick = 0f;
    }

    public void OnRunEnd()
    {
        shake = 0f;
        body = null;
        trail.Hide();
    }

    public void OnWallPassed(bool closeCall)
    {
        Vector3 p = gm.player.position;
        Burst(sparks, p, closeCall ? 26 : 14);
        PlayRing(p, closeCall ? 4.2f : 3f);
        Punch(closeCall ? 5f : 3f);
        fovKick = closeCall ? 2.5f : 1.5f;

        ThemeSfx.Note(ThemeSfx.Pass, 0.75f, noteIndex);
        if (closeCall) ThemeSfx.Note(ThemeSfx.Close, 0.6f, noteIndex + 2);
        noteIndex = (noteIndex + 1) % (ThemeSfx.ScaleLength + 3); // linger on the top note, then start over
    }

    public void OnWallSmashed(Vector3 position)
    {
        Burst(debrisSolid, position + Vector3.forward * 0.5f, 34);
        Burst(debrisHole, position + Vector3.forward * 0.5f, 18);
        Burst(sparks, gm.player.position, 24);
        PlayRing(gm.player.position, 6f);
        shake = Mathf.Max(shake, 0.22f);
        fovKick = 3f;
        Punch(6f);
        ThemeSfx.Hit(ThemeSfx.Smash, 0.95f, 0.94f + Mathf.Min(smashCount++, 8) * 0.025f); // each smash a little higher
        ThemeSfx.Note(ThemeSfx.Pass, 0.45f, 2 + smashCount);
    }

    public void OnDiamond(Vector3 position)
    {
        Burst(sparks, position, 12);
        Punch(2f);
        diamondIndex = Time.time - lastDiamondTime < 0.6f ? diamondIndex + 1 : 0; // a row of diamonds plays a run
        lastDiamondTime = Time.time;
        ThemeSfx.Note(ThemeSfx.Diamond, 0.6f, 4 + diamondIndex % 7);
    }

    public void OnMorph()
    {
        Punch(7f);
        ThemeSfx.Hit(ThemeSfx.Morph, 0.5f, Random.Range(0.97f, 1.04f));
    }

    public void OnLaneMove() { ThemeSfx.Hit(ThemeSfx.Move, 0.45f, Random.Range(0.95f, 1.08f)); }

    public void OnDeath()
    {
        shake = deathShake;
        Burst(sparks, gm.player.position, 50);
        Burst(debrisHole, gm.player.position, 14);
        ThemeSfx.Hit(ThemeSfx.Death, 0.95f);
        noteIndex = 0;
    }

    public void OnRushStart()
    {
        smashCount = 0;
        ThemeSfx.Phrase(ThemeSfx.Rush, 0.85f);
        PlayRing(gm.player.position, 8f);
        Burst(sparks, gm.player.position, 50);
        fovKick = 6f;
    }

    public void OnRushEnd() { PlayRing(gm.player.position, 4f); }

    /// <summary>Adds a bright edge to a pooled wall segment (once) so walls read clearly on every theme.</summary>
    public void DecorateWall(GameObject segment, bool isHole)
    {
        if (segment.transform.Find("Trim") != null) return;

        GameObject go = NewMesh("Trim", segment.transform, isHole ? holeTrim : solidTrim, isHole ? trimHoleMat : trimSolidMat, 0);
        go.layer = segment.layer;
    }

    #endregion

    #region Per-frame motion

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        bool running = gm.gameRunning;
        bool rush = fever.Active;
        float speed = running ? gm.EffectiveSpeed : 5f;
        float speed01 = Mathf.InverseLerp(15f, 50f, speed);

        beat = BeatClock.Pulse;
        sides.Tick(speed, beat, rush);
        parallax.Tick(gm.player.position.x, cam, running ? speed01 : 0f, rush);
        trackMat.color = WithAlpha(Accent, (IsLight ? 0.55f : 0.32f) + beat * 0.3f);

        // Road: one static mesh, wrapped every DashSpacing units
        scroll = Mathf.Repeat(scroll + speed * dt, DashSpacing);
        trackFx.position = new Vector3(0f, TrackY, -scroll);

        float lines = running ? Mathf.Lerp(5f, 26f, speed01) + (rush ? 35f : 0f) : 0f;
        SetLines(linesLeft, lines, speed);
        SetLines(linesRight, lines, speed);

        Color glowColor = rush ? Color.HSVToRGB(Mathf.Repeat(Time.time * 0.8f, 1f), 0.55f, 1f) : Accent;
        glowMat.color = WithAlpha(glowColor, rush ? 0.75f : (IsLight ? 0.55f : 0.4f) + pulse * 0.35f);
        pulse = Mathf.MoveTowards(pulse, 0f, dt * 3f);

        AnimatePlayer(dt, running, rush, speed01, glowColor);
        AnimateCamera(running, rush, speed01);
    }

    private void AnimatePlayer(float dt, bool running, bool rush, float speed01, Color glowColor)
    {
        Transform p = gm.player;
        bool visible = running && p.gameObject.activeInHierarchy && p.childCount > 0;
        if (glow.gameObject.activeSelf != visible)
        {
            glow.gameObject.SetActive(visible);
            shadow.gameObject.SetActive(visible);
            halo.gameObject.SetActive(visible);
        }
        if (!visible) { body = null; trail.Hide(); return; }

        Transform current = p.GetChild(0);
        if (current != body)
        {
            body = current;
            bodyScale = body.localScale;
            bodyAge = 0f;
            bodyRenderer = body.GetComponent<Renderer>();
            bodyRenderer.sharedMaterials = new[] { bodyRenderer.sharedMaterial, outlineMat, rimMat };
            lastX = p.position.x;
        }

        float bob = Mathf.Sin(Time.time * 4f) * 0.05f;
        Vector3 pos = p.position;
        float s = 1f - bob * 2f;
        glow.position = new Vector3(pos.x, TrackY + 0.01f, pos.z);
        glow.localScale = Vector3.one * (2.6f + pulse * 1.2f) * s;
        shadow.position = new Vector3(pos.x, TrackY + 0.005f, pos.z);
        shadow.localScale = Vector3.one * 2.1f * s;
        halo.position = pos + new Vector3(0f, 0f, 0.7f);
        halo.localScale = Vector3.one * (3.6f + pulse * 0.8f + beat * 0.35f);
        haloMat.color = IsLight ? WithAlpha(outline, 0.3f) : WithAlpha(glowColor, rush ? 0.6f : 0.34f + beat * 0.1f);

        if (dt <= 0f) return; // paused

        // Outline, edge light and trail appear once the body has dissolved in, and go out on a crash
        bodyAge = gm.CrashPending ? 0f : bodyAge + dt;
        float shown = Mathf.Clamp01((bodyAge - 0.35f) * 4f);
        Bounds bounds = bodyRenderer.bounds;
        outlineMat.SetVector(PropCenter, bounds.center);
        outlineMat.SetFloat(PropWidth, outlineWidth * shown * (1f + beat * 0.25f + pulse * 0.3f));
        outlineMat.color = rush ? Color.Lerp(glowColor, Color.white, 0.35f) : outline;
        rimMat.SetVector(PropCenter, bounds.center);
        rimMat.SetFloat(PropRadius, Mathf.Max(0.2f, bounds.extents.x, bounds.extents.y));
        rimMat.color = WithAlpha(rimMat.color, 0.85f * shown);
        TrailStyle style = trailStyle != TrailStyle.Auto || themeFx == null ? trailStyle : themeFx.trail;
        trail.Draw(style, pos, controller.ShapeIndex, themeFx != null && themeFx.trailColor.a > 0f ? themeFx.trailColor : glowColor, shown, speed01, rush);

        // Lean into lane changes
        float vx = (pos.x - lastX) / dt;
        lastX = pos.x;
        tilt = Mathf.Lerp(tilt, Mathf.Clamp(-vx * 1.8f, -maxTilt, maxTilt), 1f - Mathf.Exp(-14f * dt));

        // Squash & stretch: a damped spring kicked by Punch()
        float step = Mathf.Min(dt, 1f / 30f);
        squashVel += (-420f * squash - 20f * squashVel) * step;
        squash += squashVel * step;
        float q = Mathf.Clamp(squash, -0.3f, 0.3f);

        // Only the visual body moves; the collider lives on the Player Holder and is untouched
        body.localScale = Vector3.Scale(bodyScale, new Vector3(1f + q, 1f - q * 0.8f, 1f + q * 0.5f));
        body.localRotation = Quaternion.Euler(0f, 0f, tilt);
        body.localPosition = new Vector3(0f, bob, 0f);
    }

    private void AnimateCamera(bool running, bool rush, float speed01)
    {
        if (cam == null) return;
        float udt = Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f;

        float target = baseFov + (running ? speed01 * speedFov + (rush ? rushFov : 0f) : 0f);
        fovKick = Mathf.MoveTowards(fovKick, 0f, udt * 14f);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, target + fovKick, 1f - Mathf.Exp(-7f * udt));

        // The background art only just fills the base view: grow it from the horizon as the view widens
        Transform bg = ThemeManager.Instance != null ? ThemeManager.Instance.themeBackgroundObject.transform : null;
        if (bg != null)
        {
            float widen = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(baseFov * 0.5f * Mathf.Deg2Rad);
            float s = Mathf.Max(1f, 1f + (widen - 1f) * 1.5f) * 1.03f;
            bg.localScale = new Vector3(s, s, 1f);
            bg.localPosition = new Vector3(0f, -1f * (1f - s), 0f); // keep y = -1 (road level) fixed
        }

        shake = Mathf.MoveTowards(shake, 0f, udt * 1.1f);
        if (camFollow != null)
            camFollow.ShakeOffset = shake > 0.001f && Time.timeScale > 0f ? (Vector3)(Random.insideUnitCircle * shake) : Vector3.zero;
    }

    #endregion

    #region Helpers

    private void Punch(float strength) { squashVel += strength; pulse = 1f; }

    private static Color WithAlpha(Color c, float a) { c.a = a; return c; }

    internal static void SetColor(ParticleSystem ps, Color c)
    {
        var main = ps.main;
        main.startColor = c;
    }

    private static void SetLines(ParticleSystem ps, float rate, float speed)
    {
        var emission = ps.emission;
        emission.rateOverTime = rate;
        var main = ps.main;
        main.startSpeed = 25f + speed * 1.3f;
    }

    private static void Burst(ParticleSystem ps, Vector3 position, int count)
    {
        ps.transform.position = position;
        ps.Emit(count);
    }

    private void PlayRing(Vector3 position, float size)
    {
        if (ringRoutine != null) StopCoroutine(ringRoutine);
        ringRoutine = StartCoroutine(RingRoutine(position, size));
    }

    private IEnumerator RingRoutine(Vector3 position, float size)
    {
        const float time = 0.4f;
        ring.gameObject.SetActive(true);
        ring.position = position;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            float k = t / time;
            ring.localScale = Vector3.one * Mathf.Lerp(1f, size, FxFactory.OutCubic(k));
            ringMat.color = WithAlpha(Color.Lerp(Accent, Color.white, 0.4f), (1f - k) * 0.9f);
            yield return null;
        }
        ring.gameObject.SetActive(false);
        ringRoutine = null;
    }

    #endregion

    #region Construction

    private void Build()
    {
        Shader fx = Resources.Load<Shader>("WallRushFx");
        Shader trim = Resources.Load<Shader>("WallRushTrim");
        Texture2D dot = FxFactory.SoftDot();

        softMat = new Material(fx) { mainTexture = dot };
        glowMat = new Material(fx) { mainTexture = dot };
        haloMat = new Material(fx) { mainTexture = dot };
        trailMat = new Material(fx);
        outlineMat = new Material(Resources.Load<Shader>("WallRushOutline"));
        rimMat = new Material(Resources.Load<Shader>("WallRushRimLight"));
        ringMat = new Material(fx) { mainTexture = FxFactory.Ring() };
        trackMat = new Material(fx);
        trackMat.SetFloat(PropFadeNear, 18f);
        trackMat.SetFloat(PropFadeFar, 68f);
        trimHoleMat = new Material(trim);
        trimSolidMat = new Material(trim);
        var shadowMat = new Material(fx) { mainTexture = dot, color = new Color(0f, 0f, 0f, 0.6f) };
        shadowMat.SetFloat(PropDstBlend, (float)BlendMode.OneMinusSrcAlpha);

        Transform root = new GameObject("GameJuice (runtime)").transform;

        // Sorting orders already used by the scene: Floor = 1, Track = 2, side objects = 3
        trackFx = NewMesh("RoadMarkings", root, BuildTrackMesh(), trackMat, 3).transform;
        Mesh flat = QuadMesh(Vector3.right * 0.5f, Vector3.forward * 0.5f);
        shadow = NewMesh("PlayerShadow", root, flat, shadowMat, 4).transform;
        glow = NewMesh("PlayerGlow", root, flat, glowMat, 5).transform;
        halo = NewMesh("PlayerHalo", root, QuadMesh(Vector3.right * 0.5f, Vector3.up * 0.5f), haloMat, 6).transform;
        halo.gameObject.SetActive(false);
        trail = new PlayerTrail(root, trailMat, 8);
        sides = new SideWorld(root, fx, dot);
        ring = NewMesh("Ring", root, QuadMesh(Vector3.right * 0.5f, Vector3.up * 0.5f), ringMat, 12).transform;
        shadow.gameObject.SetActive(false);
        glow.gameObject.SetActive(false);
        ring.gameObject.SetActive(false);

        // Wall trims are in wall-segment local space: segment scale 100,100,25 = 2 x 2 x 0.5 world units
        const float e = 0.0101f, w = 0.0008f, d = 0.0204f;
        Bounds Bar(float x0, float y0, float x1, float y1)
        {
            var b = new Bounds();
            b.SetMinMax(new Vector3(x0, y0, -d * 0.5f), new Vector3(x1, y1, d * 0.5f));
            return b;
        }
        holeTrim = FxFactory.Boxes("HoleTrim", Bar(-e, -e, e, -e + w), Bar(-e, e - w, e, e), Bar(-e, -e, -e + w, e), Bar(e - w, -e, e, e));
        // Segments are rotated 180 degrees on Z, so local -Y is the top edge
        solidTrim = FxFactory.Boxes("SolidTrim", Bar(-e, -e, e, -e + w * 0.7f));

        linesLeft = NewParticles("SpeedLinesL", root, softMat, 10, 120, 0.9f, 60f, 0.05f);
        linesRight = NewParticles("SpeedLinesR", root, softMat, 10, 120, 0.9f, 60f, 0.05f);
        SetupLines(linesLeft, -8.5f);
        SetupLines(linesRight, 8.5f);

        motes = NewParticles("Motes", root, softMat, 9, 60, 7f, 2.5f, 0.14f);
        motes.transform.SetPositionAndRotation(new Vector3(0f, 4f, -15f), Quaternion.Euler(0f, 180f, 0f));
        SetBox(motes, new Vector3(18f, 9f, 40f));
        var motesMain = motes.main;
        motesMain.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.22f);
        var motesEmission = motes.emission;
        motesEmission.rateOverTime = 7f;
        var noise = motes.noise;
        noise.enabled = true;
        noise.strength = 0.5f;
        noise.frequency = 0.3f;
        FadeInOut(motes);

        sparks = NewParticles("Sparks", root, softMat, 11, 250, 0.6f, 8f, 0.28f);
        var sparksMain = sparks.main;
        sparksMain.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f);
        sparksMain.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.38f);
        sparksMain.gravityModifier = 0.8f;
        var sparksShape = sparks.shape;
        sparksShape.shapeType = ParticleSystemShapeType.Sphere;
        sparksShape.radius = 0.5f;
        ShrinkOut(sparks);

        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Mesh cubeMesh = cube.GetComponent<MeshFilter>().sharedMesh;
        cube.SetActive(false); // Destroy is deferred: keep its collider out of the scene meanwhile
        Destroy(cube);
        debrisSolid = NewDebris("DebrisSolid", root, cubeMesh);
        debrisHole = NewDebris("DebrisHole", root, cubeMesh);
    }

    internal static GameObject NewMesh(string name, Transform parent, Mesh mesh, Material mat, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.sortingOrder = order;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }

    /// <summary>Dashes on the lane dividers (x = +-1) and lines on the track borders (x = +-3).</summary>
    private static Mesh BuildTrackMesh()
    {
        var verts = new List<Vector3>();
        var colors = new List<Color>();
        var tris = new List<int>();
        void Quad(float x, float halfWidth, float z0, float z1, float alpha)
        {
            int i = verts.Count;
            verts.Add(new Vector3(x - halfWidth, 0f, z0));
            verts.Add(new Vector3(x - halfWidth, 0f, z1));
            verts.Add(new Vector3(x + halfWidth, 0f, z1));
            verts.Add(new Vector3(x + halfWidth, 0f, z0));
            for (int k = 0; k < 4; k++) colors.Add(new Color(1f, 1f, 1f, alpha));
            tris.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }

        for (float z = TrackNear; z < TrackFar + DashSpacing; z += DashSpacing)
        {
            Quad(-1f, 0.04f, z, z + 2.4f, 1f);
            Quad(1f, 0.04f, z, z + 2.4f, 1f);
            Quad(-3.05f, 0.11f, z, z + 3f, 1f);
            Quad(3.05f, 0.11f, z, z + 3f, 1f);
            // Split per spacing so the distance fade (computed per vertex) stays smooth
            Quad(-3.05f, 0.03f, z, z + DashSpacing, 0.8f);
            Quad(3.05f, 0.03f, z, z + DashSpacing, 0.8f);
        }

        var mesh = new Mesh { name = "RoadMarkings" };
        mesh.SetVertices(verts);
        mesh.SetColors(colors);
        mesh.SetUVs(0, new Vector2[verts.Count]);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    internal static Mesh QuadMesh(Vector3 r, Vector3 u)
    {
        var mesh = new Mesh
        {
            vertices = new[] { -r - u, -r + u, r + u, r - u },
            uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
            colors = new[] { Color.white, Color.white, Color.white, Color.white },
            triangles = new[] { 0, 1, 2, 0, 2, 3 }
        };
        mesh.RecalculateBounds();
        return mesh;
    }

    internal static ParticleSystem NewParticles(string name, Transform root, Material mat, int order, int max, float life, float speed, float size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = max;
        main.startLifetime = life;
        main.startSpeed = speed;
        main.startSize = size;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.sortingOrder = order;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        return ps;
    }

    private static ParticleSystem NewDebris(string name, Transform root, Mesh mesh)
    {
        ParticleSystem ps = NewParticles(name, root, null, 0, 160, 0.9f, 10f, 0.3f);
        var main = ps.main;
        main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 16f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.5f);
        main.startRotation3D = true;
        main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.gravityModifier = 2.2f;
        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.separateAxes = true;
        rot.x = rot.y = rot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
        SetBox(ps, new Vector3(5.5f, 1.8f, 0.3f));
        var shape = ps.shape;
        shape.randomDirectionAmount = 0.6f;
        ShrinkOut(ps);

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = mesh;
        return ps;
    }

    private static void SetupLines(ParticleSystem ps, float x)
    {
        ps.transform.SetPositionAndRotation(new Vector3(x, 3.5f, 22f), Quaternion.Euler(0f, 180f, 0f));
        SetBox(ps, new Vector3(9f, 8f, 4f));
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.lengthScale = 1f;
        r.velocityScale = 0.045f;
        FadeInOut(ps);
    }

    internal static void SetBox(ParticleSystem ps, Vector3 size)
    {
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = size;
    }

    private static void ShrinkOut(ParticleSystem ps)
    {
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
    }

    internal static void FadeInOut(ParticleSystem ps)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
    }

    #endregion
}
