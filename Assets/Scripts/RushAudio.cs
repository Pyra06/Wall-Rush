using UnityEngine;

/// <summary>
/// The continuous RUSH sound (Resources/Sfx/&lt;themeID&gt;/rushloop), layered over the music, which is left untouched.
/// Fades in and out, pauses with the game and follows the SFX setting. Themes without a rushloop file are unaffected.
/// </summary>
public class RushAudio : MonoBehaviour
{
    private const float FadeIn = 0.25f, FadeOut = 0.6f;

    private static RushAudio instance;
    private AudioSource loop;
    private float volume, target, peak = 0.5f;

    public static void Begin(AudioClip clip, float loudness)
    {
        if (clip == null || AudioManager.instance == null) return;
        if (instance == null) instance = AudioManager.instance.gameObject.AddComponent<RushAudio>();
        if (instance.loop == null)
        {
            instance.loop = AudioManager.instance.gameObject.AddComponent<AudioSource>();
            instance.loop.playOnAwake = false;
            instance.loop.loop = true;
        }
        if (instance.loop.clip != clip || !instance.loop.isPlaying)
        {
            instance.loop.clip = clip;
            instance.loop.volume = 0f;
            instance.volume = 0f;
            instance.loop.Play();
        }
        instance.target = loudness;
        instance.peak = Mathf.Max(loudness, 0.01f);
    }

    public static void End()
    {
        if (instance == null) return;
        instance.target = 0f;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        bool paused = Time.timeScale == 0f;
        AudioSource sfx = AudioManager.instance != null ? AudioManager.instance.sfxSource : null;
        float wanted = sfx != null && sfx.enabled ? target : 0f;

        if (loop != null && loop.clip != null)
        {
            if (paused) { if (loop.isPlaying) loop.Pause(); }
            else if (!loop.isPlaying && volume > 0f) loop.UnPause();
            if (!paused) volume = Mathf.MoveTowards(volume, wanted, dt / (wanted > volume ? FadeIn : FadeOut) * peak);
            loop.volume = volume * (sfx != null ? sfx.volume : 1f);
            if (volume <= 0f && target <= 0f && loop.isPlaying) loop.Stop();
        }
    }
}
