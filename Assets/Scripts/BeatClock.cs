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
        new Track("Theme (1)", 124f, 0f, 2), // Resources/Music/Theme (1), seamless downbeat loop, D minor
        new Track("Theme (6)", 109.95f, 0f, 4), // Resources/Music/Theme (6), seamless downbeat loop, E minor
        new Track("Theme (2)", 117.90f, 0f, 2), // Resources/Music/Theme (2), seamless downbeat loop, D major
        new Track("Theme (3)", 131.60f, 0f, 2), // Resources/Music/Theme (3), seamless downbeat loop, D minor
        new Track("Theme (4)", 118.02f, 0f, 0), // Resources/Music/Theme (4), seamless downbeat loop, C minor
        new Track("Theme (5)", 126.01f, 0f, 2), // Resources/Music/Theme (5), seamless downbeat loop, D minor / F Lydian
        new Track("Theme (7)", 114.03f, 0f, 2), // Resources/Music/Theme (7), seamless downbeat loop, D Dorian
        new Track("Theme (8)", 127.93f, 0f, 5), // Resources/Music/Theme (8), seamless downbeat loop, F major
        new Track("Theme (9)", 98.9f, 0f, 11), // Resources/Music/Theme (9), seamless downbeat loop, B minor
    };
    private static readonly Track Unknown = new Track("", 120f, 0f, 0);

    private static AudioClip cachedClip;
    private static Track track = Unknown;
    private static int pulseFrame = -1;
    private static float cachedPulse;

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

    /// <summary>1 on every beat, then falls quickly to 0. Cached once per frame.</summary>
    public static float Pulse
    {
        get
        {
            int f = Time.frameCount;
            if (f != pulseFrame)
            {
                pulseFrame = f;
                float p = Mathf.Repeat(Beats, 1f);
                cachedPulse = (1f - p) * (1f - p) * (1f - p);
            }
            return cachedPulse;
        }
    }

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
