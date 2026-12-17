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

    private readonly List<Layer> layers = new List<Layer>();
    private float x, velocity, zoom;
    private World world;

    public void SetBackground(Transform background, World world)
    {
        this.world = world;
        x = velocity = zoom = 0;
        layers.Clear();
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
                // Tint the winter layers only. The sun, green valley and spring trees
                // are separate images seen through the stone opening.
                renderer.color = i switch
                {
                    0 => ThemeFx.RGB(0xabaabb),
                    3 => ThemeFx.RGB(0xcac9d6),
                    4 or 6 => ThemeFx.RGB(0xc1becb),
                    8 => ThemeFx.RGB(0xe2dbe2),
                    _ => renderer.color
                };
            }
            // Keep the indices of replacement layers stable when hiding their painted counterparts.
            if ((world == World.Reef && i is 3 or 6) || (world == World.Bloom && i >= 5)
                || (world == World.Hollow && i is 3 or 7)
                || (world == World.Cove && i == 7))
                renderer.enabled = false;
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
            float offset = x * Mathf.Lerp(1.8f, -1.3f, l.near) + Mathf.Sin(time * 0.33f + l.phase) * Mathf.Lerp(0.8f, 0.18f, l.near);
            float rise = 0f;
            // Back to front, excluding the legacy side sprites. The focal art sits below the meter.
            switch (world, index)
            {
                case (World.Alpine, 2):
                    // The illustrated inner sky must keep covering the stone arch at wide FOV.
                    s = 1.05f + zoom;
                    offset = -x * 2.5f;
                    break;
                case (World.Alpine, 3):
                case (World.Fossil, 1): offset += 8 * Mathf.Sin(time * 0.17f); break;
                case (World.Cove, 5): offset += 3 * Mathf.Sin(time * 0.32f); rise = 0.3f * Mathf.Sin(time * 1.3f); break;
                case (World.Cove, 6): s = 0.82f; rise = -1.08f; break;
                case (World.Orbit, 2): l.t.localRotation = Quaternion.Euler(0, 0, time * 6); rise = -2.2f; break;
                case (World.Orbit, 4): rise = Mathf.Sin(time * 0.64f); offset += 1.2f * Mathf.Cos(time * 0.53f); break;
                case (World.Bloom, 0): rise = -13f; s = 1.12f; break;
                case (World.Reef, 1): offset += 9f * Mathf.Sin(time * 0.4f); break;
                case (World.Fossil, 6): s = 0.64f; rise = -2.04f; break;
                case (World.Sugar, 5): offset += Mathf.Sin(time * 0.9f) * 0.72f; s = 1.21f; rise = 2.2f; break;
                case (World.Hollow, 6): s = 0.84f; rise = -1.8f; break;
            }

            // Never slide a layer so far that its edge becomes visible
            float distance = l.t.parent.TransformPoint(l.basePos).z - camPos.z;
            float view = tanHalfWidth * distance, slack = Mathf.Max(0f, l.halfWidth * s - view);
            offset = Mathf.Clamp(offset, camPos.x - slack - l.basePos.x, camPos.x + slack - l.basePos.x);

            // Only stretch the far gradient, not the silhouettes, in the wide shop composition.
            bool sky = index == 0 || (world == World.Orbit && index == 1);
            float width = sky ? Mathf.Max(s, 1.26f * view / Mathf.Max(l.halfWidth, 1)) : s;
            float ground = RoadY - l.t.parent.localPosition.y; // keep the road level still while zooming
            Vector3 authored = new(l.basePos.x + offset, ground + (l.basePos.y - ground) * s + rise, l.basePos.z);
            // Move the illustrations behind the solid skyline along the same camera rays.
            // Compute their original parallax first so the image composition never changes.
            float ratio = (934f - index * 5f) / distance;
            Vector3 eye = l.t.parent.InverseTransformPoint(camPos);
            l.t.localPosition = eye + (authored - eye) * ratio;
            l.t.localScale = new(l.baseScale.x * width * ratio, l.baseScale.y * s * ratio, l.baseScale.z);
        }
    }
}
