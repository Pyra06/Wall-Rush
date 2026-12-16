using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class ConditionalFieldAttribute : PropertyAttribute
{
    public string conditionField;

    public ConditionalFieldAttribute(string conditionField)
    {
        this.conditionField = conditionField;
    }
}

#if UNITY_EDITOR

[CustomPropertyDrawer(typeof(ConditionalFieldAttribute))]
public class ConditionalFieldDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        ConditionalFieldAttribute cond = (ConditionalFieldAttribute)attribute;

        // find the condition field (bool) on the same object
        SerializedProperty conditionProp = property.serializedObject.FindProperty(cond.conditionField);
        if (conditionProp != null && conditionProp.propertyType == SerializedPropertyType.Boolean)
        {
            if (conditionProp.boolValue)
            {
                EditorGUI.PropertyField(position, property, label, true);
            }
        }
        else
        {
            EditorGUI.PropertyField(position, property, label, true); // fallback
        }
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        ConditionalFieldAttribute cond = (ConditionalFieldAttribute)attribute;
        SerializedProperty conditionProp = property.serializedObject.FindProperty(cond.conditionField);

        if (conditionProp != null && conditionProp.propertyType == SerializedPropertyType.Boolean && !conditionProp.boolValue)
        {
            return 0; // hide completely
        }
        return EditorGUI.GetPropertyHeight(property, label, true);
    }
}
#endif

public class AutoObjectPool : MonoBehaviour
{
    [Header("Objects that are in the pool")]
    public List<GameObject> pooledObjects = new List<GameObject>();

    [Header("Pool Settings")]
    public PoolType poolType;
    public bool isThemeBased = false;

    [ConditionalField("isThemeBased")]
    public string themeID;
    [ConditionalField("isThemeBased")]
    public int variationType;

    private bool warnedEmpty;

    private void Start()
    {
        // Collect all children into the pool
        foreach (Transform child in transform)
        {
            if (!pooledObjects.Contains(child.gameObject))
            {
                pooledObjects.Add(child.gameObject);
                child.gameObject.SetActive(false); // start inactive
            }
        }

        // Nothing placed in the scene for this theme pool: take a template from RoadsideLibrary (if it has art)
        if (isThemeBased && pooledObjects.Count == 0)
        {
            GameObject template = RoadsideLibrary.CreateTemplate(themeID, poolType, transform.GetSiblingIndex(), transform);
            if (template != null) pooledObjects.Add(template);
        }

        // Register this pool with the manager
        if (ObjectPoolManager.Instance != null)
        {
            if (isThemeBased && !string.IsNullOrEmpty(themeID))
            {
                ObjectPoolManager.Instance.SetReference(themeID, poolType, this);
            }
            else
            {
                ObjectPoolManager.Instance.SetReference(poolType, this);
            }
        }
        else
        {
            Debug.LogError($"[AutoObjectPool] No ObjectPoolManager instance found for {poolType} {(isThemeBased ? "(" + themeID + ")" : "")}");
        }
    }

    private GameObject CreateEmptyFallback(Vector3 position, Quaternion rotation)
    {
        // Pool has no template (e.g. theme side-object pools that were never populated).
        // Returns an empty GameObject so callers keep working; populate the pool in the scene to fix.
        if (!warnedEmpty)
        {
            warnedEmpty = true;
            Debug.LogWarning($"[AutoObjectPool] Pool '{name}' ({poolType}{(isThemeBased ? ", " + themeID : "")}) is empty. Using empty fallback objects.");
        }
        GameObject emptyFallback = new GameObject($"{poolType}_Fallback");
        emptyFallback.transform.SetPositionAndRotation(position, rotation);
        pooledObjects.Add(emptyFallback);
        return emptyFallback;
    }

    /// <summary>
    /// Spawns an object from the pool while preserving its original rotation.
    /// </summary>
    public GameObject Spawn(Vector3 position)
    {
        for (int i = 0; i < pooledObjects.Count; i++)
        {
            GameObject obj = pooledObjects[i];
            if (obj != null && !obj.activeInHierarchy)
            {
                obj.transform.position = position;
                obj.transform.SetParent(null);
                obj.SetActive(true);
                return obj;
            }
        }

        if (pooledObjects.Count == 0 || pooledObjects[0] == null)
        {
            return CreateEmptyFallback(position, Quaternion.identity);
        }

        GameObject newObj = Instantiate(pooledObjects[0], position, pooledObjects[0].transform.rotation, transform);
        pooledObjects.Add(newObj);
        newObj.transform.SetParent(null);
        newObj.SetActive(true);
        return newObj;
    }

    /// <summary>
    /// Spawns an object from the pool.
    /// </summary>
    public GameObject Spawn(Vector3 position, Quaternion rotation)
    {
        for (int i = 0; i < pooledObjects.Count; i++)
        {
            GameObject obj = pooledObjects[i];
            if (obj != null && !obj.activeInHierarchy)
            {
                obj.transform.SetPositionAndRotation(position, rotation);
                obj.transform.SetParent(null);
                obj.SetActive(true);
                return obj;
            }
        }

        // If no inactive object found, grow the pool:
        if (pooledObjects.Count == 0 || pooledObjects[0] == null)
        {
            return CreateEmptyFallback(position, rotation);
        }

        GameObject newObj = Instantiate(pooledObjects[0], position, rotation, transform);
        pooledObjects.Add(newObj);
        newObj.transform.SetParent(null);
        newObj.SetActive(true);
        return newObj;
    }

    /// <summary>
    /// Despawns (deactivates) an object, returning it to the pool.
    /// </summary>
    public void Despawn(GameObject obj)
    {
        if (obj == null) return;

        if (pooledObjects.Contains(obj))
        {
            obj.SetActive(false);
            obj.transform.SetParent(transform); // keep it organized
        }
        else
        {
            Debug.LogWarning($"[AutoObjectPool] Tried to despawn {obj.name}, but it's not in the pool!");
        }
    }
}