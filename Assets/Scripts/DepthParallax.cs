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

    public void SetBackground(Transform background)
    {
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

        foreach (Layer l in layers)
        {
            if (l.t == null) continue;
            float s = 1f + l.near * zoom + Mathf.Sin(time * 0.45f + l.phase) * 0.006f;
            float offset = x * Mathf.Lerp(1.7f, -0.9f, l.near) + Mathf.Sin(time * 0.33f + l.phase) * Mathf.Lerp(0.5f, 0.18f, l.near);

            // Never slide a layer so far that its edge becomes visible
            float view = tanHalfWidth * (l.t.position.z - camPos.z), slack = Mathf.Max(0f, l.halfWidth * s - view);
            offset = Mathf.Clamp(offset, camPos.x - slack - l.basePos.x, camPos.x + slack - l.basePos.x);

            l.t.localScale = new Vector3(l.baseScale.x * s, l.baseScale.y * s, l.baseScale.z);
            float ground = RoadY - l.t.parent.localPosition.y; // keep the road level still while zooming
            l.t.localPosition = new Vector3(l.basePos.x + offset, ground + (l.basePos.y - ground) * s, l.basePos.z);
        }
    }
}
