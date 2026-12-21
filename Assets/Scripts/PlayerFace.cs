using System.Collections.Generic;
using UnityEngine;

/// <summary>Five supporting lines of the actual rear polygon, including the two corners that converge on morph.</summary>
public sealed class PlayerFace
{
    private static readonly int Edges = Shader.PropertyToID("_Edges");
    private static readonly int Visibility = Shader.PropertyToID("_Visibility");
    private readonly Material material = new Material(Resources.Load<Shader>("WallRushFace"));
    private readonly Mesh snapshot = new Mesh { name = "Player contour" };
    private readonly List<Vector3> vertices = new List<Vector3>(20);
    private readonly List<int> corners = new List<int>(5);
    private readonly Vector4[] edges = new Vector4[5];
    private SkinnedMeshRenderer skin;
    private Vector2 lastWeights;

    public void SetTheme(ThemeFx theme)
    {
        Color low = theme.world == World.Citadel ? new Color(0.105f, 0.034f, 0.39f)
            : theme.world == World.Hollow ? new Color(0.06f, 0.06f, 0.06f)
            : theme.trailColor.linear * 0.24f;
        Color high = theme.world == World.Citadel ? new Color(0.45f, 0.31f, 0.96f)
            : theme.world == World.Hollow ? new Color(1.0f, 1.0f, 1.0f)
            : Color.Lerp(theme.trailColor, Color.white, 0.28f).linear;
        material.SetVector("_Low", low);
        material.SetVector("_High", high);
        material.SetFloat("_Mono", theme.world == World.Hollow ? 1f : 0f);
    }

    public void Attach(SkinnedMeshRenderer renderer)
    {
        skin = renderer;
        lastWeights = Vector2.negativeInfinity;
        skin.sharedMaterials = new[] { skin.sharedMaterial, material };
    }

    public void Draw(float shown, bool rainbow)
    {
        material.SetVector(Visibility, new Vector4(shown, rainbow ? 0f : 1f, 0f, 0f));
        Vector2 weights = new Vector2(skin.GetBlendShapeWeight(0), skin.GetBlendShapeWeight(1));
        if (weights == lastWeights) return;
        lastWeights = weights;

        // The FBX isn't CPU readable. Bake its 20 vertices only on a change of blend weights.
        skin.BakeMesh(snapshot);
        snapshot.GetVertices(vertices);
        if (corners.Count == 0)
        {
            // The rear cap occupies the right UV island. UV order survives both corner merges,
            // unlike sorting by deformed positions or relying on platform-specific vertex indices.
            Vector2[] uv = snapshot.uv;
            for (int i = 0; i < uv.Length; i++)
                if (uv[i].x > 0.5f) corners.Add(i);
            float Angle(int i) => Mathf.Atan2(uv[i].y - 0.25f, uv[i].x - 0.75f);
            corners.Sort((a, b) => Angle(a).CompareTo(Angle(b)));
        }

        for (int i = 0; i < edges.Length; i++)
        {
            Vector2 a = vertices[corners[i]] * 100f;
            Vector2 b = vertices[corners[(i + 1) % edges.Length]] * 100f;
            Vector2 n = Vector2.Perpendicular(a - b).normalized;
            edges[i] = new Vector4(n.x, n.y, -Vector2.Dot(n, a), 0f);
        }
        material.SetVectorArray(Edges, edges);
    }

    public void Dispose()
    {
        Object.Destroy(snapshot);
        Object.Destroy(material);
    }
}
