using UnityEngine;

/// <summary>
/// Knows where the music is: tempo, first beat and key of every track in AudioClips/BGMS (measured offline).
/// Effects pulse with <see cref="Pulse"/> and melodic sounds use <see cref="RootOffset"/> so they are in tune.
/// Add a row to Tracks when a new song is added; unknown songs fall back to 120 BPM in C.
/// </summary>
public static class BeatClock
{
    private struct Track
    {
        public string name; public float bpm, offset; public int root;
        public Track(string name, float bpm, float offset, int root) { this.name = name; this.bpm = bpm; this.offset = offset; this.root = root; }
    }

    // root = semitones from C (kept within -3..+8 so samples are never pitched far)
    private static readonly Track[] Tracks =
    {
        new Track("01_BGM", 139f, 0.045f, 1),
        new Track("Techno", 98f, 0.579f, -1),
        new Track("battle-of-the-dragons-8037", 170f, 0.351f, -3),
        new Track("tvari-tokyo-cafe-159065", 140f, 0.393f, -2),
        new Track("Theme (1)", 124f, 0f, 2), // Resources/Music/Theme (1), ElevenLabs, D minor
        new Track("Theme (6)", 109.95f, 0f, 4), // Resources/Music/Theme (6), ElevenLabs, E minor
        new Track("Theme (2)", 117.90f, 0.486f, 2), // ElevenLabs music_v2_5, D major (crystalline celesta, silver alpine flute, epic winter orchestra)
        new Track("Theme (3)", 131.60f, 0.048f, 2), // ElevenLabs music_v2_5, D minor (swashbuckling golden-age pirate cello, fiddle, maritime drums & heroic brass)
        new Track("Theme (4)", 118.02f, 0.219f, 0), // ElevenLabs music_v2_5, C minor (Interstellar-inspired chronometer marimba, cathedral pipe organ & cosmic orchestra)
        new Track("Theme (5)", 126.01f, 0.464f, 2), // ElevenLabs music_v2_5, D minor / F Lydian (futuristic Tron/Interstellar sci-fi synth-arpeggio & cosmic orchestra)
        new Track("Theme (7)", 114.03f, 0.405f, 2), // ElevenLabs music_v2_5, D Dorian (grand symphonic desert wood-flute, pouring sand, cello & horns)
        new Track("Theme (8)", 127.93f, 0.047f, 5), // ElevenLabs music_v2_5, F major (sparkling fairytale music-box, celesta, pizzicato strings & joyous patisserie adventure)
        new Track("Theme (9)", 98.9f, 0.017f, 11), // ElevenLabs, B minor (gothic horror)
    };
    private static readonly Track Unknown = new Track("", 120f, 0f, 0);

    private static AudioClip cachedClip;
    private static Track track = Unknown;

    public static float SecondsPerBeat => 60f / track.bpm;
    /// <summary>Semitones from C to the key of the current song.</summary>
    public static int RootOffset { get { Refresh(); return track.root; } }

    /// <summary>Beats since the first beat of the song (fractional). Keeps running when the music is muted.</summary>
    public static float Beats
    {
        get
        {
            AudioSource music = Refresh();
            float t = music != null && music.isPlaying ? (float)music.timeSamples / music.clip.frequency : Time.unscaledTime;
            return Mathf.Max(0f, t - track.offset) / SecondsPerBeat;
        }
    }

    /// <summary>1 on every beat, then falls quickly to 0.</summary>
    public static float Pulse { get { float p = Mathf.Repeat(Beats, 1f); return (1f - p) * (1f - p) * (1f - p); } }

    /// <summary>Seconds until the next 1/16 note, or 0 when waiting that long would feel late.</summary>
    public static float DelayToGrid(float maxDelay = 0.06f)
    {
        AudioSource music = Refresh();
        if (music == null || !music.isPlaying) return 0f;
        float wait = (1f - Mathf.Repeat(Beats * 4f, 1f)) * SecondsPerBeat * 0.25f;
        return wait <= maxDelay ? wait : 0f;
    }

    private static AudioSource Refresh()
    {
        AudioSource music = ThemeManager.Instance != null ? ThemeManager.Instance.musicSource : null;
        AudioClip clip = music != null ? music.clip : null;
        if (clip != cachedClip)
        {
            cachedClip = clip;
            track = Unknown;
            if (clip != null)
                foreach (Track t in Tracks)
                    if (t.name == clip.name) track = t;
        }
        return clip != null ? music : null;
    }
}
