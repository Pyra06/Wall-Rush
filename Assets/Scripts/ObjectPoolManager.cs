using System.Collections.Generic;
using UnityEngine;

public enum PoolType
{
    PentaWall,
    CubeWall,
    PyramidWall,
    FilledWall,
    WallHolder,
    Diamond,
    RightSideObjects,
    LeftSideObjects,
    RightRoadSideObjects,
    LeftRoadSideObjects,
}

public struct PoolKey : System.IEquatable<PoolKey>
{
    public string themeID;
    public PoolType category;

    public PoolKey(string themeID, PoolType category)
    {
        this.themeID = themeID;
        this.category = category;
    }

    // IEquatable avoids boxing on every Dictionary lookup
    public bool Equals(PoolKey other)
    {
        return themeID == other.themeID && category == other.category;
    }

    public override bool Equals(object obj)
    {
        return obj is PoolKey other && Equals(other);
    }

    public override int GetHashCode()
    {
        return (themeID, category).GetHashCode();
    }
}

public class ObjectPoolManager : MonoBehaviour
{
    public static ObjectPoolManager Instance { get; private set; }

    private readonly Dictionary<PoolType, AutoObjectPool> _corePools = new();
    private readonly Dictionary<PoolKey, List<AutoObjectPool>> _themePools = new();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Register a pool reference with its type.
    /// </summary>
    public void SetReference(PoolType poolType, AutoObjectPool objectPool)
    {
        _corePools[poolType] = objectPool; // overwrite if already exists
    }

    /// <summary>
    /// Register a pool for a specific theme + category combo.
    /// </summary>
    public void SetReference(string themeID, PoolType category, AutoObjectPool objectPool)
    {
        var key = new PoolKey(themeID, category);
        
        if (!_themePools.TryGetValue(key, out var list))
        {
            list = new List<AutoObjectPool>();
            _themePools[key] = list;
        }

        if (!list.Contains(objectPool))
        {
            list.Add(objectPool);
        }
    }

    /// <summary>
    /// Get the pool by type.
    /// </summary>
    public AutoObjectPool GetPool(PoolType poolType)
    {
        if (_corePools.TryGetValue(poolType, out AutoObjectPool pool))
        {
            return pool;
        }

        Debug.LogWarning($"[ObjectPoolManager] No pool registered for {poolType}");
        return null;
    }

    /// <summary>
    /// Get a pool by theme + category.
    /// </summary>
    public AutoObjectPool GetPool(string themeID, PoolType category)
    {
        var key = new PoolKey(themeID, category);

        if (_themePools.TryGetValue(key, out var list) && list.Count > 0)
        {
            return list[0];
        }

        Debug.LogWarning($"[ObjectPoolManager] No pool registered for {themeID}:{category}");
        return null;
    }

    public AutoObjectPool GetRandomPool(string themeID, PoolType category)
    {
        var key = new PoolKey(themeID, category);

        if (_themePools.TryGetValue(key, out var list) && list.Count > 0)
        {
            int index = UnityEngine.Random.Range(0, list.Count);
            return list[index];
        }

        Debug.LogWarning($"[ObjectPoolManager] No pool registered for {themeID}:{category}");
        return null;
    }

    // NEW: get all pool holders for a (themeID, category)
    public List<AutoObjectPool> GetThemePoolHolders(string themeID, PoolType category)
    {
        var key = new PoolKey(themeID, category);
        if (_themePools.TryGetValue(key, out var list)) return list;
        return new List<AutoObjectPool>();
    }

    // NEW: count of pool holders for (themeID, category)
    public int GetThemePoolHolderCount(string themeID, PoolType category)
    {
        var key = new PoolKey(themeID, category);
        if (_themePools.TryGetValue(key, out var list)) return list.Count;
        return 0;
    }
}
