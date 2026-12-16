using System.Collections.Generic;
using UnityEngine;

/// <summary>Procedural roadside props, by name. Pivot = ground contact point, sizes in world units.</summary>
public static class PropLibrary
{
    private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

    /// <param name="main">Body colour.</param><param name="glow">Colour of the lit parts.</param>
    public static Mesh Get(string prop, Color main, Color glow)
    {
        string key = prop + main + glow;
        if (!cache.TryGetValue(key, out Mesh mesh)) cache[key] = mesh = Create(prop, main, glow);
        return mesh;
    }

    private static Color Dark(Color c, float k = 0.45f) => new Color(c.r * k, c.g * k, c.b * k, 1f);
    private static Color Pale(Color c, float k = 0.5f) => Color.Lerp(c, Color.white, k);
    private static Vector2 V(float r, float y) => new Vector2(r, y);

    private static Vector3[] Curl(float height, float lean, float curl, int n = 9)
    {
        var p = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            float k = i / (n - 1f);
            p[i] = new Vector3(lean * k * k + Mathf.Sin(k * curl) * 0.25f * k, height * k * (1f - 0.18f * k * Mathf.Abs(lean)), Mathf.Cos(k * curl) * 0.15f * k);
        }
        return p;
    }

    private static Mesh Create(string prop, Color main, Color glow)
    {
        var m = new PropMesh();
        switch (prop)
        {
            case "Crystal":
                for (int i = 0; i < 5; i++)
                {
                    float h = new[] { 2.9f, 1.9f, 1.5f, 1.1f, 0.8f }[i], a = i * 2.4f, r = i == 0 ? 0f : 0.55f;
                    m.Move(Mathf.Cos(a) * r, -0.15f, Mathf.Sin(a) * r, -Mathf.Cos(a) * (i == 0 ? 4f : 24f), Mathf.Sin(a) * (i == 0 ? 0f : 20f));
                    m.Lathe(5, Color.Lerp(main, glow, 0.15f), glow, 0.6f, V(h * 0.1f, 0f), V(h * 0.17f, h * 0.62f), V(0f, h));
                }
                break;

            case "Mushroom":
                Shroom(m, 0f, 0f, 1f, 0f, main, glow);
                Shroom(m, 0.95f, -0.3f, 0.5f, -10f, main, glow);
                Shroom(m, -0.8f, 0.2f, 0.38f, 12f, main, glow);
                break;

            case "Tentacle":
                for (int i = 0; i < 3; i++)
                {
                    float s = new[] { 1f, 0.68f, 0.5f }[i], lean = new[] { 0.9f, -0.8f, 0.5f }[i];
                    Vector3[] path = Curl(3.1f * s, lean, 4f + i);
                    m.Move((i - 1) * 0.45f, -0.1f, i * 0.2f).Tube(6, 0.22f * s, 0.05f, Dark(main), main, 0f, path);
                    Vector3 tip = path[path.Length - 1];
                    m.Move((i - 1) * 0.45f + tip.x, tip.y - 0.05f, i * 0.2f + tip.z).Ball(0.26f * s, glow, Pale(glow), 1f);
                }
                break;

            case "Pods":
                for (int i = 0; i < 3; i++)
                {
                    float s = new[] { 1f, 0.7f, 0.5f }[i];
                    float x = new[] { 0f, 0.95f, -0.75f }[i];
                    m.Move(x, 0f, -i * 0.15f, -x * 12f, 0f, s);
                    m.Lathe(8, Dark(main, 0.6f), main, 0.05f, V(0.3f, 0f), V(0.62f, 0.45f), V(0.58f, 0.95f), V(0.34f, 1.3f));
                    m.Lathe(8, glow, Pale(glow), 1f, V(0.34f, 1.28f), V(0.2f, 1.45f), V(0f, 1.5f));
                }
                break;

            case "Drone": // small UFO, floats (see SideWorld)
                m.Move(0f, 0f, 0f).Lathe(12, Dark(main, 0.5f), main, 0f, V(0.2f, -0.16f), V(0.95f, 0f), V(0.45f, 0.2f));
                m.Lathe(12, glow, glow, 1f, V(0.95f, -0.03f), V(1f, 0.02f), V(0.93f, 0.06f));
                m.Move(0f, 0.18f, 0f).Lathe(10, Pale(glow, 0.2f), Pale(glow, 0.7f), 0.8f, V(0.42f, 0f), V(0.36f, 0.2f), V(0.18f, 0.34f), V(0f, 0.38f));
                break;

            case "Rock": // floats
                m.Move(0f, 0f, 0f, 14f).Lathe(6, Dark(main), main, 0f, V(0f, -0.9f), V(0.55f, -0.35f), V(0.8f, 0.15f), V(0.45f, 0.6f), V(0f, 0.7f));
                m.Move(0f, 0f, 0f, 14f).Lathe(6, glow, glow, 1f, V(0.815f, 0.1f), V(0.815f, 0.18f));
                break;

            case "Pine":
                m.Move(0f, 0f, 0f).Lathe(6, Dark(main, 0.5f), Dark(main, 0.6f), 0f, V(0.16f, 0f), V(0.14f, 0.7f));
                for (int i = 0; i < 4; i++)
                {
                    float y = 0.5f + i * 0.72f, r = 1.05f - i * 0.23f;
                    m.Lathe(7, main, glow, 0.15f, V(r, y), V(r * 0.45f, y + 0.6f), V(0f, y + 1.05f));
                }
                break;

            case "Torch":
                m.Move(0f, 0f, 0f, 4f).Lathe(6, Dark(main), main, 0f, V(0.12f, 0f), V(0.09f, 1.9f), V(0.24f, 2.1f), V(0.27f, 2.3f));
                m.Lathe(6, glow, Pale(glow, 0.7f), 1f, V(0.2f, 2.28f), V(0.3f, 2.5f), V(0.18f, 2.85f), V(0f, 3.25f));
                break;

            case "Barrel":
                m.Move(0f, 0f, 0f).Lathe(9, Dark(main, 0.7f), main, 0f, V(0.42f, 0f), V(0.56f, 0.45f), V(0.42f, 0.95f), V(0f, 0.95f));
                m.Lathe(9, glow, glow, 0.4f, V(0.5f, 0.2f), V(0.53f, 0.28f)).Lathe(9, glow, glow, 0.4f, V(0.53f, 0.66f), V(0.5f, 0.74f));
                m.Move(0.75f, 0f, 0.35f).Lathe(8, Dark(main, 0.6f), main, 0f, V(0.3f, 0f), V(0.4f, 0.3f), V(0.3f, 0.65f), V(0f, 0.65f));
                break;

            case "Coral":
                for (int i = 0; i < 6; i++)
                {
                    float a = (i - 2.5f) * 0.42f, h = 2.2f - Mathf.Abs(i - 2.5f) * 0.32f;
                    m.Move(a * 0.35f, -0.1f, (i % 2) * 0.3f).Tube(5, 0.16f, 0.1f, main, glow, 0.35f, Vector3.zero, new Vector3(a * 0.4f, h * 0.45f, 0f), new Vector3(a * 0.9f, h * 0.75f, 0f), new Vector3(a * 1.05f, h, 0f));
                    m.Move(a * 1.4f, h - 0.12f, (i % 2) * 0.3f).Ball(0.15f, glow, Pale(glow), 0.6f, 6);
                }
                break;

            case "Rib":
                for (int i = 0; i < 3; i++)
                {
                    float s = 1f - i * 0.2f;
                    m.Move(0f, -0.1f, i * 0.9f).Tube(6, 0.2f * s, 0.03f, Color.Lerp(main, glow, 0.6f), glow, 0.15f, Vector3.zero, new Vector3(0.55f, 1.1f, 0f) * s, new Vector3(0.6f, 2.1f, 0f) * s, new Vector3(0.1f, 2.95f, 0f) * s, new Vector3(-0.75f, 3.35f, 0f) * s);
                }
                break;

            case "Cactus":
                main = new Color(0.42f, 0.56f, 0.3f);
                m.Move(0f, -0.05f, 0f).Lathe(7, Dark(main, 0.75f), main, 0f, V(0.26f, 0f), V(0.32f, 0.9f), V(0.3f, 1.9f), V(0.16f, 2.2f), V(0f, 2.28f));
                m.Tube(6, 0.15f, 0.17f, Dark(main, 0.75f), main, 0f, new Vector3(0.2f, 0.85f, 0f), new Vector3(0.75f, 0.95f, 0f), new Vector3(0.82f, 1.25f, 0f), new Vector3(0.82f, 1.65f, 0f));
                m.Tube(6, 0.13f, 0.15f, Dark(main, 0.75f), main, 0f, new Vector3(-0.2f, 1.15f, 0f), new Vector3(-0.62f, 1.22f, 0f), new Vector3(-0.68f, 1.5f, 0f), new Vector3(-0.68f, 1.8f, 0f));
                m.Move(0f, 2.28f, 0f).Ball(0.14f, glow, Pale(glow), 0.7f, 6);
                break;

            case "Lollipop":
                m.Move(0f, 0f, 0f).Lathe(6, Color.white, Color.white, 0.1f, V(0.07f, 0f), V(0.07f, 1.7f));
                for (int i = 0; i < 4; i++)
                {
                    float r = 0.8f - i * 0.2f;
                    m.Move(0f, 2.35f, 0f, 0f, 90f).Lathe(16, i % 2 == 0 ? main : Color.white, i % 2 == 0 ? glow : Color.white, 0.25f,
                        V(Mathf.Max(0f, r - 0.2f), -0.14f - i * 0.02f), V(r, -0.12f), V(r, 0.12f), V(Mathf.Max(0f, r - 0.2f), 0.14f + i * 0.02f));
                }
                break;

            case "Cane":
                var cane = new Vector3[15];
                for (int i = 0; i < 15; i++)
                    cane[i] = i < 8 ? new Vector3(0f, i * 0.27f, 0f) : new Vector3(0.45f - 0.45f * Mathf.Cos((i - 7) * 0.45f), 1.89f + 0.5f * Mathf.Sin((i - 7) * 0.45f), 0f);
                for (int i = 0; i < 14; i++)
                    m.Move(0f, 0f, 0f).Tube(7, 0.17f, 0.17f, i % 2 == 0 ? main : Color.white, i % 2 == 0 ? main : Color.white, 0.2f, cane[i], cane[i + 1]);
                break;

            case "Gumdrop":
                for (int i = 0; i < 3; i++)
                {
                    float s = new[] { 1f, 0.7f, 0.55f }[i];
                    m.Move(new[] { 0f, 0.95f, -0.8f }[i], 0f, -i * 0.2f, 0f, 0f, s).Lathe(10, i == 1 ? glow : main, Pale(i == 1 ? glow : main), 0.3f, V(0.66f, 0f), V(0.62f, 0.3f), V(0.48f, 0.72f), V(0.26f, 0.98f), V(0f, 1.05f));
                }
                break;

            case "Tombstone":
                m.Move(0f, -0.1f, 0f, 6f).Box(new Vector3(0.95f, 1.15f, 0.24f), Dark(main, 0.6f), main, 0f);
                m.Move(-0.08f, 1.03f, 0f, 6f, 90f).Lathe(12, main, main, 0f, V(0f, -0.12f), V(0.475f, -0.12f), V(0.475f, 0.12f), V(0f, 0.12f));
                m.Move(-0.02f, 0.5f, -0.14f, 6f).Box(new Vector3(0.1f, 0.6f, 0.04f), glow, glow, 0.8f);
                m.Move(-0.04f, 0.8f, -0.14f, 6f).Box(new Vector3(0.36f, 0.1f, 0.04f), glow, glow, 0.8f);
                break;

            case "Pumpkin":
                main = new Color(0.86f, 0.42f, 0.1f);
                m.Move(0f, 0.5f, 0f).Ball(0.62f, Dark(main, 0.65f), main, 0.1f, 9, 0.8f);
                m.Move(0f, 0.95f, 0f, 10f).Lathe(5, Dark(main, 0.4f), Dark(main, 0.5f), 0f, V(0.09f, 0f), V(0.05f, 0.28f), V(0f, 0.28f));
                for (int s = -1; s <= 1; s += 2) m.Move(s * 0.22f, 0.5f, -0.56f, 45f).Box(new Vector3(0.15f, 0.15f, 0.06f), glow, Pale(glow), 1f);
                m.Move(0f, 0.22f, -0.56f).Box(new Vector3(0.5f, 0.11f, 0.06f), glow, Pale(glow), 1f);
                break;

            case "Lamp":
                m.Move(0f, 0f, 0f).Lathe(6, Dark(main), main, 0f, V(0.22f, 0f), V(0.08f, 0.2f), V(0.06f, 2.6f), V(0.2f, 2.68f));
                m.Lathe(6, glow, Pale(glow), 1f, V(0.15f, 2.68f), V(0.25f, 3.15f));
                m.Lathe(6, main, Dark(main), 0f, V(0.36f, 3.15f), V(0f, 3.45f));
                break;
        }
        return m.Build(prop);
    }

    private static void Shroom(PropMesh m, float x, float z, float s, float tilt, Color main, Color glow)
    {
        m.Move(x, -0.05f, z, tilt, 0f, s);
        m.Lathe(8, Dark(glow, 0.35f), Color.Lerp(Dark(glow, 0.6f), Color.white, 0.2f), 0.15f, V(0.3f, 0f), V(0.18f, 0.6f), V(0.2f, 1.75f));
        m.Lathe(12, glow, Dark(glow, 0.7f), 1f, V(0.2f, 1.72f), V(1.12f, 1.55f));                                   // lit gills
        m.Lathe(12, main, Color.Lerp(main, glow, 0.55f), 0.2f, V(1.18f, 1.52f), V(1.12f, 1.85f), V(0.8f, 2.25f), V(0.4f, 2.45f), V(0f, 2.5f));
        for (int i = 0; i < 5; i++)                                                                                // spots
        {
            float a = i * 1.2566f - 1.57f;
            Vector3 p = Quaternion.Euler(0f, 0f, tilt) * new Vector3(Mathf.Cos(a) * 0.85f, 2.14f, Mathf.Sin(a) * 0.85f) * s;
            m.Move(x + p.x, p.y - 0.05f, z + p.z, 0f, 0f, s).Ball(0.15f, glow, Pale(glow), 1f, 6, 0.6f);
        }
    }
}
