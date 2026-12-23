using System.Collections;
using System.Collections.Generic;
using LeTai.Asset.TranslucentImage;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// All world-space "game feel": scrolling road markings, speed lines, player glow/tilt/squash, wall trims,
/// bursts, camera kick and the pass/smash sounds. Purely cosmetic: it never changes score or collisions.
/// Added automatically by GameManager, builds everything in code (see FxFactory) and recolours itself per theme.
/// </summary>
public class GameJuice : MonoBehaviour
{
    public enum CitadelWall { MatteSlate = 1, SilverCap, NightGlass, InsetPortal, AmethystSilver }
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

    /// <summary>Bright theme colour used for effects and HUD accents.</summary>
    public Color Accent { get; private set; } = Color.white;
    /// <summary>True for pale themes, where additive glow would be invisible.</summary>
    public bool IsLight { get; private set; }

    private GameManager gm;
    private FeverSystem fever;
    private Camera cam;
    private CameraFollow camFollow;
    private TranslucentImageSource blurSource;
    private TranslucentImage[] blurImages;
    private float baseFov;

    [Header("Player look")]
    [Tooltip("Auto keeps the current theme trail. Signature previews its new alternative. No choice is saved.")]
    public TrailStyle trailStyle = TrailStyle.Auto;
    [Tooltip("Theme 1 only. Change in Play mode to preview a different wall. No save data is written.")]
    public CitadelWall citadelWall = CitadelWall.AmethystSilver;

    private Material softMat, trackMat, ringMat, glowMat, haloMat, trailMat;
    private Material slate, opening, edgeLight;
    private Material champSlate, champOpening, champEdge;
    private CitadelWall appliedWall;
    private static readonly int WallStyle = Shader.PropertyToID("_WallStyle");
    private static readonly int GatePulse = Shader.PropertyToID("_GatePulse");
    private float gatePulse;
    private Mesh laneDividers;
    private readonly Dictionary<string, Mesh> gateTrims = new Dictionary<string, Mesh>();
    private Transform trackFx, glow, shadow, ring, halo;
    private ParticleSystem sparks, debrisSolid, debrisHole;
    private PlayerTrail trail;
    private PlayerFace face;
    private SideWorld sides;
    private readonly DepthParallax parallax = new DepthParallax();
    private ThemeFx themeFx;
    private bool Moonlit => themeFx != null && themeFx.world == World.Citadel;
    private PlayerController controller;

    private Transform body;
    private SkinnedMeshRenderer bodyRenderer;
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
            // Mobile GPU optimization: WallRush uses zero HDR post-processing or MSAA, so disabling them
            // cuts mobile framebuffer bandwidth in half and preserves native tile-based GPU fast paths.
            cam.allowHDR = false;
            cam.allowMSAA = false;
            blurSource = cam.GetComponent<TranslucentImageSource>();
            if (blurSource != null)
            {
                // Downsample 2 (1/4x1/4 res = 16x fewer blur pixels) + 24Hz cap looks identical for frosted UI
                blurSource.Downsample = 2;
                blurSource.MaxUpdateRate = 24f;
            }
        }
        Build();
    }

    private void Start()
    {
        // Cache every TranslucentImage once so LateUpdate can disable TranslucentImageSource completely
        // during active gameplay (avoids full-screen offscreen RenderTexture + Graphics.Blit every frame!).
        blurImages = FindObjectsByType<TranslucentImage>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        SyncBlurSource();
    }

    private void SyncBlurSource()
    {
        if (blurSource == null || blurImages == null) return;
        bool needed = false;
        for (int i = 0; i < blurImages.Length; i++)
        {
            TranslucentImage ti = blurImages[i];
            if (ti != null && ti.isActiveAndEnabled && ti.gameObject.activeInHierarchy && ti.color.a > 0.01f)
            {
                needed = true;
                break;
            }
        }
        if (blurSource.enabled != needed)
            blurSource.enabled = needed;
    }

    private void OnDestroy()
    {
        face?.Dispose();
        sides?.Dispose();
        parallax.Dispose();
        Destroy(slate);
        Destroy(opening);
        Destroy(edgeLight);
        Destroy(champSlate);
        Destroy(champOpening);
        Destroy(champEdge);
        Destroy(laneDividers);
        foreach (Mesh gate in gateTrims.Values) Destroy(gate);
        if (Instance == this) Instance = null;
    }

    #region Events from gameplay

    public void OnThemeChanged(Theme theme)
    {
        if (theme == null || theme.solidWallMaterial == null || theme.holeWallMaterial == null) return;

        themeFx = ThemeFx.For(theme.themeID);
        bool noir = themeFx.world == World.Hollow;
        Color solid = noir ? new Color(0.86f, 0.86f, 0.86f) : theme.solidWallMaterial.color;
        Color hole = noir ? new Color(0.96f, 0.96f, 0.96f) : theme.holeWallMaterial.color;
        IsLight = !noir && solid.grayscale > 0.5f;

        Color.RGBToHSV(hole, out float h, out float s, out _);
        Accent = noir ? new Color(0.96f, 0.96f, 0.96f) : Color.HSVToRGB(h, IsLight ? Mathf.Min(s, 0.25f) : Mathf.Clamp(s, 0.35f, 0.65f), 1f);

        float dst = IsLight ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.One;
        softMat.SetFloat(PropDstBlend, dst);
        trackMat.SetFloat(PropDstBlend, dst);
        ringMat.SetFloat(PropDstBlend, dst);
        glowMat.SetFloat(PropDstBlend, dst);
        haloMat.SetFloat(PropDstBlend, dst);
        trailMat.SetFloat(PropDstBlend, dst);

        trail.pale = IsLight;
        // Tint only the menu backdrop. The UI's existing fade, logo and input remain independent.
        gm.MainMenuUI.GetComponent<CanvasRenderer>().SetAlpha(0.75f); // light blur in every theme, the moving scene stays visible
        if (face == null) face = new PlayerFace();
        face.SetTheme(themeFx);
        if (slate == null)
        {
            // One set for the entire pool. Don't change the theme assets in Play mode.
            slate = new Material(Resources.Load<Shader>("WallRushGate"));
            opening = new Material(slate);
            opening.SetFloat("_Opening", 1f);
            edgeLight = new Material(opening);
            edgeLight.SetFloat("_Opening", 2f);
            edgeLight.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            edgeLight.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            edgeLight.SetFloat("_ZWrite", 0f);
            edgeLight.renderQueue = (int)RenderQueue.Transparent - 15;

            champSlate = new Material(slate);
            champSlate.SetFloat("_Champion", 1f);
            champOpening = new Material(opening);
            champOpening.SetFloat("_Champion", 1f);
            champEdge = new Material(edgeLight);
            champEdge.SetFloat("_Champion", 1f);
        }
        if (trackFx != null) trackFx.gameObject.SetActive(true);
        trackMat.SetFloat(PropFadeFar, 68f);
        Texture artwork = Resources.Load<Texture2D>(Moonlit ? "MoonGate" : "WorldGates");
        slate.mainTexture = opening.mainTexture = champSlate.mainTexture = champOpening.mainTexture = artwork;
        slate.color = solid;
        opening.color = hole;
        champSlate.color = new Color(1f, 0.78f, 0.24f);
        champOpening.color = new Color(1f, 0.86f, 0.36f);
        int index = (int)themeFx.world - 2;
        Vector4 tile = Moonlit ? new Vector4(1, 1, 0, 0)
            : new Vector4(0.5f, 0.25f, 0.5f * (index % 2), 0.75f - 0.25f * (index / 2));
        slate.SetVector("_Tile", tile);
        opening.SetVector("_Tile", tile);
        champSlate.SetVector("_Tile", tile);
        champOpening.SetVector("_Tile", tile);
        edgeLight.SetColor("_Light", Moonlit ? Color.clear : themeFx.trailColor);
        edgeLight.SetFloat("_Contrast", themeFx.Pale ? 1f : 0f);
        champEdge.SetColor("_Light", new Color(1f, 0.82f, 0.28f, 1f));
        champEdge.SetFloat("_Contrast", themeFx.Pale ? 1f : 0f);
        ApplyWallStyle();
        gatePulse = 0f;
        if (body != null) ApplyBodyStyle();
        ThemeSfx.Load(theme.themeID);
        sides.SetTheme(themeFx, IsLight);
        Transform holder = ThemeManager.Instance.themeBackgroundObject.transform;
        parallax.SetBackground(!Moonlit && holder.childCount > 0 ? holder.GetChild(holder.childCount - 1) : null, themeFx.world);

        SetColor(sparks, Color.Lerp(Accent, Color.white, 0.3f));

        debrisSolid.GetComponent<ParticleSystemRenderer>().sharedMaterial = noir ? slate : theme.solidWallMaterial;
        debrisHole.GetComponent<ParticleSystemRenderer>().sharedMaterial = noir ? opening : theme.holeWallMaterial;
    }

    public void OnRunStart()
    {
        sides.ResetAir();
        gatePulse = 0f;
        noteIndex = smashCount = 0;
        lastX = gm.player.position.x;
        tilt = squash = squashVel = shake = fovKick = 0f;
        entranceStart = Time.time;
    }

    // Run start: the body rises from below the bottom of the screen into its lane while the level begins.
    private const float EntranceTime = 1.4f;
    private static readonly Vector3 EntranceFrom = new Vector3(0f, -2.6f, -7f);
    private float entranceStart = -10f;

    public void OnRunEnd()
    {
        sides.ResetAir();
        gatePulse = 0f;
        fovKick = 0f;
        if (cam != null) cam.fieldOfView = baseFov;
        shake = 0f;
        body = null;
        trail.Hide();
    }

    public void OnWallPassed(bool closeCall)
    {
        sides.GatePulse();
        gatePulse = closeCall ? 1f : 0.7f;
        Vector3 p = gm.player.position;
        Burst(sparks, p, closeCall ? 14 : 8);
        PlayRing(p, closeCall ? 3.3f : 2.5f);
        Punch(closeCall ? 5f : 3f);
        fovKick = closeCall ? 2.5f : 1.5f;

        ThemeSfx.Note(ThemeSfx.Pass, 0.85f, noteIndex);
        if (closeCall) ThemeSfx.Note(ThemeSfx.Close, 0.78f, noteIndex + 2);
        noteIndex = (noteIndex + 1) % (ThemeSfx.ScaleLength + 3); // linger on the top note, then start over
    }

    public void OnWallSmashed(Vector3 position)
    {
        sides.GatePulse();
        Burst(debrisSolid, position + Vector3.forward * 0.5f, 34);
        Burst(debrisHole, position + Vector3.forward * 0.5f, 18);
        Burst(sparks, gm.player.position, 24);
        PlayRing(gm.player.position, 6f);
        shake = Mathf.Max(shake, 0.045f);
        fovKick = 3f;
        Punch(6f);
        ThemeSfx.Hit(ThemeSfx.Smash, 0.98f, 0.94f + Mathf.Min(smashCount++, 8) * 0.025f); // each smash a little higher
        ThemeSfx.Note(ThemeSfx.Pass, 0.55f, 2 + smashCount);
    }

    public void OnDiamond(Vector3 position)
    {
        Burst(sparks, position, 12);
        Punch(2f);
        diamondIndex = Time.time - lastDiamondTime < 0.6f ? diamondIndex + 1 : 0; // a row of diamonds plays a run
        lastDiamondTime = Time.time;
        ThemeSfx.Note(ThemeSfx.Diamond, 0.80f, 4 + diamondIndex % 7);
    }

    public void OnMorph()
    {
        Punch(7f);
        ThemeSfx.Hit(ThemeSfx.Morph, 0.72f, Random.Range(0.97f, 1.04f));
    }

    public void OnLaneMove() { ThemeSfx.Hit(ThemeSfx.Move, 0.68f, Random.Range(0.95f, 1.08f)); }

    public void OnDeath()
    {
        shake = deathShake;
        Burst(sparks, gm.player.position, 50);
        Burst(debrisHole, gm.player.position, 14);
        ThemeSfx.Hit(ThemeSfx.Death, 1.0f);
        ThemeSfx.LoopStop();
        noteIndex = 0;
    }

    public void OnRushStart()
    {
        smashCount = 0;
        ThemeSfx.Phrase(ThemeSfx.Rush, 0.92f);
        ThemeSfx.LoopStart(ThemeSfx.RushLoop, 0.62f);
        PlayRing(gm.player.position, 8f);
        Burst(sparks, gm.player.position, 50);
        fovKick = 6f;
    }

    public void OnRushEnd() { PlayRing(gm.player.position, 4f); ThemeSfx.LoopStop(); }

    private void ApplyWallStyle()
    {
        appliedWall = Moonlit ? citadelWall : CitadelWall.AmethystSilver;
        slate.SetFloat(WallStyle, (float)appliedWall);
        opening.SetFloat(WallStyle, (float)appliedWall);
        edgeLight.SetFloat(WallStyle, (float)appliedWall);
        if (champSlate != null)
        {
            champSlate.SetFloat(WallStyle, (float)appliedWall);
            champOpening.SetFloat(WallStyle, (float)appliedWall);
            champEdge.SetFloat(WallStyle, (float)appliedWall);
        }
    }

    /// <summary>Applies the Radiant Trophy-Gold "New Best" glowing gate materials while preserving the active theme's carved gate design.</summary>
    public void DecorateNewBestWall(GameObject wallHolder)
    {
        if (wallHolder == null || champSlate == null) return;
        foreach (Transform child in wallHolder.transform)
        {
            if (!child.TryGetComponent<MeshRenderer>(out var mr)) continue;
            Transform trim = child.Find("Trim");
            bool isHole = child.CompareTag("SquareWall") || child.CompareTag("TriangleWall") || child.CompareTag("PentagonWall");
            mr.sharedMaterial = isHole ? champOpening : champSlate;
            if (isHole && trim != null && trim.TryGetComponent<MeshRenderer>(out var trimMr))
                trimMr.sharedMaterial = champEdge;
        }
    }

    /// <summary>Refresh pooled wall visuals before GameManager applies any new-best override.</summary>
    public void DecorateWall(GameObject segment, bool isHole)
    {
        Transform trim = segment.transform.Find("Trim");
        segment.GetComponent<MeshRenderer>().sharedMaterial = isHole ? opening : slate;
        if (!isHole)
        {
            if (trim != null) trim.gameObject.SetActive(false);
            return;
        }
        if (!gateTrims.TryGetValue(segment.tag, out Mesh mesh))
        {
            mesh = MoonlitCauseway.GateTrim(segment.tag);
            gateTrims.Add(segment.tag, mesh);
        }
        if (trim != null)
        {
            trim.gameObject.SetActive(true);
            trim.GetComponent<MeshFilter>().sharedMesh = mesh;
            trim.GetComponent<MeshRenderer>().sharedMaterial = edgeLight;
            return;
        }
        GameObject go = NewMesh("Trim", segment.transform, mesh, edgeLight, 0);
        go.layer = segment.layer;
    }

    #endregion

    #region Per-frame motion

    private float runBlend;

    private void LateUpdate()
    {
        SyncBlurSource();

        float dt = Time.deltaTime;
        bool running = gm.gameRunning;
        bool rush = fever.Active;
        // The menu drifts at 5; ease the scenery into and out of run speed instead of jumping (about 1.2 s).
        runBlend = Mathf.MoveTowards(runBlend, running ? 1f : 0f, dt / 1.2f);
        float speed = Mathf.Lerp(5f, gm.EffectiveSpeed, runBlend * runBlend * (3f - 2f * runBlend));
        float speed01 = Mathf.InverseLerp(15f, 50f, speed);
        if (edgeLight != null)
        {
            if (Moonlit && appliedWall != citadelWall) ApplyWallStyle();
            gatePulse = Mathf.MoveTowards(gatePulse, 0f, dt * 3.25f);
            edgeLight.SetFloat(GatePulse, gatePulse);
            if (champEdge != null) champEdge.SetFloat(GatePulse, gatePulse);
        }

        beat = BeatClock.Pulse;
        sides.Tick(speed, rush, running && !gm.CrashPending);
        parallax.Tick(gm.player.position.x, cam, running ? speed01 : 0f, rush);
        trackMat.color = Moonlit ? new Color(0.76f, 0.69f, 1f, 0.21f + beat * 0.04f)
            : WithAlpha(IsLight ? themeFx.trailColor : Accent, (IsLight ? 0.44f : 0.25f) + beat * 0.05f);
        scroll = Mathf.Repeat(scroll + speed * dt, DashSpacing);
        trackFx.position = new Vector3(0f, TrackY, -scroll);

        Color glowColor = rush
            ? (themeFx != null && themeFx.world == World.Hollow ? Color.white : Color.HSVToRGB(Mathf.Repeat(Time.time * 0.8f, 1f), 0.55f, 1f))
            : Accent;
        glowMat.color = WithAlpha(glowColor, rush ? 0.75f : (IsLight ? 0.55f : 0.4f) + pulse * 0.35f);
        if (themeFx != null && !rush)
        {
            Color passColor = Color.Lerp(themeFx.trailColor, Moonlit ? new Color(0.79f, 0.83f, 1f) : themeFx.lamp, gatePulse);
            glowMat.color = WithAlpha(passColor, 0.25f + pulse * 0.16f + gatePulse * 0.35f);
        }
        pulse = Mathf.MoveTowards(pulse, 0f, dt * 3f);

        AnimatePlayer(dt, running, rush, speed01, glowColor);
        AnimateCamera(running, rush, speed01);
    }

    private static readonly int TopColorId = Shader.PropertyToID("_TopColor"), BottomColorId = Shader.PropertyToID("_BottomColor");
    private static readonly int EdgeColorId = Shader.PropertyToID("_Color"), EnergyColorId = Shader.PropertyToID("_EnergyColor");

    private void ApplyBodyStyle()
    {
        // Customize slot [0] via bodyRenderer.material FIRST so Unity instantiates the body material
        // before PlayerFace attaches its live overlay material into slot [1] (calling .material after
        // Attach would clone slot [1] into a detached copy that never receives _Edges or _Visibility).
        if (bodyRenderer != null && themeFx != null)
        {
            if (themeFx.world == World.Hollow)
            {
                Material mat = bodyRenderer.material;
                Color noirBody = ThemeFx.RGB(0x282828);
                if (mat.HasProperty(TopColorId)) mat.SetColor(TopColorId, noirBody);
                if (mat.HasProperty(BottomColorId)) mat.SetColor(BottomColorId, noirBody);
                if (mat.HasProperty(EdgeColorId)) mat.SetColor(EdgeColorId, Color.white);
                if (mat.HasProperty(EnergyColorId)) mat.SetColor(EnergyColorId, ThemeFx.RGB(0xe6e6e6));
            }
            else if (Moonlit || themeFx.world == World.Orbit)
            {
                Material mat = bodyRenderer.material; // the run's own instance, destroyed in StopGame
                if (mat.HasProperty(TopColorId) && mat.HasProperty(BottomColorId)) mat.SetColor(TopColorId, mat.GetColor(BottomColorId));
            }
        }
        face.Attach(bodyRenderer);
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
            bodyRenderer = body.GetComponent<SkinnedMeshRenderer>();
            ApplyBodyStyle();
            lastX = p.position.x;
        }

        float bob = Mathf.Sin(Time.time * 4f) * 0.05f;
        // Run-start entrance: glow, shadow, halo and trail travel with the rising body.
        float e = Mathf.Clamp01((Time.time - entranceStart) / EntranceTime);
        e = e * e * (3f - 2f * e); e = 1f - (1f - e) * (1f - e); // gentle start, soft landing
        Vector3 entrance = EntranceFrom * (1f - e);
        Vector3 pos = p.position + entrance;
        float s = (1f - bob * 2f) * e; // ground glow and shadow grow in as the body rises to the road
        glow.position = new Vector3(pos.x, TrackY + 0.01f, pos.z);
        glow.localScale = Vector3.one * (2.6f + pulse * 1.2f) * s;
        shadow.position = new Vector3(pos.x, TrackY + 0.005f, pos.z);
        shadow.localScale = Vector3.one * 2.1f * s;
        // Place PlayerHalo strictly behind the player's nose tip (+1.28f; max stretched mesh nose is +1.15f)
        // along the camera ray through the body center so the glow stays centered around the silhouette
        // while NEVER slicing across or tinting the character's body in any theme.
        const float HaloBehindNose = 1.28f;
        Vector3 bodyCenter = new Vector3(pos.x, pos.y + bob, pos.z);
        float rayScale = 1f;
        if (cam != null)
        {
            Vector3 camPos = cam.transform.position;
            float zPlayer = bodyCenter.z - camPos.z;
            if (zPlayer > 1.5f)
            {
                rayScale = (zPlayer + HaloBehindNose) / zPlayer;
                halo.position = camPos + (bodyCenter - camPos) * rayScale;
            }
            else
            {
                halo.position = bodyCenter + new Vector3(0f, 0f, HaloBehindNose);
            }
        }
        else
        {
            halo.position = bodyCenter + new Vector3(0f, 0f, HaloBehindNose);
        }
        halo.localScale = Vector3.one * ((3.6f + pulse * 0.8f + beat * 0.35f) * 0.78f * rayScale * e);
        haloMat.color = WithAlpha(rush ? glowColor : themeFx.trailColor,
            0.16f + beat * 0.045f);

        if (dt <= 0f) return; // paused

        // Outline, edge light and trail appear once the body has dissolved in, and go out on a crash
        bodyAge = gm.CrashPending ? 0f : bodyAge + dt;
        float shown = Mathf.Clamp01((bodyAge - 0.35f) * 4f);
        face.Draw(shown, rush || controller.IsImmortal);
        TrailStyle style = trailStyle == TrailStyle.Auto ? themeFx.trail : trailStyle;
        trail.Draw(style, themeFx.world, pos, controller.ShapeIndex,
            themeFx.trailColor.a > 0f ? themeFx.trailColor : glowColor, shown, speed01, rush);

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
        body.localPosition = new Vector3(0f, bob, 0f) + entrance;
    }

    private void AnimateCamera(bool running, bool rush, float speed01)
    {
        if (cam == null) return;
        float udt = Time.deltaTime;

        float target = baseFov + (running ? speed01 * speedFov + (rush ? rushFov : 0f) : 0f);
        if (running) target += 1.7f * speed01;
        fovKick = Mathf.MoveTowards(fovKick, 0f, udt * 14f);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, target + fovKick, 1f - Mathf.Exp(-7f * udt));

        // The background art only just fills the base view: grow it from the horizon as the view widens
        Transform bg = ThemeManager.Instance != null ? ThemeManager.Instance.themeBackgroundObject.transform : null;
        if (bg != null)
        {
            float widen = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(baseFov * 0.5f * Mathf.Deg2Rad);
            float s = Moonlit ? 1f : Mathf.Max(1f, 1f + (widen - 1f) * 1.5f) * 1.03f;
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

    /// <summary>A wall breaks out of the road: sparks and road debris across all three lanes.</summary>
    public void OnWallRise(Vector3 basePosition)
    {
        for (int lane = -1; lane <= 1; lane++)
        {
            Vector3 p = basePosition + new Vector3(lane * 2f, 0.1f, 0f);
            Burst(sparks, p, 6);
            Burst(debrisSolid, p, 5);
        }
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
            Color light = Color.Lerp(Accent, Color.white, 0.4f);
            if (gatePulse > 0f) light = Color.Lerp(light, Moonlit ? new Color(0.89f, 0.84f, 1f) : themeFx.lamp, gatePulse);
            ringMat.color = WithAlpha(light, (1f - k) * 0.69f);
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
        Texture2D dot = FxFactory.SoftDot();

        softMat = new Material(fx) { mainTexture = dot };
        glowMat = new Material(fx) { mainTexture = dot };
        haloMat = new Material(fx) { mainTexture = dot };
        trailMat = new Material(fx);
        ringMat = new Material(fx) { mainTexture = FxFactory.Ring() };
        trackMat = new Material(fx);
        trackMat.SetFloat(PropFadeNear, 18f);
        trackMat.SetFloat(PropFadeFar, 68f);
        var shadowMat = new Material(fx) { mainTexture = dot, color = new Color(0f, 0f, 0f, 0.6f) };
        shadowMat.SetFloat(PropDstBlend, (float)BlendMode.OneMinusSrcAlpha);

        Transform root = new GameObject("GameJuice (runtime)").transform;

        // Sorting orders already used by the scene: Floor = 1, Track = 2, side objects = 3
        laneDividers = BuildTrackMesh();
        trackFx = NewMesh("RoadMarkings", root, laneDividers, trackMat, 3).transform;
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
