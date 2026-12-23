using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{
    public GameObject playerPrefab;  // Player shape prefabs

    private int currentPlayerIndex = 1;
    private GameObject currentPlayer;
    private SkinnedMeshRenderer currentSkinnedMesh;

    private const float laneDistance = 2f;
    private const float minX = -2f, maxX = 2f;
    private Vector2 inputStartPos;
    private bool isSwiping;
    private bool canSwipe = false; // Controls swipe functionality
    private bool isMoving = false;

    public GameObject gameManager;
    private GameManager gm; // cached; was GetComponent<GameManager>() every frame / every trigger

    // Tunables
    [SerializeField] float minSwipeDistance = 2f;
    [SerializeField] float axisSnapDegrees = 45f;
    bool swipeConsumed;

    // A swipe made while the player cannot react yet (mid lane change / inside a wall) is remembered briefly
    private const float SwipeBufferTime = 0.25f;
    private int bufferedHorizontal, bufferedVertical;
    private float bufferedAt;

    // A move or morph this soon before a wall counts as a close call
    private const float CloseCallWindow = 0.45f;
    private float lastActionTime = -10f;

    private Transform lastWallHolder; // one wall has 3 colliders: react to each wall only once
    private FeverSystem fever;

    public bool IsImmortal => immortality;
    /// <summary>0 = pentagon, 1 = square, 2 = triangle.</summary>
    public int ShapeIndex => currentPlayerIndex;

    private void Awake()
    {
        // Set in pixels for a 1080-wide phone; scaled so a swipe feels the same on every resolution
        minSwipeDistance *= Screen.width / 1080f;

        gm = gameManager != null ? gameManager.GetComponent<GameManager>() : GameManager.Instance;
    }

    public void PlayerStart()
    {
        isMoving = false;
        canSwipe = true;
        bufferedHorizontal = bufferedVertical = 0;
        lastActionTime = -10f;
        lastWallHolder = null;
        if (fever == null) fever = gm.GetComponent<FeverSystem>();

        int indexRandom = Random.Range(0, 3);
        SpawnPlayer();
        currentPlayerIndex = indexRandom;
        StartCoroutine(LerpBlendShape(currentPlayerIndex));

        StartCoroutine(GameManager.Instance.PlayerShader(false, 1.5f));
    }

    void Update()
    {
        if (gm != null && gm.gameRunning)
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            HandleMouseInput();
#else
            HandleTouchInput();
#endif
            RunBufferedSwipe();
        }
    }

    void RunBufferedSwipe()
    {
        if (bufferedHorizontal == 0 && bufferedVertical == 0) return;

        if (Time.time - bufferedAt > SwipeBufferTime)
        {
            bufferedHorizontal = bufferedVertical = 0;
            return;
        }
        if (!canSwipe) return;

        if (bufferedVertical != 0)
        {
            int dir = bufferedVertical;
            bufferedVertical = 0;
            TryVertical(dir);
        }
        if (bufferedHorizontal != 0 && !isMoving)
        {
            int dir = bufferedHorizontal;
            bufferedHorizontal = 0;
            TryHorizontal(dir);
        }
    }

    void HandleMouseInput()
    {
        if (Input.GetMouseButtonDown(0))
        {
            inputStartPos = Input.mousePosition;
            isSwiping = true;
            swipeConsumed = false;
        }

        if (Input.GetMouseButton(0) && isSwiping && !swipeConsumed)
        {
            Vector2 delta = (Vector2)Input.mousePosition - inputStartPos;
            TryTriggerSwipe(delta);
        }

        if (Input.GetMouseButtonUp(0))
        {
            isSwiping = false;
        }
    }

    void HandleTouchInput()
    {
        if (Input.touchCount == 0) return;
        Touch t = Input.GetTouch(0);

        if (t.phase == TouchPhase.Began)
        {
            inputStartPos = t.position;
            isSwiping = true;
            swipeConsumed = false;
        }
        else if ((t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary) && isSwiping && !swipeConsumed)
        {
            Vector2 delta = t.position - inputStartPos;
            TryTriggerSwipe(delta);
        }
        else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
        {
            isSwiping = false;
        }
    }

    void TryTriggerSwipe(Vector2 swipeDelta)
    {
        if (swipeDelta.magnitude < minSwipeDistance) return;

        float angle = Mathf.Atan2(swipeDelta.y, swipeDelta.x) * Mathf.Rad2Deg;
        if (angle >= 180f) angle -= 360f;

        // Right
        if (angle > -axisSnapDegrees && angle <= axisSnapDegrees)
            TryHorizontal(+1);
        // Up
        else if (angle > axisSnapDegrees && angle <= 180f - axisSnapDegrees)
            TryVertical(+1);
        // Down
        else if (angle <= -axisSnapDegrees && angle > -(180f - axisSnapDegrees))
            TryVertical(-1);
        // Left
        else
            TryHorizontal(-1);

        swipeConsumed = true;
    }

    void TryVertical(int dir)
    {
        if (!canSwipe)
        {
            bufferedVertical = dir;
            bufferedAt = Time.time;
            return;
        }
        int switchArg = (dir > 0) ? -1 : +1;
        SwitchPlayer(switchArg);
    }

    void TryHorizontal(int dir)
    {
        if (!canSwipe || isMoving)
        {
            bufferedHorizontal = dir;
            bufferedAt = Time.time;
            return;
        }
        float targetX = currentPlayer.transform.position.x + dir * laneDistance;
        if (targetX >= minX && targetX <= maxX)
            MoveToLane(targetX);
    }

    public void MoveToLane(float targetX)
    {
        float clampedX = Mathf.Clamp(targetX, minX, maxX);

        if (Mathf.Abs(transform.position.x - clampedX) > 0.01f)
        {
            lastActionTime = Time.time;
            if (GameJuice.Instance != null) GameJuice.Instance.OnLaneMove();
            if (GameHud.Instance != null) GameHud.Instance.OnLaneMove();
            StartCoroutine(SmoothMoveTo(clampedX));
        }
    }

    IEnumerator SmoothMoveTo(float targetX)
    {
        isMoving = true;

        float totalDistance = Mathf.Abs(transform.position.x - targetX);
        float duration = 0.25f; // total time for the whole movement (adjust if needed)
        float elapsed = 0f;

        Vector3 start = transform.position;
        Vector3 end = new Vector3(targetX, start.y, start.z);

        while (elapsed < duration)
        {
            float t = elapsed / duration;

            // Custom speed curve: EaseInOut-like behavior
            // t mapped through a custom function that speeds up in the middle
            float curveT = SmoothAcceleration(t);

            transform.position = Vector3.Lerp(start, end, curveT);

            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.position = end;
        isMoving = false;
    }

    float SmoothAcceleration(float t)
    {
        return Mathf.Sin(t * Mathf.PI * 0.5f) * Mathf.Sin(t * Mathf.PI * 0.5f); // peaks at t=0.5
    }

    void SwitchPlayer(int direction)
    {
        int newIndex = Mathf.Clamp(currentPlayerIndex + direction, 0, 2); // Restrict to [0,1,2]

        if (newIndex != currentPlayerIndex) // Only proceed if index changes
        {
            currentPlayerIndex = newIndex;
            lastActionTime = Time.time;
            if (GameJuice.Instance != null) GameJuice.Instance.OnMorph();
            if (GameHud.Instance != null) GameHud.Instance.OnMorph();

            StartCoroutine(LerpBlendShape(newIndex));
        }
    }

    void SpawnPlayer()
    {
        if (currentPlayer != null)
        {
            Destroy(currentPlayer);
        }

        currentPlayer = Instantiate(playerPrefab, transform);
        currentPlayer.transform.localPosition = Vector3.zero;
        currentPlayer.transform.rotation = Quaternion.identity; // was new Quaternion(0,0,0,0) (invalid quaternion)

        currentSkinnedMesh = currentPlayer.GetComponent<SkinnedMeshRenderer>();
        if (currentSkinnedMesh != null)
        {
            currentSkinnedMesh.sharedMaterial = ThemeManager.Instance.activeTheme.playerMaterial;
        }
    }

    IEnumerator LerpBlendShape(int targetIndex)
    {
        SkinnedMeshRenderer skinnedMesh = currentSkinnedMesh;

        if (skinnedMesh == null) yield break; // Exit if no skinned mesh

        float startBlendA = skinnedMesh.GetBlendShapeWeight(0); // Pentagon-Square
        float startBlendB = skinnedMesh.GetBlendShapeWeight(1); // Square-Triangle
        float targetBlendA = 0f;
        float targetBlendB = 0f;

        // Set target blend values based on index
        if (targetIndex == 0) { targetBlendA = 0f; targetBlendB = 0f; }   // Pentagon
        if (targetIndex == 1) { targetBlendA = 100f; targetBlendB = 0f; }   // Square
        if (targetIndex == 2) { targetBlendA = 100f; targetBlendB = 100f; }     // Triangle

        float duration = 0.075f; // Lerp time
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;

            skinnedMesh.SetBlendShapeWeight(0, Mathf.Lerp(startBlendA, targetBlendA, t));
            skinnedMesh.SetBlendShapeWeight(1, Mathf.Lerp(startBlendB, targetBlendB, t));

            yield return null;
        }

        // Ensure final value is set
        skinnedMesh.SetBlendShapeWeight(0, targetBlendA);
        skinnedMesh.SetBlendShapeWeight(1, targetBlendB);
    }

    private bool immortality = false;

    public void SetMode(bool value)
    {
        immortality = value;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.gameObject.activeInHierarchy) return; // already returned to its pool this physics step

        if (!other.CompareTag("Star"))
        {
            // Touching two segments of the same wall must not score (or kill) twice
            Transform holder = other.transform.parent;
            if (holder != null && holder == lastWallHolder) return;
            lastWallHolder = holder;

            if (fever != null && fever.Active)
            {
                gm.SmashWall(holder);
                lastWallHolder = null; // the holder is pooled and will come back as a new wall
                canSwipe = true;
                return;
            }
        }

        canSwipe = false;

        if (other.CompareTag("SquareWall") ||
            other.CompareTag("TriangleWall") ||
            other.CompareTag("PentagonWall"))
        {
            float playerX = transform.position.x;
            bool shapeMatches =
                (currentPlayerIndex == 0 && other.CompareTag("PentagonWall")) ||
                (currentPlayerIndex == 1 && other.CompareTag("SquareWall")) ||
                (currentPlayerIndex == 2 && other.CompareTag("TriangleWall"));

            // Lane X values are exact because SmoothMoveTo snaps to the target at the end
            if ((playerX == 0f || playerX == -2f || playerX == 2f) && shapeMatches)
            {
                gm.WallCrossed(Time.time - lastActionTime < CloseCallWindow);
            }
            else
            {
                if (immortality)
                {
                    gm.WallCrossed();
                }
                else
                {
                    StartCoroutine(gm.PlayerShader(true, .25f));
                    gm.CheckStopGame();
                }
            }
        }
        else if (other.CompareTag("NormalWall"))
        {
            if (immortality)
            {
                gm.WallCrossed();
            }
            else
            {
                StartCoroutine(gm.PlayerShader(true, .25f));
                gm.CheckStopGame();
            }
        }
        else if (other.CompareTag("Star"))
        {
            gm.DespawnStar(other.gameObject);

            canSwipe = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Star"))
        {
            canSwipe = true;
            lastWallHolder = null;
            gm.DespawnWall();
        }
    }

    private string GetCurrentPlayerShape()
    {
        switch (currentPlayerIndex)
        {
            case 0: return "Pentagon";
            case 1: return "Square";
            case 2: return "Triangle";
            default: return "Unknown";
        }
    }
}
