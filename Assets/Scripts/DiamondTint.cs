using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Per-theme diamond colours. The diamonds share Materials/Crystal.mat; a theme listed here gets a runtime copy
/// with its own colours (the asset is never changed). Themes not listed keep the original purple (Theme (1)).
/// </summary>
public static class DiamondTint
{
    private struct Tint { public Color top, bottom, baseColor; }

    // Each theme gets a darker, richer shade of its own palette so the diamond stands out from the world.
    private static readonly Dictionary<string, Tint> Tints = new Dictionary<string, Tint>
    {
        ["Theme (6)"] = new Tint { top = new Color(0.2f, 0f, 0.1f), bottom = new Color(0.95f, 0.3f, 0.5f), baseColor = new Color(2.8f, 1.15f, 1.7f) }, // bright coral pink: stands out on the teal road
    };

    private static readonly int Top = Shader.PropertyToID("_TopColor"), Bottom = Shader.PropertyToID("_BottomColor"), Base = Shader.PropertyToID("_BaseColor");
    private static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
    private static Material original;

    // HUD icon colour per theme (multiplies the purple icon sprite). Unlisted themes keep the original.
    private static readonly Dictionary<string, Color> Icons = new Dictionary<string, Color>
    {
        ["Theme (6)"] = new Color(1f, 0.55f, 0.75f),
    };

    /// <summary>Colour for a diamond icon in the UI, from its original colour.</summary>
    public static Color Icon(Color original, string themeID) =>
        themeID != null && Icons.TryGetValue(themeID, out Color c) ? new Color(c.r, c.g, c.b, original.a) : original;

    /// <summary>Gives a freshly spawned diamond the active theme's colours.</summary>
    public static void Apply(GameObject diamond, string themeID)
    {
        foreach (Renderer r in diamond.GetComponentsInChildren<Renderer>(true))
        {
            Material current = r.sharedMaterial;
            if (current == null) continue;
            if (original == null && !made.ContainsValue(current)) original = current;
            if (current != original && !made.ContainsValue(current)) continue; // not the crystal
            r.sharedMaterial = For(themeID);
        }
    }

    private static Material For(string themeID)
    {
        if (themeID == null || !Tints.TryGetValue(themeID, out Tint t)) return original;
        if (made.TryGetValue(themeID, out Material m) && m != null) return m;
        m = new Material(original) { name = "Crystal " + themeID };
        if (m.HasProperty(Top)) m.SetColor(Top, t.top);
        if (m.HasProperty(Bottom)) m.SetColor(Bottom, t.bottom);
        if (m.HasProperty(Base)) m.SetColor(Base, t.baseColor);
        made[themeID] = m;
        return m;
    }
}
