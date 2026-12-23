using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Extra in-run HUD built in code under the existing GameUI: diamond counter, best score, RUSH meter,
/// callouts ("CLOSE CALL!") and first-run swipe hints. Also animates the main menu and adds confetti and a
/// score count-up to the game-over popup. Added automatically by GameManager.
/// </summary>
public class GameHud : MonoBehaviour
{
    public static GameHud Instance { get; private set; }
    private const string TutorialKey = "TutorialDone";

    private GameManager gm;
    private FeverSystem fever;
    private RectTransform ui;
    private Sprite pill, dot;

    private TextMeshProUGUI diamondText, bestText, callout, hintText, rushLabel;
    private Image diamondIcon, endDiamondIcon;
    private Color diamondIconColor = Color.white, endDiamondIconColor = Color.white;
    private Color scoreInk;
    private RectTransform diamondChip, bestChip, rushBar, hintFinger;
    private Image rushFill, flash, hintFingerImage, scoreBackdrop;
    private CanvasGroup hintGroup;
    private RectTransform adRewardBanner;
    private CanvasGroup adRewardGroup;
    private Image adRewardBorder, adRewardIcon;
    private TextMeshProUGUI adRewardAmount, adRewardSubtitle;
    private Coroutine calloutRoutine, flashRoutine, countRoutine, adRewardRoutine;
    private Vector3 scoreScale;
    private float scorePop, chipPop, shownMeter;
    private int lastShownDiamonds = int.MinValue, lastShownBest = int.MinValue;
    private int tutorialStep = -1; // -1 = off, 0 = change lane, 1 = change shape, 2 = pass a wall

    private Transform menuLogo, menuPlayText;

    private void Awake()
    {
        Instance = this;
        gm = GetComponent<GameManager>();
        fever = GetComponent<FeverSystem>();
        Build();
    }

    private void Start()
    {
        // Full-screen "tap to start" and the already-throbbing Watch Ad button keep their own motion
        Transform menu = gm.MainMenuUI.transform;
        menuLogo = menu.GetChild(0);
        Transform play = menu.GetChild(1);
        menuPlayText = play.childCount > 0 ? play.GetChild(0) : null;
        GameObject watchAd = GetComponent<UIManager>().WatchAdObject;

        foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include))
        {
            if (b.transform == play || b.gameObject == watchAd) continue;
            if (b.GetComponent<PressScale>() == null) b.gameObject.AddComponent<PressScale>();
        }
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    #region Events

    public void OnRunStart()
    {
        var fx = ThemeFx.For(ThemeManager.Instance.activeTheme.themeID);
        bool pale = fx.Pale;
        gm.scoringText.color = pale ? ThemeFx.RGB(0x271837) : scoreInk;
        scoreBackdrop.enabled = !pale;
        rushLabel.color = pale ? ThemeFx.RGB(0x10182b)
            : fx.world == World.Orbit ? new Color(0.92f, 0.99f, 1f, 0.96f)
            : new Color(1f, 1f, 1f, 0.85f);
        // Diamond icons follow the theme's diamond colour (in game and on the game-over bar)
        string id = ThemeManager.Instance.activeTheme.themeID;
        diamondIcon.color = DiamondTint.Icon(diamondIconColor, id);
        if (endDiamondIcon != null) endDiamondIcon.color = DiamondTint.Icon(endDiamondIconColor, id);
        Refresh();
        shownMeter = scorePop = chipPop = 0f;
        callout.gameObject.SetActive(false);
        flash.gameObject.SetActive(false);
        if (adRewardRoutine != null) { StopCoroutine(adRewardRoutine); adRewardRoutine = null; }
        if (adRewardBanner != null) adRewardBanner.gameObject.SetActive(false);
        tutorialStep = PlayerPrefs.GetInt(TutorialKey, 0) == 0 && PlayerPrefs.GetInt("HighScore", 0) < 5 ? 0 : -1;
    }

    public void RefreshFromDevTools()
    {
        lastShownDiamonds = int.MinValue;
        lastShownBest = int.MinValue;
        Refresh();
    }

    private void Refresh()
    {
        // Only update TMP text & dirty the UI Canvas when values actually changed (eliminates per-wall UI rebuilds).
        int diamonds = PlayerPrefs.GetInt("StarCount", 0);
        if (diamonds != lastShownDiamonds)
        {
            lastShownDiamonds = diamonds;
            diamondText.text = diamonds.ToString();
        }
        int best = PlayerPrefs.GetInt("HighScore", 0);
        if (best != lastShownBest)
        {
            lastShownBest = best;
            bestText.text = "BEST " + best;
            bestChip.gameObject.SetActive(best > 0);
        }
    }

    public void OnDiamond()
    {
        Refresh();
        chipPop = 1f;
    }

    public void OnWall(int score, bool closeCall, bool newBest)
    {
        Refresh();
        scorePop = 1f;
        if (tutorialStep == 2)
        {
            tutorialStep = -1;
            PlayerPrefs.SetInt(TutorialKey, 1);
        }

        if (newBest) Callout("NEW BEST!", 1.15f);
        else if (score % 10 == 0) Callout(Milestone(score), 1.1f);
        else if (closeCall) Callout("CLOSE CALL!", 0.8f);
    }

    private static string Milestone(int score)
    {
        switch (score / 10)
        {
            case 1: return "NICE!";
            case 2: return "GREAT!";
            case 3: return "AWESOME!";
            case 4: return "INSANE!";
            case 5: return "UNSTOPPABLE!";
            default: return score + "!";
        }
    }

    public void OnLaneMove() { if (tutorialStep == 0) tutorialStep = 1; }
    public void OnMorph() { if (tutorialStep == 1) tutorialStep = 2; }

    public void OnDeath()
    {
        if (!ui.gameObject.activeInHierarchy) return;
        if (flashRoutine != null) StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine(new Color(1f, 0.25f, 0.25f, 0.45f)));
    }

    public void Callout(string text, float scale)
    {
        if (!ui.gameObject.activeInHierarchy) return;
        if (calloutRoutine != null) StopCoroutine(calloutRoutine);
        calloutRoutine = StartCoroutine(CalloutRoutine(text, scale));
    }

    /// <summary>Clear, non-blocking reward banner shown when the player earns diamonds for watching a rewarded interstitial ad.</summary>
    public void ShowAdReward(int diamonds)
    {
        Refresh();
        chipPop = 1.4f;
        ThemeSfx.Note(ThemeSfx.Diamond, 0.90f, 5);
        if (!ui.gameObject.activeInHierarchy || adRewardBanner == null) return;
        if (adRewardRoutine != null) StopCoroutine(adRewardRoutine);
        adRewardRoutine = StartCoroutine(AdRewardRoutine(diamonds));
    }

    /// <summary>Game over: count the score up, and throw confetti for a new best.</summary>
    public void OnGameOver(TMP_Text scoreText, int score, bool newBest, Transform popup)
    {
        if (countRoutine != null) StopCoroutine(countRoutine);
        countRoutine = StartCoroutine(CountUp(scoreText, score));
        if (newBest && score > 0) StartCoroutine(Confetti(popup));
    }

    #endregion

    #region Animation

    private void Update()
    {
        if (gm.MainMenuUI.activeInHierarchy && menuPlayText != null)
        {
            float w = Time.unscaledTime;
            menuLogo.localScale = Vector3.one * (1f + 0.025f * Mathf.Sin(w * 1.6f));
            menuLogo.localRotation = Quaternion.Euler(0f, 0f, 1.2f * Mathf.Sin(w * 0.9f));
            menuPlayText.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(w * 3.4f));
        }

        if (!ui.gameObject.activeInHierarchy) return;
        float dt = Time.unscaledDeltaTime;

        scorePop = Mathf.MoveTowards(scorePop, 0f, dt * 4.5f);
        chipPop = Mathf.MoveTowards(chipPop, 0f, dt * 4.5f);
        gm.scoringText.transform.localScale = scoreScale * (1f + 0.35f * scorePop * scorePop);
        diamondChip.localScale = Vector3.one * (1f + 0.25f * chipPop * chipPop);

        bool rush = fever.Active;
        shownMeter = rush ? fever.Meter : Mathf.Lerp(shownMeter, fever.Meter, 1f - Mathf.Exp(-9f * dt));
        rushFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(shownMeter), 1f);
        rushFill.enabled = shownMeter > 0.02f;
        rushFill.color = rush ? Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime * 0.8f, 1f), 0.6f, 1f) : GameJuice.Instance.Accent;
        rushBar.localScale = Vector3.one * (rush || fever.Meter > 0.8f ? 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 14f) : 1f);

        UpdateHint(dt);
    }

    private void UpdateHint(float dt)
    {
        bool show = tutorialStep >= 0 && gm.gameRunning && Time.timeScale > 0f;
        hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, show ? 1f : 0f, dt * 4f);
        if (!show) return;

        hintText.text = tutorialStep == 0 ? "SWIPE LEFT / RIGHT\nTO MOVE"
                      : tutorialStep == 1 ? "SWIPE UP / DOWN\nTO CHANGE SHAPE"
                      : "MATCH THE HOLE!";

        // A soft dot swipes back and forth in the direction being taught
        bool finger = tutorialStep < 2;
        hintFingerImage.enabled = finger;
        if (!finger) return;
        float cycle = Time.unscaledTime / 0.9f;
        float k = cycle - Mathf.Floor(cycle);
        float sign = ((int)Mathf.Floor(cycle) & 1) == 0 ? 1f : -1f;
        float move = Mathf.Lerp(-130f, 130f, FxFactory.OutCubic(k)) * sign;
        hintFinger.anchoredPosition = FingerHome + (tutorialStep == 0 ? new Vector2(move, 0f) : new Vector2(0f, move * 0.75f));
        hintFingerImage.color = new Color(1f, 1f, 1f, Mathf.Sin(k * Mathf.PI));
    }

    private static readonly Vector2 FingerHome = new Vector2(0f, 300f); // over the player
    private static readonly Vector2 CalloutHome = new Vector2(0f, -800f);
    private static readonly Vector2 AdRewardHome = new Vector2(0f, -720f);

    private IEnumerator AdRewardRoutine(int diamonds)
    {
        string themeId = ThemeManager.Instance != null && ThemeManager.Instance.activeTheme != null
            ? ThemeManager.Instance.activeTheme.themeID
            : "Theme (1)";
        Color accent = GameJuice.Instance != null ? GameJuice.Instance.Accent : new Color(0.38f, 0.90f, 1f, 1f);
        adRewardIcon.color = DiamondTint.Icon(diamondIconColor, themeId);
        adRewardBorder.color = new Color(accent.r, accent.g, accent.b, 0.85f);
        adRewardSubtitle.color = Color.Lerp(accent, Color.white, 0.45f);
        adRewardAmount.text = $"+{diamonds} DIAMONDS";

        adRewardBanner.gameObject.SetActive(true);
        adRewardBanner.SetAsLastSibling();
        adRewardBanner.anchoredPosition = AdRewardHome;
        adRewardGroup.alpha = 0f;

        // Crisp elastic entrance (0.28s)
        const float enterDur = 0.28f;
        for (float elapsed = 0f; elapsed < enterDur; elapsed += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(elapsed / enterDur);
            adRewardBanner.localScale = Vector3.one * Mathf.LerpUnclamped(0.62f, 1f, FxFactory.OutBack(k, 2.2f));
            adRewardBanner.anchoredPosition = AdRewardHome + Vector2.down * (32f * (1f - FxFactory.OutCubic(k)));
            adRewardGroup.alpha = FxFactory.OutCubic(k);
            yield return null;
        }
        adRewardBanner.localScale = Vector3.one;
        adRewardBanner.anchoredPosition = AdRewardHome;
        adRewardGroup.alpha = 1f;

        // Clear readable hold (2.0s) with gentle icon shimmer
        const float holdDur = 2.0f;
        for (float elapsed = 0f; elapsed < holdDur; elapsed += Time.unscaledDeltaTime)
        {
            float pulse = 1f + 0.08f * Mathf.Sin(elapsed * 7.5f);
            adRewardIcon.rectTransform.localScale = Vector3.one * pulse;
            yield return null;
        }
        adRewardIcon.rectTransform.localScale = Vector3.one;

        // Smooth upward float & fade out (0.45s)
        const float exitDur = 0.45f;
        for (float elapsed = 0f; elapsed < exitDur; elapsed += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(elapsed / exitDur);
            float ease = FxFactory.InCubic(k);
            adRewardBanner.anchoredPosition = AdRewardHome + Vector2.up * (90f * ease);
            adRewardBanner.localScale = Vector3.one * Mathf.Lerp(1f, 0.90f, ease);
            adRewardGroup.alpha = 1f - ease;
            yield return null;
        }

        adRewardGroup.alpha = 0f;
        adRewardBanner.gameObject.SetActive(false);
        adRewardRoutine = null;
    }

    private IEnumerator CalloutRoutine(string text, float scale)
    {
        RectTransform rt = callout.rectTransform;
        callout.gameObject.SetActive(true);
        callout.text = text;
        Color c = Color.white;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.95f)
        {
            rt.localScale = Vector3.one * scale * Mathf.LerpUnclamped(0.3f, 1f, FxFactory.OutBack(t / 0.25f, 2.5f));
            rt.anchoredPosition = CalloutHome + Vector2.up * 70f * FxFactory.InCubic((t - 0.5f) / 0.5f);
            c.a = 1f - FxFactory.InCubic((t - 0.55f) / 0.45f);
            callout.color = c;
            yield return null;
        }
        callout.gameObject.SetActive(false);
        calloutRoutine = null;
    }

    private IEnumerator FlashRoutine(Color color)
    {
        flash.gameObject.SetActive(true);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
        {
            flash.color = new Color(color.r, color.g, color.b, color.a * (1f - t));
            yield return null;
        }
        flash.gameObject.SetActive(false);
    }

    private static IEnumerator CountUp(TMP_Text text, int value)
    {
        float time = Mathf.Clamp(value * 0.04f, 0f, 0.9f);
        for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
        {
            text.text = Mathf.RoundToInt(value * FxFactory.OutCubic(t / time)).ToString();
            yield return null;
        }
        text.text = value.ToString();
    }

    private struct Piece { public RectTransform rt; public Vector2 vel; public float spin, flip; }

    private static IEnumerator Confetti(Transform popup)
    {
        yield return new WaitForSecondsRealtime(0.25f);
        if (!popup.gameObject.activeInHierarchy) yield break;

        RectTransform holder = FxFactory.UiRect("Confetti", popup, new Vector2(0.5f, 1f), new Vector2(0f, -750f), Vector2.zero);
        var pieces = new List<Piece>(60);
        for (int i = 0; i < 60; i++)
        {
            RectTransform rt = FxFactory.UiRect("Piece", holder, Vector2.one * 0.5f, Vector2.zero, new Vector2(Random.Range(18f, 34f), Random.Range(26f, 46f)));
            FxFactory.UiImage(rt, null, Color.HSVToRGB(Random.value, 0.65f, 1f));
            float angle = Random.Range(20f, 160f) * Mathf.Deg2Rad;
            pieces.Add(new Piece
            {
                rt = rt,
                vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(700f, 1900f),
                spin = Random.Range(-400f, 400f),
                flip = Random.Range(4f, 12f)
            });
        }

        for (float t = 0f; t < 2.8f && popup.gameObject.activeInHierarchy; t += Time.unscaledDeltaTime)
        {
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < pieces.Count; i++)
            {
                Piece p = pieces[i];
                p.vel = new Vector2(p.vel.x * Mathf.Max(0f, 1f - 1.2f * dt), Mathf.Max(p.vel.y - 2600f * dt, -900f));
                p.rt.anchoredPosition += p.vel * dt;
                p.rt.Rotate(0f, 0f, p.spin * dt);
                p.rt.localScale = new Vector3(Mathf.Cos(t * p.flip), 1f, 1f);
                pieces[i] = p;
            }
            yield return null;
        }
        Destroy(holder.gameObject);
    }

    #endregion

    #region Construction

    private void Build()
    {
        ui = gm.GameUI.GetComponent<RectTransform>();
        pill = FxFactory.RoundedSprite();
        dot = FxFactory.ToSprite(FxFactory.SoftDot());
        TMP_FontAsset font = gm.scoringText.font;
        scoreScale = gm.scoringText.transform.localScale;
        scoreInk = gm.scoringText.color;
        Vector2 topCenter = new Vector2(0.5f, 1f), middle = Vector2.one * 0.5f;

        // Replaced below by the diamond chip / best label. GameManager still writes to these texts.
        HideTitle(gm.speedText);
        HideTitle(gm.highScoreText);
        HideTitle(gm.totalStarText);

        // Soft dark spot so the white score stays readable on any sky
        RectTransform spot = FxFactory.UiRect("ScoreBackdrop", ui, topCenter, new Vector2(0f, -400f), new Vector2(950f, 860f));
        scoreBackdrop = FxFactory.UiImage(spot, dot, new Color(0f, 0f, 0f, 0.6f));
        spot.SetAsFirstSibling();

        // Give Score + its New-Best Crown generous clean clearance below BestChip (fixes BEST pill / Crown overlap!)
        RectTransform scoreRt = gm.scoringText.rectTransform;
        scoreRt.anchoredPosition = new Vector2(scoreRt.anchoredPosition.x, -318f);
        if (gm.crownIconGameUi != null)
        {
            RectTransform crownRt = gm.crownIconGameUi.GetComponent<RectTransform>();
            if (crownRt != null)
            {
                crownRt.localScale = Vector3.one * 2.15f;
                crownRt.anchoredPosition = new Vector2(0f, -14f);
            }
        }

        // Diamond counter + best score, top right
        diamondChip = FxFactory.UiRect("DiamondChip", ui, Vector2.one, new Vector2(-50f, -125f), new Vector2(230f, 96f));
        diamondChip.pivot = new Vector2(1f, 0.5f);
        FxFactory.UiImage(diamondChip, pill, new Color(0f, 0f, 0f, 0.45f), 48f);
        Image source = FindDiamondIcon();
        RectTransform icon = FxFactory.UiRect("Icon", diamondChip, new Vector2(0f, 0.5f), new Vector2(54f, 0f), new Vector2(60f, 64f));
        diamondIconColor = source != null ? source.color : Color.white;
        diamondIcon = FxFactory.UiImage(icon, source != null ? source.sprite : dot, diamondIconColor);
        diamondIcon.preserveAspect = true;
        endDiamondIcon = source;
        endDiamondIconColor = diamondIconColor;
        diamondText = FxFactory.UiText(FxFactory.UiRect("Count", diamondChip, middle, new Vector2(32f, 0f), new Vector2(130f, 90f)),
            font, 58f, Color.white, TextAlignmentOptions.Center);
        diamondText.enableAutoSizing = true;
        diamondText.fontSizeMin = 24f;
        diamondText.fontSizeMax = 58f;
        // Best score at the top centre, cleanly above Score + Crown with zero overlap.
        bestChip = FxFactory.UiRect("BestChip", ui, new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(270f, 60f));
        bestChip.pivot = new Vector2(0.5f, 0.5f);
        FxFactory.UiImage(bestChip, pill, new Color(0f, 0f, 0f, 0.45f), 30f);
        Image crown = gm.crownIconGameUi != null ? gm.crownIconGameUi.GetComponent<Image>() : null;
        RectTransform crownIcon = FxFactory.UiRect("Crown", bestChip, new Vector2(0f, 0.5f), new Vector2(38f, 1f), new Vector2(38f, 32f));
        FxFactory.UiImage(crownIcon, crown != null ? crown.sprite : dot, crown != null ? crown.color : new Color(1f, 0.84f, 0.4f)).preserveAspect = true;
        bestText = FxFactory.UiText(FxFactory.UiRect("Best", bestChip, middle, new Vector2(20f, 0f), new Vector2(200f, 56f)), font, 38f, Color.white, TextAlignmentOptions.Center);
        bestText.enableAutoSizing = true;
        bestText.fontSizeMin = 20f;
        bestText.fontSizeMax = 40f;

        // Rush meter under the score
        rushBar = FxFactory.UiRect("RushBar", ui, topCenter, new Vector2(0f, -558f), new Vector2(420f, 34f));
        FxFactory.UiImage(rushBar, pill, new Color(0f, 0f, 0f, 0.5f), 17f);
        RectTransform area = FxFactory.UiRect("Area", rushBar, Vector2.zero, Vector2.zero, Vector2.zero);
        area.anchorMax = Vector2.one;
        area.offsetMin = Vector2.one * 6f;
        area.offsetMax = Vector2.one * -6f;
        rushFill = FxFactory.UiImage(FxFactory.UiRect("Fill", area, Vector2.zero, Vector2.zero, Vector2.zero), pill, Color.white, 11f);
        TextMeshProUGUI label = FxFactory.UiText(FxFactory.UiRect("Label", rushBar, new Vector2(0.5f, 0f), new Vector2(0f, -30f), new Vector2(300f, 44f)),
            font, 32f, new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.Center);
        label.text = "RUSH";
        rushLabel = label;
        label.characterSpacing = 18f;
        rushBar.gameObject.SetActive(fever.feverEnabled);

        // First-run hint
        RectTransform hint = FxFactory.UiRect("SwipeHint", ui, topCenter, new Vector2(0f, -2370f), new Vector2(880f, 210f));
        FxFactory.UiImage(hint, pill, new Color(0f, 0f, 0f, 0.6f), 80f);
        hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
        hintGroup.alpha = 0f;
        hintGroup.blocksRaycasts = false;
        hintGroup.interactable = false;
        hintText = FxFactory.UiText(FxFactory.UiRect("Text", hint, middle, Vector2.zero, new Vector2(860f, 240f)), font, 62f, Color.white, TextAlignmentOptions.Center);
        hintFinger = FxFactory.UiRect("Finger", hint, middle, FingerHome, new Vector2(170f, 170f));
        hintFingerImage = FxFactory.UiImage(hintFinger, dot, Color.white);

        // Callout + damage flash
        callout = FxFactory.UiText(FxFactory.UiRect("Callout", ui, topCenter, CalloutHome, new Vector2(1200f, 200f)), font, 130f, Color.white, TextAlignmentOptions.Center);
        callout.gameObject.SetActive(false);

        // Dedicated non-blocking Rewarded Interstitial Diamond Reward Banner
        adRewardBanner = FxFactory.UiRect("AdRewardBanner", ui, topCenter, AdRewardHome, new Vector2(748f, 138f));
        adRewardBorder = FxFactory.UiImage(adRewardBanner, pill, new Color(0.45f, 0.88f, 1f, 0.85f), 69f);
        adRewardGroup = adRewardBanner.gameObject.AddComponent<CanvasGroup>();
        adRewardGroup.blocksRaycasts = false;
        adRewardGroup.interactable = false;
        RectTransform adInner = FxFactory.UiRect("Inner", adRewardBanner, Vector2.zero, Vector2.zero, Vector2.zero);
        adInner.anchorMax = Vector2.one;
        adInner.offsetMin = Vector2.one * 6f;
        adInner.offsetMax = Vector2.one * -6f;
        FxFactory.UiImage(adInner, pill, new Color(0.06f, 0.08f, 0.13f, 0.92f), 63f);
        RectTransform adIconRt = FxFactory.UiRect("DiamondIcon", adInner, new Vector2(0f, 0.5f), new Vector2(82f, 0f), new Vector2(74f, 78f));
        adRewardIcon = FxFactory.UiImage(adIconRt, source != null ? source.sprite : dot, diamondIconColor);
        adRewardIcon.preserveAspect = true;
        adRewardAmount = FxFactory.UiText(FxFactory.UiRect("Amount", adInner, middle, new Vector2(46f, 16f), new Vector2(540f, 66f)),
            font, 52f, Color.white, TextAlignmentOptions.Center);
        adRewardAmount.fontStyle = FontStyles.Bold;
        adRewardAmount.enableAutoSizing = true;
        adRewardAmount.fontSizeMin = 30f;
        adRewardAmount.fontSizeMax = 52f;
        adRewardSubtitle = FxFactory.UiText(FxFactory.UiRect("Subtitle", adInner, middle, new Vector2(46f, -32f), new Vector2(540f, 36f)),
            font, 24f, new Color(0.75f, 0.94f, 1f, 1f), TextAlignmentOptions.Center);
        adRewardSubtitle.text = "AD REWARD EARNED";
        adRewardSubtitle.fontStyle = FontStyles.Bold;
        adRewardSubtitle.characterSpacing = 10f;
        adRewardBanner.gameObject.SetActive(false);

        RectTransform flashRect = FxFactory.UiRect("Flash", ui, Vector2.zero, Vector2.zero, Vector2.zero);
        flashRect.anchorMax = Vector2.one;
        flash = FxFactory.UiImage(flashRect, null, Color.clear);
        flash.gameObject.SetActive(false);
    }

    private static void HideTitle(TMP_Text value)
    {
        // The value text is a child of its title, e.g. "Speed:" > "15"
        if (value != null && value.transform.parent != null) value.transform.parent.gameObject.SetActive(false);
    }

    private Image FindDiamondIcon()
    {
        Transform bar = gm.endGameEarnedStarText != null ? gm.endGameEarnedStarText.transform.parent : null;
        Transform icon = bar != null ? bar.Find("DiamondIcon") : null;
        return icon != null ? icon.GetComponent<Image>() : null;
    }

    #endregion
}
