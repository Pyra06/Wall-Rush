using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using RDG;

/// <summary>
/// Music / SFX / vibration settings + SFX playback.
/// Settings are stored in PlayerPrefs "Settings" as a 3-char string [music, sfx, vibration]
/// where '0' = ON and '1' = OFF (yes, inverted).
/// SFX indices (sfxAudioClips in the scene): 0,1 PopUpOpen | 2 Diamond | 3 Previous | 4 HighScore |
/// 5 CounterTick | 6 GameOver | 7 HighScore (continue prompt).
/// </summary>
public class AudioManager : MonoBehaviour
{
    // '0' = ON. The old default was "111" which meant a fresh install started with music, SFX and
    // vibration all OFF. Change back to "111" if that was intentional.
    private const string DefaultSettings = "000";
    // Master mix headroom: keeps normalized -16 dBFS BGM lush underneath without burying SFX.
    private const float BgmMixVolume = 0.62f;
    public const float LaunchBgmFadeSeconds = 1.6f;
    public const float SwitchBgmFadeSeconds = 0.65f;
    public const float ToggleBgmFadeSeconds = 0.5f;
    public static AudioManager instance;

    public Sprite[] stateSprite;
    public Sprite[] backgroundSprite;

    [Header("Audio Sources")]
    public AudioSource bgmSource;
    public AudioSource sfxSource;

    [Header("UI Buttons")]
    public Button[] musicBtns;  // Index 0 = Settings Popup, Index 1 = Pause Popup
    public RectTransform[] musicIcon; 
    public Image[] musicbackgrounds;
    public Button[] sfxBtns;
    public RectTransform[] sfxIcon;
    public Image[] sfxbackgrounds;
    public Button[] vibrateBtns;
    public RectTransform[] vibrateIcon;
    public Image[] vibratebackgrounds;

    public AudioClip[] sfxAudioClips;
    public List<Button> allButtons = new List<Button>();

    private string settings = DefaultSettings;
    private Coroutine bgmFadeCoroutine;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            settings = PlayerPrefs.GetString("Settings", DefaultSettings);
            if (settings == null || settings.Length < 3) settings = DefaultSettings;

            if (bgmSource != null)
            {
                bgmSource.playOnAwake = false;
                bgmSource.volume = 0f;
                bgmSource.enabled = settings[0] != '1';
            }
            if (sfxSource != null) sfxSource.volume = 1f;
        }
    }

    private void Start()
    {
        LoadSettings();
    }

    /// <summary>Starts or fades BGM smoothly from silence up to <see cref="BgmMixVolume"/>.</summary>
    public void FadeInBgm(float duration = LaunchBgmFadeSeconds, bool restart = false)
    {
        if (bgmSource == null || !bgmSource.isActiveAndEnabled || bgmSource.clip == null) return;

        if (bgmFadeCoroutine != null)
        {
            StopCoroutine(bgmFadeCoroutine);
            bgmFadeCoroutine = null;
        }

        if (restart || !bgmSource.isPlaying)
        {
            bgmSource.volume = 0f;
            bgmSource.Play();
        }

        bgmFadeCoroutine = StartCoroutine(FadeBgmVolumeRoutine(bgmSource.volume, BgmMixVolume, duration));
    }

    /// <summary>Resumes paused BGM (e.g. after a fullscreen ad) with a gentle fade-in.</summary>
    public void ResumeBgmWithFadeIn(float duration = ToggleBgmFadeSeconds)
    {
        if (bgmSource == null || !bgmSource.isActiveAndEnabled || bgmSource.clip == null) return;

        if (bgmFadeCoroutine != null)
        {
            StopCoroutine(bgmFadeCoroutine);
            bgmFadeCoroutine = null;
        }

        bgmSource.volume = 0f;
        bgmSource.UnPause();
        if (!bgmSource.isPlaying) bgmSource.Play();
        bgmFadeCoroutine = StartCoroutine(FadeBgmVolumeRoutine(0f, BgmMixVolume, duration));
    }

    /// <summary>Immediately stops BGM playback and cancels any active fade.</summary>
    public void StopBgmImmediate()
    {
        if (bgmFadeCoroutine != null)
        {
            StopCoroutine(bgmFadeCoroutine);
            bgmFadeCoroutine = null;
        }
        if (bgmSource != null)
        {
            bgmSource.volume = 0f;
            bgmSource.Stop();
        }
    }

    private IEnumerator FadeBgmVolumeRoutine(float fromVolume, float toVolume, float duration)
    {
        if (bgmSource == null) yield break;
        if (duration <= 0.001f)
        {
            bgmSource.volume = toVolume;
            bgmFadeCoroutine = null;
            yield break;
        }

        float elapsed = 0f;
        bgmSource.volume = fromVolume;
        while (elapsed < duration)
        {
            if (bgmSource == null || !bgmSource.isActiveAndEnabled)
            {
                bgmFadeCoroutine = null;
                yield break;
            }
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float t = Mathf.Clamp01(elapsed / duration);
            // Perceptual power curve feels linearly smooth to human hearing (logarithmic loudness).
            float eased = Mathf.Pow(t, 1.8f);
            bgmSource.volume = Mathf.Lerp(fromVolume, toVolume, eased);
            yield return null;
        }

        if (bgmSource != null) bgmSource.volume = toVolume;
        bgmFadeCoroutine = null;
    }

    public void AssignAndPlaySFX(int i)
    {
        if (sfxAudioClips == null || i < 0 || i >= sfxAudioClips.Length) return;

        sfxSource.clip = sfxAudioClips[i];
        if (sfxSource.enabled)
        {
            sfxSource.Stop();
            sfxSource.Play();
        }
    }

    // Separate sources for generated effects: they can overlap and each has its own pitch
    private AudioSource[] fxSources;
    private int nextFxSource;

    /// <summary>Plays a clip over the other sounds with its own volume and pitch. Respects the SFX setting.</summary>
    public void PlayFx(AudioClip clip, float volume, float pitch, float delay = 0f)
    {
        if (clip == null || !sfxSource.enabled) return;

        if (fxSources == null)
        {
            fxSources = new AudioSource[12];
            for (int i = 0; i < fxSources.Length; i++)
            {
                fxSources[i] = gameObject.AddComponent<AudioSource>();
                fxSources[i].playOnAwake = false;
            }
        }

        AudioSource source = fxSources[nextFxSource];
        nextFxSource = (nextFxSource + 1) % fxSources.Length;
        source.clip = clip;
        source.volume = volume * sfxSource.volume;
        source.pitch = pitch;
        source.PlayDelayed(delay);
    }

    private void LoadSettings()
    {
        settings = PlayerPrefs.GetString("Settings", DefaultSettings);
        if (settings == null || settings.Length < 3) settings = DefaultSettings;
        UpdateMusicSettings(isInitialLoad: true);
        UpdateSfxSettings();
        UpdateVibrateSettings();
    }

    private void SaveSettings()
    {
        PlayerPrefs.SetString("Settings", settings);
        PlayerPrefs.Save();
    }

    private void UpdateMusicSettings(bool isInitialLoad = false)
    {
        bool isMusicOff = settings[0] == '1';
        bgmSource.enabled = !isMusicOff;

        if (bgmSource.isActiveAndEnabled)
        {
            if (isInitialLoad)
            {
                // Avoid starting the wrong default clip before ThemeManager resolves RandomTheme,
                // and avoid restarting if ThemeManager.Start() already began the launch fade-in.
                bool awaitingRandomTheme = PlayerPrefs.GetString("ActiveTheme", "Theme (1)") == "RandomTheme";
                if (!bgmSource.isPlaying && !awaitingRandomTheme && bgmSource.clip != null)
                {
                    FadeInBgm(LaunchBgmFadeSeconds, restart: true);
                }
            }
            else
            {
                FadeInBgm(ToggleBgmFadeSeconds, restart: !bgmSource.isPlaying);
            }
        }
        else
        {
            StopBgmImmediate();
        }

        UpdateButtonStates(musicBtns, musicIcon, musicbackgrounds, isMusicOff);
    }

    private void UpdateSfxSettings()
    {
        bool isSfxOff = settings[1] == '1';
        sfxSource.enabled = !isSfxOff;

        UpdateButtonStates(sfxBtns, sfxIcon, sfxbackgrounds, isSfxOff);
    }

    private void UpdateVibrateSettings()
    {
        bool isVibrationOff = settings[2] == '1';
        SetupButtonListeners(!isVibrationOff);
        UpdateButtonStates(vibrateBtns, vibrateIcon, vibratebackgrounds, isVibrationOff);
    }

    // isOn here actually means "is OFF" (setting char == '1'); kept for minimal churn.
    private void UpdateButtonStates(Button[] buttons, RectTransform[] icons, Image[] backgrounds, bool isOn)
    {
        float startButtonX = isOn ? 130f : -130f;
        float targetButtonX = isOn ? -130f : 130f;

        float startIconX = isOn ? -70f : 70f;
        float targetIconX = isOn ? 70f : -70f;

        StartCoroutine(AnimateButton(buttons, icons, backgrounds, startButtonX, targetButtonX, startIconX, targetIconX,
            isOn ? stateSprite[1] : stateSprite[0], isOn ? backgroundSprite[1] : backgroundSprite[0]));
    }

    IEnumerator AnimateButton(Button[] buttons, RectTransform[] icons, Image[] backgrounds, float startButtonX, float targetButtonX, float startIconX, float targetIconX, Sprite newSprite, Sprite newBackgroundSprite)
    {
        float duration = 0.3f;
        float elapsed = 0f;
        bool spriteChanged = false;

        Vector3[] initialButtonPositions = new Vector3[buttons.Length];
        Vector3[] initialIconPositions = new Vector3[icons.Length];

        for (int i = 0; i < buttons.Length; i++)
        {
            initialButtonPositions[i] = buttons[i].transform.localPosition;
            initialIconPositions[i] = icons[i].localPosition;
        }

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / duration;

            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].transform.localPosition = new Vector3(Mathf.Lerp(initialButtonPositions[i].x, targetButtonX, t), buttons[i].transform.localPosition.y, 0);
                icons[i].localPosition = new Vector3(Mathf.Lerp(initialIconPositions[i].x, targetIconX, t), icons[i].localPosition.y, 0);
            }

            if (!spriteChanged && t >= 0.5f)
            {
                for (int i = 0; i < buttons.Length; i++)
                {
                    buttons[i].image.sprite = newSprite;
                    backgrounds[i].sprite = newBackgroundSprite;
                }
                spriteChanged = true;
            }

            yield return null;
        }

        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].transform.localPosition = new Vector3(targetButtonX, buttons[i].transform.localPosition.y, 0);
            icons[i].localPosition = new Vector3(targetIconX, icons[i].localPosition.y, 0);
        }
    }

    public void ToggleMusic()
    {
        settings = (settings[0] == '1' ? "0" : "1") + settings.Substring(1);
        SaveSettings();
        UpdateMusicSettings();
    }

    public void ToggleSFX()
    {
        settings = settings.Substring(0, 1) + (settings[1] == '1' ? "0" : "1") + settings.Substring(2);
        SaveSettings();
        UpdateSfxSettings();
    }

    public void ToggleVibration()
    {
        settings = settings.Substring(0, 2) + (settings[2] == '1' ? "0" : "1");
        SaveSettings();
        UpdateVibrateSettings();
    }

    public void GetButtons()
    {
        allButtons.Clear();
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include);
        allButtons.AddRange(buttons);
    }

    private void SetupButtonListeners(bool value)
    {
        if (value)
        {
            GetButtons();
            foreach (Button button in allButtons)
            {
                button.onClick.RemoveListener(Vibrate); // avoid stacking duplicate listeners on repeated toggles
                button.onClick.AddListener(Vibrate);
            }
        }
        else
        {
            foreach (Button button in allButtons)
            {
                button.onClick.RemoveListener(Vibrate);
            }
        }
    }

    public void Vibrate()
    {
        if (SystemInfo.supportsVibration)
        {
            Vibration.Vibrate(25, 50);
        }
    }

    public void VibrateLong()
    {
        if (settings[2] == '0' && SystemInfo.supportsVibration)
        {
            Vibration.Vibrate(300, 50);
        }
    }

    public void VibrateShort()
    {
        if (settings[2] == '0' && SystemInfo.supportsVibration)
        {
            Vibration.Vibrate(150, 50);
        }
    }
}
