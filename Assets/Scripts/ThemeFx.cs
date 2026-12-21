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
        ["Theme (1)"] = new(World.Citadel, 0x181433, 0x463f7f, 0x402463, 0x3d3658, 0xa3a0d4, 0xffd790, 0xa58dff, TrailStyle.Signature),
        ["Theme (2)"] = new(World.Alpine, 0xe5eff8, 0x7b94b0, 0xb8cde0, 0x455a70, 0xeaf5ff, 0x62e5ff, 0x38bfff, TrailStyle.Signature),
        ["Theme (3)"] = new(World.Cove, 0x542839, 0x291637, 0x53203d, 0xad5a39, 0xf8bd69, 0xff9d3a, 0xffa638, TrailStyle.Signature),
        ["Theme (4)"] = new(World.Orbit, 0x261922, 0x5d3037, 0x0c1424, 0x2a222a, 0x3d5566, 0x8ae6f7, 0x4cd8ff, TrailStyle.Signature),
        ["Theme (5)"] = new(World.Bloom, 0x081416, 0x122c2c, 0x0a2626, 0x0e181b, 0x36ff84, 0x52ffa0, 0x36ff84, TrailStyle.Signature),
        ["Theme (6)"] = new(World.Reef, 0x0a6278, 0x1a9da6, 0x15a4ab, 0x23778b, 0x87f4e9, 0x66f7eb, 0x58fff1, TrailStyle.Signature, Ambient.Bubbles, 0xc3ffff),
        ["Theme (7)"] = new(World.Fossil, 0xf2b46d, 0xc9763b, 0xf4b263, 0xa8552f, 0xe89c4a, 0xffab36, 0xd9781e, TrailStyle.Signature),
        ["Theme (8)"] = new(World.Sugar, 0xffcbe2, 0xf28ec2, 0xffdcf0, 0xe8b27c, 0xfff6ec, 0xfff2f8, 0xff74c0, TrailStyle.Signature),
        ["Theme (9)"] = new(World.Hollow, 0x161616, 0x363636, 0x242424, 0x2a2a2a, 0xd4d4d4, 0xffffff, 0xeaeaea, TrailStyle.Signature)
    };

    public static ThemeFx For(string id) => id != null && Table.TryGetValue(id, out var fx) ? fx : Table["Theme (1)"];
}
