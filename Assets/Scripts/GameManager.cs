using UnityEngine;
using System.Collections.Generic;
using TMPro;
using System.Collections;
using System;
using UnityEngine.UI;

public struct WallParts
{
    public GameObject holder;
    public List<GameObject> filledWalls;
    public GameObject holeWall;
    public PoolType holeWallType;
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    //PlayerRelated
    public Transform originPoint;
    public Transform player;

    //ObjectPrefabs
    public GameObject currentBestText;
    public GameObject newBestText;
    public Material newBestGlowWallMaterial;

    //HolderObjects
    private GameObject previousWall;
    private GameObject currentWall;
    private GameObject newBestWall;
    private bool SetShatter = false;
    public List<GameObject> stars = new();
    private readonly Dictionary<GameObject, float> wallDistances = new();

    //Tunables / Holder variables
    private const float BehindPlayerDespawnOffset = -15f; // safety net: holders this far behind the player (past the camera) are pooled
    private const float StarDespawnOffset = -10f; // stars this far behind the player are returned to the pool
    private int continueTimes = 0;
    private int showAdAt = 4;          // show the rewarded-interstitial after every 4 runs (5th run)
    private int requiredStars = 50;    // diamonds to continue a run (shown on the button by GameHud; a good run earns ~40)
    public int ContinueCost => DevTools.EffectiveCost(requiredStars);
    private int starCount = 0;         // diamonds collected this run
    private int holePosition = 0;      // lane index (0/1/2) of the last spawned hole, used to place diamonds
    private int currentScore = 0;
    public float wallSpeed = 15f;
    private float initialWallSpeed = 15f;
    private float acceleratedSpeed = 150f;
    private float accelerationDistance = 10f;
    private float spawnDistance = 10f;
    private int wallCountTillNewBest = 0;
    private int runStartHighScore = 0;
    private int runStartPreviousBest = 0;
    [HideInInspector]
    public bool NewBestWallCheck = false;
    [HideInInspector]
    public bool gameRunning = false;
    private bool PreviousGameWallCheck = false;
    private bool isBestScore = false;

    //GamePopUpUI
    public GameObject AskPlayAgainPopUP;
    public GameObject EndGamePopUp;
    public GameObject MainMenuUI;
    public GameObject GameUI;

    //GameUIValues
    public GameObject crownIconGameUi;
    public TMP_Text speedText;
    public TMP_Text scoringText;
    public TMP_Text highScoreText;
    public TMP_Text totalStarText;

    //EndGameUIValues
    public TMP_Text endGameScoringText;
    public TMP_Text endGameHighScoreText;
    public TMP_Text endGameBestScoreText;
    public TMP_Text endGameEarnedStarText;
    public Button endGameEarnedStarBtn;

    //Cached sibling components (all live on the "Manager" GameObject)
    private UIManager uiManager;
    private AdManager adManager;
    private SideObjectSpawnManager sideObjectSpawnManager;
    private PlayerController playerController;
    private FeverSystem fever;
    private GameJuice juice;
    private GameHud hud;
    private Coroutine immortalityRoutine;

    /// <summary>Temporary speed boost (RUSH mode). wallSpeed stays the "real" speed of the run.</summary>
    public float SpeedMultiplier { get; set; } = 1f;
    public float EffectiveSpeed => wallSpeed * SpeedMultiplier;
    /// <summary>The player has just crashed and the continue / game-over popup is about to open.</summary>
    public bool CrashPending => IsInvoking(nameof(AskContinuePlaying));
    public bool PlayerIsImmortal => playerController != null && playerController.IsImmortal;
    public Material PlayerMaterial => player.childCount > 0 ? player.GetChild(0).GetComponent<SkinnedMeshRenderer>().material : null;

    //ObjectPools (resolved lazily because AutoObjectPool registers itself in Start(),
    //and Start() order between GameObjects is not guaranteed)
    private AutoObjectPool _wallHolderPool, _pentaWallPool, _cubeWallPool, _pyramidWallPool, _filledWallPool, _diamondPool;
    private AutoObjectPool WallHolderPool => _wallHolderPool != null ? _wallHolderPool : (_wallHolderPool = ObjectPoolManager.Instance.GetPool(PoolType.WallHolder));
    private AutoObjectPool PentaWallPool => _pentaWallPool != null ? _pentaWallPool : (_pentaWallPool = ObjectPoolManager.Instance.GetPool(PoolType.PentaWall));
    private AutoObjectPool CubeWallPool => _cubeWallPool != null ? _cubeWallPool : (_cubeWallPool = ObjectPoolManager.Instance.GetPool(PoolType.CubeWall));
    private AutoObjectPool PyramidWallPool => _pyramidWallPool != null ? _pyramidWallPool : (_pyramidWallPool = ObjectPoolManager.Instance.GetPool(PoolType.PyramidWall));
    private AutoObjectPool FilledWallPool => _filledWallPool != null ? _filledWallPool : (_filledWallPool = ObjectPoolManager.Instance.GetPool(PoolType.FilledWall));
    private AutoObjectPool DiamondPool => _diamondPool != null ? _diamondPool : (_diamondPool = ObjectPoolManager.Instance.GetPool(PoolType.Diamond));

    private readonly List<WallParts> SpawnedWalls = new List<WallParts>();

    // Shared cube mesh for the "new best" shatter effect (avoids CreatePrimitive + collider per fragment)
    private static Mesh fragmentMesh;

    void Awake()
    {
        if (Instance == null)
            Instance = this;

        uiManager = GetComponent<UIManager>();
        adManager = GetComponent<AdManager>();
        sideObjectSpawnManager = GetComponent<SideObjectSpawnManager>();
        if (player != null) playerController = player.GetComponent<PlayerController>();

        initialWallSpeed = wallSpeed;

        // Order matters: GameJuice and GameHud look up FeverSystem in their Awake.
        // Add any of these to the Manager object by hand to tune them in the Inspector.
        fever = GetOrAdd<FeverSystem>();
        juice = GetOrAdd<GameJuice>();
        hud = GetOrAdd<GameHud>();
    }

    private T GetOrAdd<T>() where T : Component
    {
        return TryGetComponent<T>(out var existing) ? existing : gameObject.AddComponent<T>();
    }

    void Start()
    {
        // Lock a cool, rock-steady 60 FPS on 60Hz/90Hz/120Hz mobile screens and disable unused shadow/probe passes.
        QualitySettings.vSyncCount = 0;
        QualitySettings.shadows = ShadowQuality.Disable;
        QualitySettings.softParticles = false;
        QualitySettings.realtimeReflectionProbes = false;
        Time.maximumDeltaTime = 0.05f;
        Application.targetFrameRate = 60;
        gameRunning = false;
    }

    void Update()
    {
        if (!gameRunning) return;

        // Android back button / Escape -> pause (only while actually playing)
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TryAutoPause();
        }

        // Move every live wall holder (normally 2: current + previous)
        for (int i = 0; i < SpawnedWalls.Count; i++)
        {
            MoveWall(SpawnedWalls[i].holder);
        }

        if (currentWall != null && currentWall.transform.position.z - player.position.z <= spawnDistance)
        {
            previousWall = currentWall;
            SpawnWall();
        }

        // Safety net only: walls are normally returned to the pool in DespawnWall() on trigger exit.
        // NOTE: the player sits at world z ~ -42 and walls spawn at z 27.5, so never use an absolute Z here.
        float despawnZ = player.position.z + BehindPlayerDespawnOffset;
        for (int i = SpawnedWalls.Count - 1; i >= 0; i--)
        {
            WallParts wp = SpawnedWalls[i];
            if (wp.holder == null || wp.holder.transform.position.z <= despawnZ)
            {
                if (wp.holder == previousWall) previousWall = null;
                DespawnWallParts(wp);
                SpawnedWalls.RemoveAt(i);
            }
        }

        if (stars.Count >= 1)
        {
            for (int i = 0; i < stars.Count; i++)
            {
                MoveStar(stars[i]);
            }

            if (stars[0].transform.position.z - player.position.z <= StarDespawnOffset)
            {
                DiamondPool.Despawn(stars[0]);
                stars.RemoveAt(0);
            }
        }
    }

    #region Lifecycle helpers (pause on background / back button)

    private void OnApplicationPause(bool paused)
    {
        if (paused) TryAutoPause();
    }

    /// <summary>
    /// Opens the pause popup by "clicking" the in-game pause button, but only while the run is
    /// actively playing (not during a popup, ad, continue countdown, etc.).
    /// </summary>
    private void TryAutoPause()
    {
        if (!gameRunning || Time.timeScale < 1f || pauseButton == null || !pauseButton.activeInHierarchy) return;

        Button btn = pauseButton.GetComponent<Button>();
        if (btn != null && btn.interactable)
        {
            btn.onClick.Invoke();
        }
    }

    #endregion

    /// <summary>
    /// Called by PlayerController.OnTriggerExit when the player leaves a wall trigger.
    /// Returns the wall that was just passed (the rearmost holder) to the pool immediately — same visual
    /// timing as the original code — and shatters it first if it was the "new best" wall.
    /// </summary>
    public void DespawnWall()
    {
        int idx = -1;
        float minZ = float.MaxValue;
        for (int i = 0; i < SpawnedWalls.Count; i++)
        {
            GameObject h = SpawnedWalls[i].holder;
            if (h != null && h.transform.position.z < minZ)
            {
                minZ = h.transform.position.z;
                idx = i;
            }
        }
        if (idx < 0) return;

        // Guard: never remove a wall that is still clearly in front of the player
        if (minZ > player.position.z + 5f) return;

        WallParts wp = SpawnedWalls[idx];

        if (SetShatter && wp.holder == newBestWall)
        {
            SetShatter = false;
            ShatterWall(wp.holder);
        }

        if (wp.holder == previousWall) previousWall = null;
        DespawnWallParts(wp);
        SpawnedWalls.RemoveAt(idx);
    }

    /// <summary>RUSH mode: the player breaks straight through a wall. Counts as a normal pass.</summary>
    public void SmashWall(Transform holder)
    {
        for (int i = 0; i < SpawnedWalls.Count; i++)
        {
            if (SpawnedWalls[i].holder == null || SpawnedWalls[i].holder.transform != holder) continue;

            WallParts wp = SpawnedWalls[i];
            if (SetShatter && wp.holder == newBestWall)
            {
                SetShatter = false;
                ShatterWall(wp.holder);
            }

            juice.OnWallSmashed(wp.holder.transform.position);
            CountWall(false, true);

            if (wp.holder == previousWall) previousWall = null;
            DespawnWallParts(wp);
            SpawnedWalls.RemoveAt(i);
            return;
        }
    }

    /// <summary>Distance to the closest wall that is still in front of the player.</summary>
    public float NextWallDistance()
    {
        float best = float.MaxValue;
        for (int i = 0; i < SpawnedWalls.Count; i++)
        {
            if (SpawnedWalls[i].holder == null) continue;
            float d = SpawnedWalls[i].holder.transform.position.z - player.position.z;
            if (d > 0f && d < best) best = d;
        }
        return best;
    }

    private void ShatterWall(GameObject wallHolder)
    {
        const int numFragments = 10; // Number of pieces per wall
        const float explosionForce = 1000f;
        const float explosionRadius = 10f;
        const float fragmentLifetime = 0.75f;

        AudioManager.instance.AssignAndPlaySFX(4);

        if (fragmentMesh == null)
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fragmentMesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(temp);
        }

        // Loop through each child (the actual walls)
        foreach (Transform childWall in wallHolder.transform)
        {
            // MeshRenderer only: skips empty reference points and the sprite-based "New Best" label
            if (!childWall.TryGetComponent<MeshRenderer>(out var renderer)) continue;

            Vector3 size = renderer.bounds.size;
            Material sharedMat = renderer.sharedMaterial;

            for (int i = 0; i < numFragments; i++)
            {
                // Fragments intentionally have NO collider: a collider here would hit the player's
                // trigger, disable swiping and re-fire DespawnWall().
                GameObject fragment = new GameObject("WallFragment");
                fragment.transform.SetPositionAndRotation(childWall.position + UnityEngine.Random.insideUnitSphere * 0.5f, UnityEngine.Random.rotation);
                fragment.transform.localScale = size / 20f;
                fragment.AddComponent<MeshFilter>().sharedMesh = fragmentMesh;
                var fmr = fragment.AddComponent<MeshRenderer>();
                fmr.sharedMaterial = sharedMat;
                fmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                fmr.receiveShadows = false;

                Rigidbody rb = fragment.AddComponent<Rigidbody>();
                rb.AddExplosionForce(explosionForce, childWall.position, explosionRadius);

                Destroy(fragment, fragmentLifetime);
            }
        }
    }

    /// <summary>Returns every piece of a wall (hole wall, filled walls, best-score labels, holder) to its pool.</summary>
    private void DespawnWallParts(WallParts wp)
    {
        if (wp.holder != null) { wallDistances.Remove(wp.holder); wallRiseAge.Remove(wp.holder); }

        // Despawn hole wall
        if (wp.holeWall != null)
        {
            var holePool = ObjectPoolManager.Instance.GetPool(wp.holeWallType);
            if (holePool != null)
                holePool.Despawn(wp.holeWall);
            else
                Debug.LogWarning($"[DespawnWallParts] No pool found for {wp.holeWallType}");
        }

        // Despawn filled walls
        if (wp.filledWalls != null)
        {
            AutoObjectPool filledPool = FilledWallPool;
            foreach (var fw in wp.filledWalls)
            {
                if (fw != null && filledPool != null)
                    filledPool.Despawn(fw);
            }
        }

        if (wp.holder != null)
        {
            // Destroy "Previous Score"/"New Best" labels that were instantiated on this holder
            for (int i = wp.holder.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = wp.holder.transform.GetChild(i);
                if (child.GetComponent<DropText>() != null || child.name.Contains("Previous") || child.name.Contains("New"))
                {
                    Destroy(child.gameObject);
                }
            }

            WallHolderPool?.Despawn(wp.holder);
        }
    }

    // Wall.prefab, Wall_Cube/Penta/Pyramid.prefab all use this scale under the unscaled Wall Holder. Update it if the prefabs change.
    private static readonly Vector3 WallSegmentScale = new Vector3(100f, 100f, 25f);

    void SpawnWall()
    {
        currentWall = WallHolderPool.Spawn(originPoint.position, originPoint.rotation);
        currentWall.transform.localScale = Vector3.one; // a holder despawned mid-wobble keeps its squash; reset before parenting segments

        wallCountTillNewBest++;

        wallDistances[currentWall] = 0f;
        wallRiseAge.Remove(currentWall);
        currentWall.transform.position += Vector3.down * 60f; // hidden until it rises out of the road (MoveWall)

        SpawnSubWalls(currentWall);

        // Compare against frozen pre-run milestones so live PlayerPrefs updates in CountWall() can never race ahead of SpawnWall()
        // at high/RUSH speeds (or falsely trigger on Wall #2 of a fresh 0-score save).
        bool isNewBestWall = runStartHighScore > 0 && wallCountTillNewBest >= runStartHighScore + 1 && !NewBestWallCheck;

        if (runStartPreviousBest > 0 && wallCountTillNewBest == runStartPreviousBest && !PreviousGameWallCheck && !isNewBestWall)
        {
            PreviousGameWallCheck = true;
            ShowCurrentBestText();
        }

        if (isNewBestWall)
        {
            newBestWall = currentWall;
            SetShatter = true;
            NewBestWallCheck = true;
            ShowNewBestText();
            ApplyGlowEffect(currentWall);
        }

        TrySpawnStar();
    }

    private readonly Transform[] referencePoints = new Transform[3];

    void SpawnSubWalls(GameObject wall)
    {
        for (int i = 0; i < 3; i++)
        {
            referencePoints[i] = wall.transform.Find($"ReferencePoint{i + 1}");
        }

        if (referencePoints[0] == null || referencePoints[1] == null || referencePoints[2] == null)
        {
            Debug.LogError("Missing reference points in wall prefab!");
            return;
        }

        RandomizeWallStructure(referencePoints, wall);
    }

    struct WallHistory
    {
        public int holeIndex;
        public PoolType holeType;

        public WallHistory(int index, PoolType type)
        {
            holeIndex = index;
            holeType = type;
        }
    }

    // Last 3 spawned walls; used to avoid 4 identical holes/shapes in a row
    private readonly Queue<WallHistory> lastWalls = new Queue<WallHistory>();

    private static readonly PoolType[] HoleTypes = { PoolType.CubeWall, PoolType.PentaWall, PoolType.PyramidWall };

    private AutoObjectPool GetHolePool(PoolType type)
    {
        switch (type)
        {
            case PoolType.CubeWall: return CubeWallPool;
            case PoolType.PentaWall: return PentaWallPool;
            default: return PyramidWallPool;
        }
    }

    private bool LastThreeHoleIndicesEqual(int index)
    {
        if (lastWalls.Count < 3) return false;
        foreach (var w in lastWalls) if (w.holeIndex != index) return false;
        return true;
    }

    private bool LastThreeHoleTypesEqual(PoolType type)
    {
        if (lastWalls.Count < 3) return false;
        foreach (var w in lastWalls) if (w.holeType != type) return false;
        return true;
    }

    void RandomizeWallStructure(Transform[] refPoints, GameObject wallHolder)
    {
        // 1) Hole lane: never the same lane 4 times in a row
        int newHoleIndex = UnityEngine.Random.Range(0, refPoints.Length);
        int retries = 0;
        while (LastThreeHoleIndicesEqual(newHoleIndex) && retries < 10)
        {
            newHoleIndex = UnityEngine.Random.Range(0, refPoints.Length);
            retries++;
        }
        if (LastThreeHoleIndicesEqual(newHoleIndex))
        {
            newHoleIndex = (newHoleIndex + 1) % refPoints.Length;
        }

        // 2) Hole shape: never the same shape 4 times in a row
        PoolType newHoleType = HoleTypes[UnityEngine.Random.Range(0, HoleTypes.Length)];
        retries = 0;
        while (LastThreeHoleTypesEqual(newHoleType) && retries < 10)
        {
            newHoleType = HoleTypes[UnityEngine.Random.Range(0, HoleTypes.Length)];
            retries++;
        }
        if (LastThreeHoleTypesEqual(newHoleType))
        {
            newHoleType = HoleTypes[(Array.IndexOf(HoleTypes, newHoleType) + 1) % HoleTypes.Length];
        }

        AutoObjectPool cutPool = GetHolePool(newHoleType);
        AutoObjectPool filledPool = FilledWallPool;
        Theme theme = ThemeManager.Instance != null ? ThemeManager.Instance.activeTheme : null;

        // Build record
        WallParts newWall = new WallParts
        {
            holder = wallHolder,
            filledWalls = new List<GameObject>(2),
            holeWall = null,
            holeWallType = newHoleType
        };

        Quaternion wallRotation = Quaternion.Euler(0, 0, 180);

        for (int i = 0; i < refPoints.Length; i++)
        {
            var refPoint = refPoints[i];
            if (refPoint == null) continue;

            GameObject spawnedWall;
            if (i == newHoleIndex)
            {
                spawnedWall = cutPool.Spawn(refPoint.position, wallRotation);
                newWall.holeWall = spawnedWall;
                if (theme != null && spawnedWall.TryGetComponent<MeshRenderer>(out var mr))
                    mr.sharedMaterial = theme.holeWallMaterial;
                juice.DecorateWall(spawnedWall, true);
            }
            else
            {
                spawnedWall = filledPool.Spawn(refPoint.position, wallRotation);
                newWall.filledWalls.Add(spawnedWall);
                if (theme != null && spawnedWall.TryGetComponent<MeshRenderer>(out var mr))
                    mr.sharedMaterial = theme.solidWallMaterial;
                juice.DecorateWall(spawnedWall, false);
            }

            spawnedWall.transform.SetParent(refPoint.parent, true);
            // Pooled segments can come back with a leftover squash from a wall that was despawned mid-wobble,
            // which made hole and solid segments different heights. Every segment starts at its true size.
            spawnedWall.transform.localScale = WallSegmentScale;
            spawnedWall.transform.localPosition = refPoint.localPosition;
        }

        SpawnedWalls.Add(newWall);
        holePosition = newHoleIndex;

        // update history
        lastWalls.Enqueue(new WallHistory(newHoleIndex, newHoleType));
        if (lastWalls.Count > 3)
            lastWalls.Dequeue();
    }

    void TrySpawnStar()
    {
        // 25% chance per wall (1 in 4)
        if (UnityEngine.Random.Range(1, 5) == 2)
        {
            float spawnDelay = CalculateStarSpawnDelay();
            Invoke(nameof(SpawnStar), spawnDelay);
        }
    }

    float CalculateStarSpawnDelay()
    {
        float partitionLength = 25f / 7f;
        float minTargetPos = partitionLength * 2f;
        float maxTargetPos = partitionLength * 8f;

        float minTime = minTargetPos / wallSpeed;
        float maxTime = maxTargetPos / wallSpeed;

        return UnityEngine.Random.Range(minTime, maxTime);
    }

    void SpawnStar()
    {
        if (!gameRunning) return;

        int starX = GetFurthestStarPosition(holePosition);

        Vector3 spawnPosition = new Vector3(starX, originPoint.position.y, originPoint.position.z);

        GameObject newStar = DiamondPool.Spawn(spawnPosition, Quaternion.Euler(90, 0, 0));
        DiamondTint.Apply(newStar, ThemeManager.Instance.activeTheme.themeID);
        stars.Add(newStar);
    }

    /// <summary>Spawns a diamond in the given lane unless it would overlap a wall. Returns false if it was skipped.</summary>
    public bool TrySpawnBonusDiamond(float laneX)
    {
        float z = originPoint.position.z;
        for (int i = 0; i < SpawnedWalls.Count; i++)
        {
            // Fresh walls slide 10 units in from the origin, so keep clear of that stretch too
            if (SpawnedWalls[i].holder != null && SpawnedWalls[i].holder.transform.position.z > z - 14f) return false;
        }
        GameObject bonus = DiamondPool.Spawn(new Vector3(laneX, originPoint.position.y, z), Quaternion.Euler(90, 0, 0));
        DiamondTint.Apply(bonus, ThemeManager.Instance.activeTheme.themeID);
        stars.Add(bonus);
        return true;
    }

    public void DespawnStar()
    {
        DespawnStar(null);
    }

    /// <param name="collided">The collider GameObject the player touched (the "Star" child of a StarHolder).
    /// Used to despawn the right diamond when more than one is on screen; falls back to the oldest.</param>
    public void DespawnStar(GameObject collided)
    {
        int index = -1;
        if (collided != null)
        {
            for (int i = 0; i < stars.Count; i++)
            {
                if (stars[i] != null && (collided == stars[i] || collided.transform.IsChildOf(stars[i].transform)))
                {
                    index = i;
                    break;
                }
            }
        }
        if (index < 0 && stars.Count > 0) index = 0;

        if (index >= 0)
        {
            juice.OnDiamond(stars[index].transform.position);
            DiamondPool.Despawn(stars[index]);
            stars.RemoveAt(index);
        }

        int diamondGain = DevTools.DiamondCollectReward;
        int totalStarCount = PlayerPrefs.GetInt("StarCount", 0) + diamondGain;
        PlayerPrefs.SetInt("StarCount", totalStarCount);
        PlayerPrefs.Save();

        if (totalStarText != null && totalStarText.gameObject.activeInHierarchy)
            totalStarText.text = totalStarCount.ToString();

        starCount += diamondGain;
        hud.OnDiamond();
        fever.AddDiamond();
    }

    /// <summary>Returns a lane X (-2/0/2) that is NOT the lane of the last hole.</summary>
    int GetFurthestStarPosition(int holeLane)
    {
        if (holeLane == 0) return UnityEngine.Random.value < 0.5f ? 0 : 2;
        if (holeLane == 2) return UnityEngine.Random.value < 0.5f ? -2 : 0;
        return UnityEngine.Random.value < 0.5f ? -2 : 2;
    }

    // NOTE: the old "wind particle" system (SpawnWindSide / WindMover) was removed from here while it was
    // commented out. See WindMover.cs and Assets/Prefabs/WindParticle if it needs to come back.

    private const float WallRiseTime = 0.3f, WallRiseDepth = 3.2f, WallRiseZ = 10f, WallRoadY = -1f; // WallRiseZ: where the fog thins (origin is z 27.5)
    private readonly Dictionary<GameObject, float> wallRiseAge = new();

    void MoveWall(GameObject wall)
    {
        if (wall == null) return;

        wallDistances.TryGetValue(wall, out float travelled);
        travelled += Time.deltaTime * acceleratedSpeed;
        wallDistances[wall] = travelled;

        float speed = travelled < accelerationDistance ? acceleratedSpeed : EffectiveSpeed;
        wall.transform.Translate(speed * Time.deltaTime * Vector3.back);

        // Stay under the road until the fog thins (z = WallRiseZ), then rise over WallRiseTime seconds. z travel is unchanged.
        Vector3 p = wall.transform.position;
        wallRiseAge.TryGetValue(wall, out float age);
        if (p.z <= originPoint.position.z - (27.5f - WallRiseZ))
        {
            if (age <= 0f && juice != null) juice.OnWallRise(new Vector3(0f, originPoint.position.y, p.z));
            age += Time.deltaTime;
            wallRiseAge[wall] = age;
        }
        // Before the rise the wall waits far below the world: the distant ground curves down, so a shallow wait showed it.
        // Squash and stretch while it pops out: tall and thin, a wide squash on landing, then a damped wobble back to size.
        float stretch = age > 0f ? 0.5f * Mathf.Exp(-5.5f * age) * Mathf.Cos(17f * age) : 0f;
        float sy = 1f + stretch, sx = 1f - stretch * 0.55f;
        wall.transform.localScale = new Vector3(sx, sy, 1f);
        // Scale about the road surface (y = -1) so the base never floats or sinks.
        float baseOffset = originPoint.position.y - WallRoadY;
        float y = age > 0f
            ? originPoint.position.y - WallRiseDepth * (1f - FxFactory.OutCubic(age / WallRiseTime)) + (sy - 1f) * baseOffset
            : originPoint.position.y - 60f;
        wall.transform.position = new Vector3(p.x, y, p.z);
    }

    void MoveStar(GameObject star)
    {
        if (star != null)
        {
            // Star is rotated 90° on X, so local "down" is world "back"
            star.transform.Translate(Time.deltaTime * EffectiveSpeed * Vector3.down);
        }
    }

    public void WallCrossed() { WallCrossed(false); }

    /// <param name="closeCall">The player moved or changed shape at the last moment.</param>
    public void WallCrossed(bool closeCall)
    {
        juice.OnWallPassed(closeCall);
        CountWall(closeCall, false);
    }

    private int cachedHighScore;
    private int cachedPreviousBest;

    private void CountWall(bool closeCall, bool smashed)
    {
        AudioManager.instance.VibrateShort();
        currentScore++;
        if (speedText != null && speedText.gameObject.activeInHierarchy)
            speedText.text = wallSpeed.ToString();
        scoringText.text = currentScore.ToString();

        if (currentScore > cachedPreviousBest)
        {
            cachedPreviousBest = currentScore;
            PlayerPrefs.SetInt("PreviousGameBest", currentScore);
        }

        bool beatBestNow = currentScore > cachedHighScore && !isBestScore && cachedHighScore > 0;

        if (currentScore > cachedHighScore)
        {
            cachedHighScore = currentScore;
            isBestScore = true;
            PlayerPrefs.SetInt("HighScore", currentScore);
            crownIconGameUi.SetActive(true);
        }

        if (highScoreText != null && highScoreText.gameObject.activeInHierarchy)
            highScoreText.text = cachedHighScore.ToString();

        if (wallSpeed <= 30f)
            wallSpeed += 0.5f;
        else if (wallSpeed <= 40f)
            wallSpeed += 0.25f;
        else if (wallSpeed < 50f)
            wallSpeed += 0.125f;
        else
            wallSpeed = 50f;

        hud.OnWall(currentScore, closeCall, beatBestNow);
        if (!smashed) fever.AddWall(closeCall);
    }

    /// <summary>Slow-motion effect (currently unused; was triggered on beating the high score).</summary>
    IEnumerator LerpTimeScale()
    {
        // Phase 1: Quick decrease (1 -> 0.1)
        float downDuration = 0.25f;
        float elapsed = 0f;
        float startScale = 1f;
        float targetScale = 0.1f;

        while (elapsed < downDuration)
        {
            Time.timeScale = Mathf.Lerp(startScale, targetScale, elapsed / downDuration);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        Time.timeScale = targetScale;

        // Phase 2: Slower increase (0.1 -> 0.5)
        float upDurationA = 0.5f;
        elapsed = 0f;
        startScale = targetScale;
        targetScale = 0.5f;

        while (elapsed < upDurationA)
        {
            Time.timeScale = Mathf.Lerp(startScale, targetScale, elapsed / upDurationA);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        // Phase 3: Faster increase (0.5 -> 1)
        float upDurationB = 0.25f;
        elapsed = 0f;
        startScale = targetScale;
        targetScale = 1f;

        while (elapsed < upDurationB)
        {
            Time.timeScale = Mathf.Lerp(startScale, targetScale, elapsed / upDurationB);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        Time.timeScale = targetScale;
    }

    private void ShowCurrentBestText()
    {
        if (currentWall == null) return;
        PositionTextAboveWall(currentBestText);
    }

    private void ShowNewBestText()
    {
        if (currentWall == null) return;
        PositionTextAboveWall(newBestText);
    }

    private void ApplyGlowEffect(GameObject wallHolder)
    {
        if (juice != null)
        {
            juice.DecorateNewBestWall(wallHolder);
            return;
        }
        foreach (Transform childWall in wallHolder.transform)
        {
            if (childWall.TryGetComponent<MeshRenderer>(out var mr))
            {
                // sharedMaterial: no per-wall material instance (the old `new Material(...)` leaked one per wall)
                mr.sharedMaterial = newBestGlowWallMaterial;
            }
        }
    }

    void PositionTextAboveWall(GameObject textPrefab)
    {
        GameObject text = Instantiate(textPrefab, currentWall.transform);
        text.SetActive(true);
        text.transform.localPosition = new Vector3(0, -0.75f, 0);
    }

    private static bool playedThisLaunch; // false until the first run after the app opens

    public async void ResetGame()
    {
        if (sideObjectSpawnManager != null)
        {
            sideObjectSpawnManager.ClearAllPrefabs();
            sideObjectSpawnManager.enabled = sideObjectSpawnManager.spawnSideObjects;
        }

        int gameCount = PlayerPrefs.GetInt("GameCount", 0);
        continueTimes = 0;

        // Never on the first run after the app opens: the counter keeps counting and the ad comes on a later run.
        bool firstRunThisLaunch = !playedThisLaunch;
        playedThisLaunch = true;
        bool rewardedInterstitialEarned = false;
        if (gameCount >= showAdAt && !firstRunThisLaunch)
        {
            rewardedInterstitialEarned = await adManager.ShowRewardedInterstitialAd();
            if (adManager.LastRewardedInterstitialShown)
            {
                // Reset cadence whether the player watched in full (+20 diamonds) or skipped (0 diamonds)
                // so skipping an ad never triggers back-to-back ads on the next turn.
                PlayerPrefs.SetInt("GameCount", 0);
                PlayerPrefs.Save();
            }
        }
        else
        {
            gameCount++;
            PlayerPrefs.SetInt("GameCount", gameCount);
            PlayerPrefs.Save();
        }

        if (this == null) return; // scene unloaded while awaiting the ad

        runStartHighScore = PlayerPrefs.GetInt("HighScore", 0);
        runStartPreviousBest = PlayerPrefs.GetInt("PreviousGameBest", 0);
        cachedHighScore = runStartHighScore;
        cachedPreviousBest = runStartPreviousBest;
        if (speedText != null && speedText.gameObject.activeInHierarchy) speedText.text = wallSpeed.ToString();
        if (totalStarText != null && totalStarText.gameObject.activeInHierarchy) totalStarText.text = PlayerPrefs.GetInt("StarCount", 0).ToString();
        if (highScoreText != null && highScoreText.gameObject.activeInHierarchy) highScoreText.text = runStartHighScore.ToString();
        scoringText.text = currentScore.ToString();
        crownIconGameUi.SetActive(false);

        SpawnWall();

        player.gameObject.SetActive(true);

        gameRunning = true;

        playerController.PlayerStart();

        fever.ResetRun();
        juice.OnRunStart();
        hud.OnRunStart();

        if (rewardedInterstitialEarned)
        {
            hud.ShowAdReward(AdManager.RewardedInterstitialDiamondBonus);
        }
    }

    public void CheckStopGame()
    {
        AudioManager.instance.VibrateLong();
        if (!IsInvoking(nameof(AskContinuePlaying)))
        {
            juice.OnDeath();
            hud.OnDeath();
        }

        // Guard against two wall hits inside the 0.35s window queuing two continue prompts
        if (!IsInvoking(nameof(AskContinuePlaying)))
            Invoke(nameof(AskContinuePlaying), 0.35f);
    }

    public IEnumerator PlayerShader(bool SetActive, float baseDuration = 0.25f)
    {
        const float minDuration = 0.2f;
        const float maxDuration = 0.6f;

        float normalized = Mathf.InverseLerp(15f, 45f, wallSpeed);
        float setDuration = Mathf.Lerp(maxDuration, minDuration, normalized);

        if (player.childCount == 0) yield break;
        SkinnedMeshRenderer smr = player.GetChild(0).GetComponent<SkinnedMeshRenderer>();
        if (smr == null) yield break;

        float startValue = SetActive ? -42f : -45f;
        float endValue = SetActive ? -45f : -40f;

        void ApplyCutOff(float v)
        {
            if (smr == null) return;
            Material m = smr.sharedMaterial;
            if (m != null && m.HasProperty(ShaderCutOffHeight)) m.SetFloat(ShaderCutOffHeight, v);
        }

        ApplyCutOff(startValue);

        float elapsed = 0f;
        while (elapsed < setDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            ApplyCutOff(Mathf.Lerp(startValue, endValue, elapsed / setDuration));
            yield return null;
        }

        ApplyCutOff(endValue);
    }

    private static readonly int ShaderCutOffHeight = Shader.PropertyToID("_CutOffHeight");
    private static readonly int ShaderRainbowSpeed = Shader.PropertyToID("_RainbowSpeed");
    private static readonly int ShaderImmortality = Shader.PropertyToID("_Immortality");

    public void StopGame()
    {
        sideObjectSpawnManager.enabled = false;

        AskPlayAgainPopUP.SetActive(false);
        uiManager.StopCoroutine();
        ResumeGame();

        // Stop spawning stars and disable game running state
        CancelInvoke(nameof(SpawnStar));
        CancelInvoke(nameof(AskContinuePlaying));
        gameRunning = false;
        fever.ResetRun();
        juice.OnRunEnd();
        if (immortalityRoutine != null)
        {
            // Quitting right after a continue must not leave the next run invincible
            StopCoroutine(immortalityRoutine);
            immortalityRoutine = null;
            playerController.SetMode(false);
        }
        player.gameObject.SetActive(false);
        UIAnimator.Instance.AnimatePopup(EndGamePopUp);
        GameUI.SetActive(false);
        AudioManager.instance.AssignAndPlaySFX(6);

        // Set EndUI Variables
        PlayerPrefs.SetInt("PreviousGameBest", currentScore);
        PlayerPrefs.Save(); // persist HighScore / PreviousGameBest (mobile OS may kill the app without OnApplicationQuit)

        int highScore = PlayerPrefs.GetInt("HighScore", 0);
        endGameEarnedStarBtn.gameObject.SetActive(starCount != 0);
        endGameEarnedStarText.text = starCount.ToString();
        endGameBestScoreText.text = highScore.ToString();
        endGameScoringText.text = currentScore.ToString();
        endGameHighScoreText.text = highScore.ToString();
        endGameBestScoreText.gameObject.SetActive(isBestScore);
        endGameHighScoreText.gameObject.SetActive(!isBestScore);
        endGameScoringText.gameObject.SetActive(!isBestScore);
        StartCoroutine(ForceRefreshLayout());
        hud.OnGameOver(isBestScore ? endGameBestScoreText : endGameScoringText, currentScore, isBestScore, EndGamePopUp.transform);

        // Reset player position and destroy its body (a new one is instantiated in PlayerStart)
        player.localPosition = new Vector3(0, 0, player.localPosition.z);
        if (player.childCount > 0)
        {
            GameObject body = player.GetChild(0).gameObject;
            if (body.TryGetComponent<SkinnedMeshRenderer>(out var smr) && smr.material != null)
            {
                Destroy(smr.material); // free the runtime material instance created by .material
            }
            Destroy(body);
        }

        // Reset game parameters
        currentScore = 0;
        wallCountTillNewBest = 0;
        wallSpeed = initialWallSpeed;
        starCount = 0;
        isBestScore = false;
        crownIconGameUi.SetActive(false);

        // Reset wall tracking variables
        previousWall = null;
        currentWall = null;
        newBestWall = null;
        SetShatter = false;
        PreviousGameWallCheck = false;
        NewBestWallCheck = false;
        lastWalls.Clear();

        // Return all stars to the pool
        foreach (GameObject star in stars)
        {
            if (star != null)
            {
                DiamondPool.Despawn(star);
            }
        }
        stars.Clear();

        // Return all walls (and their best-score labels) to the pools
        for (int i = SpawnedWalls.Count - 1; i >= 0; i--)
        {
            DespawnWallParts(SpawnedWalls[i]);
        }

        SpawnedWalls.Clear();
        wallDistances.Clear();
        wallRiseAge.Clear();

        sideObjectSpawnManager.ClearAllPrefabs();
    }

    public async void DoubleTheStars()
    {
        bool adWatched = await adManager.ShowRewardedAd("DoubleStars");
        if (this == null) return;

        if (adWatched && int.TryParse(endGameEarnedStarText.text, out int earned))
        {
            endGameEarnedStarText.text = (2 * earned).ToString();
        }

        endGameEarnedStarBtn.gameObject.SetActive(false);
        StartCoroutine(ForceRefreshLayout());
    }

    private IEnumerator ForceRefreshLayout()
    {
        yield return null; // Wait one frame

        LayoutRebuilder.ForceRebuildLayoutImmediate(endGameEarnedStarText.rectTransform.parent.GetComponent<RectTransform>());
    }

    public void BackToMainMenu()
    {
        uiManager.StopGame();

        UIAnimator.Instance.DeanimatePopup(EndGamePopUp);
    }

    public void ExitToMainMenu()
    {
        StopGame();
        uiManager.StopGame();

        UIAnimator.Instance.DeanimatePopup(EndGamePopUp);
    }

    public void PlayAgain()
    {
        GameUI.SetActive(true);
        UIAnimator.Instance.DeanimatePopup(EndGamePopUp);

        _ = ThemeManager.Instance.SetActiveTheme();
        ResetGame();
    }

    private void AskContinuePlaying()
    {
        if (!gameRunning) return;

        bool hasEnoughStars = PlayerPrefs.GetInt("StarCount", 0) >= ContinueCost;

        bool adAvailable = adManager.rewardedAd != null && adManager.rewardedAd.CanShowAd();
        uiManager.UseStarsObject.GetComponent<Button>().interactable = hasEnoughStars;
        uiManager.WatchAdObject.GetComponent<Button>().interactable = adAvailable;

        if (continueTimes >= 1 || (!hasEnoughStars && !adAvailable))
        {
            StopGame();
        }
        else
        {
            AudioManager.instance.AssignAndPlaySFX(7);
            continueTimes++;
            PauseGame();
            UIAnimator.Instance.AnimatePopup(AskPlayAgainPopUP);
            uiManager.DecisionTime();
        }
    }

    public void ContinuePlayingUsingStars()
    {
        uiManager.StopCoroutine();

        int totalStarCount = PlayerPrefs.GetInt("StarCount", 0);

        int cost = ContinueCost;
        if (totalStarCount >= cost)
        {
            PlayerPrefs.SetInt("StarCount", totalStarCount - cost);
            PlayerPrefs.Save();
            totalStarText.text = (totalStarCount - cost).ToString();

            StartCoroutine(ContinueGame());
        }
        else
        {
            Debug.Log("Not enough stars to continue.");
        }
    }

    public async void ContinuePlayingWithAd()
    {
        uiManager.StopCoroutine();

        bool adWatched = await adManager.ShowRewardedAd("ContinueGame");
        if (this == null) return;

        if (adWatched)
        {
            StartCoroutine(ContinueGame());
        }
        else
        {
            StopGame();
        }
    }

    public TextMeshProUGUI counterResume;
    public GameObject pauseButton;

    IEnumerator ContinueGame()
    {
        UIAnimator.Instance.DeanimatePopup(AskPlayAgainPopUP);
        if (EndGamePopUp.activeSelf || player.childCount == 0) yield break;

        counterResume.gameObject.SetActive(true);
        scoringText.gameObject.SetActive(false);
        pauseButton.SetActive(false);

        float elapsedTime = 0;
        while (elapsedTime < 0.01f)
        {
            Time.timeScale = 0f;
            elapsedTime += Time.unscaledDeltaTime;
            yield return null;
        }

        Material mat = player.GetChild(0).GetComponent<SkinnedMeshRenderer>().material;
        bool hasCutOff = mat.HasProperty(ShaderCutOffHeight);
        immortalityRoutine = StartCoroutine(Immortality(mat));

        const float startValue = -45f;
        const float endValue = -40f;
        const float totalTime = 3f;
        float elapsed = 0f;

        for (int i = 3; i > 0; i--)
        {
            counterResume.text = i.ToString();
            float scaleElapsed = 0f;
            const float maxScale = 1.3f;
            const float minScale = 1f;

            if (i == 3) Time.timeScale = 0.15f;
            else if (i == 2) Time.timeScale = 0.25f;
            else Time.timeScale = 0.35f;

            while (scaleElapsed < 1f)
            {
                float scale = Mathf.Lerp(minScale, maxScale, Mathf.PingPong(scaleElapsed * 2f, 1f));
                counterResume.transform.localScale = Vector3.one * scale;

                if (hasCutOff)
                    mat.SetFloat(ShaderCutOffHeight, Mathf.Lerp(startValue, endValue, elapsed / totalTime));

                scaleElapsed += Time.unscaledDeltaTime;
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        counterResume.text = "";
        counterResume.transform.localScale = Vector3.one;
        counterResume.gameObject.SetActive(false);
        scoringText.gameObject.SetActive(true);
        pauseButton.SetActive(true);
        ResumeGame();

        if (hasCutOff)
            mat.SetFloat(ShaderCutOffHeight, endValue);
    }

    private IEnumerator Immortality(Material mat)
    {
        mat.SetFloat(ShaderRainbowSpeed, 10f);
        mat.SetFloat(ShaderImmortality, 1f);
        playerController.SetMode(true);

        // Scaled time: ~0.75s of this elapses during the slow-mo countdown, the rest after resuming
        yield return new WaitForSeconds(7.52f);

        if (mat != null) mat.SetFloat(ShaderImmortality, 0f);
        playerController.SetMode(false);
        immortalityRoutine = null;
    }

    public void ResumeGame()
    {
        Time.timeScale = 1f;
    }

    public void PauseGame()
    {
        Time.timeScale = 0f;
    }
}
