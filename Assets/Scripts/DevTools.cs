using System;
using System.Collections;
using System.Security.Cryptography;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Developer Mode runtime gate + Editor testing helpers for WallRush.
/// - In player builds (including Release APKs): Developer Mode starts OFF by default.
///   Only tapping the "SETTINGS" title 20 times rapidly and entering the secret 4-digit PIN
///   toggles Developer Mode ON / OFF (awarding 1,000 diamonds per diamond collected when ON).
///   The PIN is verified against a salted SHA-256 hash and is never stored in plaintext.
/// - All extra Unity Editor convenience cheats (diamonds, unlocks, 1-gem test pricing, resets)
///   live strictly under #if UNITY_EDITOR and are completely excluded from player builds.
/// </summary>
public static class DevTools
{
    private const string DevModeKey = "wr_dm_v1";
    private const string PinSalt    = "WR_FF_DEV_2026::";
    private const string PinSha256  = "9c64bc7c18665865ca7dc237f89cd1b16c748e53d3e29bcdee717d2c386d224c";

    public const int DevDiamondCollectReward = 1000;

    /// <summary>Runtime Developer Mode state (OFF by default on every fresh install).</summary>
    public static bool IsDevModeActive
    {
        get => PlayerPrefs.GetInt(DevModeKey, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(DevModeKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Diamonds granted per collected diamond in-game: 1,000 when Developer Mode is ON, 1 when OFF.
    /// This is the sole active Developer Mode behavior in player builds.
    /// </summary>
    public static int DiamondCollectReward => IsDevModeActive ? DevDiamondCollectReward : 1;

    /// <summary>Validates the 4-digit code against the salted SHA-256 hash and toggles Developer Mode if valid.</summary>
    public static bool TryToggleDevModeWithPin(string code)
    {
        if (string.IsNullOrEmpty(code) || code.Length != 4) return false;
        if (!VerifyPinHash(code)) return false;

        IsDevModeActive = !IsDevModeActive;
        return true;
    }

    private static bool VerifyPinHash(string code)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(PinSalt + code);
        byte[] hash;
        using (var sha = SHA256.Create())
            hash = sha.ComputeHash(bytes);

        var sb = new StringBuilder(64);
        for (int i = 0; i < hash.Length; i++)
            sb.Append(hash[i].ToString("x2"));

        string actual = sb.ToString();
        if (actual.Length != PinSha256.Length) return false;

        int diff = 0;
        for (int i = 0; i < actual.Length; i++)
            diff |= actual[i] ^ PinSha256[i];
        return diff == 0;
    }

#if UNITY_EDITOR
    private const string OneDiamondKey = "Dev_OneDiamondMode";

    public static bool OneDiamondMode
    {
        get => PlayerPrefs.GetInt(OneDiamondKey, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(OneDiamondKey, value ? 1 : 0);
            PlayerPrefs.Save();
            RefreshLiveUI();
        }
    }

    public static int EffectiveCost(int baseCost) => baseCost > 0 && OneDiamondMode ? 1 : baseCost;

    public static void AddDiamonds(int delta)
    {
        int next = Mathf.Max(0, PlayerPrefs.GetInt("StarCount", 0) + delta);
        SetDiamonds(next);
    }

    public static void SetDiamonds(int amount)
    {
        PlayerPrefs.SetInt("StarCount", Mathf.Max(0, amount));
        PlayerPrefs.Save();
        RefreshLiveUI();
    }

    public static void SetAllThemesUnlocked(bool unlocked)
    {
        for (int i = 1; i <= 9; i++)
        {
            string id = $"Theme ({i})";
            PlayerPrefs.SetInt("ThemeUnlocked_" + id, (i == 1 || unlocked) ? 1 : 0);
        }
        PlayerPrefs.SetInt("ThemeUnlocked_RandomTheme", 1);
        if (!unlocked)
            PlayerPrefs.SetString("ActiveTheme", "Theme (1)");
        PlayerPrefs.Save();

        if (Application.isPlaying && ThemeManager.Instance != null)
        {
            ThemeManager.Instance.LoadThemeUnlockStates();
            if (!unlocked)
            {
                ThemeManager.Instance.activeThemeID = "Theme (1)";
                _ = ThemeManager.Instance.SetActiveTheme(true);
            }
        }
        RefreshLiveUI();
    }

    public static void ResetHighScore()
    {
        PlayerPrefs.SetInt("HighScore", 0);
        PlayerPrefs.SetInt("PreviousGameBest", 0);
        PlayerPrefs.Save();
        RefreshLiveUI();
    }

    public static void ResetTutorial()
    {
        PlayerPrefs.SetInt("TutorialDone", 0);
        PlayerPrefs.Save();
        RefreshLiveUI();
    }

    public static void ResetAllProgress()
    {
        OneDiamondMode = false;
        IsDevModeActive = false;
        PlayerPrefs.SetInt("StarCount", 0);
        PlayerPrefs.SetInt("HighScore", 0);
        PlayerPrefs.SetInt("PreviousGameBest", 0);
        PlayerPrefs.SetInt("GameCount", 0);
        PlayerPrefs.SetInt("TutorialDone", 0);
        SetAllThemesUnlocked(false);
    }

    public static void RefreshLiveUI()
    {
        if (!Application.isPlaying) return;
        if (GameHud.Instance != null) GameHud.Instance.RefreshFromDevTools();
        ShopManager shop = UnityEngine.Object.FindAnyObjectByType<ShopManager>(FindObjectsInactive.Include);
        if (shop != null && shop.gameObject.activeInHierarchy)
            shop.RefreshFromDevTools();
    }
#else
    public static bool OneDiamondMode
    {
        get => false;
        set { }
    }

    public static int EffectiveCost(int baseCost) => baseCost;
#endif
}

/// <summary>
/// Discreet in-game Developer Mode gate active across all builds (including Splash -> GameScene flow):
/// tap the "SETTINGS" title 20 times rapidly inside SettingsPopUp to open a 4-digit PIN keypad that
/// toggles Developer Mode (+1,000 diamonds per diamond collected) ON or OFF.
/// </summary>
public sealed class DevModePinGate : MonoBehaviour
{
    private const int   RequiredTaps      = 20;
    private const float MaxTapGapSeconds  = 1.5f;
    private const int   PinLength         = 4;

    private static readonly Color DotEmptyColor  = new Color(0.32f, 0.37f, 0.48f, 1f);
    private static readonly Color DotFilledColor = new Color(0.35f, 0.88f, 1.00f, 1f);
    private static readonly Color DotErrorColor  = new Color(0.95f, 0.30f, 0.34f, 1f);

    private GameObject      overlay;
    private RectTransform   cardRect;
    private Image[]         pinDots;
    private GameObject      toastObj;
    private Image           toastBg;
    private TextMeshProUGUI toastText;
    private CanvasGroup     toastGroup;

    private string    enteredDigits = string.Empty;
    private bool      inputLocked;
    private int       tapCount;
    private float     lastTapTime;
    private Coroutine shakeRoutine;
    private Coroutine toastRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        var go = new GameObject("WallRushDevPinGate");
        DontDestroyOnLoad(go);
        go.AddComponent<DevModePinGate>();
    }

    private void Awake()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        AttachToSettingsTitle();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Update()
    {
        if (overlay == null || !overlay.activeInHierarchy || inputLocked) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            ClosePinOverlay();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Backspace))
        {
            OnBackspacePressed();
            return;
        }
        for (int d = 0; d <= 9; d++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha0 + d) || Input.GetKeyDown(KeyCode.Keypad0 + d))
            {
                OnDigitPressed(d.ToString());
                return;
            }
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Clean references from any destroyed scene canvas and re-attach when GameScene loads after Splash.
        overlay = null;
        cardRect = null;
        pinDots = null;
        toastObj = null;
        toastBg = null;
        toastText = null;
        toastGroup = null;
        tapCount = 0;
        enteredDigits = string.Empty;
        inputLocked = false;

        AttachToSettingsTitle();
    }

    private void AttachToSettingsTitle()
    {
        Canvas canvas = FindGameCanvas();
        if (canvas == null) return;

        Transform settingsPopUp = canvas.transform.Find("SettingsPopUp");
        if (settingsPopUp == null) return;

        Transform titleTr = settingsPopUp.Find("MainBackground/Background/SettingTitle");
        if (titleTr == null)
        {
            foreach (TMP_Text t in settingsPopUp.GetComponentsInChildren<TMP_Text>(true))
            {
                if (string.Equals(t.text?.Trim(), "SETTINGS", StringComparison.OrdinalIgnoreCase))
                {
                    titleTr = t.transform;
                    break;
                }
            }
        }
        if (titleTr == null) return;

        if (titleTr.TryGetComponent<Graphic>(out var graphic))
            graphic.raycastTarget = true;

        var trigger = titleTr.GetComponent<TitleTapTrigger>();
        if (trigger == null) trigger = titleTr.gameObject.AddComponent<TitleTapTrigger>();
        trigger.onTap = OnSettingsTitleTapped;
    }

    private static Canvas FindGameCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            if (canvases[i] != null && canvases[i].transform.Find("SettingsPopUp") != null)
                return canvases[i];
        }
        return null;
    }

    private void OnSettingsTitleTapped()
    {
        float now = Time.unscaledTime;
        if (now - lastTapTime > MaxTapGapSeconds)
            tapCount = 0;
        lastTapTime = now;
        tapCount++;

        if (tapCount >= RequiredTaps)
        {
            tapCount = 0;
            OpenPinOverlay();
        }
    }

    private void OpenPinOverlay()
    {
        if (overlay == null) BuildOverlay();
        if (overlay == null) return;

        enteredDigits = string.Empty;
        inputLocked = false;
        UpdatePinDots(DotFilledColor);
        overlay.SetActive(true);
        overlay.transform.SetAsLastSibling();
    }

    private void ClosePinOverlay()
    {
        enteredDigits = string.Empty;
        inputLocked = false;
        if (overlay != null) overlay.SetActive(false);
    }

    private void OnDigitPressed(string digit)
    {
        if (inputLocked || enteredDigits.Length >= PinLength) return;
        enteredDigits += digit;
        UpdatePinDots(DotFilledColor);

        if (enteredDigits.Length == PinLength)
        {
            if (DevTools.TryToggleDevModeWithPin(enteredDigits))
            {
                bool active = DevTools.IsDevModeActive;
                ClosePinOverlay();
                ShowToast(active ? "DEV MODE: ON  (+1,000 PER DIAMOND)" : "DEV MODE: OFF", active);
            }
            else
            {
                if (shakeRoutine != null) StopCoroutine(shakeRoutine);
                shakeRoutine = StartCoroutine(WrongPinFeedbackRoutine());
            }
        }
    }

    private void OnBackspacePressed()
    {
        if (inputLocked || enteredDigits.Length == 0) return;
        enteredDigits = enteredDigits.Substring(0, enteredDigits.Length - 1);
        UpdatePinDots(DotFilledColor);
    }

    private void UpdatePinDots(Color filledColor)
    {
        if (pinDots == null) return;
        for (int i = 0; i < pinDots.Length; i++)
            pinDots[i].color = i < enteredDigits.Length ? filledColor : DotEmptyColor;
    }

    private IEnumerator WrongPinFeedbackRoutine()
    {
        inputLocked = true;
        UpdatePinDots(DotErrorColor);

        Vector2 basePos = cardRect != null ? cardRect.anchoredPosition : Vector2.zero;
        const float duration = 0.32f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float decay = 1f - Mathf.Clamp01(elapsed / duration);
            float offsetX = Mathf.Sin(elapsed * 55f) * 24f * decay;
            if (cardRect != null) cardRect.anchoredPosition = basePos + new Vector2(offsetX, 0f);
            yield return null;
        }
        if (cardRect != null) cardRect.anchoredPosition = basePos;

        enteredDigits = string.Empty;
        UpdatePinDots(DotFilledColor);
        inputLocked = false;
        shakeRoutine = null;
    }

    private void ShowToast(string message, bool isOn)
    {
        if (toastObj == null) BuildToast();
        if (toastObj == null) return;

        toastText.text = message;
        toastBg.color = isOn ? new Color(0.11f, 0.56f, 0.36f, 0.96f) : new Color(0.20f, 0.24f, 0.32f, 0.96f);
        toastObj.SetActive(true);
        toastObj.transform.SetAsLastSibling();

        if (toastRoutine != null) StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastFadeRoutine());
    }

    private IEnumerator ToastFadeRoutine()
    {
        toastGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(1.8f);

        float elapsed = 0f;
        const float fadeTime = 0.45f;
        while (elapsed < fadeTime)
        {
            elapsed += Time.unscaledDeltaTime;
            toastGroup.alpha = 1f - Mathf.Clamp01(elapsed / fadeTime);
            yield return null;
        }
        toastGroup.alpha = 0f;
        toastObj.SetActive(false);
        toastRoutine = null;
    }

    private static TMP_FontAsset ResolveFont()
    {
        if (GameManager.Instance != null && GameManager.Instance.scoringText != null)
            return GameManager.Instance.scoringText.font;
        return TMP_Settings.defaultFontAsset;
    }

    private void BuildToast()
    {
        Canvas canvas = FindGameCanvas();
        if (canvas == null) return;

        TMP_FontAsset font = ResolveFont();
        Sprite pill = FxFactory.RoundedSprite();

        RectTransform rt = FxFactory.UiRect("DevModeToast", canvas.transform, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(760f, 88f));
        toastObj = rt.gameObject;
        toastBg = FxFactory.UiImage(rt, pill, new Color(0.11f, 0.56f, 0.36f, 0.96f), 44f);
        toastBg.raycastTarget = false;
        toastGroup = toastObj.AddComponent<CanvasGroup>();
        toastGroup.blocksRaycasts = false;

        RectTransform txtRt = FxFactory.UiRect("Label", rt, Vector2.zero, Vector2.zero, Vector2.zero);
        txtRt.anchorMax = Vector2.one;
        toastText = FxFactory.UiText(txtRt, font, 30f, Color.white, TextAlignmentOptions.Center);
        toastText.fontStyle = FontStyles.Bold;
        toastText.raycastTarget = false;
        toastObj.SetActive(false);
    }

    private void BuildOverlay()
    {
        Canvas canvas = FindGameCanvas();
        if (canvas == null) return;

        TMP_FontAsset font = ResolveFont();
        Sprite pill = FxFactory.RoundedSprite();

        overlay = new GameObject("AccessCodeOverlay", typeof(RectTransform));
        overlay.transform.SetParent(canvas.transform, false);
        RectTransform oRt = overlay.GetComponent<RectTransform>();
        oRt.anchorMin = Vector2.zero;
        oRt.anchorMax = Vector2.one;
        oRt.offsetMin = Vector2.zero;
        oRt.offsetMax = Vector2.zero;

        // Sibling backdrop behind the card so only taps outside the card close the overlay.
        GameObject backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image), typeof(Button));
        backdrop.transform.SetParent(oRt, false);
        RectTransform bRt = backdrop.GetComponent<RectTransform>();
        bRt.anchorMin = Vector2.zero;
        bRt.anchorMax = Vector2.one;
        bRt.offsetMin = Vector2.zero;
        bRt.offsetMax = Vector2.zero;
        Image backdropImg = backdrop.GetComponent<Image>();
        backdropImg.color = new Color(0f, 0f, 0f, 0.74f);
        backdropImg.raycastTarget = true;
        Button backdropBtn = backdrop.GetComponent<Button>();
        backdropBtn.targetGraphic = backdropImg;
        backdropBtn.transition = Selectable.Transition.None;
        backdropBtn.onClick.AddListener(ClosePinOverlay);

        // Card container
        cardRect = FxFactory.UiRect("Card", oRt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740f, 960f));
        Image cardBg = FxFactory.UiImage(cardRect, pill, new Color(0.11f, 0.13f, 0.18f, 0.98f), 42f);
        cardBg.raycastTarget = true;

        var vlg = cardRect.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(46, 46, 46, 46);
        vlg.spacing = 26f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Neutral header
        RectTransform hdr = FxFactory.UiRect("Title", cardRect, Vector2.one * 0.5f, Vector2.zero, new Vector2(0f, 64f));
        TextMeshProUGUI hdrTmp = FxFactory.UiText(hdr, font, 44f, Color.white, TextAlignmentOptions.Center);
        hdrTmp.text = "ACCESS CODE";
        hdrTmp.fontStyle = FontStyles.Bold;
        hdrTmp.raycastTarget = false;

        // 4 PIN dots row
        RectTransform dotsRow = FxFactory.UiRect("PinDots", cardRect, Vector2.one * 0.5f, Vector2.zero, new Vector2(0f, 70f));
        var dotsLayout = dotsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
        dotsLayout.spacing = 36f;
        dotsLayout.childAlignment = TextAnchor.MiddleCenter;
        dotsLayout.childControlWidth = false;
        dotsLayout.childControlHeight = false;
        dotsLayout.childForceExpandWidth = false;
        dotsLayout.childForceExpandHeight = false;

        pinDots = new Image[PinLength];
        for (int i = 0; i < PinLength; i++)
        {
            RectTransform dRt = FxFactory.UiRect($"Dot{i}", dotsRow, Vector2.one * 0.5f, Vector2.zero, new Vector2(36f, 36f));
            pinDots[i] = FxFactory.UiImage(dRt, pill, DotEmptyColor, 18f);
            pinDots[i].raycastTarget = false;
        }

        Color keyColor   = new Color(0.19f, 0.23f, 0.31f, 1f);
        Color utilColor  = new Color(0.26f, 0.29f, 0.38f, 1f);

        void AddKeyRow(string a, string b, string c)
        {
            RectTransform row = FxFactory.UiRect("Row", cardRect, Vector2.one * 0.5f, Vector2.zero, new Vector2(0f, 146f));
            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 22f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            void AddKey(string label)
            {
                bool isCancel = label == "CANCEL";
                bool isDel    = label == "DEL";
                RectTransform kRt = FxFactory.UiRect("Key_" + label, row, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
                Image keyImg = FxFactory.UiImage(kRt, pill, (isCancel || isDel) ? utilColor : keyColor, 30f);
                keyImg.raycastTarget = true;
                var btn = kRt.gameObject.AddComponent<Button>();
                btn.targetGraphic = keyImg;
                kRt.gameObject.AddComponent<PressScale>();

                if (isCancel) btn.onClick.AddListener(ClosePinOverlay);
                else if (isDel) btn.onClick.AddListener(OnBackspacePressed);
                else
                {
                    string captured = label;
                    btn.onClick.AddListener(() => OnDigitPressed(captured));
                }

                RectTransform tRt = FxFactory.UiRect("Label", kRt, Vector2.zero, Vector2.zero, Vector2.zero);
                tRt.anchorMax = Vector2.one;
                TextMeshProUGUI tmp = FxFactory.UiText(tRt, font, (isCancel || isDel) ? 28f : 48f, Color.white, TextAlignmentOptions.Center);
                tmp.text = label;
                tmp.fontStyle = FontStyles.Bold;
                tmp.raycastTarget = false;
            }

            AddKey(a);
            AddKey(b);
            AddKey(c);
        }

        AddKeyRow("1", "2", "3");
        AddKeyRow("4", "5", "6");
        AddKeyRow("7", "8", "9");
        AddKeyRow("CANCEL", "0", "DEL");

        overlay.SetActive(false);
    }

    private sealed class TitleTapTrigger : MonoBehaviour, IPointerClickHandler
    {
        public Action onTap;
        public void OnPointerClick(PointerEventData eventData) => onTap?.Invoke();
    }
}
