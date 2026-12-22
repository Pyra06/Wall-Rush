#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Unity Editor top-bar Developer Tools menu (WallRush / Dev Tools / ...).
/// Works seamlessly in both Edit Mode and Play Mode, and is automatically excluded from player builds.
/// </summary>
public static class WallRushDevToolsMenu
{
    private const string Root = "WallRush/Dev Tools/";
    private const string BuildDevModePath = Root + "Developer Mode in Builds (1,000 Diamonds per Collect)";
    private const string BuildDevModeDefine = "WALLRUSH_DEV_MODE";
    private const string OneGemPath = Root + "Pricing/1-Diamond Test Mode";

    private static readonly NamedBuildTarget[] BuildTargets =
    {
        NamedBuildTarget.Android,
        NamedBuildTarget.iOS,
        NamedBuildTarget.Standalone,
    };

    private static bool IsBuildDevModeActive()
    {
        string defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android);
        return defines.Split(';').Any(d => d.Trim() == BuildDevModeDefine);
    }

    private static void SetBuildDevModeActive(bool enabled)
    {
        foreach (NamedBuildTarget target in BuildTargets)
        {
            string raw = PlayerSettings.GetScriptingDefineSymbols(target);
            var list = raw.Split(';')
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrEmpty(s) && s != BuildDevModeDefine)
                .ToList();
            if (enabled) list.Add(BuildDevModeDefine);
            PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", list));
        }
        AssetDatabase.SaveAssets();
    }

    [MenuItem(BuildDevModePath, false, 1)]
    public static void ToggleBuildDevMode()
    {
        bool next = !IsBuildDevModeActive();
        SetBuildDevModeActive(next);
        Debug.Log($"[WallRush Dev] Developer Mode in Builds = {(next ? "ON (+1,000 diamonds per diamond collected)" : "OFF (normal production +1 diamond)")}");
    }

    [MenuItem(BuildDevModePath, true)]
    public static bool ToggleBuildDevModeValidate()
    {
        Menu.SetChecked(BuildDevModePath, IsBuildDevModeActive());
        return true;
    }

    [MenuItem(Root + "Diamonds/+1,000 Diamonds", false, 10)]
    public static void Add1000Diamonds()
    {
        DevTools.AddDiamonds(1000);
        Debug.Log($"[WallRush Dev] Diamonds = {PlayerPrefs.GetInt("StarCount", 0)}");
    }

    [MenuItem(Root + "Diamonds/+10,000 Diamonds", false, 11)]
    public static void Add10000Diamonds()
    {
        DevTools.AddDiamonds(10000);
        Debug.Log($"[WallRush Dev] Diamonds = {PlayerPrefs.GetInt("StarCount", 0)}");
    }

    [MenuItem(Root + "Diamonds/Set Diamonds to 0", false, 12)]
    public static void ZeroDiamonds()
    {
        DevTools.SetDiamonds(0);
        Debug.Log("[WallRush Dev] Diamonds reset to 0.");
    }

    [MenuItem(Root + "Themes/Unlock All Themes", false, 30)]
    public static void UnlockAllThemes()
    {
        DevTools.SetAllThemesUnlocked(true);
        Debug.Log("[WallRush Dev] All 9 Themes unlocked.");
    }

    [MenuItem(Root + "Themes/Lock All Themes (Reset to Theme 1)", false, 31)]
    public static void LockAllThemes()
    {
        DevTools.SetAllThemesUnlocked(false);
        Debug.Log("[WallRush Dev] Themes locked (reset to Theme 1 + Random).");
    }

    [MenuItem(OneGemPath, false, 60)]
    public static void ToggleOneDiamondMode()
    {
        bool next = !DevTools.OneDiamondMode;
        DevTools.OneDiamondMode = next;
        Debug.Log($"[WallRush Dev] 1-Diamond Test Mode = {(next ? "ON (Themes & Continue cost 1 diamond)" : "OFF (normal 1000 / 50 pricing)")}");
    }

    [MenuItem(OneGemPath, true)]
    public static bool ToggleOneDiamondModeValidate()
    {
        Menu.SetChecked(OneGemPath, DevTools.OneDiamondMode);
        return true;
    }

    [MenuItem(Root + "Scores/Reset High Score to 0", false, 80)]
    public static void ResetHighScore()
    {
        DevTools.ResetHighScore();
        Debug.Log("[WallRush Dev] HighScore & PreviousGameBest reset to 0.");
    }

    [MenuItem(Root + "Scores/Reset First-Run Tutorial", false, 81)]
    public static void ResetTutorial()
    {
        DevTools.ResetTutorial();
        Debug.Log("[WallRush Dev] TutorialDone reset to 0.");
    }

    [MenuItem(Root + "Reset Everything (Fresh Install)", false, 100)]
    public static void ResetEverything()
    {
        DevTools.ResetAllProgress();
        Debug.Log("[WallRush Dev] Full progress reset to fresh install state.");
    }
}
#endif
