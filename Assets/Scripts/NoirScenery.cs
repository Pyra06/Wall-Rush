using UnityEngine;
using static ThemeFx;

/// <summary>
/// Theme (9) Film Noir Gothic Horror V6 — 8 Razor-Crisp Chiseled Gothic Architectural &amp; Botanical Set-Pieces
/// (ZERO blobby Play-Doh humanoids, ZERO smooth melted toy churches!):
///   0 = Gnarled Twisted Pitch-Black Haunted Dead Oak with swaying glowing wrought-iron cage lantern!
///   1 = Ruined Gothic Cathedral Pointed Stone Archway with chiseled voussoirs &amp; hanging iron lantern!
///   2 = Chiseled Haunted Graveyard Headstone Trio with spiked iron cemetery fence &amp; flickering taper candles!
///   3 = Grand Victorian Wrought-Iron Cemetery Gate &amp; Chiseled Fluted Ashlar Pier with sharp Gothic spire finial!
///   4 = Towering Chiseled 4-Sided Dark-Granite Cemetery Obelisk &amp; Beveled Stone Sarcophagus Tomb!
///   5 = Crisp Chiseled Classical Gothic Stone Mausoleum Vault with recessed iron-barred crypt doorway!
///   6 = Haunted Crossroads Wrought-Iron Lamp-Shrine &amp; Crooked Cemetery Signpost with swaying lantern!
///   7 = Chiseled Low Ashlar Stone Cemetery Boundary Wall with spiked black wrought-iron railings!
///   + Hero Landmark: Abandoned Black Victorian Funeral Hearse with swaying glowing Gothic coach lantern!
/// </summary>
internal readonly struct NoirScenery
{
    private static readonly Color PitchBlack  = RGB(0x060607);
    private static readonly Color IronBlack   = RGB(0x111114);
    private static readonly Color CharcoalMid = RGB(0x28282d);
    private static readonly Color SlateMid    = RGB(0x4a4a52);
    private static readonly Color SilverTrim  = RGB(0xa4a4ae);
    private static readonly Color MoonEdge    = RGB(0xd8d8e0);
    private static readonly Color GhostWhite  = RGB(0xffffff);

    private readonly PropMesh m;
    private readonly Matrix4x4 root;

    public NoirScenery(PropMesh mesh, Matrix4x4 frame)
    {
        m = mesh;
        root = frame;
    }

    private float BaseY => root.m13;
    private float ScaleY => root.lossyScale.y;
    private static Vector2 V(float x, float y) => new Vector2(x, y);
    private static float H(float n) => Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.547f, 1f);

    private void Local(Vector3 pos, float yaw = 0f, float tiltZ = 0f, float pitchX = 0f, float scale = 1f) =>
        m.at = root * Matrix4x4.TRS(pos, Quaternion.Euler(pitchX, yaw, tiltZ), Vector3.one * scale);

    private void Put(string name, Vector3 pos, Vector3 euler, float scale, float brightness = 1f)
    {
        Mesh mesh = NoirKit.Get(name);
        if (mesh == null) return;
        m.at = root * Matrix4x4.TRS(pos, Quaternion.Euler(euler), Vector3.one * scale);
        m.Imported(mesh, brightness);
    }

    private void Sway(int first, float height, float phase, float sway = 0.14f, float lift = 0.02f, float glint = 0f) =>
        m.AnimateFrom(first, BaseY + 0.40f * ScaleY, height * ScaleY, phase, sway, lift, glint);

    private void Spin(int first, Vector3 localCenter, float speed, float phase, float bob = 0.06f, float pulse = 0.24f)
    {
        Vector3 worldPivot = root.MultiplyPoint3x4(localCenter);
        m.SpinFrom(first, worldPivot, speed, phase, bob, pulse);
    }

    public void Cluster(int kind, float phase)
    {
        float yaw = (H(phase * 1.43f) - 0.5f) * 16f;
        float outDir = root.m03 >= 0f ? 1f : -1f;
        switch (kind)
        {
        case 0:
            // 0: Gnarled Twisted Pitch-Black Haunted Dead Oak with swaying glowing iron cage lantern!
            {
                float treeYaw = outDir > 0f ? 180f + yaw * 0.4f : yaw * 0.4f;
                int p = m.VertexCount;
                Put("tree0", Vector3.zero, new Vector3(0f, treeYaw, 0f), 0.94f);
                Sway(p, 4.4f, phase + 0.2f, 0.15f, 0.02f);

                int spinStart = m.VertexCount;
                Mesh lan = NoirKit.BuildHangingLantern();
                Vector3 lanLocal = Quaternion.Euler(0f, treeYaw, 0f) * new Vector3(1.56f, 2.58f, -0.02f) * 0.94f;
                Local(lanLocal, treeYaw, 0f, 0f, 0.90f);
                m.Imported(lan, 1f);
                Object.Destroy(lan);
                Spin(spinStart, lanLocal, 0.55f, phase * 1.3f, 0.05f, 0.26f);
            }
            break;

        case 1:
            // 1: Ruined Gothic Cathedral Pointed Stone Archway with hanging glowing lantern!
            Put("arch0", Vector3.zero, new Vector3(0f, yaw * 0.30f - 16f * outDir, 0f), 0.94f);
            break;

        case 2:
            // 2: Chiseled Haunted Graveyard Headstone Trio with spiked iron fence & glowing melted candles!
            {
                int first = m.VertexCount;
                Put("grave0", Vector3.zero, new Vector3(0f, yaw * 0.35f - 14f * outDir, 0f), 0.98f);
                Sway(first, 0.9f, phase + 0.4f, 0f, 0f, 0.22f);
            }
            break;

        case 3:
            // 3: Grand Victorian Wrought-Iron Cemetery Gate & Chiseled Ashlar Pier!
            Put("gate0", Vector3.zero, new Vector3(0f, yaw * 0.30f - 14f * outDir, 0f), 0.96f);
            break;

        case 4:
            // 4: Towering Chiseled 4-Sided Dark-Granite Cemetery Obelisk & Sarcophagus Tomb!
            Put("obelisk0", Vector3.zero, new Vector3(0f, yaw * 0.35f - 12f * outDir, 0f), 0.94f);
            break;

        case 5:
            // 5: Crisp Chiseled Classical Gothic Stone Mausoleum Vault!
            Put("crypt0", Vector3.zero, new Vector3(0f, yaw * 0.28f - 18f * outDir, 0f), 0.92f);
            break;

        case 6:
            // 6: Haunted Crossroads Wrought-Iron Lamp-Shrine & Crooked Signpost with swaying lantern!
            {
                float lampYaw = outDir > 0f ? 180f + yaw * 0.35f : yaw * 0.35f;
                Put("lamp0", Vector3.zero, new Vector3(0f, lampYaw, 0f), 0.96f);

                int spinStart = m.VertexCount;
                Mesh lan = NoirKit.BuildHangingLantern();
                Vector3 lanLocal = Quaternion.Euler(0f, lampYaw, 0f) * new Vector3(0.88f, 3.16f, 0f) * 0.96f;
                Local(lanLocal, lampYaw, 0f, 0f, 0.92f);
                m.Imported(lan, 1f);
                Object.Destroy(lan);
                Spin(spinStart, lanLocal, 0.62f, phase * 1.4f, 0.05f, 0.26f);
            }
            break;

        default:
            // 7: Chiseled Low Ashlar Stone Cemetery Boundary Wall & Spiked Wrought-Iron Fence!
            Put("fence0", Vector3.zero, new Vector3(0f, yaw * 0.25f - 12f * outDir, 0f), 0.94f);
            break;
        }
    }

    public void Fringe(int variant, float phase)
    {
        float yaw = (H(phase * 2.1f) - 0.5f) * 48f;
        int mod = ((variant % 5) + 5) % 5;
        int first = m.VertexCount;
        Put("fringe" + mod, Vector3.zero, new Vector3(0f, yaw, 0f), 0.92f);
        if (mod is 0 or 2 or 3) Sway(first, 0.85f, phase + 0.5f, 0f, 0f, 0.30f);
    }

    public void Bank(int variant, float phase)
    {
        float yaw = (H(phase * 1.9f) - 0.5f) * 28f;
        int mod = ((variant % 4) + 4) % 4;
        switch (mod)
        {
        case 0:
            {
                int p = m.VertexCount;
                Put("tree1", Vector3.zero, new Vector3(0f, yaw, 0f), 0.96f);
                Sway(p, 3.6f, phase + 0.5f, 0.14f, 0.02f);
            }
            break;
        case 1:
            Put("grave0", Vector3.zero, new Vector3(0f, yaw, 0f), 0.92f);
            break;
        case 2:
            Put("obelisk0", Vector3.zero, new Vector3(0f, yaw * 0.4f, 0f), 0.88f);
            break;
        default:
            Put("arch0", Vector3.zero, new Vector3(0f, yaw * 0.4f, 0f), 0.84f);
            break;
        }
    }

    public void Shelf(int variant, float phase)
    {
        float yaw = (H(phase * 1.7f) - 0.5f) * 40f;
        int mod = ((variant % 3) + 3) % 3;
        Put("mound0", Vector3.down * 0.28f, new Vector3(0f, yaw, 0f), 1.18f);
        if (mod == 0)
        {
            int p = m.VertexCount;
            Put("tree0", new Vector3(0.20f, 0.60f, -0.14f), new Vector3(0f, yaw + 22f, 0f), 1.04f);
            Sway(p, 4.4f, phase, 0.16f, 0.02f);
        }
        else if (mod == 1)
        {
            Put("obelisk0", new Vector3(0.14f, 0.62f, -0.10f), new Vector3(0f, yaw + 15f, 0f), 0.90f);
        }
    }

    // =========================================================================
    // HERO LANDMARK: ABANDONED BLACK VICTORIAN FUNERAL HEARSE (CRISP CHISELED WOODWORK!)
    // =========================================================================
    public void HearseBase()
    {
        Put("mound0", new Vector3(0f, -0.26f, 0.12f), Vector3.zero, 0.98f);

        Local(new Vector3(0f, 0.96f, 0f));
        m.Box(new Vector3(3.84f, 0.34f, 1.64f), PitchBlack, CharcoalMid, 0.02f);
        Local(new Vector3(-1.58f, 1.24f, 0f));
        m.Box(new Vector3(0.92f, 0.84f, 1.48f), PitchBlack, SlateMid, 0.02f);
        Local(new Vector3(-2.12f, 1.56f, 0f), 0f, 22f);
        m.Box(new Vector3(0.16f, 0.72f, 1.46f), IronBlack, SilverTrim, 0.04f);

        Local(new Vector3(0.32f, 1.26f, 0f));
        m.Box(new Vector3(2.86f, 2.12f, 1.54f), PitchBlack, CharcoalMid, 0.02f);
        Local(new Vector3(0.32f, 3.34f, 0f));
        m.Box(new Vector3(3.18f, 0.18f, 1.80f), IronBlack, MoonEdge, 0.05f);
        Local(new Vector3(0.32f, 3.52f, 0f));
        m.Box(new Vector3(2.70f, 0.36f, 1.46f), PitchBlack, SlateMid, 0.03f);

        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Local(new Vector3(0.32f + sx * 1.44f, 3.52f, sz * 0.76f));
                m.Lathe(6, CharcoalMid, MoonEdge, 0.06f, V(0.14f, 0f), V(0.10f, 0.28f), V(0.01f, 0.62f));
            }
        Local(new Vector3(0.32f, 3.86f, 0f));
        m.Box(new Vector3(0.09f, 0.76f, 0.09f), IronBlack, MoonEdge, 0.06f);
        Local(new Vector3(0.32f, 4.32f, 0f));
        m.Box(new Vector3(0.46f, 0.09f, 0.09f), IronBlack, MoonEdge, 0.06f);

        for (int j = -1; j <= 1; j++)
        {
            float wx = 0.32f + j * 0.86f;
            Local(new Vector3(wx, 1.76f, -0.78f));
            m.Box(new Vector3(0.64f, 1.24f, 0.08f), MoonEdge, GhostWhite, 0.94f);
            Local(new Vector3(wx, 2.66f, -0.82f));
            m.Box(new Vector3(0.68f, 0.30f, 0.08f), PitchBlack, CharcoalMid, 0.02f);
            Local(new Vector3(wx, 1.76f, -0.83f));
            m.Box(new Vector3(0.055f, 1.24f, 0.05f), PitchBlack, SlateMid, 0f);
        }
        Local(new Vector3(-1.12f, 2.02f, 0f));
        m.Box(new Vector3(0.08f, 0.96f, 1.06f), MoonEdge, GhostWhite, 0.90f);

        for (int sz = -1; sz <= 1; sz += 2)
        {
            BuildWheel(new Vector3(-1.46f, 0.74f, sz * 0.94f), 0.72f);
            BuildWheel(new Vector3( 1.24f, 0.94f, sz * 0.96f), 0.92f);
        }

        m.at = root;
        m.Tube(5, 0.045f, 0.032f, PitchBlack, SilverTrim, 0.04f,
            new Vector3(-1.26f, 2.18f, -0.74f), new Vector3(-1.66f, 2.74f, -0.78f), new Vector3(-1.95f, 2.86f, -0.78f));
    }

    private void BuildWheel(Vector3 center, float r)
    {
        var rim = new Vector3[17];
        for (int i = 0; i <= 16; i++)
        {
            float a = i * Mathf.PI * 2f / 16f;
            rim[i] = center + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
        }
        m.at = root;
        m.Tube(6, 0.078f, 0.078f, PitchBlack, SilverTrim, 0f, rim);
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.PI * 0.25f;
            Vector3 d = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            m.Tube(4, 0.032f, 0.032f, IronBlack, SlateMid, 0f, center - d, center + d);
        }
        Local(center);
        m.Ball(0.14f, CharcoalMid, MoonEdge, 0.08f, 8);
    }

    public void HearseSwingingLantern()
    {
        Mesh lan = NoirKit.BuildHangingLantern();
        Local(Vector3.zero, 0f, 0f, 0f, 0.88f);
        m.Imported(lan, 1f);
        Object.Destroy(lan);
    }
}
