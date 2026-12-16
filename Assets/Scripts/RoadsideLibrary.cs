using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Roadside art per theme (Assets/Resources/RoadsideLibrary.asset). An AutoObjectPool that has no children in
/// the scene takes its template from here, so a theme gets scenery by editing this asset instead of dozens of
/// pool objects. Pools that do have children in the scene ignore it.
/// </summary>
[CreateAssetMenu(menuName = "WallRush/Roadside Library")]
public class RoadsideLibrary : ScriptableObject
{
    private const float RoadLevel = -1f; // y of the Track sprite

    [Serializable]
    public class Entry
    {
        public string themeID;
        public PoolType poolType;
        [Tooltip("Multiplies the prefab's own scale. Keep objects clear of the road (|x| < 3).")]
        public float scale = 1f;
        [Tooltip("Pool V1 uses the first prefab, V2 the second, and so on (wraps around).")]
        public GameObject[] prefabs;
    }

    public List<Entry> entries = new List<Entry>();

    private static RoadsideLibrary loaded;
    private static bool tried;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { loaded = null; tried = false; }

    /// <summary>Creates an inactive template for the pool, or returns null when the theme has no art for it.</summary>
    public static GameObject CreateTemplate(string themeID, PoolType type, int variation, Transform parent)
    {
        if (!tried)
        {
            tried = true;
            loaded = Resources.Load<RoadsideLibrary>("RoadsideLibrary");
        }
        Entry entry = loaded != null ? loaded.entries.Find(e => e.themeID == themeID && e.poolType == type) : null;
        if (entry == null || entry.prefabs == null || entry.prefabs.Length == 0) return null;
        GameObject prefab = entry.prefabs[variation % entry.prefabs.Length];
        if (prefab == null) return null;

        // The spawner places the root at y = 0, so the sprite sits on a child that rests on the road plane
        var root = new GameObject(prefab.name);
        root.SetActive(false);
        root.transform.SetParent(parent, false);
        Transform art = Instantiate(prefab, root.transform).transform;
        art.localScale *= entry.scale;

        float bottom = 0f;
        if (art.TryGetComponent<SpriteRenderer>(out var sr) && sr.sprite != null)
        {
            bottom = float.MaxValue;
            foreach (Vector2 v in sr.sprite.vertices) bottom = Mathf.Min(bottom, v.y * art.localScale.y);
        }
        art.localPosition = new Vector3(0f, RoadLevel - bottom, 0f);
        return root;
    }
}
