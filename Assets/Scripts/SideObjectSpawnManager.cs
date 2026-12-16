using UnityEngine;
using System.Collections.Generic;
using System.Collections;

public struct SpawnedObjects
{
    public AutoObjectPool AutoObjectPool;
    public GameObject Object;
}

public class SideObjectSpawnManager : MonoBehaviour
{
    [Tooltip("Off: the old roadside pictures are not spawned; SideWorld fills the sides instead. Pools and art stay in the project.")]
    public bool spawnSideObjects = false;

    public int spawnCount = 5; // Number of prefabs to maintain
    public int spawnCountTrack = 5; // Number of prefabs to maintain
    public float zStart = -4f;
    public float zEnd = 52.5f;
    public int prefabSpeedBias = 10;
    private bool canCheck = false;

    // Left side spawn range
    public float xMinLeft = -16f;
    public float xMaxLeft = -6f;

    // Right side spawn range
    public float xMinRight = 6f;
    public float xMaxRight = 16f;

    // Left side spawn track range
    public float xLeftTrack = -3.5f;
    public float xRightTrack = 3f;

    private List<SpawnedObjects> spawnedObjectsLeft = new List<SpawnedObjects>();
    private List<SpawnedObjects> spawnedObjectsRight = new List<SpawnedObjects>();

    private List<SpawnedObjects> spawnedObjectsLeftTrack = new List<SpawnedObjects>();
    private List<SpawnedObjects> spawnedObjectsRightTrack = new List<SpawnedObjects>();

    private float lastSpawnedXLeft;
    private float lastSpawnedXRight;

    public GameManager wallController; // Reference to the wall's speed

    void Update()
    {
        if (!spawnSideObjects || wallController == null || !wallController.gameRunning)
        {
            return;
        }

        MovePrefabs();

        if (canCheck)
        {
            CheckAndSpawnNewPrefab();
        }
    }

    private void Awake()
    {
        if (wallController == null) wallController = GetComponent<GameManager>();
    }

    private void OnEnable()
    {
        canCheck = false;

        // Disabled in the scene by default; GameManager.ResetGame() enables it, which re-initializes here.
        if (ObjectPoolManager.Instance == null || ThemeManager.Instance == null || ThemeManager.Instance.activeTheme == null) return;

        InitializePrefabs();
    }

    public void InitializePrefabs()
    {
        ClearAllPrefabs(); // never stack a second set on top of an existing one
        if (!spawnSideObjects) return;

        float zStep = (zEnd - zStart) / (spawnCount - 1);
        string themeID = ThemeManager.Instance.activeTheme.themeID;

        lastSpawnedXLeft = Random.Range(xMinLeft, xMaxLeft);
        lastSpawnedXRight = Random.Range(xMinRight, xMaxRight);

        for (int i = 0; i < spawnCount; i++)
        {
            float randomXLeft = GetBiasedX(ref lastSpawnedXLeft, xMinLeft, xMaxLeft);
            float randomXRight = GetBiasedX(ref lastSpawnedXRight, xMinRight, xMaxRight);
            float zPosition = zStart + zStep * i;

            AutoObjectPool leftPool = ObjectPoolManager.Instance.GetRandomPool(themeID, PoolType.LeftSideObjects);
            AutoObjectPool rightPool = ObjectPoolManager.Instance.GetRandomPool(themeID, PoolType.RightSideObjects);
            
            if (leftPool == null || rightPool == null)
            {
                Debug.LogError("[InitializePrefabs] Missing pool for roadside objects");
                continue;
            }

            // spawn from pools
            GameObject leftObj = leftPool.Spawn(new Vector3(randomXLeft, 0, zPosition));

            GameObject rightObj = rightPool.Spawn(new Vector3(randomXRight, 0, zPosition));

            SpawnedObjects spawnedObjectLeft = new SpawnedObjects();
            spawnedObjectLeft.AutoObjectPool = leftPool;
            spawnedObjectLeft.Object = leftObj;

            spawnedObjectsLeft.Add(spawnedObjectLeft);

            SpawnedObjects spawnedObjectRight = new SpawnedObjects();
            spawnedObjectRight.AutoObjectPool = rightPool;
            spawnedObjectRight.Object = rightObj;

            spawnedObjectsRight.Add(spawnedObjectRight);

            StartCoroutine(FadeInImagesBasedOnDistance(leftObj, leftObj.transform, 10f));
            StartCoroutine(FadeInImagesBasedOnDistance(rightObj, rightObj.transform, 10f));
        }

        for (int i = 0; i < spawnCountTrack; i++)
        {
            float randomXLeftTrack = xLeftTrack;
            float randomXRightTrack = xRightTrack;
            float zPosition = zStart + zStep * i;

            AutoObjectPool leftTrackPool = ObjectPoolManager.Instance.GetRandomPool(themeID, PoolType.LeftRoadSideObjects);
            AutoObjectPool rightTrackPool = ObjectPoolManager.Instance.GetRandomPool(themeID, PoolType.RightRoadSideObjects);

            if (leftTrackPool == null || rightTrackPool == null)
            {
                Debug.LogError("[InitializePrefabs] Missing pool for track objects");
                continue;
            }

            GameObject leftObjTrack = leftTrackPool.Spawn(
                new Vector3(xLeftTrack, 0, zPosition)
            );

            GameObject rightObjTrack = rightTrackPool.Spawn(
                new Vector3(xRightTrack, 0, zPosition)
            );


            SpawnedObjects spawnedObjectLeft = new SpawnedObjects();
            spawnedObjectLeft.AutoObjectPool = leftTrackPool;
            spawnedObjectLeft.Object = leftObjTrack;

            spawnedObjectsLeftTrack.Add(spawnedObjectLeft);

            SpawnedObjects spawnedObjectRight = new SpawnedObjects();
            spawnedObjectRight.AutoObjectPool = rightTrackPool;
            spawnedObjectRight.Object = rightObjTrack;

            spawnedObjectsRightTrack.Add(spawnedObjectRight);

            StartCoroutine(FadeInImagesBasedOnDistance(leftObjTrack, leftObjTrack.transform, 3.5f));
            StartCoroutine(FadeInImagesBasedOnDistance(rightObjTrack, rightObjTrack.transform, 3.5f));
        }
        canCheck = true;
    }

    /*IEnumerator FadeInImageBasedOnDistance(SpriteRenderer img, float moveSpeed)
    {
        float fadeDistance = 15f; // Distance over which the fade happens
        float duration = fadeDistance / moveSpeed; // Time = Distance / Speed

        Color color = img.color;
        color.a = 0f;
        img.color = color;

        float elapsed = 0f;

        while (elapsed < duration)
        {   
            if (img == null)
            {
                break;
            }

            float t = elapsed / duration;
            color.a = Mathf.Lerp(0f, 1f, t);
            img.color = color;

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (img == null)
        {
            yield break;
        }

        color.a = 1f;
        img.color = color;
    }*/

    IEnumerator FadeInImagesBasedOnDistance(GameObject obj, Transform movingObject, float fadeDistance = 5f)
    {
        if (obj == null || movingObject == null)
            yield break;

        // Get all SpriteRenderers in the object and its children
        SpriteRenderer[] renderers = obj.GetComponentsInChildren<SpriteRenderer>();
        if (renderers.Length == 0)
            yield break;

        Vector3 startPosition = movingObject.position;

        // Set all alpha to 0 at start
        foreach (var r in renderers)
        {
            if (r == null) continue;
            Color c = r.color;
            c.a = 0f;
            r.color = c;
        }

        while (true)
        {
            // Stop if the object was returned to the pool mid-fade (otherwise this loop never ends
            // and fights with the next fade when the object is reused)
            if (obj == null || movingObject == null || !obj.activeInHierarchy)
                yield break;

            float distance = Vector3.Distance(startPosition, movingObject.position);
            float t = Mathf.Clamp01(distance / fadeDistance);

            // Update all renderers’ alpha
            foreach (var r in renderers)
            {
                if (r == null) continue;
                Color c = r.color;
                c.a = t;
                r.color = c;
            }

            if (t >= 1f)
                break;

            yield return null;
        }

        // Ensure final alpha = 1
        foreach (var r in renderers)
        {
            if (r == null) continue;
            Color c = r.color;
            c.a = 1f;
            r.color = c;
        }
    }

    void MovePrefabs()
    {
        float dt = Time.deltaTime;
        Vector3 sideDelta = (wallController.EffectiveSpeed + prefabSpeedBias) * dt * Vector3.back;
        Vector3 trackDelta = wallController.EffectiveSpeed * dt * Vector3.back;

        MoveList(spawnedObjectsLeft, sideDelta);
        MoveList(spawnedObjectsRight, sideDelta);
        MoveList(spawnedObjectsLeftTrack, trackDelta);
        MoveList(spawnedObjectsRightTrack, trackDelta);
    }

    private static void MoveList(List<SpawnedObjects> list, Vector3 delta)
    {
        for (int i = 0; i < list.Count; i++)
        {
            GameObject go = list[i].Object;
            if (go != null) go.transform.Translate(delta);
        }
    }

    void CheckAndSpawnNewPrefab()
    {
        float threshold = zEnd - (zEnd - zStart) / (spawnCount - 1);
        string themeID = ThemeManager.Instance.activeTheme.themeID;

        if (IsFurthestBelow(spawnedObjectsLeft, threshold))
        {
            AutoObjectPool leftPool = ObjectPoolManager.Instance.GetRandomPool(themeID, PoolType.LeftSideObjects);
            SpawnNewPrefab(ref spawnedObjectsLeft, ref lastSpawnedXLeft, xMinLeft, xMaxLeft, leftPool, 10f);
        }

        if (IsFurthestBelow(spawnedObjectsRight, threshold))
        {
            AutoObjectPool rightPool = ObjectPoolManager.Instance.GetRandomPool(themeID, PoolType.RightSideObjects);
            SpawnNewPrefab(ref spawnedObjectsRight, ref lastSpawnedXRight, xMinRight, xMaxRight, rightPool, 10f);
        }

        if (IsFurthestBelow(spawnedObjectsLeftTrack, threshold))
        {
            AutoObjectPool leftTrackPool = ObjectPoolManager.Instance.GetRandomPool(themeID, PoolType.LeftRoadSideObjects);
            SpawnNewPrefabTrack(ref spawnedObjectsLeftTrack, xLeftTrack, leftTrackPool, 3.5f);
        }

        if (IsFurthestBelow(spawnedObjectsRightTrack, threshold))
        {
            AutoObjectPool rightTrackPool = ObjectPoolManager.Instance.GetRandomPool(themeID, PoolType.RightRoadSideObjects);
            SpawnNewPrefabTrack(ref spawnedObjectsRightTrack, xRightTrack, rightTrackPool, 3.5f);
        }
    }

    private static bool IsFurthestBelow(List<SpawnedObjects> list, float threshold)
    {
        if (list.Count == 0) return false; // pool was missing at init -> nothing to recycle
        GameObject furthest = list[list.Count - 1].Object;
        return furthest != null && furthest.transform.position.z <= threshold;
    }

    void SpawnNewPrefab(ref List<SpawnedObjects> spawnedObjects, ref float lastX, float xMin, float xMax, AutoObjectPool pool, float fadeDistance)
    {
        if (pool == null) return;

        float randomX = GetBiasedX(ref lastX, xMin, xMax);
        Vector3 newSpawnPos = new(randomX, 0, zEnd);

        GameObject obj = pool.Spawn(newSpawnPos);

        SpawnedObjects spawnedObject = new();
        spawnedObject.AutoObjectPool = pool;
        spawnedObject.Object = obj;

        spawnedObjects.Add(spawnedObject);

        StartCoroutine(FadeInImagesBasedOnDistance(obj, obj.transform, fadeDistance));

        // Despawn oldest instead of Destroy
        GameObject oldest = spawnedObjects[0].Object;
        spawnedObjects[0].AutoObjectPool.Despawn(oldest);
        spawnedObjects.RemoveAt(0);
    }

    void SpawnNewPrefabTrack(ref List<SpawnedObjects> spawnedObjects, float fixedX, AutoObjectPool pool, float fadeDistance)
    {
        if (pool == null) return;

        Vector3 newSpawnPos = new(fixedX, 0, zEnd);

        GameObject obj = pool.Spawn(newSpawnPos);

        SpawnedObjects spawnedObject = new();
        spawnedObject.AutoObjectPool = pool;
        spawnedObject.Object = obj;

        spawnedObjects.Add(spawnedObject);

        StartCoroutine(FadeInImagesBasedOnDistance(obj, obj.transform, fadeDistance));

        // Despawn oldest
        GameObject oldest = spawnedObjects[0].Object;
        spawnedObjects[0].AutoObjectPool.Despawn(oldest);
        spawnedObjects.RemoveAt(0);
    }

    float GetBiasedX(ref float lastSpawnedX, float xMin, float xMax)
    {
        float newX;
        int attempts = 10;

        do
        {
            newX = Random.Range(xMin, xMax);
            attempts--;
        }
        while ((Mathf.Abs(newX - lastSpawnedX) < 3f || Mathf.Abs(newX - lastSpawnedX) > 5f) && attempts > 0);

        lastSpawnedX = newX;
        return newX;
    }

    public void ClearAllPrefabs()
    {
        StopAllCoroutines(); // pending fades belong to objects that are about to be despawned
        ClearList(spawnedObjectsLeft);
        ClearList(spawnedObjectsRight);
        ClearList(spawnedObjectsLeftTrack);
        ClearList(spawnedObjectsRightTrack);
    }

    private void ClearList(List<SpawnedObjects> spawnedObjects)
    {
        foreach (SpawnedObjects sO in spawnedObjects)
        {
            if (sO.AutoObjectPool != null && sO.Object != null)
                sO.AutoObjectPool.Despawn(sO.Object);
        }
        spawnedObjects.Clear();
    }
}
