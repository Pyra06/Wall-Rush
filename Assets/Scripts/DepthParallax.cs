using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Replaces BackgroundParallaxEffect at runtime. Works on every layer of the background prefab (several themes had only
/// one layer assigned): far layers stay with the camera, near layers slide against the player's movement, all of them
/// drift a little, and the near ones rush towards the camera with speed. Offsets are limited to the width of the art.
/// </summary>
public class DepthParallax
{
    private const float RoadY = -1f;

    private class Layer { public Transform t; public Vector3 basePos, baseScale; public float near, phase, halfWidth; }
    private struct SailingShip
    {
        public Transform t;
        public float startX, speed, yOffset, scale, bobPhase, bobAmp, rollAmp, ratio;
        public bool rightBound;
    }

    private readonly List<Layer> layers = new List<Layer>();
    private readonly List<SailingShip> coveShips = new List<SailingShip>();
    private Material orbitBlackHoleMat, coveMoonMat, coveCaveMat, coveIslandMat, sugarTreeMat, sugarMaskMat;
    private Material noirSkyMat, noirMoonMat, noirCloudMat, noirHillsMat, noirPinesMat, noirManorMat, noirTreesMat;
    private Sprite coveShipSprite;
    private float x, velocity, zoom;
    private World world;

    public void Dispose()
    {
        if (orbitBlackHoleMat != null)
        {
            Object.Destroy(orbitBlackHoleMat);
            orbitBlackHoleMat = null;
        }
        if (coveMoonMat != null)
        {
            Object.Destroy(coveMoonMat);
            coveMoonMat = null;
        }
        if (coveCaveMat != null)
        {
            Object.Destroy(coveCaveMat);
            coveCaveMat = null;
        }
        if (coveIslandMat != null)
        {
            Object.Destroy(coveIslandMat);
            coveIslandMat = null;
        }
        if (sugarTreeMat != null)
        {
            Object.Destroy(sugarTreeMat);
            sugarTreeMat = null;
        }
        if (sugarMaskMat != null)
        {
            Object.Destroy(sugarMaskMat);
            sugarMaskMat = null;
        }
        Material[] noirMats = { noirSkyMat, noirMoonMat, noirCloudMat, noirHillsMat, noirPinesMat, noirManorMat, noirTreesMat };
        for (int i = 0; i < noirMats.Length; i++)
            if (noirMats[i] != null) Object.Destroy(noirMats[i]);
        noirSkyMat = noirMoonMat = noirCloudMat = noirHillsMat = noirPinesMat = noirManorMat = noirTreesMat = null;
        foreach (var s in coveShips)
            if (s.t != null) Object.Destroy(s.t.gameObject);
        coveShips.Clear();
        if (coveShipSprite != null)
        {
            Object.Destroy(coveShipSprite);
            coveShipSprite = null;
        }
    }

    public void SetBackground(Transform background, World world)
    {
        this.world = world;
        x = velocity = zoom = 0;
        layers.Clear();
        Dispose();
        if (background == null) return;
        if (background.TryGetComponent<BackgroundParallaxEffect>(out var old)) old.enabled = false;

        foreach (SpriteRenderer sr in background.GetComponentsInChildren<SpriteRenderer>())
        {
            if (sr.name.StartsWith("Side_")) { sr.enabled = false; continue; } // static roadside art baked into Theme (6)
            layers.Add(new Layer
            {
                t = sr.transform, basePos = sr.transform.localPosition, baseScale = sr.transform.localScale,
                halfWidth = sr.sprite != null ? sr.bounds.extents.x : 0f
            });
        }
        layers.Sort((a, b) => b.basePos.z.CompareTo(a.basePos.z)); // farthest first
        for (int i = 0; i < layers.Count; i++)
        {
            layers[i].near = layers.Count > 1 ? i / (layers.Count - 1f) : 0f;
            layers[i].phase = i * 1.7f;
            // Preserve the prefab's far-to-near order as the FOV changes. Sprite-centre
            // distances alone can swap the Alpine sky and the sun behind its arch.
            var renderer = layers[i].t.GetComponent<SpriteRenderer>();
            renderer.sortingOrder = i - layers.Count + 1;
            if (world == World.Alpine)
            {
                // Crisp frosty winter tint on the winter layers only. The sky flakes (1), spring sky/sun (2),
                // green hills (5) and spring trees (7) inside the stone portal stay untouched.
                renderer.color = i switch
                {
                    0 => ThemeFx.RGB(0xc0d0e0),
                    3 => ThemeFx.RGB(0xdce8f4),
                    4 or 6 => ThemeFx.RGB(0xd6e4f2),
                    8 => ThemeFx.RGB(0xf0f6fc),
                    _ => renderer.color
                };
            }
            if (world == World.Orbit)
            {
                // Replace ONLY flat teal sky (0), stock clouds (1), and static clipart sticker clocks (2 = Asset 5@2x)
                // with our cosmic night sky & live working celestial clock!
                // Keep ALL FOUR original hero parallax layers:
                //   3 = Group 386 (swirling icy-cyan Black Hole + curved black swirling road exit stub)
                //   4 = Asset 10@2x (tall dark-blue bigger mountains)
                //   5 = Asset 3@2x (painted crimson-navy swirling boulders around the Black Hole!)
                //   6 = Asset 24@2x (foreground smaller red-edged dark mountains!)
                if (i is 0 or 1 or 2) renderer.enabled = false;
                else if (i == 3)
                {
                    renderer.color = new Color(0.92f, 0.97f, 1.00f, 1f);
                    Shader bhSpriteShader = Resources.Load<Shader>("WallRushBlackHoleSprite");
                    if (bhSpriteShader != null)
                    {
                        orbitBlackHoleMat = new Material(bhSpriteShader) { name = "Orbit black hole vortex sprite" };
                        renderer.sharedMaterial = orbitBlackHoleMat;
                    }
                }
                else if (i == 4) renderer.color = ThemeFx.RGB(0x5c7ca8);
                else if (i == 5) renderer.color = ThemeFx.RGB(0xf0e0e4);
                else if (i == 6) renderer.color = ThemeFx.RGB(0xf5e2e6);
            }
            // Keep the indices of replacement layers stable when hiding their painted counterparts.
            // Theme (5) Alien World: replace flat teal sky (0), static cartoon sticker starfield (1), and flat 2D UFO (6)
            // with our procedural cosmic alien sky (`WallRushAlienSky`: twinkling deep cosmos, ringed planet, crescent moon,
            // nebula, shooting stars & Aurora Borealis) and 3D Mothership! Keep ALL 5 signature world layers:
            //   2..4 = layered nocturnal alien jungle silhouettes, 5 = spiral sanctuary huts, 7 = exotic alien flora!
            if ((world == World.Reef && i is 3 or 6) || (world == World.Bloom && i is 0 or 1 or 6)
                || (world == World.Hollow && i is 2 or 3)
                || (world == World.Cove && i == 7))
                renderer.enabled = false;
            if (world == World.Cove)
            {
                Shader pirateShader = Resources.Load<Shader>("WallRushPirate");
                // Layer 0 (Asset 24@2x twilight sky) sits at sortingOrder -8, leaving sortingOrder -7 open for PirateFx's
                // living twinkling starfield strictly behind Layer 1 (7@2x Harvest Moon at sortingOrder -6)!
                if (i == 0) renderer.sortingOrder = -8;
                else if (i == 1 && pirateShader != null)
                {
                    coveMoonMat = new Material(pirateShader) { name = "Pirate clean Harvest Moon mask" };
                    coveMoonMat.SetFloat("_Mode", 6f);
                    coveMoonMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    coveMoonMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    renderer.sharedMaterial = coveMoonMat;
                }
                else if (i == 5 && pirateShader != null && renderer.sprite != null)
                {
                    // Keep ONLY the right island strip on Asset 31@2x (u >= 0.54) and extract the illustrated ship
                    // into a living 3-ship sailing pirate fleet cruising continuously across the twilight sea!
                    coveIslandMat = new Material(pirateShader) { name = "Pirate right island mask" };
                    coveIslandMat.SetFloat("_Mode", 8f);
                    coveIslandMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    coveIslandMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    renderer.sharedMaterial = coveIslandMat;

                    SpawnCoveFleet(layers[i], renderer);
                }
                else if (i == 6 && pirateShader != null)
                {
                    // Warm breathing golden treasure/firelight glow & subtle rays shining out of the Skull Cave doorway!
                    coveCaveMat = new Material(pirateShader) { name = "Pirate glowing Skull Cave doorway" };
                    coveCaveMat.SetFloat("_Mode", 7f);
                    coveCaveMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    coveCaveMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    renderer.sharedMaterial = coveCaveMat;
                }
            }
            if (world == World.Sugar)
            {
                Shader candyShader = Resources.Load<Shader>("WallRushCandy");
                if (i == 5 && candyShader != null)
                {
                    // Breathing pearl-rose fairy shimmer inside the Giant Heart Tree's doorway & canopy heart!
                    sugarTreeMat = new Material(candyShader) { name = "Candy glowing Giant Heart Tree" };
                    sugarTreeMat.SetFloat("_Mode", 2f);
                    sugarTreeMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    sugarTreeMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    renderer.sharedMaterial = sugarTreeMat;
                }
                else if (i == 6 && candyShader != null)
                {
                    // Strip static painted white sky dots from Layer1 1.png (replaced by CandyFx's live twinkling fairy glints!)
                    // while keeping 100% of the bottom pink cotton-candy clouds & twin foreground pink blossom trees intact.
                    sugarMaskMat = new Material(candyShader) { name = "Candy clean foreground clouds & trees mask" };
                    sugarMaskMat.SetFloat("_Mode", 1f);
                    sugarMaskMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    sugarMaskMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    renderer.sharedMaterial = sugarMaskMat;
                }
            }
            if (world == World.Hollow)
            {
                // Strict Pure Black-and-White Film Noir conversion on ALL 7 visible layers (restoring Layer1 gnarled framing trees!)
                Shader noirShader = Resources.Load<Shader>("WallRushNoir");
                if (noirShader != null)
                {
                    Material MakeNoir(string matName, float mode, float contrast = 1.25f, float bright = 1.0f)
                    {
                        var mat = new Material(noirShader) { name = matName };
                        mat.SetFloat("_Mode", mode);
                        mat.SetFloat("_Contrast", contrast);
                        mat.SetFloat("_Brightness", bright);
                        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                        return mat;
                    }
                    if (i == 0)
                    {
                        noirSkyMat = MakeNoir("Noir storm sky", 8f, 1.0f, 1.0f);
                        renderer.sharedMaterial = noirSkyMat;
                        renderer.sortingOrder = -9; // strictly behind distant storm lightning (-8), Moon (-7), and seamless storm clouds (-5)!
                    }
                    else if (i == 1)
                    {
                        noirMoonMat = MakeNoir("Noir bleached silver moon", 2f);
                        renderer.sharedMaterial = noirMoonMat;
                        renderer.sortingOrder = -7; // cleanly in front of sky & lightning, behind seamless full-sky drifting clouds (-5)!
                    }
                    else if (i == 4) { noirHillsMat = MakeNoir("Noir ash forest hills", 1f, 0.74f, 0.68f); renderer.sharedMaterial = noirHillsMat; }
                    else if (i == 5) { noirPinesMat = MakeNoir("Noir dead pine ridge", 1f, 0.92f, 0.40f); renderer.sharedMaterial = noirPinesMat; }
                    else if (i == 6) { noirManorMat = MakeNoir("Noir haunted Victorian manor", 3f); renderer.sharedMaterial = noirManorMat; }
                    else if (i == 7) { noirTreesMat = MakeNoir("Noir flanking dead trees", 1f, 1.15f, 0.16f); renderer.sharedMaterial = noirTreesMat; }
                }
            }
            if (world == World.Bloom)
            {
                // Crisp luminous emerald-lit atmospheric grading so the ancient spiral sanctuary huts (5) and exotic
                // alien palms (7) read with unmistakable clarity behind the Mothership!
                renderer.color = i switch
                {
                    2 or 3 or 4 => ThemeFx.RGB(0x5c968a),
                    5 => ThemeFx.RGB(0xc4f6dc),
                    7 => ThemeFx.RGB(0x9ee0c2),
                    _ => renderer.color
                };
            }
        }
    }

    public void Tick(float playerX, Camera cam, float speed01, bool rush)
    {
        float dt = Time.deltaTime;
        if (layers.Count == 0 || cam == null || dt <= 0f) return;

        x = Mathf.SmoothDamp(x, playerX, ref velocity, 0.28f);
        zoom = Mathf.Lerp(zoom, speed01 * 0.05f + (rush ? 0.1f : 0f), 1f - Mathf.Exp(-2.5f * dt));
        float tanHalfWidth = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * cam.aspect, time = Time.time;
        Vector3 camPos = cam.transform.position;

        for (int index = 0; index < layers.Count; index++)
        {
            Layer l = layers[index];
            if (l.t == null) continue;
            float s = 1f + l.near * zoom;
            float widthOverride = -1f;
            float offset = x * Mathf.Lerp(1.8f, -1.3f, l.near) + Mathf.Sin(time * 0.33f + l.phase) * Mathf.Lerp(0.8f, 0.18f, l.near);
            float rise = 0f;
            // Back to front, excluding the legacy side sprites. The focal art sits below the meter.
            switch (world, index)
            {
                case (World.Alpine, 2):
                    // Spring sky & sun inside the portal: stays cleanly aligned behind the stone arch opening.
                    s = 1.04f + zoom * 0.45f;
                    offset = -x * 0.20f;
                    break;
                case (World.Alpine, 3):
                    offset = x * 0.35f + 6f * Mathf.Sin(time * 0.14f);
                    break;
                case (World.Alpine, 4):
                    // Far flanking painted snowy peaks: calm grounded alpine depth.
                    offset = x * 0.22f;
                    break;
                case (World.Alpine, 5):
                    // Distant green spring hills seen through the portal opening.
                    s = 1f + zoom * 0.35f;
                    offset = -x * 0.10f;
                    break;
                case (World.Alpine, 6):
                    // Nearer flanking painted snowy mountains.
                    offset = -x * 0.18f;
                    break;
                case (World.Alpine, 7):
                    // Spring trees & sunlit path framed right inside the stone gateway.
                    s = 1f + zoom * 0.40f;
                    offset = -x * 0.16f;
                    break;
                case (World.Alpine, 8):
                    // Monumental center stone portal arch: anchored firmly to the end of the road (no wild lane swing).
                    s = 1f + zoom * 0.45f;
                    offset = -x * 0.22f;
                    break;
                case (World.Fossil, 1): offset += 8 * Mathf.Sin(time * 0.17f); break;
                case (World.Cove, 5): offset *= 0.45f; break; // stationary right-side island strip (ships now sail freely in SpawnCoveFleet!)
                case (World.Cove, 6): s = 0.82f; rise = -1.08f; break;
                case (World.Orbit, 0):
                    offset = x * 0.08f;
                    break;
                case (World.Orbit, 3):
                    // Full-size swirling icy-cyan Black Hole vortex (Group 386): welded FLUSH onto the end of the highway!
                    // At s=1.20, rise=+0.55, and unclamped offset aligning u=0.469 to x=0, the black curved swirling road
                    // exit stub sits cleanly ABOVE the horizon mist line, swirling straight out of our highway into the Black Hole!
                    s = (1.20f + zoom * 0.34f) * (1f + 0.008f * Mathf.Sin(time * 1.15f));
                    offset = (2.077f * s - l.basePos.x) - x * 0.18f;
                    rise = 0.55f;
                    l.t.localRotation = Quaternion.identity;
                    break;
                case (World.Orbit, 4):
                {
                    // Full-size tall dark-blue bigger mountains (Asset 10@2x): aspect-adaptive width so peaks frame both
                    // portrait gameplay and wide shop preview cleanly, with base rooted deep behind red mountains (ZERO gap!)
                    float wideScale = Mathf.Lerp(1.0f, 1.48f, Mathf.InverseLerp(0.56f, 1.70f, cam.aspect));
                    s = 1.32f + zoom * 0.28f;
                    widthOverride = (0.96f + zoom * 0.20f) * wideScale;
                    offset = -x * 0.22f;
                    rise = -4.2f;
                    break;
                }
                case (World.Orbit, 5):
                {
                    // User's painted two-tone crimson & dark-navy swirling boulders (Asset 3@2x):
                    // Unclamped so they react briskly to left/right plane movement (-0.48*x), orbit elliptically,
                    // rotate with torsional pull, and breathe subtly under the Black Hole's tidal gravity!
                    float breath = 1f + 0.036f * Mathf.Sin(time * 1.35f + 0.6f);
                    float tidalStretch = 1f + 0.028f * Mathf.Cos(time * 1.15f);
                    s = (1.08f + zoom * 0.36f) * breath;
                    widthOverride = s * tidalStretch;
                    offset = -x * 0.48f + 0.95f * Mathf.Sin(time * 0.68f);
                    rise = -0.35f + 0.62f * Mathf.Cos(time * 0.74f);
                    l.t.localRotation = Quaternion.Euler(0f, 0f, 8.5f * Mathf.Sin(time * 0.56f));
                    break;
                }
                case (World.Orbit, 6):
                {
                    // Foreground smaller RED-edged dark mountains (Asset 24@2x): compact horizontal width in portrait (0.70)
                    // brings the BIG bold red mountain peaks directly inside the phone screen on both left & right sides
                    // right in front of the tall blue mountains, scaling smoothly out to 1.04 on wide shop preview — ZERO gap!
                    float wideScale = Mathf.Lerp(1.0f, 1.50f, Mathf.InverseLerp(0.56f, 1.70f, cam.aspect));
                    s = 1.66f + zoom * 0.28f;
                    widthOverride = (0.70f + zoom * 0.18f) * wideScale;
                    offset = -l.basePos.x - x * 0.26f;
                    rise = -1.25f;
                    break;
                }
                case (World.Bloom, 0):
                    // Stretch deep cosmic teal sky gradient cleanly below the far horizon so wide shop view has ZERO white edge gap!
                    rise = -48f;
                    s = 1.72f;
                    break;
                case (World.Bloom, 1):
                    // Starfield: slow hypnotic cosmic drift
                    s = 1.18f;
                    offset = x * 0.14f + 4.5f * Mathf.Sin(time * 0.08f);
                    break;
                case (World.Bloom, 2):
                case (World.Bloom, 3):
                case (World.Bloom, 4):
                {
                    // Layered nocturnal alien jungle silhouettes: aspect-adaptive width fills wide shop horizon with ZERO gap
                    float wideScale = Mathf.Lerp(1.0f, 1.56f, Mathf.InverseLerp(0.56f, 1.70f, cam.aspect));
                    s = 1.16f + zoom * 0.18f;
                    widthOverride = s * wideScale;
                    offset = x * Mathf.Lerp(0.28f, -0.14f, (index - 2) / 2f);
                    rise = -7.5f;
                    break;
                }
                case (World.Bloom, 5):
                {
                    // Restored Layer_6@2x (spiral-carved ancient alien sanctuary huts clearly visible flanking the Mothership!)
                    float wideScale = Mathf.Lerp(1.0f, 1.34f, Mathf.InverseLerp(0.56f, 1.70f, cam.aspect));
                    s = 1.20f + zoom * 0.28f;
                    widthOverride = (0.98f + zoom * 0.20f) * wideScale;
                    offset = -x * 0.22f;
                    rise = -2.0f;
                    break;
                }
                case (World.Bloom, 7):
                {
                    // Restored Layer_8@2x (exotic emerald fan-leaf alien palm & twisting turquoise tentacle tree + ferns):
                    // Framed cleanly on the outer flanks so both the ancient huts and 3D Mothership stay crystal clear!
                    float wideScale = Mathf.Lerp(1.0f, 1.38f, Mathf.InverseLerp(0.56f, 1.70f, cam.aspect));
                    s = 1.04f + zoom * 0.30f;
                    widthOverride = (1.18f + zoom * 0.22f) * wideScale;
                    offset = -x * 0.30f;
                    rise = -4.6f;
                    break;
                }
                case (World.Reef, 1): offset += 9f * Mathf.Sin(time * 0.4f); break;
                case (World.Fossil, 6): s = 0.64f; rise = -2.04f; break;
                case (World.Sugar, 1):
                    // Dreamy pastel sky clouds drifting softly across the pink horizon
                    offset = x * 0.22f + 4.8f * Mathf.Sin(time * 0.14f);
                    break;
                case (World.Sugar, 2):
                    // Floating crystal-pink diamond islands bobbing gently in the pastel sky
                    offset = x * 0.12f;
                    rise = 0.65f * Mathf.Sin(time * 0.72f + 0.8f);
                    break;
                case (World.Sugar, 3):
                    // Rolling misty cotton-candy hills anchored deeply behind all trees & horizon fog
                    s = 1.06f + zoom * 0.14f;
                    offset = -x * 0.10f;
                    rise = -3.0f;
                    break;
                case (World.Sugar, 4):
                    // Twin mid-ground pink blossom trees + center bush ridge: rooted firmly below Layer1 & Layer2 bushes (ZERO floating roots!)
                    s = 1.04f + zoom * 0.18f;
                    offset = -x * 0.16f;
                    rise = -4.2f;
                    break;
                case (World.Sugar, 5):
                    // Hero Giant Heart Tree + flanking bushes sunk cleanly into the whitish-pink horizon fog (ZERO floating gap!)
                    s = 1.06f + zoom * 0.22f;
                    offset = -x * 0.22f;
                    rise = -3.2f;
                    break;
                case (World.Sugar, 6):
                    // Foreground scalloped pink bushes & twin blossom trees emerging smoothly out of the whitish-pink horizon fog (ZERO straight cutoff!)
                    s = 1.06f + zoom * 0.24f;
                    offset = -x * 0.28f;
                    rise = -1.6f;
                    break;
                case (World.Hollow, 1):
                    // Colossal Bleached Silver-White Cratered Full Moon centred ominously right behind the Haunted Manor spire!
                    s = 1.18f + zoom * 0.14f;
                    offset = -22.5f + x * 0.08f;
                    rise = -4.2f;
                    break;
                case (World.Hollow, 2):
                    // Continuously UV-scrolling dual-layer storm clouds (Mode 9) gliding seamlessly across the Moon & storm sky!
                    s = 1.14f;
                    offset = x * 0.24f;
                    break;
                case (World.Hollow, 4):
                    // Distant misty monochrome cemetery forest hills rooted smoothly behind the dead pines
                    s = 1.06f + zoom * 0.14f;
                    offset = -x * 0.10f;
                    rise = -2.2f;
                    break;
                case (World.Hollow, 5):
                    // Dark silhouetted dead pine forest ridge framing the Haunted Manor
                    s = 1.08f + zoom * 0.18f;
                    offset = -x * 0.16f;
                    rise = -2.6f;
                    break;
                case (World.Hollow, 6):
                    // Hero Crooked Victorian Haunted Manor grounded firmly in eerie low ground mist, towering before the Full Moon!
                    s = 0.94f + zoom * 0.22f;
                    offset = -x * 0.22f;
                    rise = -2.4f;
                    break;
                case (World.Hollow, 7):
                {
                    // Restored Layer1.png: Twin pitch-black gnarled moss-draped dead trees framing both flanks without hiding the Manor!
                    float wideScale = Mathf.Lerp(1.0f, 1.38f, Mathf.InverseLerp(0.56f, 1.70f, cam.aspect));
                    s = 1.02f + zoom * 0.26f;
                    widthOverride = (1.14f + zoom * 0.20f) * wideScale;
                    offset = -x * 0.30f;
                    rise = -2.6f;
                    break;
                }
            }

            // Only stretch the far gradient, not the silhouettes, in the wide shop composition.
            float distance = l.t.parent.TransformPoint(l.basePos).z - camPos.z;
            float view = tanHalfWidth * distance;
            bool sky = index == 0 || (world == World.Orbit && index == 1);
            float width = widthOverride > 0f ? widthOverride : (sky ? Mathf.Max(s, 1.26f * view / Mathf.Max(l.halfWidth, 1)) : s);
            float slack = Mathf.Max(0f, l.halfWidth * width - view);
            if (!(world == World.Orbit && (index == 3 || index == 5)))
                offset = Mathf.Clamp(offset, camPos.x - slack - l.basePos.x, camPos.x + slack - l.basePos.x);
            float ground = RoadY - l.t.parent.localPosition.y; // keep the road level still while zooming
            Vector3 authored = new(l.basePos.x + offset, ground + (l.basePos.y - ground) * s + rise, l.basePos.z);
            // Move the illustrations behind the solid skyline along the same camera rays.
            // Compute their original parallax first so the image composition never changes.
            float ratio = (934f - index * 5f) / distance;
            Vector3 eye = l.t.parent.InverseTransformPoint(camPos);
            l.t.localPosition = eye + (authored - eye) * ratio;
            l.t.localScale = new(l.baseScale.x * width * ratio, l.baseScale.y * s * ratio, l.baseScale.z);
        }

        if (world == World.Cove && coveShips.Count > 0 && layers.Count > 5)
            TickCoveFleet(camPos, time);
        if (sugarTreeMat != null)
            sugarTreeMat.SetFloat("_Beat", BeatClock.Pulse);
        if (noirManorMat != null)
            noirManorMat.SetFloat("_Beat", BeatClock.Pulse);
    }

    private void SpawnCoveFleet(Layer shipLayer, SpriteRenderer srcRenderer)
    {
        Sprite src = srcRenderer.sprite;
        Texture2D tex = src.texture;
        // Exact normalized ship + water reflection bounds measured on Asset 31@2x (5881x2000 -> u: 0.296..0.422, v: 0.158..0.608)
        float rx = tex.width * 0.296f, ry = tex.height * 0.158f;
        float rw = tex.width * 0.126f, rh = tex.height * 0.450f;
        // Preserve exact physical sprite scale even if Unity downscaled the texture from source dimensions!
        float ppu = src.pixelsPerUnit * (tex.width / Mathf.Max(1f, src.rect.width));
        // Pivot DEAD-ON the ocean waterline (v_water = 0.254 inside full sprite -> (0.254 - 0.158)/0.450 = 0.213 of sliced height!)
        // so scaling ships of different sizes NEVER lifts their hulls up into the sky!
        coveShipSprite = Sprite.Create(tex, new Rect(rx, ry, rw, rh), new Vector2(0.5f, 0.213f), ppu, 0, SpriteMeshType.FullRect);
        coveShipSprite.name = "ExtractedPirateShip";

        float origH = src.bounds.size.y * shipLayer.baseScale.y;
        // Exact waterline Y anchored firmly IN the dark blue sea water (v = 0.252 -> -0.248 * origH below sprite center!)
        float waterY = -0.248f * origH;

        var specs = new (string name, float startX, float speed, float yOff, float scale, int sortOrder, Color tint, float bobAmp, float rollAmp, bool rightBound)[]
        {
            ("Sailing Galleon",  -16f,  2.55f, waterY,                  0.92f, -2, Color.white,                            0.14f, 1.8f, true),
            ("Corsair Brig",      26f, -1.75f, waterY + 0.008f * origH, 0.68f, -3, new Color(0.86f, 0.80f, 0.94f, 0.96f),  0.10f, 1.4f, false),
        };

        for (int k = 0; k < specs.Length; k++)
        {
            var sp = specs[k];
            var go = new GameObject(sp.name);
            go.transform.SetParent(shipLayer.t.parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = coveShipSprite;
            sr.sortingOrder = sp.sortOrder;
            sr.flipX = !sp.rightBound;
            sr.color = sp.tint;
            coveShips.Add(new SailingShip
            {
                t = go.transform,
                startX = sp.startX,
                speed = sp.speed,
                yOffset = sp.yOff,
                scale = sp.scale,
                bobPhase = k * 2.35f,
                bobAmp = sp.bobAmp,
                rollAmp = sp.rollAmp,
                ratio = 909f - k * 2f,
                rightBound = sp.rightBound
            });
        }
    }

    private void TickCoveFleet(Vector3 camPos, float time)
    {
        Layer l = layers[5];
        if (l.t == null) return;
        float distance = l.t.parent.TransformPoint(l.basePos).z - camPos.z;
        // ZERO lane-swipe parallax & ZERO speed zoom: lock horizontal eye to X=0 so the ships simply swim calmly across the ocean!
        Vector3 eye = l.t.parent.InverseTransformPoint(new Vector3(0f, camPos.y, camPos.z));
        const float span = 124f;

        for (int k = 0; k < coveShips.Count; k++)
        {
            SailingShip sh = coveShips[k];
            if (sh.t == null) continue;
            float patrolX = Mathf.Repeat(sh.startX + time * sh.speed + span * 0.5f, span) - span * 0.5f;
            float bob = sh.bobAmp * Mathf.Sin(time * 1.45f + sh.bobPhase);
            Vector3 authored = new Vector3(
                l.basePos.x + patrolX,
                l.basePos.y + sh.yOffset + bob,
                l.basePos.z);
            float ratio = sh.ratio / distance;
            sh.t.localPosition = eye + (authored - eye) * ratio;
            float sc = sh.scale * ratio;
            sh.t.localScale = new Vector3(l.baseScale.x * sc, l.baseScale.y * sc, l.baseScale.z);
            sh.t.localRotation = Quaternion.Euler(0f, 0f, sh.rollAmp * Mathf.Sin(time * 1.15f + sh.bobPhase + 0.6f));
        }
    }
}
