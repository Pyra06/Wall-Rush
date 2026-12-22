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
    private readonly List<Material> sharedMats = new List<Material>(2);
    private readonly Vector4[] edges = new Vector4[5];
    private SkinnedMeshRenderer skin;
    private Mesh lastSourceMesh;
    private Vector2 lastWeights;

    public void SetTheme(ThemeFx theme)
    {
        if (material == null) return;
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
        if (skin == null || material == null) return;
        if (skin.sharedMesh != lastSourceMesh)
        {
            lastSourceMesh = skin.sharedMesh;
            corners.Clear();
        }
        skin.sharedMaterials = new[] { skin.sharedMaterial, material };
    }

    public void Draw(float shown, bool rainbow)
    {
        if (skin == null || material == null) return;

        // If another script accessed skin.material (e.g. RUSH/Continue), Unity auto-cloned slot [1]
        // into a detached copy. Re-attach our live overlay material with zero per-frame allocations.
        sharedMats.Clear();
        skin.GetSharedMaterials(sharedMats);
        if (sharedMats.Count < 2 || sharedMats[1] != material)
        {
            if (sharedMats.Count >= 2 && sharedMats[1] != null && sharedMats[1].shader == material.shader)
                Object.Destroy(sharedMats[1]);
            Material baseMat = sharedMats.Count > 0 ? sharedMats[0] : skin.sharedMaterial;
            skin.sharedMaterials = new[] { baseMat, material };
        }

        material.SetVector(Visibility, new Vector4(shown, rainbow ? 0f : 1f, 0f, 0f));
        Vector2 weights = new Vector2(skin.GetBlendShapeWeight(0), skin.GetBlendShapeWeight(1));
        if (weights == lastWeights) return;
        lastWeights = weights;

        // Player.fbx has Read/Write enabled so BakeMesh works identically on Android/iOS IL2CPP and Editor.
        skin.BakeMesh(snapshot, false);
        snapshot.GetVertices(vertices);
        if (vertices.Count < 5) return;

        if (corners.Count < 5)
        {
            corners.Clear();
            // The rear cap occupies the right UV island. UV order survives both corner merges,
            // unlike sorting by deformed positions or relying on platform-specific vertex indices.
            Vector2[] uv = snapshot.uv;
            if (uv != null && uv.Length == vertices.Count)
            {
                for (int i = 0; i < uv.Length; i++)
                    if (uv[i].x > 0.5f) corners.Add(i);
                float Angle(int i) => Mathf.Atan2(uv[i].y - 0.25f, uv[i].x - 0.75f);
                corners.Sort((a, b) => Angle(a).CompareTo(Angle(b)));
            }

            // Geometric fallback if UV data were ever unavailable: select vertices on the rear face (min Z).
            if (corners.Count < 5)
            {
                corners.Clear();
                float minZ = float.MaxValue;
                for (int i = 0; i < vertices.Count; i++)
                    if (vertices[i].z < minZ) minZ = vertices[i].z;
                for (int i = 0; i < vertices.Count; i++)
                    if (vertices[i].z <= minZ + 0.002f) corners.Add(i);
                corners.Sort((a, b) => Mathf.Atan2(vertices[a].y, vertices[a].x).CompareTo(Mathf.Atan2(vertices[b].y, vertices[b].x)));
            }
        }

        if (corners.Count < 5) return;

        for (int i = 0; i < edges.Length; i++)
        {
            int idxA = corners[i];
            int idxB = corners[(i + 1) % edges.Length];
            if (idxA >= vertices.Count || idxB >= vertices.Count) return;
            Vector2 a = vertices[idxA] * 100f;
            Vector2 b = vertices[idxB] * 100f;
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
