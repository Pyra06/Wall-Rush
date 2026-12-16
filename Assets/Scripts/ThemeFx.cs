using System.Collections.Generic;
using UnityEngine;

public enum SideMode { Water, Energy, Cracks, Grid, Mist, Swirl, Dunes }
public enum Ambient { None, Snow, Embers, Bubbles, Petals, Spores, Sand }

/// <summary>The look of everything GameJuice / SideWorld add around the road, one entry per theme. Tune a theme here.</summary>
public class ThemeFx
{
    public SideMode side;
    public Color deep, surface, glow;       // roadside surface
    public float wave = 0.08f, sparkle = 0.5f;
    public TrailStyle trail = TrailStyle.TwinLines;
    public Color trailColor = Color.clear;  // clear = theme accent. Pale themes need a strong colour to be seen
    public Ambient ambient;
    public Color ambientColor = Color.white;
    public string[] props = new string[0];  // names from PropLibrary, placed beside the road
    public string floating;                 // optional prop that hovers above the roadside
    public Color propMain, propGlow;
    public float horizonGlow = 0.35f;       // light on the horizon that pulses with the music
    public Vector2 horizonSize = new Vector2(46f, 34f);
    public float horizonY = 10f;
    public Color horizonColor = Color.clear; // clear = theme accent
    public bool beam;                       // particles rising in the light at the horizon

    private static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out Color c); return c; }

    private static readonly Dictionary<string, ThemeFx> table = new Dictionary<string, ThemeFx>
    {
        ["Theme (1)"] = new ThemeFx { // purple night
            side = SideMode.Energy, deep = C("0D0520"), surface = C("2A0C56"), glow = C("C65CFF"), trail = TrailStyle.TwinLines,
            props = new[] { "Crystal", "Crystal", "Tentacle" }, propMain = C("3B1470"), propGlow = C("C86BFF"), ambient = Ambient.Spores, ambientColor = C("D58CFF") },
        ["Theme (2)"] = new ThemeFx { // snow gate
            side = SideMode.Cracks, deep = C("A9C4D6"), surface = C("D3E4EE"), glow = C("FFFFFF"), wave = 0.03f, trail = TrailStyle.SpeedStreaks, trailColor = C("1F8FFF"),
            props = new[] { "Pine", "Crystal", "Pine" }, propMain = C("7FB3D3"), propGlow = C("F4FBFF"), ambient = Ambient.Snow, horizonGlow = 0.12f },
        ["Theme (3)"] = new ThemeFx { // pirate skull island
            side = SideMode.Water, deep = C("120A26"), surface = C("33133C"), glow = C("FF8A3D"), wave = 0.16f, trail = TrailStyle.TwinLines,
            props = new[] { "Torch", "Barrel", "Torch" }, propMain = C("6B3A24"), propGlow = C("FF8A2E"), ambient = Ambient.Embers, ambientColor = C("FF9A4A"), horizonY = 5f, horizonSize = new Vector2(34f, 24f) },
        ["Theme (4)"] = new ThemeFx { // black hole
            side = SideMode.Grid, deep = C("0A0712"), surface = C("32121E"), glow = C("59C8FF"), wave = 0.22f, trail = TrailStyle.Echo,
            props = new[] { "Crystal" }, floating = "Rock", propMain = C("5E2A38"), propGlow = C("59C8FF"), ambient = Ambient.Embers, ambientColor = C("7FD4FF"), horizonColor = C("4FB8FF") },
        ["Theme (5)"] = new ThemeFx { // alien valley (complete theme)
            side = SideMode.Energy, deep = C("04202B"), surface = C("0B5A48"), glow = C("B6FF3C"), wave = 0.14f, sparkle = 0.8f, trail = TrailStyle.Helix,
            props = new[] { "Mushroom", "Tentacle", "Pods", "Mushroom", "Crystal" }, floating = "Drone", propMain = C("12806A"), propGlow = C("B9FF45"),
            ambient = Ambient.Spores, ambientColor = C("C9FF6B"), beam = true, horizonY = 12f, horizonSize = new Vector2(30f, 40f), horizonGlow = 0.22f },
        ["Theme (6)"] = new ThemeFx { // under the sea
            side = SideMode.Water, deep = C("00405F"), surface = C("00788C"), glow = C("8CFFF2"), wave = 0.1f, trail = TrailStyle.Helix,
            props = new[] { "Coral", "Tentacle", "Coral", "Pods" }, propMain = C("E0487A"), propGlow = C("FF9E6B"), ambient = Ambient.Bubbles, ambientColor = C("B8FFF8"), horizonGlow = 0.2f },
        ["Theme (7)"] = new ThemeFx { // bone desert
            side = SideMode.Dunes, deep = C("D98B45"), surface = C("EDAE62"), glow = C("FFE3AE"), wave = 0.2f, sparkle = 0.35f, trail = TrailStyle.SpeedStreaks, trailColor = C("F0410F"),
            props = new[] { "Rib", "Cactus", "Rib" }, propMain = C("C98A52"), propGlow = C("FFF1D6"), ambient = Ambient.Sand, ambientColor = C("FFE2B0"), horizonGlow = 0.18f, horizonColor = C("FF7A2E"), horizonY = 5f },
        ["Theme (8)"] = new ThemeFx { // candy garden
            side = SideMode.Swirl, deep = C("F58FD2"), surface = C("FFC2EA"), glow = C("FFFFFF"), wave = 0.12f, trail = TrailStyle.EnergyRibbon, trailColor = C("F0128C"),
            props = new[] { "Lollipop", "Cane", "Gumdrop", "Lollipop" }, propMain = C("E83E9C"), propGlow = C("FF9AD5"), ambient = Ambient.Petals, ambientColor = C("FF6FBF"), horizonGlow = 0.15f },
        ["Theme (9)"] = new ThemeFx { // haunted house
            side = SideMode.Mist, deep = C("060D0D"), surface = C("2C4A3A"), glow = C("D9E86A"), wave = 0.1f, sparkle = 0.2f, trail = TrailStyle.Echo,
            props = new[] { "Tombstone", "Pumpkin", "Tombstone", "Lamp" }, propMain = C("4C5F58"), propGlow = C("FFD84D"), ambient = Ambient.Spores, ambientColor = C("E9F28A"), horizonGlow = 0.22f, horizonY = 7f },
    };

    public static ThemeFx For(string themeID)
    {
        return themeID != null && table.TryGetValue(themeID, out ThemeFx fx) ? fx : table["Theme (1)"];
    }
}
