using System.Collections.Generic;
using UnityEngine;

public enum World { Citadel = 1, Alpine, Cove, Orbit, Bloom, Reef, Fossil, Sugar, Hollow }
public enum Ambient { None, Snow, Embers, Bubbles, Petals, Spores, Sand }

/// <summary>Palette and physical environment for each existing shop ID, not a second selection or save system.</summary>
public sealed class ThemeFx
{
    public readonly World world;
    public bool Pale => world is World.Alpine or World.Fossil or World.Sugar;
    public readonly Color ground, ridge, mist, paving, trim, lamp, trailColor;
    public readonly TrailStyle trail;
    public readonly Ambient ambient;
    public readonly Color ambientColor;

    private ThemeFx(World world, int ground, int ridge, int mist, int paving, int trim, int lamp,
        int trailColor, TrailStyle trail, Ambient ambient = Ambient.None, int ambientColor = 0xffffff)
    {
        this.world = world;
        this.ground = RGB(ground);
        this.ridge = RGB(ridge);
        this.mist = RGB(mist);
        this.paving = RGB(paving);
        this.trim = RGB(trim);
        this.lamp = RGB(lamp);
        this.trailColor = RGB(trailColor);
        this.trail = trail;
        this.ambient = ambient;
        this.ambientColor = RGB(ambientColor);
    }

    internal static Color RGB(int value) => new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);

    private static readonly Dictionary<string, ThemeFx> Table = new()
    {
        ["Theme (1)"] = new(World.Citadel, 0x181433, 0x463f7f, 0x402463, 0x3d3658, 0xa3a0d4, 0xffd790, 0xa58dff, TrailStyle.Starlight),
        ["Theme (2)"] = new(World.Alpine, 0xd7dbe4, 0x707989, 0x9ea8b8, 0x525e72, 0xe0e6ee, 0xb8d2ed, 0x1976e5, TrailStyle.SpeedStreaks, Ambient.Snow),
        ["Theme (3)"] = new(World.Cove, 0x542839, 0x291637, 0x53203d, 0xad5a39, 0xf8bd69, 0xff922d, 0xff9141, TrailStyle.TwinLines, Ambient.Embers, 0xff9f44),
        ["Theme (4)"] = new(World.Orbit, 0x141932, 0x422139, 0x25446a, 0x384462, 0x5cddff, 0x47e5ff, 0x62dbff, TrailStyle.EnergyRibbon, Ambient.Spores, 0x88dfff),
        ["Theme (5)"] = new(World.Bloom, 0x154339, 0x14665b, 0x155950, 0x316e50, 0xb6ef53, 0xc7ff42, 0xb7ff54, TrailStyle.Helix, Ambient.Spores, 0xd2ff86),
        ["Theme (6)"] = new(World.Reef, 0x0a6278, 0x1a9da6, 0x0686a0, 0x23778b, 0x87f4e9, 0x66f7eb, 0x58fff1, TrailStyle.TwinLines, Ambient.Bubbles, 0xc3ffff),
        ["Theme (7)"] = new(World.Fossil, 0xffcc89, 0xd27d44, 0xf5b263, 0xb4603e, 0xffe7b0, 0xffaf32, 0xe84b1a, TrailStyle.SpeedStreaks, Ambient.Sand, 0xffebbf),
        ["Theme (8)"] = new(World.Sugar, 0xffc3df, 0xef83c7, 0xffb0da, 0xe05196, 0xfff1de, 0xff8ed4, 0xe91e83, TrailStyle.EnergyRibbon, Ambient.Petals, 0xff449c),
        ["Theme (9)"] = new(World.Hollow, 0x152423, 0x253d32, 0x29463a, 0x44524c, 0x9ebc7e, 0xffb33a, 0xc5fa74, TrailStyle.TwinLines, Ambient.Spores, 0xd0fd77)
    };

    public static ThemeFx For(string id) => id != null && Table.TryGetValue(id, out var fx) ? fx : Table["Theme (1)"];
}
