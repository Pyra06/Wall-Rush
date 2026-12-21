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
        Haze(0.56f, 0x124fa8, 0.36f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector4 edge = side * new Vector4(0.27f, 0.45f, 0.13f, 0.04f);
            Ray(edge, 0.068f, 0x0a56c4, 0x3ec8ff, 1.18f, side, 0.018f);
            Ray(edge * 0.92f, 0.032f, 0x5ed6ff, 0xf0ffff, 1.16f, side, 0.018f);
            Ray(side * new Vector4(0.32f, 0.62f, 0.22f, 0.01f), 0.022f,
                0x1982e8, 0xa8f2ff, 0.84f, side * 1.7f, 0.014f);
        }
        Glints(0xdcfaff, 0.72f, 2.3f);
    }

    private void Sundown()
    {
        // Blazing Pirate Treasure-Gold, Warm Lantern-Amber & Sunset Sea-Breeze Wake with golden doubloon sparkles!
        Haze(0.58f, 0xd84e12, 0.32f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector4 wake = side * new Vector4(0.32f, 0.52f, 0.14f, 0.03f);
            Ray(wake, 0.056f, 0xe86214, 0xffd564, 1.16f, side * 1.1f, 0.040f, 10.5f, 1.08f);
            Ray(wake * 0.86f, 0.026f, 0xff9824, 0xfff5c2, 1.14f, side * 1.1f, 0.040f, 10.5f, 1.08f);
            Ray(side * new Vector4(0.24f, 0.18f, -0.34f, -0.02f), 0.022f,
                0xd43a16, 0xffb848, 0.86f, side * 0.6f, 0.056f, 8.8f, 0.92f);
        }
        Ray(new(0f, -0.08f, 0.10f, 0f), 0.036f, 0xff8c1a, 0xfff2ad, 0.80f, 0.4f, 0.052f, 10f, 1.12f);
        Glints(0xffe07a, 0.68f, 3.2f);
    }

    private void LightOrbit()
    {
        // Sleek Event-Horizon Gravitational Lensing Wake: bold sweeping cyan-blue accretion arcs and razor-sharp
        // photon-ring highlights pinching gracefully into a singularity tail, with a subtle warm amber core thread & stardust glints.
        Haze(0.56f, 0x0a3868, 0.36f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector4 arc = side * new Vector4(0.30f, 0.56f, 0.14f, 0.02f);
            Ray(arc, 0.062f, 0x0958b5, 0x46dcff, 1.15f, side * 1.1f, 0.026f, 9f, 1.05f);
            Ray(arc * 0.86f, 0.028f, 0x4cd6ff, 0xf2feff, 1.12f, side * 1.1f, 0.026f, 9f, 1.05f);
            Ray(side * new Vector4(0.24f, 0.18f, -0.26f, -0.02f), 0.022f,
                0x1b78d4, 0x9ceeff, 0.78f, side * 0.6f, 0.044f, 7.5f, 0.85f);
        }
        // Subtle warm supernova-amber core filament echoing the amber diamonds & volcanic rock highlights
        Ray(new(0f, -0.07f, 0.10f, 0f), 0.032f, 0xb8521c, 0xffd074, 0.54f, 0.2f, 0.036f, 8.5f, 1.12f);
        Glints(0xd8faff, 0.72f, 2.8f);
    }

    private void Aurora()
    {
        // Theme (5) Alien Sanctuary — 100% Pure Electric Alien Emerald-Green, Neon Lime & Luminous Mint Plasma Wake (ZERO purple!)
        Haze(0.56f, 0x0b4a34, 0.36f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector4 arc = side * new Vector4(0.30f, 0.54f, 0.14f, 0.02f);
            Ray(arc, 0.058f, 0x16e878, 0x86ffaa, 1.14f, side * 1.0f, 0.032f, 9.5f, 1.02f);
            Ray(arc * 0.85f, 0.026f, 0x38ffaa, 0xeafff4, 1.10f, side * 1.0f, 0.032f, 9.5f, 1.02f);
            Ray(side * new Vector4(0.22f, 0.14f, -0.26f, -0.03f), 0.022f,
                0x6cff68, 0x4ef5b8, 0.68f, side * 0.5f, 0.052f, 8.2f, 0.88f);
        }
        // Central luminous alien emerald-mint core filament
        Ray(new(0f, -0.06f, 0.09f, 0f), 0.030f, 0x26e88a, 0xdcffec, 0.68f, 0.3f, 0.042f, 10.5f, 1.10f);
        Glints(0xb8ffd6, 0.72f, 2.7f);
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
        // Swirling golden desert sand & sunlit wind wake (warm ochre & sun-gold, no blood-red lines).
        Haze(0.54f, 0xc87422, 0.24f);
        for (int j = -2; j <= 2; j++)
        {
            float x = 0.175f * j;
            Vector4 gust = new(x, x * 1.32f + 0.2f, x * 0.48f - 0.21f, -0.06f);
            bool deep = j % 2 == 0;
            Ray(gust, deep ? 0.054f : 0.044f, deep ? 0xb55e18 : 0xe38b29,
                deep ? 0xf5b856 : 0xfff3c4, 1.25f, j * 1.81f, 0.042f, 8f, 1.36f);
        }
        Ray(new(-0.26f, -0.1f, 0.16f, -0.23f), 0.027f, 0xffad38, 0xfff4bd, 1.25f, 2.1f, 0.08f, 7f);
        Glints(0xffe89e, 0.85f, 3.4f);
    }

    private void RoseSilk()
    {
        // Dreamy Pookie Pastel-Pink & Silky Pearl-White Ribbon Trail (ZERO crimson/red!)
        Haze(0.56f, 0xff7ec8, 0.30f);
        float fold = 0.11f * Cos(phase * 0.81f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector4 silk = side * new Vector4(0.32f, 0.31f + fold, -0.94f, 0.16f);
            Ray(silk, 0.078f, 0xff5eb4, 0xffb8e0, 1.28f, side, 0.064f, 9f, 0.84f);
            Ray(silk * 0.84f, 0.040f, 0xff9cd4, 0xffffff, 1.38f, side, 0.064f, 9f, 0.84f);
            Ray(side * new Vector4(0.25f, 0.77f, -0.28f + fold, 0.27f), 0.032f,
                0xff88cc, 0xffffff, 1.24f, side * 1.7f, 0.038f);
        }
        Glints(0xffffff, 0.78f, 2.8f);
    }

    private void Wisp()
    {
        // Strict Pure Black-and-White Film Noir Phantom Smoke & Spectral Bone-White Moonlight Ribbons (ZERO green!)
        Haze(0.56f, 0x2e2e2e, 0.34f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector4 drift = side * new Vector4(0.30f, 0.52f, 0.14f, 0.03f);
            Ray(drift, 0.056f, 0x8e8e8e, 0xf8f8f8, 1.12f, side * 1.1f, 0.064f, 11.5f, 0.92f);
            Ray(drift * 0.84f, 0.025f, 0xd2d2d2, 0xffffff, 1.16f, side * 1.1f, 0.064f, 11.5f, 0.92f);
            Ray(side * new Vector4(0.22f, 0.16f, -0.34f, -0.02f), 0.022f,
                0x6c6c6c, 0xe6e6e6, 0.78f, side * 0.7f, 0.095f, 13.0f, 0.76f);
        }
        Ray(new(0f, -0.08f, 0.11f, 0f), 0.034f, 0xa4a4a4, 0xffffff, 0.72f, 0.4f, 0.072f, 14.0f, 1.02f);
        Glints(0xf6f6f6, 0.62f, 2.85f);
    }
}
