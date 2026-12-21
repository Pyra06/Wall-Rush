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
        ["Theme (2)"] = new Tint { top = new Color(0.01f, 0.06f, 0.34f), bottom = new Color(0.04f, 0.56f, 0.98f), baseColor = new Color(0.18f, 1.35f, 3.15f) }, // glacial ice sapphire: crisp cobalt & frost-cyan crystal popping on slate snow road
        ["Theme (3)"] = new Tint { top = new Color(0.28f, 0.16f, 0.00f), bottom = new Color(1.00f, 0.84f, 0.14f), baseColor = new Color(3.25f, 2.45f, 0.32f) }, // pirate treasure gold: radiant sun-citrine doubloon crystal popping on twilight harbor road
        ["Theme (4)"] = new Tint { top = new Color(0.24f, 0.04f, 0.00f), bottom = new Color(1.00f, 0.50f, 0.04f), baseColor = new Color(3.05f, 1.32f, 0.08f) }, // supernova accretion amber-gold: blazing golden-orange plasma crystal popping on dark cosmic slate
        ["Theme (5)"] = new Tint { top = new Color(0.04f, 0.30f, 0.08f), bottom = new Color(0.52f, 1.00f, 0.24f), baseColor = new Color(1.42f, 3.15f, 0.68f) }, // alien neon lime-emerald plasma crystal: vivid radiant green gem popping crisply against the dark obsidian highway!
        ["Theme (6)"] = new Tint { top = new Color(0.2f, 0f, 0.1f), bottom = new Color(0.95f, 0.3f, 0.5f), baseColor = new Color(2.8f, 1.15f, 1.7f) }, // bright coral pink: stands out on the teal road
        ["Theme (7)"] = new Tint { top = new Color(0.18f, 0f, 0.02f), bottom = new Color(0.94f, 0.16f, 0.03f), baseColor = new Color(2.45f, 0.36f, 0.06f) }, // fiery desert ruby-carnelian: rich relic jewel that pops on pale golden sand
        ["Theme (8)"] = new Tint { top = new Color(0.58f, 0.06f, 0.34f), bottom = new Color(1.00f, 0.48f, 0.78f), baseColor = new Color(3.15f, 1.35f, 2.25f) }, // gleaming baby-pink sakura crystal with crisp rose facet contrast on the pastel road!
        ["Theme (9)"] = new Tint { top = new Color(0.62f, 0.62f, 0.64f), bottom = new Color(1.00f, 1.00f, 1.00f), baseColor = new Color(4.60f, 4.60f, 4.70f) }, // blinding pure moonlight-white Film-Noir crystal popping vividly on the dark charcoal road!
    };

    private static readonly int Top = Shader.PropertyToID("_TopColor"), Bottom = Shader.PropertyToID("_BottomColor"), Base = Shader.PropertyToID("_BaseColor");
    private static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
    private static Material original;

    // HUD icon colour per theme (multiplies the purple icon sprite). Unlisted themes keep the original.
    private static readonly Dictionary<string, Color> Icons = new Dictionary<string, Color>
    {
        ["Theme (2)"] = new Color(0.32f, 0.78f, 1f),
        ["Theme (3)"] = new Color(1.00f, 0.85f, 0.24f),
        ["Theme (4)"] = new Color(1.00f, 0.72f, 0.18f),
        ["Theme (5)"] = new Color(0.48f, 1.00f, 0.46f),
        ["Theme (6)"] = new Color(1f, 0.55f, 0.75f),
        ["Theme (7)"] = new Color(1f, 0.46f, 0.16f),
        ["Theme (8)"] = new Color(1.00f, 0.56f, 0.82f),
        ["Theme (9)"] = new Color(0.92f, 0.92f, 0.92f),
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
