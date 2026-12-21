using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Theme (8) Sugarheart Grove V3 — Clean, Enchanting Fairytale Candy Wonderland Ambience (ZERO red/white petal blobs!):
///   1) Soft Translucent Pastel Fairytale Sugar-Rainbow Arching in the distant sky behind the Giant Heart Tree (`Mode 5`).
///   2) 5 Living Illustrated Gossamer Fairytale Butterflies with high-res 256×256 painted translucent sakura/lavender/gold
///      wings flapping smoothly on true GPU hinge joints along graceful sky arcs (`Mode 4`).
///   3) Crisp Twinkling 4-Point Fairytale Starlight Sparkles &amp; Champagne-Gold Sugar Glints rising softly around the
///      Heart Tree canopy &amp; patisserie groves (pure tiny diamond starlight — ZERO colored spots!).
///   4) Soft Dreamy Cream-Gold Fairytale Sunbeams filtering gently across the outer groves (`Mode 3`).
///   5) Delicate Frosted Sugar-Crystal Road-Curb Shimmer scrolling 1:1 along the outer road edges (`Mode 0`).
/// </summary>
public sealed class CandyFx
{
    private static readonly int TravelId = Shader.PropertyToID("_Travel");
    private static readonly int BeatId   = Shader.PropertyToID("_Beat");

    private struct ButterflyActor
    {
        public Transform t;
        public float centerX, centerY, centerZ, rx, ry, rz, speed, phase;
    }

    private readonly Material curbMat, beamMat, rainbowMat, fogMat, butterflyMat, sparkleMat;
    private readonly Mesh curbMesh, beamMesh, rainbowMesh, fogMesh, butterflyMesh;
    private readonly Texture2D wingTex, sparkleTex;
    private readonly List<ButterflyActor> butterflies = new List<ButterflyActor>();

    public CandyFx(Transform root)
    {
        Shader candyShader = Resources.Load<Shader>("WallRushCandy");
        Shader fxShader = Resources.Load<Shader>("WallRushFx");

        // 1) Delicate Frosted Sugar-Crystal Curb Shimmer along outer road edges (strictly keeps pink center lanes crisp!)
        curbMat = new Material(candyShader) { name = "Candy road curb frost" };
        curbMat.SetFloat("_Mode", 0f);
        curbMat.SetFloat("_Strength", 0.54f);
        curbMat.SetColor("_Tint", ThemeFx.RGB(0xfff8f2));
        curbMat.SetColor("_Accent", ThemeFx.RGB(0xffd4ea));
        curbMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        curbMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

        curbMesh = new Mesh { name = "Candy road frost floor" };
        curbMesh.vertices = new[]
        {
            new Vector3(-3.20f, -0.975f, -56f),
            new Vector3(-3.20f, -0.975f,  90f),
            new Vector3( 3.20f, -0.975f,  90f),
            new Vector3( 3.20f, -0.975f, -56f),
        };
        curbMesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        curbMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        curbMesh.RecalculateBounds();
        GameJuice.NewMesh("Candy curb frost", root, curbMesh, curbMat, 3);

        // 2) Soft Translucent Pastel Fairytale Sugar-Rainbow arching behind the Giant Heart Tree canopy!
        // Placed at z = 918 with sortingOrder = -4 so it renders softly behind Layer5 crystal islands & the Giant Heart Tree!
        rainbowMat = new Material(candyShader) { name = "Candy fairytale pastel rainbow" };
        rainbowMat.SetFloat("_Mode", 5f);
        rainbowMat.SetFloat("_Strength", 0.30f);
        rainbowMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        rainbowMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

        rainbowMesh = new Mesh { name = "Candy pastel sky rainbow" };
        rainbowMesh.vertices = new[]
        {
            new Vector3(-370f,  24f, 918f),
            new Vector3(-370f, 440f, 918f),
            new Vector3( 370f, 440f, 918f),
            new Vector3( 370f,  24f, 918f),
        };
        rainbowMesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        rainbowMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        rainbowMesh.RecalculateBounds();
        GameJuice.NewMesh("Candy pastel rainbow", root, rainbowMesh, rainbowMat, -4);

        // 3) Soft Dreamy Cream-Gold Fairytale Sunbeams filtering softly across the outer patisserie groves
        beamMat = new Material(candyShader) { name = "Candy fairytale sunbeams" };
        beamMat.SetFloat("_Mode", 3f);
        beamMat.SetFloat("_Strength", 0.092f);
        beamMat.SetColor("_Tint", ThemeFx.RGB(0xfff6e2));
        beamMat.SetColor("_Accent", ThemeFx.RGB(0xffd2e8));
        beamMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        beamMat.SetFloat("_DstBlend", (float)BlendMode.One);

        beamMesh = FairytaleBeams();
        GameJuice.NewMesh("Candy fairytale sunbeams", root, beamMesh, beamMat, 4);

        // 3b) Delicate whisper of pinkish-white cotton-candy mist right along the low horizon seam (never hides the bushes or Heart Tree!)
        fogMat = new Material(candyShader) { name = "Candy pinkish-white horizon fog" };
        fogMat.SetFloat("_Mode", 6f);
        fogMat.SetFloat("_Strength", 0.34f);
        fogMat.SetColor("_Tint", ThemeFx.RGB(0xffe4f2));
        fogMat.SetColor("_Accent", ThemeFx.RGB(0xffbade));
        fogMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        fogMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

        fogMesh = new Mesh { name = "Candy horizon cloud fog" };
        fogMesh.vertices = new[]
        {
            new Vector3(-48f, -1.35f, 22.0f),
            new Vector3(-48f,  1.55f, 22.0f),
            new Vector3( 48f,  1.55f, 22.0f),
            new Vector3( 48f, -1.35f, 22.0f),
        };
        fogMesh.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
        fogMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        fogMesh.RecalculateBounds();
        GameJuice.NewMesh("Candy horizon fog", root, fogMesh, fogMat, 5);

        // 4) 14 Dainty Living Illustrated Gossamer Fairytale Butterflies fluttering across the wide sky & patisserie groves!
        wingTex = GossamerWingTexture(256);
        butterflyMat = new Material(candyShader) { name = "Candy gossamer butterflies", mainTexture = wingTex };
        butterflyMat.SetFloat("_Mode", 4f);
        butterflyMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        butterflyMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);

        butterflyMesh = BuildButterflyMesh();
        var specs = new (float cx, float cy, float cz, float rx, float ry, float rz, float spd, float sc, float ph, Color tint)[]
        {
            // Sky & Giant Heart Tree canopy flocks (delicate small fairytale butterflies)
            (-11.5f,  9.2f, 22f, 5.4f, 1.75f, 6.2f, 0.56f, 0.62f, 0.2f, ThemeFx.RGB(0xfff8fc)),
            ( 11.8f, 10.4f, 26f, 5.8f, 1.85f, 6.6f, 0.50f, 0.64f, 1.5f, ThemeFx.RGB(0xfff2e8)),
            ( -7.2f, 12.2f, 34f, 6.2f, 1.60f, 5.4f, 0.44f, 0.68f, 3.1f, ThemeFx.RGB(0xf6ecff)),
            (  7.6f, 11.8f, 36f, 6.0f, 1.65f, 5.6f, 0.46f, 0.66f, 4.4f, ThemeFx.RGB(0xffecf6)),
            (  0.4f, 13.8f, 42f, 7.6f, 1.45f, 4.8f, 0.42f, 0.68f, 2.3f, ThemeFx.RGB(0xfff8e2)),
            (-15.8f, 12.6f, 38f, 4.8f, 1.55f, 5.2f, 0.48f, 0.66f, 5.6f, ThemeFx.RGB(0xffeff8)),
            ( 15.6f, 13.0f, 40f, 4.8f, 1.50f, 5.0f, 0.47f, 0.66f, 0.9f, ThemeFx.RGB(0xf8f0ff)),
            // Mid-altitude & flanking roadside patisserie grove flocks (wider scenic presence!)
            ( -8.4f,  5.6f,  8f, 4.2f, 1.35f, 6.4f, 0.62f, 0.52f, 2.7f, ThemeFx.RGB(0xffffff)),
            (  8.6f,  6.2f, 10f, 4.4f, 1.40f, 6.8f, 0.58f, 0.54f, 4.1f, ThemeFx.RGB(0xfff0f8)),
            (-13.2f,  6.8f, 16f, 4.6f, 1.55f, 7.2f, 0.54f, 0.58f, 1.2f, ThemeFx.RGB(0xfff6e6)),
            ( 13.4f,  7.2f, 18f, 4.6f, 1.50f, 7.0f, 0.52f, 0.58f, 3.8f, ThemeFx.RGB(0xf4eaff)),
            // Closer lower roadside groves (tiny dainty fluttering butterflies!)
            ( -6.8f,  3.2f, -12f, 2.8f, 0.95f, 4.8f, 0.68f, 0.44f, 5.0f, ThemeFx.RGB(0xfff6fb)),
            (  7.0f,  3.5f, -10f, 2.8f, 0.95f, 4.6f, 0.66f, 0.46f, 0.6f, ThemeFx.RGB(0xffffff)),
            ( -1.2f,  7.4f, 16f,  5.6f, 1.40f, 5.8f, 0.55f, 0.56f, 3.4f, ThemeFx.RGB(0xfff2fa)),
        };
        for (int i = 0; i < specs.Length; i++)
        {
            var sp = specs[i];
            Mesh mCopy = Object.Instantiate(butterflyMesh);
            mCopy.name = "Gossamer butterfly " + i;
            var cols = new Color[mCopy.vertexCount];
            var uvs1 = new List<Vector4>();
            mCopy.GetUVs(1, uvs1);
            for (int v = 0; v < cols.Length; v++)
            {
                cols[v] = sp.tint;
                var d = uvs1[v];
                d.y = sp.ph * 2.1f;
                d.z = 7.4f + (i % 3) * 1.1f;
                uvs1[v] = d;
            }
            mCopy.SetColors(cols);
            mCopy.SetUVs(1, uvs1);
            mCopy.UploadMeshData(true);
            GameObject go = GameJuice.NewMesh("Gossamer Butterfly " + i, root, mCopy, butterflyMat, 7);
            go.transform.localScale = Vector3.one * sp.sc;
            butterflies.Add(new ButterflyActor
            {
                t = go.transform,
                centerX = sp.cx, centerY = sp.cy, centerZ = sp.cz,
                rx = sp.rx, ry = sp.ry, rz = sp.rz,
                speed = sp.spd, phase = sp.ph
            });
        }

        // 5) Crisp Twinkling Fairytale 4-Point Starlight Sparkles (pure luminous white & champagne-gold stars — ZERO red dots!)
        sparkleTex = DiamondSparkleTexture(64);
        sparkleMat = new Material(fxShader) { name = "Candy starlight sparkles", mainTexture = sparkleTex };
        sparkleMat.SetColor("_Color", Color.white);
        sparkleMat.SetFloat("_DstBlend", (float)BlendMode.One);

        SugarSparkles(root, "Heart-tree canopy sparkles", new Vector3(0f, 7.8f,   6f), new Vector3(30f, 8.5f, 44f), 28f, 0.22f, 0.44f, 3.8f, 0.96f, 6);
        SugarSparkles(root, "Grove sugar glints",         new Vector3(0f, 2.8f, -18f), new Vector3(24f, 5.2f, 44f), 22f, 0.16f, 0.34f, 3.2f, 0.88f, 7);
        SugarSparkles(root, "Near fairy glints",          new Vector3(0f, 1.9f, -36f), new Vector3(13f, 3.8f, 16f),  9f, 0.12f, 0.24f, 2.6f, 0.76f, 8);
    }

    private static Mesh BuildButterflyMesh()
    {
        // Two smooth curved hinged wings (6 subdivisions across span so wingtips flex organically!)
        // X = left/right span (-1.1..+1.1), Y = front/back (-0.85..+0.95), Z = subtle dihedral camber
        var verts = new List<Vector3>();
        var uvs0  = new List<Vector2>();
        var uvs1  = new List<Vector4>();
        var tris  = new List<int>();
        const int cols = 5, rows = 4;
        for (int s = -1; s <= 1; s += 2)
        {
            int baseV = verts.Count;
            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows;
                float y = Mathf.Lerp(-0.78f, 0.92f, v);
                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols;
                    float x = s * (0.04f + u * 1.16f);
                    float z = 0.10f * Mathf.Sin(u * Mathf.PI * 0.7f);
                    verts.Add(new Vector3(x, y, z));
                    uvs0.Add(new Vector2(u, v));
                    uvs1.Add(new Vector4(s, 0f, 8.0f, 0f));
                }
            }
            int stride = cols + 1;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int i = baseV + r * stride + c;
                    if (s > 0)
                    {
                        tris.Add(i); tris.Add(i + stride); tris.Add(i + 1);
                        tris.Add(i + 1); tris.Add(i + stride); tris.Add(i + stride + 1);
                    }
                    else
                    {
                        tris.Add(i); tris.Add(i + 1); tris.Add(i + stride);
                        tris.Add(i + 1); tris.Add(i + stride + 1); tris.Add(i + stride);
                    }
                }
        }
        var mesh = new Mesh { name = "Gossamer butterfly template" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs0);
        mesh.SetUVs(1, uvs1);
        mesh.SetTriangles(tris, 0);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4f);
        return mesh;
    }

    // High-resolution 256×256 painted Translucent Gossamer Fairytale Butterfly Wing (half-wing: u=0 body -> u=1 tip, v=0 hind -> v=1 fore)
    private static Texture2D GossamerWingTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "CandyGossamerWing" };
        var px = new Color32[size * size];
        Color cBody    = ThemeFx.RGB(0xf6b896);
        Color cRoseIn  = ThemeFx.RGB(0xff84c4);
        Color cSakura  = ThemeFx.RGB(0xffc6e6);
        Color cLav     = ThemeFx.RGB(0xecd0ff);
        Color cGold    = ThemeFx.RGB(0xfffaf0);
        Color cEdge    = ThemeFx.RGB(0xec56a2);
        Color cPearl   = ThemeFx.RGB(0xffffff);

        for (int py = 0; py < size; py++)
            for (int pxI = 0; pxI < size; pxI++)
            {
                float u = pxI / (float)(size - 1);
                float v = py / (float)(size - 1);

                // Slender warm rose-gold butterfly body + tiny curled antenna along u < 0.055
                float bodyD = Mathf.Sqrt(Mathf.Pow(u / 0.048f, 2f) + Mathf.Pow((v - 0.50f) / 0.26f, 2f));
                float bodyA = Mathf.Clamp01((1.0f - bodyD) * 5.0f);

                // Graceful sweeping upper forewing lobe (centered at u=0.48, v=0.68, tilted up-outward!)
                float fu = u - 0.44f, fv = v - 0.67f;
                float fc = Mathf.Cos(-0.46f), fs = Mathf.Sin(-0.46f);
                float fx = fu * fc - fv * fs, fy = fu * fs + fv * fc;
                // Gentle scallop along outer wing edge
                float angF = Mathf.Atan2(fy, fx);
                float scallF = 1.0f + 0.032f * Mathf.Sin(angF * 10f);
                float dFore = Mathf.Sqrt(Mathf.Pow(fx / (0.48f * scallF), 2f) + Mathf.Pow(fy / (0.24f * scallF), 2f));
                // Taper cleanly back into the thorax at u -> 0
                if (u < 0.12f) dFore += (0.12f - u) * 0.55f * Mathf.Abs(v - 0.54f);

                // Dainty rounded lower hindwing lobe (centered at u=0.33, v=0.33, tilted gracefully down-outward!)
                float hu = u - 0.32f, hv = v - 0.34f;
                float hc = Mathf.Cos(0.42f), hs = Mathf.Sin(0.42f);
                float hx = hu * hc - hv * hs, hy = hu * hs + hv * hc;
                float angH = Mathf.Atan2(hy, hx);
                float scallH = 1.0f + 0.038f * Mathf.Sin(angH * 9f);
                float dHind = Mathf.Sqrt(Mathf.Pow(hx / (0.31f * scallH), 2f) + Mathf.Pow(hy / (0.19f * scallH), 2f));

                float dWing = Mathf.Min(dFore, dHind);
                float wingMask = Mathf.Clamp01((1.0f - dWing) * 14.0f) * Mathf.Clamp01(u * 26.0f);

                // Luminous iridescent fairytale pastel gradient across the wing (rose-pink -> sakura -> lavender -> champagne-gold)
                Color wCol = Color.Lerp(cRoseIn, cSakura, Mathf.SmoothStep(0.05f, 0.55f, u));
                wCol = Color.Lerp(wCol, cLav, Mathf.SmoothStep(0.35f, 0.85f, 1.0f - v) * 0.55f);
                wCol = Color.Lerp(wCol, cGold, Mathf.SmoothStep(0.30f, 0.90f, u) * Mathf.SmoothStep(0.35f, 0.85f, v) * 0.68f);

                // Delicate glowing gossamer veins radiating gracefully from the thorax hinge (0.04, 0.52)
                float vAng = Mathf.Atan2(v - 0.52f, u + 0.02f);
                float veins = Mathf.Pow(Mathf.Abs(Mathf.Cos(vAng * 5.5f)), 18.0f) * Mathf.SmoothStep(0.08f, 0.45f, u) * (1f - Mathf.SmoothStep(0.84f, 0.96f, dWing));
                wCol = Color.Lerp(wCol, cGold, veins * 0.55f);

                // Crisp rose-berry rim outline + pearl shimmer spots along the outer border so butterfly pops clearly against pink sky!
                float rim = Mathf.Clamp01((dWing - 0.82f) / 0.14f) * wingMask;
                wCol = Color.Lerp(wCol, cEdge, rim * 0.72f);

                float spot = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(vAng * 11f)), 8f) * Mathf.Exp(-Mathf.Pow((dWing - 0.86f) / 0.055f, 2f));
                wCol = Color.Lerp(wCol, cPearl, spot * 0.88f);

                // Translucent iridescent glass-like body alpha (brightest on veins, rim & center glow)
                float wingAlpha = wingMask * Mathf.Clamp01(0.74f + rim * 0.24f + veins * 0.16f + spot * 0.22f);

                Color finalCol = Color.Lerp(wCol, cBody, bodyA);
                float finalA = Mathf.Max(wingAlpha, bodyA);
                px[py * size + pxI] = new Color32(
                    (byte)(Mathf.Clamp01(finalCol.r) * 255f),
                    (byte)(Mathf.Clamp01(finalCol.g) * 255f),
                    (byte)(Mathf.Clamp01(finalCol.b) * 255f),
                    (byte)(Mathf.Clamp01(finalA) * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    private static Mesh FairytaleBeams()
    {
        var verts = new List<Vector3>();
        var uv = new List<Vector2>();
        var seeds = new List<Vector4>();
        var tris = new List<int>();
        float[] xs = { -7.6f, 7.8f, -11.4f, 11.0f, -9.2f, 13.4f };
        for (int i = 0; i < xs.Length; i++)
        {
            float x = xs[i], lean = x < 0 ? 3.2f : -3.2f;
            float bottom = 1.9f + 0.45f * (i % 3), top = 0.8f;
            int b = verts.Count;
            verts.Add(new Vector3(x + lean - top, 19.0f, 0f));
            verts.Add(new Vector3(x + lean + top, 19.0f, 0f));
            verts.Add(new Vector3(x + bottom, -1.0f, 0f));
            verts.Add(new Vector3(x - bottom, -1.0f, 0f));
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
            var seed = new Vector4(i * 15.6f, i * 2.1f, 0, 0);
            for (int k = 0; k < 4; k++) seeds.Add(seed);
            tris.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
        }
        var mesh = new Mesh { name = "Candy fairytale sunbeams" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uv);
        mesh.SetUVs(1, seeds);
        mesh.SetTriangles(tris, 0);
        mesh.bounds = new Bounds(new Vector3(0f, 8f, 0f), new Vector3(64f, 42f, 300f));
        return mesh;
    }

    private void SugarSparkles(Transform root, string name, Vector3 pos, Vector3 box, float rate,
        float sMin, float sMax, float life, float alpha, int sortingOrder)
    {
        ParticleSystem ps = GameJuice.NewParticles(name, root, sparkleMat, sortingOrder, 180, life, 0f, sMax);
        ps.transform.position = pos;
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.75f, life * 1.15f);
        main.startSize = new ParticleSystem.MinMaxCurve(sMin, sMax);
        main.startRotation = new ParticleSystem.MinMaxCurve(-0.18f, 0.18f);
        main.startSpeed = 0f;

        var pal = new Gradient();
        pal.SetKeys(
            new[]
            {
                new GradientColorKey(ThemeFx.RGB(0xfffef8), 0.00f),
                new GradientColorKey(ThemeFx.RGB(0xfff4d0), 0.55f),
                new GradientColorKey(ThemeFx.RGB(0xffe4f4), 1.00f),
            },
            new[] { new GradientAlphaKey(alpha, 0f), new GradientAlphaKey(alpha, 1f) }
        );
        main.startColor = new ParticleSystem.MinMaxGradient(pal) { mode = ParticleSystemGradientMode.RandomColor };
        main.prewarm = true;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = box;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.Local;
        vel.x = new ParticleSystem.MinMaxCurve(-0.22f, 0.30f);
        vel.y = new ParticleSystem.MinMaxCurve(0.26f, 0.76f);
        vel.z = new ParticleSystem.MinMaxCurve(-0.20f, 0.20f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.38f;
        noise.frequency = 0.45f;

        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0.00f, 0.05f),
            new Keyframe(0.22f, 1.05f),
            new Keyframe(0.50f, 0.35f),
            new Keyframe(0.76f, 1.00f),
            new Keyframe(1.00f, 0.00f)));

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.20f), new GradientAlphaKey(0.45f, 0.50f), new GradientAlphaKey(1f, 0.76f), new GradientAlphaKey(0f, 1f) }
        );
        fade.color = g;
        ps.Play();
    }

    private static Texture2D DiamondSparkleTexture(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "CandySugarSparkle" };
        var px = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x - half) / half, v = (y - half) / half;
                float r2 = u * u + v * v;
                float core = Mathf.Exp(-18f * r2);
                float spH = Mathf.Exp(-Mathf.Abs(v) * 14f) * Mathf.Exp(-Mathf.Abs(u) * 3.2f);
                float spV = Mathf.Exp(-Mathf.Abs(u) * 14f) * Mathf.Exp(-Mathf.Abs(v) * 3.2f);
                float edge = Mathf.Clamp01((1f - Mathf.Sqrt(r2)) * 2.5f);
                float a = Mathf.Clamp01((core + (spH + spV) * 0.78f) * edge);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    public void Tick(float travel, float beat = 0f)
    {
        curbMat.SetFloat(TravelId, travel);
        beamMat.SetFloat(TravelId, travel);
        beamMat.SetFloat(BeatId, beat);
        rainbowMat.SetFloat(BeatId, beat);

        // Glide our 5 Illustrated Gossamer Butterflies along graceful 3D figure-8 flight curves facing gently toward camera!
        float time = Time.time;
        for (int i = 0; i < butterflies.Count; i++)
        {
            var b = butterflies[i];
            if (b.t == null) continue;
            float u = time * b.speed + b.phase;
            float x = b.centerX + b.rx * Mathf.Sin(u);
            float y = b.centerY + b.ry * Mathf.Sin(u * 1.7f + 0.6f);
            float z = b.centerZ + b.rz * Mathf.Cos(u);
            float vx = b.rx * Mathf.Cos(u) * b.speed;
            // Tilt gracefully in the direction of flight while ALWAYS displaying the luminous illustrated wings toward the viewer!
            float roll = Mathf.Clamp(-vx * 9.5f, -34f, 34f);
            float yaw  = Mathf.Clamp(vx * 7.0f, -26f, 26f);
            float pitch = -28f + 10f * Mathf.Cos(u * 1.7f);
            b.t.localPosition = new Vector3(x, y, z);
            b.t.localRotation = Quaternion.Euler(pitch, yaw, roll);
        }
    }

    public void Dispose()
    {
        Object.Destroy(curbMat);
        Object.Destroy(curbMesh);
        Object.Destroy(rainbowMat);
        Object.Destroy(rainbowMesh);
        Object.Destroy(fogMat);
        Object.Destroy(fogMesh);
        Object.Destroy(beamMat);
        Object.Destroy(beamMesh);
        Object.Destroy(butterflyMat);
        Object.Destroy(butterflyMesh);
        Object.Destroy(wingTex);
        Object.Destroy(sparkleMat);
        Object.Destroy(sparkleTex);
        for (int i = 0; i < butterflies.Count; i++)
            if (butterflies[i].t != null)
            {
                var mf = butterflies[i].t.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) Object.Destroy(mf.sharedMesh);
            }
        butterflies.Clear();
    }
}
