using System.Collections;
using UnityEngine;

/// <summary>
/// "RUSH" mode. Passing walls, close calls and diamonds fill a meter; when it is full the player becomes
/// unstoppable for a few seconds: turbo speed, rainbow body, and every wall is smashed instead of dodged.
/// Added automatically by GameManager. Add it to the "Manager" object by hand to tune it in the Inspector.
/// </summary>
public class FeverSystem : MonoBehaviour
{
    public bool feverEnabled = true;

    [Header("Meter (0..1)")]
    public float gainPerWall = 0.033f;  // ~25 walls per RUSH in normal play (was 0.02, about 41 walls)
    public float gainPerCloseCall = 0.033f; // on top of gainPerWall
    public float gainPerDiamond = 0.065f;

    [Header("Rush")]
    public float duration = 5f;
    public float rushSpeed = 45f;      // actual speed while rushing (never slower than 1.25x the current speed)
    public int diamondsPerRush = 8;    // bonus diamonds per rush (was 28: rush was most of a run's income, themes unlocked in a day)
    public float diamondSpacing = 14f; // world units between them

    /// <summary>Walls further away than this when the rush ends leave the player a normal reaction time.</summary>
    private const float SafeEndDistance = 45f;
    private const float RampTime = 0.35f;

    public float Meter { get; private set; }
    public bool Active { get; private set; }

    private static readonly int ShaderRainbowSpeed = Shader.PropertyToID("_RainbowSpeed");
    private static readonly int ShaderImmortality = Shader.PropertyToID("_Immortality");

    private GameManager gm;
    private Coroutine routine;

    private void Awake() { gm = GetComponent<GameManager>(); }

    public void AddWall(bool closeCall) { Add(gainPerWall + (closeCall ? gainPerCloseCall : 0f)); }
    public void AddDiamond() { Add(gainPerDiamond); }

    private void Add(float amount)
    {
        // Not while already invincible (rush itself, or the grace period after a continue) or already crashed
        if (!feverEnabled || Active || !gm.gameRunning || gm.PlayerIsImmortal || gm.CrashPending) return;

        Meter = Mathf.Clamp01(Meter + amount);
        if (Meter >= 0.999f) routine = StartCoroutine(Rush());
    }

    /// <summary>Called when a run starts and when it ends.</summary>
    public void ResetRun()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        Active = false;
        Meter = 0f;
        gm.SpeedMultiplier = 1f;
        ThemeSfx.LoopStop();
    }

    private IEnumerator Rush()
    {
        Active = true;
        Material body = gm.PlayerMaterial;
        SetRainbow(body, true);
        if (GameJuice.Instance != null) GameJuice.Instance.OnRushStart();
        if (GameHud.Instance != null) GameHud.Instance.Callout("RUSH!", 1.25f);

        float boost = Mathf.Max(1.25f, rushSpeed / gm.wallSpeed);
        float elapsed = 0f;
        int diamondsLeft = diamondsPerRush;
        float sinceDiamond = 0f;
        int lane = Random.Range(0, 3), inLane = 0;

        // End only when the next wall is far away, so the player is never dropped right in front of one.
        while (elapsed < duration || (gm.NextWallDistance() < SafeEndDistance && elapsed < duration + 3f))
        {
            elapsed += Time.deltaTime;
            gm.SpeedMultiplier = Mathf.Lerp(1f, boost, elapsed / RampTime);
            Meter = Mathf.Clamp01(1f - elapsed / duration);

            // Rows of five that step to a neighbouring lane, so following them feels like surfing.
            // Stops early enough that the last ones arrive while the rush is still on.
            sinceDiamond += gm.EffectiveSpeed * Time.deltaTime;
            if (diamondsLeft > 0 && sinceDiamond >= diamondSpacing && elapsed < duration - 1.2f && gm.TrySpawnBonusDiamond(lane * 2f - 2f))
            {
                sinceDiamond = 0f;
                diamondsLeft--;
                if (++inLane == 5)
                {
                    inLane = 0;
                    lane = lane == 1 ? (Random.value < 0.5f ? 0 : 2) : 1;
                }
            }
            yield return null;
        }

        for (float t = 0f; t < RampTime; t += Time.deltaTime)
        {
            gm.SpeedMultiplier = Mathf.Lerp(boost, 1f, t / RampTime);
            yield return null;
        }

        gm.SpeedMultiplier = 1f;
        Meter = 0f;
        Active = false;
        routine = null;
        SetRainbow(body, false);
        if (GameJuice.Instance != null) GameJuice.Instance.OnRushEnd();
    }

    private static void SetRainbow(Material mat, bool on)
    {
        if (mat == null) return;
        if (on) mat.SetFloat(ShaderRainbowSpeed, 10f);
        mat.SetFloat(ShaderImmortality, on ? 1f : 0f);
    }
}
