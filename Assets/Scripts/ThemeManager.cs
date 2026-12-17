using System.Collections.Generic;
using System.Threading.Tasks;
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
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializeThemes()
    {
        if (!PlayerPrefs.HasKey("ActiveTheme"))
        {
            PlayerPrefs.SetString("ActiveTheme", "Theme (1)");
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

    private Task ApplyTheme(bool CanPlayMusic)
    {
        if (activeTheme == null) return Task.CompletedTask;

        var world = ThemeFx.For(activeTheme.themeID).world;
        if (gradientRenderer)
        {
            gradientRenderer.sprite = activeTheme.gradientSprite;
            gradientRenderer.color = world == World.Alpine ? ThemeFx.RGB(0xbdbaca) : Color.white;
        }
        if (trackRenderer)
        {
            trackRenderer.sprite = activeTheme.trackSprite;
            trackRenderer.color = world == World.Alpine ? ThemeFx.RGB(0xafa6af) : Color.white;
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

        // Only the citadel supplies its whole sky. Spore Valley keeps the sky layers behind its saucer.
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
            backgroundForSprite.GetComponent<Image>().sprite = activeTheme.popUpBackgroundSprite;

        // Keep the previous track if a theme has no music assigned (Theme (8) currently has none)
        if (activeTheme.themeMusic != null)
            musicSource.clip = activeTheme.themeMusic;

        if (GameJuice.Instance != null) GameJuice.Instance.OnThemeChanged(activeTheme);

        if (CanPlayMusic)
        {
            if (musicSource.isActiveAndEnabled)
            {
                musicSource.Play();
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
