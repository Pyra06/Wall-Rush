using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class Theme
{
    public string themeID; // Unique identifier for the theme
    public GameObject backgroundObject;
    public Sprite gradientSprite;
    public Sprite trackSprite;
    public Material solidWallMaterial;
    public Material holeWallMaterial;
    public Material playerMaterial;
    public AudioClip themeMusic;
    public Sprite[] buttonSpritesOn;
    public Sprite[] buttonSpritesOff;
    public Sprite popUpBackgroundSprite;
    public bool isUnlocked;
}

public class ThemeManager : MonoBehaviour
{
    public static ThemeManager Instance;

    public List<Theme> themes = new List<Theme>(); // List of themes
    public string activeThemeID; // Stores the active theme's ID

    [HideInInspector]
    public Theme activeTheme; // The currently applied theme
    private string currentRandomTheme = "";

    [Header("Scene References")]
    public SpriteRenderer gradientRenderer;
    public SpriteRenderer trackRenderer;
    public Button[] buttonsForSprite;
    public GameObject backgroundForSprite;
    public AudioSource musicSource;
    public GameObject themeBackgroundObject;

    [Tooltip("Legacy behaviour instantiated the theme background prefab TWICE at the same position (double overdraw). " +
             "Enable only if a theme visibly depends on the doubled alpha.")]
    [SerializeField] private bool duplicateBackgroundInstance = false;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            InitializeThemes();
            CueSavedThemeMusic();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializeThemes()
    {
        if (!PlayerPrefs.HasKey("ActiveTheme") || PlayerPrefs.GetString("ActiveTheme") == "Theme (10)")
        {
            PlayerPrefs.SetString("ActiveTheme", PlayerPrefs.GetString("ActiveTheme") == "Theme (10)" ? "Theme (4)" : "Theme (1)");
        }

        foreach (Theme theme in themes)
        {
            if (!PlayerPrefs.HasKey("ThemeUnlocked_" + theme.themeID))
            {
                bool isDefaultTheme = theme.themeID == "Theme (1)" || theme.themeID == "RandomTheme";
                PlayerPrefs.SetInt("ThemeUnlocked_" + theme.themeID, isDefaultTheme ? 1 : 0);
            }

            theme.isUnlocked = PlayerPrefs.GetInt("ThemeUnlocked_" + theme.themeID, 0) == 1;
        }

        PlayerPrefs.Save();
    }

    // The scene's music source starts with its own clip; put the saved theme's track on it before anything plays,
    // so a launch never opens with another theme's music and then switches.
    private void CueSavedThemeMusic()
    {
        if (musicSource == null) return;
        musicSource.playOnAwake = false;
        musicSource.Stop();
        string saved = PlayerPrefs.GetString("ActiveTheme", "Theme (1)");
        if (saved == "RandomTheme") return; // resolved in Start
        AudioClip track = Resources.Load<AudioClip>("Music/" + saved);
        if (track == null) track = themes.Find(t => t.themeID == saved)?.themeMusic;
        if (track != null) musicSource.clip = track;
    }

    void Start()
    {
        LoadThemeUnlockStates();
        LoadActiveTheme();
    }

    public void LoadThemeUnlockStates()
    {
        foreach (var theme in themes)
        {
            theme.isUnlocked = PlayerPrefs.GetInt("ThemeUnlocked_" + theme.themeID, 0) == 1;
        }
    }

    void SaveThemeUnlockState(string themeID, bool isUnlocked)
    {
        PlayerPrefs.SetInt("ThemeUnlocked_" + themeID, isUnlocked ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void UnlockTheme(string themeID)
    {
        Theme theme = themes.Find(t => t.themeID == themeID);
        if (theme != null && !theme.isUnlocked)
        {
            theme.isUnlocked = true;
            SaveThemeUnlockState(themeID, true);
        }
        else
        {
            Debug.LogWarning("Theme already unlocked or not found: " + themeID);
        }
    }

    private void LoadActiveTheme()
    {
        activeThemeID = PlayerPrefs.GetString("ActiveTheme", themes[0].themeID);
        _ = SetActiveTheme(true);
    }

    public async Task SetActiveTheme(bool CanPlayMusic = false)
    {
        string themeID = activeThemeID;
        Theme selectedTheme = GetTheme(themeID);

        if (themeID == "RandomTheme")
        {
            CanPlayMusic = true;
        }

        if (selectedTheme != null && selectedTheme.isUnlocked)
        {
            activeThemeID = themeID;
            activeTheme = selectedTheme;
            await ApplyTheme(CanPlayMusic);
            PlayerPrefs.SetString("ActiveTheme", activeThemeID);
        }
        else
        {
            Debug.LogWarning("Theme not found or locked: " + themeID);

            // Nothing applied yet (e.g. saved theme got locked/renamed) -> fall back to the default theme
            if ((activeTheme == null || string.IsNullOrEmpty(activeTheme.themeID)) && themes.Count > 0)
            {
                activeThemeID = themes[0].themeID;
                activeTheme = themes[0];
                await ApplyTheme(true);
                PlayerPrefs.SetString("ActiveTheme", activeThemeID);
            }
        }
    }

    private Vector2? gradientScene; // Floor Gradient z position and length scale as set in the scene
    private Material defaultTrackMat, defaultGradMat, noirTrackMat, noirGradMat;
    private bool hasStartedInitialMusic;

    private void OnDestroy()
    {
        if (noirTrackMat != null) Destroy(noirTrackMat);
        if (noirGradMat != null) Destroy(noirGradMat);
    }

    private Task ApplyTheme(bool CanPlayMusic)
    {
        if (activeTheme == null) return Task.CompletedTask;

        var world = ThemeFx.For(activeTheme.themeID).world;
        if (gradientRenderer)
        {
            if (defaultGradMat == null) defaultGradMat = gradientRenderer.sharedMaterial;
            gradientRenderer.sprite = activeTheme.gradientSprite;
            gradientRenderer.color = world == World.Alpine ? ThemeFx.RGB(0xcad8e6)
                                   : world == World.Orbit ? ThemeFx.RGB(0x202b40)
                                   : world == World.Bloom ? ThemeFx.RGB(0x507c76) : Color.white;
            if (world == World.Hollow)
            {
                if (noirGradMat == null)
                {
                    Shader s = Resources.Load<Shader>("WallRushNoir");
                    if (s != null)
                    {
                        noirGradMat = new Material(s) { name = "Noir floor gradient" };
                        noirGradMat.SetFloat("_Mode", 1f);
                        noirGradMat.SetFloat("_Contrast", 1.25f);
                        noirGradMat.SetFloat("_Brightness", 0.78f);
                        noirGradMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                        noirGradMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    }
                }
                if (noirGradMat != null) gradientRenderer.sharedMaterial = noirGradMat;
            }
            else if (defaultGradMat != null)
            {
                gradientRenderer.sharedMaterial = defaultGradMat;
            }
            // Theme (1): end the floor gradient at z = 8, where the side ground starts curving down;
            // past that its flat black end showed at the horizon. Other themes keep the scene size.
            Transform g = gradientRenderer.transform;
            if (gradientScene == null) gradientScene = new Vector2(g.localPosition.z, g.localScale.y);
            float length = gradientRenderer.sprite != null ? gradientRenderer.sprite.bounds.size.y : 0f;
            Vector2 scene = gradientScene.Value;
            if (world == World.Citadel && length > 0f)
            {
                float start = scene.x - length * scene.y * 0.5f, end = 8f;
                g.localScale = new Vector3(g.localScale.x, (end - start) / length, g.localScale.z);
                g.localPosition = new Vector3(g.localPosition.x, g.localPosition.y, (start + end) * 0.5f);
            }
            else
            {
                g.localScale = new Vector3(g.localScale.x, scene.y, g.localScale.z);
                g.localPosition = new Vector3(g.localPosition.x, g.localPosition.y, scene.x);
            }
        }
        if (trackRenderer)
        {
            if (defaultTrackMat == null) defaultTrackMat = trackRenderer.sharedMaterial;
            trackRenderer.enabled = true;
            trackRenderer.sprite = activeTheme.trackSprite;
            trackRenderer.color = world == World.Alpine ? ThemeFx.RGB(0xbac9d8)
                                : world == World.Orbit ? ThemeFx.RGB(0xc8b4b8)
                                : world == World.Bloom ? ThemeFx.RGB(0x4c746c) : Color.white;
            if (world == World.Hollow)
            {
                if (noirTrackMat == null)
                {
                    Shader s = Resources.Load<Shader>("WallRushNoir");
                    if (s != null)
                    {
                        noirTrackMat = new Material(s) { name = "Noir wet road track" };
                        noirTrackMat.SetFloat("_Mode", 1f);
                        noirTrackMat.SetFloat("_Contrast", 1.32f);
                        noirTrackMat.SetFloat("_Brightness", 0.90f);
                        noirTrackMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                        noirTrackMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    }
                }
                if (noirTrackMat != null) trackRenderer.sharedMaterial = noirTrackMat;
            }
            else if (defaultTrackMat != null)
            {
                trackRenderer.sharedMaterial = defaultTrackMat;
            }
        }

        // Replace the background: remove ALL existing instances, then spawn the new one.
        // (The old code destroyed by index while Destroy() is deferred, and always ended up with two copies.)
        Transform bgHolder = themeBackgroundObject.transform;
        for (int i = bgHolder.childCount - 1; i >= 0; i--)
        {
            var old = bgHolder.GetChild(i).gameObject;
            old.SetActive(false);
            Destroy(old);
        }

        // Citadel supplies its whole procedural 3D sky & mountain valley.
        if (activeTheme.backgroundObject != null && world != World.Citadel)
        {
            Instantiate(activeTheme.backgroundObject, bgHolder, false);
            if (duplicateBackgroundInstance)
                Instantiate(activeTheme.backgroundObject, bgHolder);
        }

        int buttonCount = Mathf.Min(buttonsForSprite.Length,
            activeTheme.buttonSpritesOn != null ? activeTheme.buttonSpritesOn.Length : 0,
            activeTheme.buttonSpritesOff != null ? activeTheme.buttonSpritesOff.Length : 0);

        for (int i = 0; i < buttonCount; i++)
        {
            // Only "pressed" is themed; other states intentionally cleared (same as before)
            SpriteState myStates = new SpriteState { pressedSprite = activeTheme.buttonSpritesOff[i] };

            buttonsForSprite[i].image.sprite = activeTheme.buttonSpritesOn[i];
            buttonsForSprite[i].spriteState = myStates;
        }

        if (backgroundForSprite != null && activeTheme.popUpBackgroundSprite != null)
        {
            backgroundForSprite.GetComponent<Image>().sprite = activeTheme.popUpBackgroundSprite;

            // Snow theme uses a pale silver-grey popup frame where white "STORE" text washes out;
            // switch the popup header text to crisp deep alpine slate on Snow and pure white otherwise.
            Transform titleTr = backgroundForSprite.transform.Find("Background/ShopTitle");
            if (titleTr != null && titleTr.TryGetComponent<TMP_Text>(out var titleTmp))
                titleTmp.color = world == World.Alpine ? new Color(0.14f, 0.21f, 0.30f, 1f) : Color.white;
        }

        // A theme's own track in Resources/Music/<themeID> wins over the scene's clip.
        // Keep the previous track if a theme has no music at all (Theme (8) currently has none).
        AudioClip themeTrack = Resources.Load<AudioClip>("Music/" + activeTheme.themeID);
        if (themeTrack == null) themeTrack = activeTheme.themeMusic;
        bool clipChanged = themeTrack != null && musicSource.clip != themeTrack;
        if (themeTrack != null)
            musicSource.clip = themeTrack;
        musicSource.loop = true; // the scene source has Loop off; short theme tracks must repeat

        if (GameJuice.Instance != null) GameJuice.Instance.OnThemeChanged(activeTheme);

        if (CanPlayMusic)
        {
            bool isLaunchStart = !hasStartedInitialMusic;
            hasStartedInitialMusic = true;

            if (musicSource.isActiveAndEnabled)
            {
                if (AudioManager.instance != null)
                {
                    if (!musicSource.isPlaying || clipChanged)
                    {
                        float fade = isLaunchStart
                            ? AudioManager.LaunchBgmFadeSeconds
                            : AudioManager.SwitchBgmFadeSeconds;
                        AudioManager.instance.FadeInBgm(fade, restart: true);
                    }
                }
                else
                {
                    musicSource.Play();
                }
            }
        }

        return Task.CompletedTask;
    }

    public Theme GetTheme(string themeID)
    {
        if (themeID == "RandomTheme")
        {
            List<Theme> unlockedThemes = themes.FindAll(t => t.isUnlocked && t.themeID != "RandomTheme" && t.themeID != currentRandomTheme);

            if (unlockedThemes.Count == 0)
            {
                Debug.LogWarning("No unlocked themes available to randomize.");
                return null;
            }

            int randomIndex = Random.Range(0, unlockedThemes.Count);
            Theme foundTheme = unlockedThemes[randomIndex];
            currentRandomTheme = foundTheme.themeID;
            Debug.Log("FoundTheme" + foundTheme.themeID);
            return foundTheme;
        }
        else
        {
            return themes.Find(t => t.themeID == themeID);
        }
    }
}
