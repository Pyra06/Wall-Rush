using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Per-theme sound effects. Files live in Resources/Sfx/&lt;themeID&gt;/&lt;name&gt; (wav, mp3 or ogg): replace a file to
/// replace the sound, no code or scene change needed. Tools/make_sfx.py created the current set.
/// Melodic sounds (pass, close, diamond, rush) are recorded in C and pitched to the key of the song.
/// </summary>
public static class ThemeSfx
{
    public const string Pass = "pass", Close = "close", Smash = "smash", Move = "move", Morph = "morph",
                        Diamond = "diamond", Rush = "rush", Death = "death", RushLoop = "rushloop";

    // Minor pentatonic: fits the key of all four songs
    private static readonly int[] Scale = { -12, -9, -7, -5, -2, 0, 3, 5, 7, 10, 12 };

    private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private static string loadedTheme;

    // Themes whose effects are real sounds (whooshes, stone, glass), not notes: played as recorded, never stepped up a scale.
    private static readonly HashSet<string> Unpitched = new HashSet<string> { "Theme (1)", "Theme (2)", "Theme (3)", "Theme (4)", "Theme (5)", "Theme (6)", "Theme (7)", "Theme (8)", "Theme (9)" }; // all real recorded SFX now
    private static bool Pitched => !Unpitched.Contains(loadedTheme);

    public static int ScaleLength => Scale.Length;

    public static void Load(string themeID)
    {
        if (themeID == loadedTheme) return;
        loadedTheme = themeID;
        clips.Clear();
        foreach (AudioClip clip in Resources.LoadAll<AudioClip>("Sfx/" + themeID)) clips[clip.name] = clip;
    }

    /// <summary>An impact or movement sound, played immediately.</summary>
    public static void Hit(string name, float volume, float pitch = 1f)
    {
        if (clips.TryGetValue(name, out AudioClip clip)) AudioManager.instance.PlayFx(clip, volume, pitch);
    }

    /// <summary>A musical sound: in the key of the song and snapped to the beat grid when that is close enough.</summary>
    public static void Note(string name, float volume, int scaleStep)
    {
        if (!clips.TryGetValue(name, out AudioClip clip)) return;
        if (!Pitched) { AudioManager.instance.PlayFx(clip, volume, Random.Range(0.97f, 1.03f)); return; }
        int semitones = Scale[Mathf.Clamp(scaleStep, 0, Scale.Length - 1)] + BeatClock.RootOffset;
        AudioManager.instance.PlayFx(clip, volume, Mathf.Pow(2f, semitones / 12f), BeatClock.DelayToGrid());
    }

    /// <summary>Starts the theme's continuous RUSH sound (if it has one), on top of the music.</summary>
    public static void LoopStart(string name, float volume)
    {
        if (clips.TryGetValue(name, out AudioClip clip)) RushAudio.Begin(clip, volume);
    }

    /// <summary>Fades the continuous sound out.</summary>
    public static void LoopStop() { RushAudio.End(); }

    /// <summary>A longer musical phrase, only moved to the key of the song.</summary>
    public static void Phrase(string name, float volume) { Hit(name, volume, Pitched ? Mathf.Pow(2f, BeatClock.RootOffset / 12f) : 1f); }
}
