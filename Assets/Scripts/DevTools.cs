using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Developer testing tools for WallRush (Diamonds, Unlocks, High Score reset, and 1-Diamond Test Mode).
/// Strictly active ONLY in Unity Editor or Development Builds — all cheats and the hidden 5-tap Dev Panel
/// are completely compiled out of Release builds.
/// </summary>
public static class DevTools
{
    private const string OneDiamondKey = "Dev_OneDiamondMode";
    public const int DevDiamondCollectReward = 1000;

    /// <summary>
    /// True when "WallRush / Dev Tools / Developer Mode in Builds" is toggled ON
    /// (defines WALLRUSH_DEV_MODE in PlayerSettings). Completely compiled out when toggled OFF.
    /// </summary>
    public static bool IsBuildDevModeEnabled
    {
        get
        {
#if WALLRUSH_DEV_MODE
            return true;
#else
            return false;
#endif
        }
    }

    /// <summary>
    /// Diamonds granted per collected diamond in-game: 1,000 when Developer Mode is enabled in the build, 1 normally.
    /// This is the sole active Developer Mode behavior in non-Development release builds.
    /// </summary>
    public static int DiamondCollectReward => IsBuildDevModeEnabled ? DevDiamondCollectReward : 1;

    public static bool OneDiamondMode
    {
        get
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            return PlayerPrefs.GetInt(OneDiamondKey, 0) == 1;
#else
            return false;
#endif
        }
        set
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            PlayerPrefs.SetInt(OneDiamondKey, value ? 1 : 0);
            PlayerPrefs.Save();
            RefreshLiveUI();
#endif
        }
    }

    /// <summary>Returns 1 in Editor/Development builds when 1-Diamond Test Mode is enabled; always returns baseCost in Release builds.</summary>
    public static int EffectiveCost(int baseCost)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        return baseCost > 0 && OneDiamondMode ? 1 : baseCost;
#else
        return baseCost;
#endif
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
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
        ShopManager shop = Object.FindAnyObjectByType<ShopManager>(FindObjectsInactive.Include);
        if (shop != null && shop.gameObject.activeInHierarchy)
            shop.RefreshFromDevTools();
        DevToolsPanel panel = Object.FindAnyObjectByType<DevToolsPanel>(FindObjectsInactive.Include);
        if (panel != null) panel.RefreshStatus();
    }
#endif
}

#if UNITY_EDITOR || DEVELOPMENT_BUILD
/// <summary>
/// Hidden in-game Dev Panel for Editor &amp; Development Builds: tap the "SETTINGS" title 5 times
/// inside SettingsPopUp to open/close live testing controls on device or in Play mode.
/// </summary>
public sealed class DevToolsPanel : MonoBehaviour
{
    private GameObject overlay;
    private TextMeshProUGUI statusText;
    private TextMeshProUGUI oneGemLabel;
    private Image oneGemBg;
    private int tapCount;
    private float lastTapTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        var go = new GameObject("WallRushDevTools");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<DevToolsPanel>();
    }

    private void Start()
    {
        // Attach a clean invisible 5-tap trigger onto SettingsPopUp's "SETTINGS" title!
        Canvas canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        if (canvas == null) return;
        Transform settingsTitle = canvas.transform.Find("SettingsPopUp/MainBackground/Background/SettingTitle");
        if (settingsTitle == null) return;

        var trigger = settingsTitle.gameObject.AddComponent<TitleTapTrigger>();
        trigger.onTap = OnSettingsTitleTapped;
    }

    private void OnSettingsTitleTapped()
    {
        float now = Time.unscaledTime;
        if (now - lastTapTime > 2.2f) tapCount = 0;
        lastTapTime = now;
        tapCount++;
        if (tapCount >= 5)
        {
            tapCount = 0;
            TogglePanel();
        }
    }

    public void TogglePanel()
    {
        if (overlay == null) BuildOverlay();
        if (overlay == null) return;
        bool next = !overlay.activeSelf;
        overlay.SetActive(next);
        if (next)
        {
            overlay.transform.SetAsLastSibling();
            RefreshStatus();
        }
    }

    public void RefreshStatus()
    {
        if (statusText == null) return;
        int stars = PlayerPrefs.GetInt("StarCount", 0);
        int best  = PlayerPrefs.GetInt("HighScore", 0);
        bool one  = DevTools.OneDiamondMode;
        statusText.text = $"DIAMONDS: {stars}   |   BEST: {best}   |   1-GEM MODE: {(one ? "ON" : "OFF")}";
        if (oneGemLabel != null) oneGemLabel.text = one ? "1-GEM TEST PRICES: ON" : "1-GEM TEST PRICES: OFF";
        if (oneGemBg != null) oneGemBg.color = one ? new Color(0.16f, 0.72f, 0.45f, 1f) : new Color(0.24f, 0.28f, 0.35f, 1f);
    }

    private void BuildOverlay()
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
        if (canvas == null) return;

        TMP_FontAsset font = null;
        if (GameManager.Instance != null && GameManager.Instance.scoringText != null)
            font = GameManager.Instance.scoringText.font;
        Sprite pill = FxFactory.RoundedSprite();

        overlay = new GameObject("DevToolsOverlay", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(canvas.transform, false);
        var oRt = overlay.GetComponent<RectTransform>();
        oRt.anchorMin = Vector2.zero;
        oRt.anchorMax = Vector2.one;
        oRt.offsetMin = Vector2.zero;
        oRt.offsetMax = Vector2.zero;
        overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

        // Card container
        RectTransform card = FxFactory.UiRect("Card", oRt, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 1140f));
        FxFactory.UiImage(card, pill, new Color(0.13f, 0.15f, 0.20f, 0.98f), 36f);

        var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(44, 44, 44, 44);
        vlg.spacing = 22f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Title
        RectTransform hdr = FxFactory.UiRect("Title", card, Vector2.one * 0.5f, Vector2.zero, new Vector2(0f, 68f));
        TextMeshProUGUI titleTmp = FxFactory.UiText(hdr, font, 50f, Color.white, TextAlignmentOptions.Center);
        titleTmp.text = "WALLRUSH DEV TOOLS";
        titleTmp.fontStyle = FontStyles.Bold;

        // Live status bar
        RectTransform statRt = FxFactory.UiRect("Status", card, Vector2.one * 0.5f, Vector2.zero, new Vector2(0f, 60f));
        FxFactory.UiImage(statRt, pill, new Color(0.08f, 0.10f, 0.14f, 1f), 20f);
        statusText = FxFactory.UiText(statRt, font, 28f, new Color(0.65f, 0.90f, 1f, 1f), TextAlignmentOptions.Center);
        statusText.fontStyle = FontStyles.Bold;

        RectTransform MakeRow()
        {
            var r = FxFactory.UiRect("Row", card, Vector2.one * 0.5f, Vector2.zero, new Vector2(0f, 96f));
            var hlg = r.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 20f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            return r;
        }

        (Image bg, TextMeshProUGUI lbl) AddBtn(Transform parent, string text, Color bgCol, UnityEngine.Events.UnityAction onClick)
        {
            var rt = FxFactory.UiRect("Btn", parent, Vector2.one * 0.5f, Vector2.zero, new Vector2(0f, 96f));
            Image bg = FxFactory.UiImage(rt, pill, bgCol, 28f);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<PressScale>();
            var tRt = FxFactory.UiRect("Text", rt, Vector2.zero, Vector2.zero, Vector2.zero);
            tRt.anchorMax = Vector2.one;
            TextMeshProUGUI tmp = FxFactory.UiText(tRt, font, 30f, Color.white, TextAlignmentOptions.Center);
            tmp.text = text;
            tmp.fontStyle = FontStyles.Bold;
            tmp.raycastTarget = false;
            return (bg, tmp);
        }

        Color blue   = new Color(0.15f, 0.58f, 0.94f, 1f);
        Color green  = new Color(0.16f, 0.72f, 0.45f, 1f);
        Color slate  = new Color(0.24f, 0.28f, 0.35f, 1f);
        Color red    = new Color(0.78f, 0.24f, 0.28f, 1f);

        // Row 1: Diamonds
        RectTransform r1 = MakeRow();
        AddBtn(r1, "+1,000 ◆",  blue,  () => DevTools.AddDiamonds(1000));
        AddBtn(r1, "+10,000 ◆", blue,  () => DevTools.AddDiamonds(10000));
        AddBtn(r1, "SET 0 ◆",   slate, () => DevTools.SetDiamonds(0));

        // Row 2: Themes
        RectTransform r2 = MakeRow();
        AddBtn(r2, "UNLOCK ALL THEMES", green, () => DevTools.SetAllThemesUnlocked(true));
        AddBtn(r2, "LOCK THEMES",       slate, () => DevTools.SetAllThemesUnlocked(false));

        // Row 3: 1-Diamond Test Pricing Toggle
        RectTransform r4 = MakeRow();
        (oneGemBg, oneGemLabel) = AddBtn(r4, "1-GEM TEST PRICES: OFF", slate, () => DevTools.OneDiamondMode = !DevTools.OneDiamondMode);

        // Row 5: Scores & Tutorial
        RectTransform r5 = MakeRow();
        AddBtn(r5, "RESET HIGH SCORE (0)", slate, () => DevTools.ResetHighScore());
        AddBtn(r5, "RESET TUTORIAL",       slate, () => DevTools.ResetTutorial());

        // Row 6: Full Wipe
        RectTransform r6 = MakeRow();
        AddBtn(r6, "RESET EVERYTHING (FRESH INSTALL)", red, () => DevTools.ResetAllProgress());

        // Row 7: Close
        RectTransform r7 = MakeRow();
        AddBtn(r7, "CLOSE", new Color(0.32f, 0.36f, 0.44f, 1f), () => overlay.SetActive(false));

        overlay.SetActive(false);
    }

    private sealed class TitleTapTrigger : MonoBehaviour, IPointerClickHandler
    {
        public System.Action onTap;
        public void OnPointerClick(PointerEventData eventData) => onTap?.Invoke();
    }
}
#endif
