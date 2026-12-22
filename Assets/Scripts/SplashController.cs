using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Studio Splash Screen player (matching HiddenPuzzle's deterministic flipbook splash):
/// plays pre-packed flipbook sprite sheets on a UI RawImage synced with studio intro audio,
/// supports tap-to-skip after a short grace window, and smoothly fades to black before loading GameScene.
/// </summary>
public class SplashController : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private string nextSceneName = "GameScene";

    [Header("Flipbook Media")]
    [SerializeField] private Texture2D[] flipbookSheets;
    [SerializeField] private int         columns         = 3;
    [SerializeField] private int         rows            = 4;
    [SerializeField] private int         totalFrames     = 78;
    [SerializeField] private float       framesPerSecond = 24f;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip   splashAudio;

    [Header("UI")]
    [SerializeField] private RawImage          flipbookDisplay;
    [SerializeField] private CanvasGroup       flipbookGroup;
    [SerializeField] private AspectRatioFitter flipbookAspectFitter;
    [SerializeField] private Image             fallbackLogo;
    [SerializeField] private CanvasGroup       fallbackGroup;
    [SerializeField] private CanvasGroup       fadeOverlay;

    [Header("Timing")]
    [SerializeField] private float endHoldSeconds      = 0.25f;
    [SerializeField] private float fallbackHoldSeconds = 2.0f;
    [SerializeField] private float fadeInSeconds       = 0.08f;
    [SerializeField] private float fadeOutSeconds      = 0.35f;
    [SerializeField] private float skipUnlockSeconds   = 0.6f;
    [SerializeField] private bool  allowTapToSkip      = true;

    public bool  IsPlaying    => _isPlaying;
    public int   CurrentFrame => _currentFrame;
    public float CurrentTime  => _playbackTime;
    public int   TotalFrames  => totalFrames;
    public bool  UsedFallback => _usedFallback;

    private bool  _isPlaying;
    private int   _currentFrame = -1;
    private float _playbackTime;
    private bool  _usedFallback;
    private bool  _skipRequested;
    private float _sceneElapsed;

    private void Awake()
    {
        Time.timeScale = 1f;
        if (fadeOverlay != null)   fadeOverlay.alpha   = 0f;
        if (flipbookGroup != null) flipbookGroup.alpha = 0f;
        if (fallbackGroup != null) fallbackGroup.alpha = 0f;
    }

    private IEnumerator Start()
    {
        bool hasFlipbook = flipbookDisplay != null &&
                           flipbookSheets != null &&
                           flipbookSheets.Length > 0 &&
                           flipbookSheets[0] != null &&
                           totalFrames > 0;

        if (hasFlipbook)
        {
            yield return StartCoroutine(PlayFlipbookRoutine());
        }
        else
        {
            _usedFallback = true;
            yield return StartCoroutine(FallbackLogoRoutine());
        }

        // Smooth fade to black (and fade out any remaining splash audio) before loading GameScene.
        yield return StartCoroutine(FadeOutSplashRoutine(fadeOutSeconds));

        if (audioSource != null && audioSource.isPlaying)
            audioSource.Stop();

        if (Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            var loadOp = SceneManager.LoadSceneAsync(nextSceneName);
            if (loadOp != null)
            {
                while (!loadOp.isDone)
                    yield return null;
                yield break;
            }
        }
        SceneManager.LoadScene(nextSceneName);
    }

    private void Update()
    {
        _sceneElapsed += Time.unscaledDeltaTime;
        if (!allowTapToSkip || _skipRequested) return;
        if (_sceneElapsed < skipUnlockSeconds) return;

        if (Input.GetMouseButtonDown(0))
        {
            _skipRequested = true;
            return;
        }
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            _skipRequested = true;
    }

    private IEnumerator PlayFlipbookRoutine()
    {
        if (flipbookAspectFitter != null)
            flipbookAspectFitter.aspectRatio = 4f / 3f;

        flipbookDisplay.color = Color.white;
        ApplyFrame(0);

        // Wait one frame so the first frame delta isn't inflated by scene load time
        yield return null;

        _isPlaying    = true;
        _playbackTime = 0f;

        if (audioSource != null && splashAudio != null)
            audioSource.PlayOneShot(splashAudio);

        StartCoroutine(FadeCanvas(flipbookGroup, 0f, 1f, fadeInSeconds));

        float fps      = Mathf.Max(1f, framesPerSecond);
        float duration = totalFrames / fps;

        while (_playbackTime < duration && !_skipRequested)
        {
            int frame = Mathf.Clamp(Mathf.FloorToInt(_playbackTime * fps), 0, totalFrames - 1);
            if (frame != _currentFrame)
                ApplyFrame(frame);

            yield return null;
            _playbackTime += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        }

        ApplyFrame(totalFrames - 1);

        // Brief hold on the final gleaming logo before fading out
        float hold = 0f;
        while (hold < endHoldSeconds && !_skipRequested)
        {
            hold += Time.unscaledDeltaTime;
            yield return null;
        }

        _isPlaying = false;
    }

    public void ApplyFrame(int frameIndex)
    {
        int cols     = Mathf.Max(1, columns);
        int rws      = Mathf.Max(1, rows);
        int perSheet = cols * rws;

        int sheetIdx = frameIndex / perSheet;
        if (sheetIdx < 0 || sheetIdx >= flipbookSheets.Length) return;

        Texture2D tex = flipbookSheets[sheetIdx];
        if (tex == null) return;

        int slot          = frameIndex % perSheet;
        int col           = slot % cols;
        int rowFromTop    = slot / cols;
        int rowFromBottom = (rws - 1) - rowFromTop;

        float cellW = 1f / cols;
        float cellH = 1f / rws;

        if (flipbookDisplay.texture != tex)
            flipbookDisplay.texture = tex;

        flipbookDisplay.uvRect = new Rect(col * cellW, rowFromBottom * cellH, cellW, cellH);
        _currentFrame = frameIndex;
    }

    private IEnumerator FallbackLogoRoutine()
    {
        if (fallbackLogo == null || fallbackGroup == null)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            yield break;
        }

        if (audioSource != null && splashAudio != null)
            audioSource.PlayOneShot(splashAudio);

        yield return StartCoroutine(FadeCanvas(fallbackGroup, 0f, 1f, 0.35f));

        float elapsed = 0f;
        while (elapsed < fallbackHoldSeconds && !_skipRequested)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private IEnumerator FadeOutSplashRoutine(float duration)
    {
        float startAlpha = fadeOverlay != null ? fadeOverlay.alpha : 0f;
        float startVol   = audioSource != null ? audioSource.volume : 0f;
        if (duration <= 0.001f)
        {
            if (fadeOverlay != null) fadeOverlay.alpha = 1f;
            if (audioSource != null) audioSource.volume = 0f;
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(t / duration);
            if (fadeOverlay != null) fadeOverlay.alpha = Mathf.Lerp(startAlpha, 1f, p);
            if (audioSource != null && audioSource.isPlaying) audioSource.volume = Mathf.Lerp(startVol, 0f, p);
            yield return null;
        }

        if (fadeOverlay != null) fadeOverlay.alpha = 1f;
        if (audioSource != null) audioSource.volume = 0f;
    }

    private static IEnumerator FadeCanvas(CanvasGroup cg, float from, float to, float duration)
    {
        if (cg == null) yield break;
        if (duration <= 0.001f) { cg.alpha = to; yield break; }

        float t = 0f;
        cg.alpha = from;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
            yield return null;
        }
        cg.alpha = to;
    }
}
