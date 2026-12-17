using UnityEngine;
using static UnityEngine.Mathf;

public partial class PlayerTrail
{
    // Each light uses the feathered half of the existing trail texture. Sample
    // the lane once per row so every filament follows exactly the same turn.
    private readonly Vector3[] spine = new Vector3[Segments + 1];
    private readonly float[] falloff = new float[Segments + 1];
    private float phase;

    private void Signature(World world, float speed)
    {
        if (alpha <= 0f) return;
        length = 3.95f + 0.53f * speed + (rush ? 0.78f : 0f);
        life = Lerp(0.36f, 0.26f, speed);
        phase = flow * 1.38f;
        for (int i = 0; i <= Segments; i++)
        {
            float t = i / (float)Segments;
            // Stay attached at the rear rim, then ease into the full recorded history.
            float age = life * t * (0.48f + 0.52f * t);
            spine[i] = new Vector3(XAt(age), origin.y - 0.56f - 0.16f * Clamp01(5f * t), origin.z - 0.35f - length * t);
            falloff[i] = alpha * Clamp01(t * 10f) * (1f - t) * (1f - 0.32f * t);
        }
        // Soften the corners between history samples at a low frame rate.
        float previous = spine[0].x;
        for (int i = 1; i < Segments; i++)
        {
            float x = spine[i].x;
            spine[i].x = 0.25f * (previous + 2f * x + spine[i + 1].x);
            previous = x;
        }
        switch (world)
        {
            case World.Citadel: Moonlight(); break;
            case World.Alpine: Glacier(); break;
            case World.Cove: Sundown(); break;
            case World.Orbit: LightOrbit(); break;
            case World.Bloom: Aurora(); break;
            case World.Reef: TideLines(); break;
            case World.Fossil: Sirocco(); break;
            case World.Sugar: RoseSilk(); break;
            case World.Hollow: Wisp(); break;
        }
    }

    private static Color Light(int hex) => ThemeFx.RGB(hex).linear;

    private void Band(int i, float x, float width, Color color, float intensity, int stride = 2)
    {
        Vector3 p = spine[i];
        color.a = Clamp01(falloff[i] * intensity);
        verts.Add(p + Vector3.right * (x - width));
        verts.Add(p + Vector3.right * (x + width));
        colors.Add(color); colors.Add(color);
        uvs.Add(new Vector2(LineU0, 0f)); uvs.Add(new Vector2(LineU1, 0f));
        if (i == 0) return;
        int b = verts.Count - 2;
        tris.Add(b - stride); tris.Add(b - stride + 1); tris.Add(b);
        tris.Add(b - stride + 1); tris.Add(b + 1); tris.Add(b);
    }

    private static float Pulse(float angle)
    {
        float x = 0.5f + 0.5f * Cos(angle);
        x *= x;
        return x * x;
    }

    // Cubic offsets set the sweep. A travelling highlight runs over the soft
    // halo and its much narrower core without moving the trail's endpoints.
    private void Ray(Vector4 sweep, float width, int halo, int core, float power, float offset,
        float ripple = 0f, float waves = 10f, float rate = 1f)
    {
        Color glow = Light(halo), hot = Light(core);
        float a = phase * rate - offset;
        for (int i = 0; i <= Segments; i++)
        {
            float t = i / (float)Segments, s = 1f - t;
            float x = s * s * (s * sweep.x + 3f * t * sweep.y) + t * t * (3f * s * sweep.z + t * sweep.w);
            x += ripple * Sin(waves * t - a) * Sin(t * PI);
            float shimmer = Pulse(16f * t - 2.6f * a);
            float w = width * (1f - 0.6f * t) * (1f + 0.14f * shimmer);
            Color fringe = glow, ink = Color.Lerp(hot, glow, t * 0.63f);
            if (rush)
            {
                Color flash = TintAt(t, 1f);
                fringe = Color.Lerp(glow, flash, 0.74f);
                ink = Color.Lerp(ink, flash, 0.33f);
            }
            Band(i, x, w * 4.6f, fringe, power * (pale ? 1.05f : 0.55f) * (0.8f + 0.36f * shimmer), 4);
            Band(i, x, w, ink, power * (0.84f + 0.53f * shimmer), 4);
        }
    }

    private void Glints(int hex, float drift, float stretch)
    {
        Color tint = Light(hex);
        for (int j = 0; j < 9; j++)
        {
            float t = Repeat(j * 0.618f + flow * drift, 1f);
            float x = Sin(4.1f * j + t * 2f) * (0.33f + 0.04f * t);
            float row = t * Segments;
            int i = Min((int)row, Segments - 1);
            Vector3 p = Vector3.Lerp(spine[i], spine[i + 1], row - i) + Vector3.right * x;
            tint.a = alpha * t * (1f - t) * 4f * (0.42f + 0.32f * Sin(j + 17f * t));
            float r = 0.013f + 0.014f * Repeat(j * 0.371f, 1f);
            Vector3 tangent = spine[i + 1] - spine[i];
            Vector3 d = new Vector3(tangent.x, tangent.z, 0f).normalized * (stretch * r);
            Vector3 n = Vector3.Cross(d, Vector3.forward) / stretch;
            int first = verts.Count;
            verts.Add(p); colors.Add(tint); uvs.Add(new Vector2(0.25f, 0f));
            verts.Add(p + d); verts.Add(p + n); verts.Add(p - d); verts.Add(p - n);
            for (int k = 0; k < 4; k++)
            {
                colors.Add(tint); uvs.Add(new Vector2(LineU0, 0f));
                tris.Add(first); tris.Add(first + 1 + k); tris.Add(first + 1 + (k + 1) % 4);
            }
        }
    }

    private void Haze(float width, int color, float strength)
    {
        Color tint = Light(color);
        for (int i = 0; i <= Segments; i++)
        {
            float t = i / (float)Segments;
            Band(i, 0, width * (1f - t), tint, strength * (1f - t));
        }
    }

    private void Moonlight()
    {
        Haze(0.64f, 0x9660ff, 0.29f);
        for (int side = -1; side <= 1; side += 2)
        {
            Ray(side * new Vector4(0.36f, 0.48f, 0.09f, 0.04f), 0.051f,
                0x9b66ff, 0xf4edff, 1f, side * 1.2f, 0.034f);
            Ray(side * new Vector4(0.27f, 0.22f, -0.44f, -0.06f), 0.024f,
                side < 0 ? 0xb16dff : 0x7b98ff, 0xefdeff, 0.78f, side, 0.057f, 7f, 0.79f);
        }
        Ray(new(0, -0.08f, 0.14f, 0), 0.083f, 0x8041ff, 0xc69aff, 0.39f, 0, 0.033f);
        Glints(0xe6d9ff, 0.54f, 2f);
    }

    private void Glacier()
    {
        Haze(0.58f, 0x052d96, 0.55f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector4 edge = side * new Vector4(0.27f, 0.45f, 0.13f, 0.04f);
            Ray(edge, 0.073f, 0x0031ac, 0x0572ff, 1.23f, side, 0.014f);
            Ray(edge * 0.92f, 0.033f, 0x359aff, 0xdcffff, 1.19f, side, 0.014f);
            Ray(side * new Vector4(0.32f, 0.64f, 0.24f, 0.01f), 0.022f,
                0x0052dd, 0x81d6ff, 0.82f, side * 1.7f, 0.012f);
        }
    }

    private void Sundown()
    {
        Haze(0.57f, 0xff5b16, 0.3f);
        Ray(new(-0.34f, -0.55f, 0.04f, -0.04f), 0.048f, 0xff6a11, 0xffefad, 1.14f, 0, 0.046f, 11f);
        Ray(new(0.33f, 0.14f, 0.39f, 0.02f), 0.052f, 0xff861a, 0xffefad, 1.04f, 1.6f, 0.05f, 11f);
        Ray(new(0.07f, -0.36f, 0.32f, 0), 0.032f, 0xff9421, 0xffcf6f, 0.91f, 0.6f, 0.089f, 10f);
        Ray(new(0.3f, 0.67f, 0.02f, -0.11f), 0.022f, 0xff4211, 0xffad4e, 0.93f, 1.3f, 0.054f, 11f);
        Ray(new(-0.24f, -0.14f, -0.43f, 0), 0.02f, 0xff5411, 0xffc456, 0.83f, 0.4f, 0.057f, 9f);
        Glints(0xffcf6f, 0.65f, 3.7f);
    }

    private void LightOrbit()
    {
        float slip = 0.12f * Sin(phase * 0.78f);
        Vector4 arc = new(0.16f, 0.91f, -0.12f + slip, -0.14f);
        Ray(-arc, 0.047f, 0x136eff, 0x5dfaff, 1.13f, 0);
        Ray(arc, 0.047f, 0x741bff, 0xec87ff, 1.14f, PI);
        Ray(-arc * 0.71f, 0.018f, 0x208dff, 0x9adcff, 0.82f, 0.5f, 0.06f, 7f);
        Ray(arc * 0.71f, 0.018f, 0xa239ff, 0xfaafff, 0.88f, 3.64f, 0.06f, 7f);
        Ray(new(-0.28f, 0.42f + slip, -0.32f, 0.21f), 0.021f,
            0x592aff, 0x849cff, 0.61f, 1.6f, 0.19f, 9f, 0.67f);
    }

    private void Aurora()
    {
        Haze(0.42f, 0x4fcd51, 0.23f);
        for (int strand = 0; strand < 3; strand++)
        {
            float angle = strand * (2f * PI / 3f);
            Vector4 sweep = new(0.3f * Sin(angle), 0, 0, 0);
            int halo = strand == 0 ? 0xb0ff17 : strand == 1 ? 0x05ddbc : 0x2cda40;
            int core = strand == 0 ? 0xf1ff89 : strand == 1 ? 0x6afff0 : 0x9ffc42;
            Ray(sweep, 0.05f, halo, core, 0.91f, angle, 0.34f, 10.2f, 0.79f);
            Ray(sweep * 0.68f, 0.02f, halo, core, 0.45f, angle + 0.33f, 0.36f, 10.2f, 0.79f);
        }
        Glints(0xc5ff6c, 0.4f, 1.65f);
    }

    private void TideLines()
    {
        Haze(0.51f, 0x2ddfff, 0.18f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector4 current = side * new Vector4(0.3f, 0.24f, 0.19f, 0.03f);
            float offset = side * 0.24f;
            Ray(current, 0.046f, 0x00d9eb, 0xaaffff, 0.89f, offset, 0.13f, 13.3f, 1.17f);
            Ray(current * 1.32f, 0.022f, 0x0175fe, 0x68dcff, 0.94f, offset + 0.74f, 0.108f, 13.3f, 1.17f);
        }
        Ray(Vector4.zero, 0.034f, 0x1a99fc, 0x6cf9ff, 0.76f, 0.7f, 0.18f, 13.3f, 1.17f);
        Glints(0xa4ffff, 0.45f, 1.26f);
    }

    private void Sirocco()
    {
        // Short travelling amber reflections race along the red slipstream.
        for (int j = -2; j <= 2; j++)
        {
            float x = 0.175f * j;
            Vector4 gust = new(x, x * 1.32f + 0.2f, x * 0.48f - 0.21f, -0.06f);
            bool ember = j % 2 == 0;
            Ray(gust, ember ? 0.056f : 0.046f, ember ? 0x970c16 : 0xe6420e,
                ember ? 0xc81f09 : 0xfffaca, 1.36f, j * 1.81f, 0.042f, 8f, 1.36f);
        }
        Ray(new(-0.26f, -0.1f, 0.16f, -0.23f), 0.027f, 0xff8407, 0xfff2a3, 1.34f, 2.1f, 0.08f, 7f);
        Glints(0xffed9a, 0.85f, 3.8f);
    }

    private void RoseSilk()
    {
        Haze(0.55f, 0xe51761, 0.34f);
        float fold = 0.11f * Cos(phase * 0.81f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector4 silk = side * new Vector4(0.32f, 0.31f + fold, -0.94f, 0.16f);
            Ray(silk, 0.079f, 0xc6045a, 0xe70458, 1.4f, side, 0.064f, 9f, 0.84f);
            Ray(silk * 0.83f, 0.036f, 0xff4783, 0xfff8d9, 1.27f, side, 0.064f, 9f, 0.84f);
            Ray(side * new Vector4(0.25f, 0.77f, -0.28f + fold, 0.27f), 0.029f,
                0xcb1988, 0xfff5fd, 1.06f, side * 1.7f, 0.038f);
        }
    }

    private void Wisp()
    {
        Haze(0.45f, 0x26b585, 0.25f);
        Ray(new(-0.29f, -0.53f, 0.12f, -0.04f), 0.06f, 0x008a87, 0x8effbe, 0.94f, 0, 0.11f, 17f, 0.73f);
        Ray(new(0.28f, 0.46f, 0.14f, -0.12f), 0.052f, 0x28b475, 0xd9ff88, 0.85f, 2.6f, 0.12f, 12f, 0.85f);
        Ray(new(0.13f, -0.35f, 0.24f, 0), 0.025f, 0x60da73, 0xe6ff9e, 0.76f, 1.7f, 0.15f, 14f, 0.61f);
        Ray(new(-0.17f, 0.17f, 0.31f, 0), 0.034f, 0x08bfc5, 0x84ffe3, 0.71f, 0.7f, 0.105f, 20f, 1.08f);
        Glints(0xccff83, 0.36f, 2.73f);
    }
}
