using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Theme (9) Film Noir Gothic Horror V6 — Razor-Crisp Flat-Faceted Chiseled Gothic Architecture &amp; Botanical Prop Kit
/// (ZERO blobby Play-Doh humanoids, ZERO melted smooth-shaded toy churches! Every stone block, arch, cornice, roof,
///  obelisk, and tombstone uses UNSHARED flat-faceted vertices for sharp chiseled chiaroscuro stone edges — just like
///  DesertKit, Citadel &amp; Underwater!):
///   - tree0..1   : Gnarled Twisted Pitch-Black Haunted Dead Oak with flaring roots, skeletal twigs &amp; tattered moss veils
///   - arch0      : Ruined Gothic Cathedral Pointed Stone Archway (chiseled ashlar piers, multi-voussoir Gothic arch &amp; hanging iron lantern!)
///   - grave0     : Crisp Chiseled Haunted Graveyard Headstone Trio (pointed gable slab, Celtic cross slab, leaning slab) + iron spikes &amp; candles!
///   - gate0      : Grand Victorian Wrought-Iron Cemetery Gate &amp; Chiseled Fluted Ashlar Pier topped with sharp faceted Gothic spire finial!
///   - obelisk0   : Towering Chiseled 4-Sided Dark-Granite Victorian Cemetery Obelisk &amp; Beveled Stone Sarcophagus Tomb!
///   - crypt0     : Crisp Chiseled Classical Gothic Stone Mausoleum Vault (fluted front columns, recessed iron-barred crypt &amp; sharp gable roof!)
///   - lamp0      : Haunted Crossroads Wrought-Iron Lamp-Shrine &amp; Crooked Cemetery Signpost on stepped octagonal granite plinth!
///   - fence0     : Chiseled Low Ashlar Stone Cemetery Boundary Wall with spiked black wrought-iron spearhead railings &amp; stone cap piers!
///   - mound0     : Dark Weathered Noir Cemetery Knoll for outer vista terraces
///   - fringe0..4 : 5 razor-crisp chiseled shoulder micro-props (beveled headstone + candle, chained bollards, taper candles, iron stake lantern, Celtic cross)
/// </summary>
internal static class NoirKit
{
    // HIGH-CONTRAST FILM NOIR CHIAROSCURO ARCHITECTURAL PALETTE (strict 0-chroma monochrome!)
    private static readonly Color PitchBlack  = Hex(0x070708);
    private static readonly Color IronBlack   = Hex(0x111113);
    private static readonly Color BarkDark    = Hex(0x141416);
    private static readonly Color StoneDark   = Hex(0x1e1e21);
    private static readonly Color GraniteLo   = Hex(0x2c2c31);
    private static readonly Color GraniteMid  = Hex(0x46464d);
    private static readonly Color GraniteHi   = Hex(0x6e6e76);
    private static readonly Color SilverEdge  = Hex(0xa8a8b2);
    private static readonly Color MoonCap     = Hex(0xd6d6de);
    private static readonly Color GhostWhite  = Hex(0xffffff);

    private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

    private static Color Hex(int v) => new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255);

    public static Mesh Get(string name)
    {
        if (cache.TryGetValue(name, out Mesh mesh) && mesh != null) return mesh;
        int variant = char.IsDigit(name[name.Length - 1]) ? name[name.Length - 1] - '0' : 0;
        string shape = char.IsDigit(name[name.Length - 1]) ? name.Substring(0, name.Length - 1) : name;
        float seed = variant * 5.71f + shape.Length * 2.13f;

        Builder b;
        switch (shape)
        {
            case "tree":
                b = new Builder(PitchBlack, GraniteMid);
                TwistedDeadOak(b, variant, seed);
                break;
            case "arch":
                b = new Builder(StoneDark, SilverEdge);
                RuinedGothicArchway(b);
                break;
            case "grave":
                b = new Builder(StoneDark, SilverEdge);
                ChiseledGraveyardCluster(b);
                break;
            case "gate":
                b = new Builder(IronBlack, SilverEdge);
                VictorianCemeteryGate(b);
                break;
            case "obelisk":
                b = new Builder(StoneDark, SilverEdge);
                GothicObeliskAndTomb(b);
                break;
            case "crypt":
                b = new Builder(StoneDark, MoonCap);
                ChiseledStoneMausoleum(b);
                break;
            case "lamp":
                b = new Builder(PitchBlack, SilverEdge);
                CrossroadsSignpostShrine(b);
                break;
            case "fence":
                b = new Builder(PitchBlack, SilverEdge);
                CemeteryBoundaryWall(b);
                break;
            case "mound":
                b = new Builder(IronBlack, GraniteLo);
                NoirKnoll(b, seed);
                break;
            case "fringe":
                b = new Builder(IronBlack, SilverEdge);
                NoirFringe(b, variant, seed);
                break;
            default:
                return null;
        }
        cache[name] = mesh = b.Build(name);
        return mesh;
    }

    // =========================================================================
    // 0) GNARLED PITCH-BLACK HAUNTED DEAD OAK (organic silhouette + hanging iron lantern bough!)
    // =========================================================================
    private static void TwistedDeadOak(Builder b, int variant, float seed)
    {
        float h = variant == 0 ? 4.45f : 3.65f;
        float d = variant == 0 ? 1f : -1f;

        for (int r = 0; r < 8; r++)
        {
            float a = r * Mathf.PI * 2f / 8f + seed * 0.35f;
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            b.Tube(6, 0.24f, 0.030f, PitchBlack, GraniteLo, new[]
            {
                new Vector3(0f, 0.85f, 0f) + dir * 0.14f,
                new Vector3(0f, 0.40f, 0f) + dir * 0.56f,
                new Vector3(0f, 0.12f, 0f) + dir * 1.06f,
                new Vector3(0f, -0.10f, 0f) + dir * 1.50f,
            });
        }

        b.Tube(8, 0.46f, 0.058f, PitchBlack, GraniteMid, new[]
        {
            new Vector3(0f, -0.06f, 0f),
            new Vector3(-0.26f * d, h * 0.20f,  0.08f),
            new Vector3( 0.22f * d, h * 0.42f, -0.10f),
            new Vector3(-0.10f * d, h * 0.64f,  0.06f),
            new Vector3( 0.32f * d, h * 0.82f, -0.06f),
            new Vector3( 0.64f * d, h * 0.98f,  0.02f),
        });

        void Limb(Vector3[] main, float r0, float r1, bool moss, params Vector3[][] twigs)
        {
            b.Tube(6, r0, r1, PitchBlack, GraniteMid, main);
            if (moss && main.Length >= 3)
                b.MossVeil(main[main.Length - 2], 0.65f, 0.15f, GraniteHi, StoneDark);
            for (int i = 0; i < twigs.Length; i++)
                b.Tube(5, r1 * 1.45f, 0.015f, BarkDark, GraniteHi, twigs[i]);
        }

        // Road-facing lantern bough (+X -> lantern hooks at (1.56, 2.58, -0.02) in NoirScenery!)
        Limb(new[]
        {
            new Vector3(0.14f * d, h * 0.46f, -0.06f),
            new Vector3(0.88f,     h * 0.60f, -0.10f),
            new Vector3(1.58f,     h * 0.67f, -0.02f),
            new Vector3(2.02f,     h * 0.78f,  0.08f),
        }, 0.20f, 0.024f, true,
        new[] { new Vector3(1.18f, h * 0.64f, -0.06f), new Vector3(1.42f, h * 0.88f,  0.24f), new Vector3(1.66f, h * 1.04f,  0.34f) },
        new[] { new Vector3(1.58f, h * 0.67f, -0.02f), new Vector3(1.94f, h * 0.62f, -0.34f), new Vector3(2.22f, h * 0.72f, -0.44f) });

        Limb(new[]
        {
            new Vector3(-0.18f * d, h * 0.36f,  0.04f),
            new Vector3(-0.96f,     h * 0.52f, -0.18f),
            new Vector3(-1.58f,     h * 0.70f, -0.08f),
            new Vector3(-2.04f,     h * 0.88f, -0.22f),
        }, 0.20f, 0.024f, true,
        new[] { new Vector3(-0.96f, h * 0.52f, -0.18f), new Vector3(-1.34f, h * 0.74f,  0.24f), new Vector3(-1.62f, h * 0.94f,  0.34f) },
        new[] { new Vector3(-1.58f, h * 0.70f, -0.08f), new Vector3(-1.92f, h * 0.62f, -0.42f), new Vector3(-2.18f, h * 0.70f, -0.52f) },
        new[] { new Vector3(-1.58f, h * 0.70f, -0.08f), new Vector3(-1.64f, h * 0.96f,  0.04f), new Vector3(-1.46f, h * 1.10f,  0.14f) });

        Limb(new[]
        {
            new Vector3(-0.06f * d, h * 0.64f,  0.04f),
            new Vector3(-0.56f * d, h * 0.86f,  0.26f),
            new Vector3(-0.94f * d, h * 1.06f,  0.16f),
            new Vector3(-0.74f * d, h * 1.22f,  0.02f),
        }, 0.14f, 0.020f, true,
        new[] { new Vector3(-0.56f * d, h * 0.86f, 0.26f), new Vector3(-0.32f * d, h * 1.10f, 0.44f), new Vector3(-0.50f * d, h * 1.24f, 0.52f) });

        Limb(new[]
        {
            new Vector3(0.32f * d, h * 0.80f, -0.05f),
            new Vector3(0.10f * d, h * 1.02f, -0.34f),
            new Vector3(-0.18f * d, h * 1.18f, -0.44f),
        }, 0.10f, 0.016f, false,
        new[] { new Vector3(0.56f * d, h * 0.92f, 0.02f), new Vector3(0.96f * d, h * 1.08f, 0.14f), new Vector3(1.16f * d, h * 1.20f, 0.04f) });
    }

    // =========================================================================
    // 1) RUINED GOTHIC CATHEDRAL POINTED STONE ARCHWAY (razor-crisp chiseled ashlar stone!)
    // =========================================================================
    private static void RuinedGothicArchway(Builder b)
    {
        // Stepped weathered dark ashlar foundation slabs
        b.FlatBox(new Vector3(0f, -0.06f, 0f), Quaternion.identity, new Vector3(3.64f, 0.22f, 1.32f), PitchBlack, GraniteLo);
        b.FlatBox(new Vector3(0f,  0.14f, 0f), Quaternion.identity, new Vector3(3.32f, 0.14f, 1.08f), StoneDark, GraniteMid);

        // Twin tall stepped Gothic cathedral stone piers with chiseled ashlar pilasters & sharp capitals
        for (int s = -1; s <= 1; s += 2)
        {
            float px = s * 1.24f;
            b.FlatBox(new Vector3(px, 0.26f, 0f), Quaternion.identity, new Vector3(0.84f, 0.34f, 0.88f), StoneDark, GraniteHi);
            b.FlatBox(new Vector3(px, 0.60f, 0f), Quaternion.identity, new Vector3(0.68f, 2.24f, 0.72f), IronBlack, GraniteMid);
            // Crisp fluted outer buttress pilaster + front carved mullion strip
            b.FlatBox(new Vector3(px + s * 0.42f, 0.26f, 0f), Quaternion.identity, new Vector3(0.30f, 1.85f, 0.50f), PitchBlack, GraniteLo);
            b.FlatBox(new Vector3(px + s * 0.42f, 2.11f, 0f), Quaternion.identity, new Vector3(0.24f, 0.72f, 0.40f), StoneDark, SilverEdge);
            b.PyramidCap(new Vector3(px + s * 0.42f, 2.83f, 0f), 0.24f, 0.40f, 0.38f, GraniteMid, MoonCap);
            // Sharp overhanging Gothic stone impost capital
            b.FlatBox(new Vector3(px, 2.82f, 0f), Quaternion.identity, new Vector3(0.90f, 0.18f, 0.94f), GraniteMid, MoonCap);
        }

        // CHISELED MULTI-VOUSSOIR POINTED GOTHIC ARCH (10 individual crisp angled ashlar arch stones — 100% mirror-symmetric!)
        for (int s = -1; s <= 1; s += 2)
        {
            for (int k = 0; k < 5; k++)
            {
                float u0 = k / 5f, u1 = (k + 1) / 5f;
                // Pointed Gothic arch curve sweeping cleanly from (s*1.22, 2.98) up to apex (0, 4.46)!
                Vector2 P(float u) => new Vector2(s * 1.22f * Mathf.Cos(u * Mathf.PI * 0.5f),
                                                  2.98f + 1.48f * Mathf.Sin(u * Mathf.PI * 0.5f) + u * 0.16f);
                Vector2 a = P(u0), c = P(u1), mid = (a + c) * 0.5f;
                // Always orient tangent left-to-right (tVec.x >= 0) so FlatBox's local +Y always points UP & OUTWARD on BOTH sides!
                Vector2 tVec = (s < 0 ? (c - a) : (a - c)).normalized;
                Vector2 outN = new Vector2(-tVec.y, tVec.x); // guaranteed outward (+Y) normal on both left & right halves
                float segLen = Vector2.Distance(a, c) + 0.06f;
                float ang = Mathf.Atan2(tVec.y, tVec.x) * Mathf.Rad2Deg;
                Color cLo = k % 2 == 0 ? StoneDark : GraniteLo;
                Color cHi = k % 2 == 0 ? GraniteHi : SilverEdge;
                Vector2 basePt = mid - outN * 0.22f;
                b.FlatBox(new Vector3(basePt.x, basePt.y, 0f), Quaternion.Euler(0f, 0f, ang),
                    new Vector3(segLen, 0.44f, 0.66f), cLo, cHi);
            }
        }
        // Prominent carved Gothic Keystone block + jagged broken stone crown parapet + iron roof cross!
        b.FlatBox(new Vector3(0f, 4.30f, 0f), Quaternion.identity, new Vector3(0.42f, 0.62f, 0.78f), GraniteMid, MoonCap);
        b.FlatBox(new Vector3(-0.74f, 4.18f, 0f), Quaternion.identity, new Vector3(0.56f, 0.34f, 0.56f), StoneDark, GraniteHi);
        b.FlatBox(new Vector3( 0.86f, 3.88f, 0f), Quaternion.identity, new Vector3(0.50f, 0.42f, 0.56f), StoneDark, GraniteHi);
        b.FlatBox(new Vector3(0f, 4.92f, 0f), Quaternion.identity, new Vector3(0.08f, 0.68f, 0.08f), IronBlack, MoonCap);
        b.FlatBox(new Vector3(0f, 5.32f, 0f), Quaternion.identity, new Vector3(0.42f, 0.075f, 0.075f), IronBlack, MoonCap);

        // Fallen broken ashlar stone blocks & delicate forged iron hanging lantern suspended right under the arch keystone!
        b.FlatBox(new Vector3(-1.62f, -0.04f, -0.58f), Quaternion.Euler(0f, 24f, 0f), new Vector3(0.58f, 0.32f, 0.46f), StoneDark, GraniteHi);
        b.FlatBox(new Vector3( 1.56f, -0.04f, -0.52f), Quaternion.Euler(0f, -18f, 0f), new Vector3(0.48f, 0.26f, 0.42f), PitchBlack, GraniteMid);
        BuildLanternAt(b, new Vector3(0f, 4.32f, 0f), 0.72f, 0.94f);
    }

    // =========================================================================
    // 2) CHISELED HAUNTED GRAVEYARD HEADSTONE TRIO (razor-sharp faceted stone + iron fence + candles!)
    // =========================================================================
    private static void ChiseledGraveyardCluster(Builder b)
    {
        b.SoftMound(new Vector3(0f, -0.10f, 0.08f), 2.12f, 0.34f, 1.66f, PitchBlack, GraniteLo, 3.1f);

        void CrispHeadstone(Vector3 pos, float yaw, float tiltZ, float w, float h, float d, bool gothicGable)
        {
            Quaternion rot = Quaternion.Euler(0f, yaw, tiltZ);
            b.FlatBox(pos, rot, new Vector3(w * 1.24f, 0.20f, d * 1.48f), PitchBlack, GraniteLo);
            b.FlatBox(pos + rot * new Vector3(0f, 0.18f, 0f), rot, new Vector3(w, h, d), StoneDark, GraniteHi);
            Vector3 topC = pos + rot * new Vector3(0f, 0.18f + h, 0f);
            if (gothicGable)
            {
                // Crisp chiseled triangular gable capstone (flat-faceted — ZERO marshmallow dome!)
                b.WedgeGable(topC, rot, w * 1.06f, 0.56f, d * 1.08f, GraniteLo, MoonCap);
                b.PyramidCap(topC + rot * new Vector3(0f, 0.52f, 0f), 0.18f, 0.18f, 0.34f, GraniteMid, MoonCap);
            }
            else
            {
                // Sharp beveled chamfered Gothic tombstone crown
                b.TaperBlock(topC, rot, w, d, w * 0.58f, d * 0.84f, 0.34f, GraniteLo, SilverEdge);
            }
            // Recessed dark front panel & raised crisp silver stone cross relief
            b.FlatBox(pos + rot * new Vector3(0f, 0.32f, -d * 0.51f), rot, new Vector3(w * 0.68f, h * 0.72f, 0.04f), PitchBlack, StoneDark);
            b.FlatBox(pos + rot * new Vector3(0f, 0.44f, -d * 0.54f), rot, new Vector3(0.085f, h * 0.50f, 0.045f), GraniteHi, MoonCap);
            b.FlatBox(pos + rot * new Vector3(0f, 0.44f + h * 0.32f, -d * 0.54f), rot, new Vector3(w * 0.40f, 0.085f, 0.045f), GraniteHi, MoonCap);
        }

        CrispHeadstone(new Vector3( 0.06f, 0.18f,  0.14f),  -8f, -6f,  0.94f, 2.08f, 0.28f, true);
        CrispHeadstone(new Vector3(-1.10f, 0.14f, -0.18f),  15f, 11f,  0.80f, 1.48f, 0.24f, false);
        CrispHeadstone(new Vector3( 1.14f, 0.12f, -0.22f), -16f, -13f, 0.74f, 1.32f, 0.22f, false);

        // 9 Sharp black wrought-iron cemetery spearhead fence rods arching behind the graves
        for (int i = -4; i <= 4; i++)
        {
            float px = i * 0.40f;
            float pz = 0.72f - Mathf.Abs(i) * 0.08f;
            float tilt = (i % 2 == 0 ? 1f : -1f) * (2.5f + Mathf.Abs(i) * 1.2f);
            float fh = 1.92f - Mathf.Abs(i) * 0.06f;
            Quaternion fr = Quaternion.Euler(0f, 0f, tilt);
            b.FlatBox(new Vector3(px, 0.06f, pz), fr, new Vector3(0.052f, fh, 0.052f), PitchBlack, GraniteHi);
            b.PyramidCap(new Vector3(px, 0.06f, pz) + fr * new Vector3(0f, fh, 0f), 0.14f, 0.14f, 0.30f, GraniteMid, MoonCap);
        }
        b.FlatBox(new Vector3(0f, 0.72f, 0.62f), Quaternion.identity, new Vector3(3.46f, 0.08f, 0.07f), PitchBlack, GraniteMid);
        b.FlatBox(new Vector3(0f, 1.48f, 0.62f), Quaternion.identity, new Vector3(3.46f, 0.08f, 0.07f), PitchBlack, SilverEdge);

        // 6 Crisp flickering stark-white cemetery candles nestled at the tombstone bases
        Vector3[] candles =
        {
            new(-0.84f, 0.16f, -0.54f), new(-0.66f, 0.16f, -0.62f),
            new( 0.02f, 0.18f, -0.44f), new( 0.20f, 0.16f, -0.52f),
            new( 0.90f, 0.14f, -0.56f), new( 1.08f, 0.12f, -0.62f),
        };
        float[] ch = { 0.42f, 0.28f, 0.38f, 0.24f, 0.40f, 0.26f };
        for (int c = 0; c < candles.Length; c++)
        {
            b.FlatBox(candles[c], Quaternion.identity, new Vector3(0.11f, ch[c], 0.11f), SilverEdge, GhostWhite, 0.28f);
            b.PyramidCap(candles[c] + new Vector3(0f, ch[c], 0f), 0.09f, 0.09f, 0.16f, MoonCap, GhostWhite, 1.0f);
        }
    }

    // =========================================================================
    // 3) GRAND VICTORIAN WROUGHT-IRON CEMETERY GATE & CHISELED ASHLAR PIER (NO Play-Doh gargoyle!)
    // =========================================================================
    private static void VictorianCemeteryGate(Builder b)
    {
        // Tall razor-sharp chiseled dark-granite gate pier with classical stepped plinth, recessed panel & sharp Gothic spire finial!
        Vector3 pier = new Vector3(-1.18f, 0f, 0f);
        b.FlatBox(pier + Vector3.down * 0.06f, Quaternion.identity, new Vector3(1.36f, 0.32f, 1.36f), PitchBlack, GraniteLo);
        b.FlatBox(pier + Vector3.up * 0.26f,   Quaternion.identity, new Vector3(1.16f, 0.16f, 1.16f), GraniteMid, SilverEdge);
        b.FlatBox(pier + Vector3.up * 0.42f,   Quaternion.identity, new Vector3(0.98f, 2.48f, 0.98f), StoneDark, GraniteMid);
        // Deep carved dark recessed Gothic vertical panels on front & side faces
        b.FlatBox(pier + new Vector3(0f, 0.68f, -0.50f), Quaternion.identity, new Vector3(0.56f, 1.94f, 0.05f), PitchBlack, StoneDark);
        b.FlatBox(pier + new Vector3(0.50f, 0.68f, 0f),  Quaternion.identity, new Vector3(0.05f, 1.94f, 0.56f), PitchBlack, StoneDark);
        // Sharp stepped overhanging Gothic cornice cap & tall chiseled faceted stone spire finial!
        b.FlatBox(pier + Vector3.up * 2.90f,   Quaternion.identity, new Vector3(1.28f, 0.20f, 1.28f), GraniteMid, MoonCap);
        b.FlatBox(pier + Vector3.up * 3.10f,   Quaternion.identity, new Vector3(0.96f, 0.16f, 0.96f), StoneDark, SilverEdge);
        b.TaperBlock(pier + Vector3.up * 3.26f, Quaternion.identity, 0.72f, 0.72f, 0.42f, 0.42f, 0.36f, GraniteLo, SilverEdge);
        b.PyramidCap(pier + Vector3.up * 3.62f, 0.46f, 0.46f, 0.94f, GraniteMid, MoonCap);

        // Tall sleek black wrought-iron cemetery gate swinging slightly ajar with curved top arch & sharp spearheads!
        Quaternion gateRot = Quaternion.Euler(0f, -22f, 0f);
        Vector3 hinge = new Vector3(-0.66f, 0f, 0f);
        const int pickets = 9;
        float gateW = 2.62f;
        for (int i = 0; i < pickets; i++)
        {
            float u = i / (float)(pickets - 1);
            float lx = 0.14f + u * (gateW - 0.18f);
            float ph = 2.18f + Mathf.Sin(u * Mathf.PI * 0.72f) * 0.82f;
            Vector3 pPos = hinge + gateRot * new Vector3(lx, 0.14f, 0f);
            b.FlatBox(pPos, gateRot, new Vector3(0.052f, ph, 0.052f), PitchBlack, GraniteHi);
            b.PyramidCap(pPos + Vector3.up * ph, 0.14f, 0.14f, 0.32f, GraniteMid, MoonCap);
        }
        var topRail = new Vector3[pickets];
        for (int i = 0; i < pickets; i++)
        {
            float u = i / (float)(pickets - 1);
            float lx = 0.14f + u * (gateW - 0.18f);
            topRail[i] = hinge + gateRot * new Vector3(lx, 2.12f + Mathf.Sin(u * Mathf.PI * 0.72f) * 0.82f, 0f);
        }
        b.Tube(5, 0.055f, 0.055f, PitchBlack, SilverEdge, topRail);
        b.FlatBox(hinge + gateRot * new Vector3(gateW * 0.52f, 0.44f, 0f), gateRot, new Vector3(gateW, 0.11f, 0.08f), PitchBlack, GraniteMid);
        b.FlatBox(hinge + gateRot * new Vector3(gateW * 0.52f, 1.38f, 0f), gateRot, new Vector3(gateW, 0.09f, 0.08f), PitchBlack, GraniteMid);
    }

    // =========================================================================
    // 4) TOWERING CHISELED GOTHIC CEMETERY OBELISK & STEPPED STONE SARCOPHAGUS TOMB!
    // =========================================================================
    private static void GothicObeliskAndTomb(Builder b)
    {
        // Tall razor-sharp faceted 4-sided dark granite Victorian cemetery obelisk (left)
        Vector3 ob = new Vector3(-0.76f, 0f, 0.18f);
        b.FlatBox(ob + Vector3.down * 0.06f, Quaternion.identity, new Vector3(1.56f, 0.28f, 1.56f), PitchBlack, GraniteLo);
        b.FlatBox(ob + Vector3.up * 0.22f,   Quaternion.identity, new Vector3(1.26f, 0.24f, 1.26f), StoneDark, GraniteMid);
        b.FlatBox(ob + Vector3.up * 0.46f,   Quaternion.identity, new Vector3(1.00f, 0.72f, 1.00f), IronBlack, GraniteHi);
        b.FlatBox(ob + Vector3.up * 1.18f,   Quaternion.identity, new Vector3(1.12f, 0.14f, 1.12f), GraniteMid, MoonCap);
        // Sleek tapered 4-sided obelisk shaft + sharp pyramidion point reaching y = 4.92!
        b.TaperBlock(ob + Vector3.up * 1.32f, Quaternion.identity, 0.76f, 0.76f, 0.44f, 0.44f, 3.04f, StoneDark, SilverEdge);
        b.PyramidCap(ob + Vector3.up * 4.36f, 0.44f, 0.44f, 0.62f, GraniteHi, MoonCap);

        // Chiseled Beveled Stone Sarcophagus Tomb & Raised Carved Cross beside it (right)
        Vector3 tb = new Vector3(0.84f, 0f, -0.20f);
        b.FlatBox(tb + Vector3.down * 0.06f, Quaternion.identity, new Vector3(1.74f, 0.24f, 1.24f), PitchBlack, GraniteLo);
        b.FlatBox(tb + Vector3.up * 0.18f,   Quaternion.identity, new Vector3(1.48f, 0.66f, 0.98f), StoneDark, GraniteMid);
        b.TaperBlock(tb + Vector3.up * 0.84f, Quaternion.identity, 1.62f, 1.10f, 1.32f, 0.82f, 0.22f, GraniteMid, MoonCap);
        // Raised chiseled stone Latin cross lying flat atop the sarcophagus lid
        b.FlatBox(tb + new Vector3(0f, 1.06f, 0f), Quaternion.identity, new Vector3(1.02f, 0.07f, 0.16f), SilverEdge, MoonCap);
        b.FlatBox(tb + new Vector3(-0.22f, 1.06f, 0f), Quaternion.identity, new Vector3(0.16f, 0.07f, 0.58f), SilverEdge, MoonCap);

        // Standing sharp stone Gothic Cross behind the sarcophagus + 2 flickering white candles
        Vector3 cr = new Vector3(0.92f, 0f, 0.78f);
        b.FlatBox(cr + Vector3.down * 0.04f, Quaternion.identity, new Vector3(0.84f, 0.24f, 0.66f), PitchBlack, GraniteLo);
        b.FlatBox(cr + Vector3.up * 0.20f,   Quaternion.identity, new Vector3(0.24f, 2.26f, 0.22f), StoneDark, SilverEdge);
        b.FlatBox(cr + Vector3.up * 1.64f,   Quaternion.identity, new Vector3(1.16f, 0.22f, 0.20f), StoneDark, MoonCap);

        b.FlatBox(new Vector3(0.12f, 0.18f, -0.84f), Quaternion.identity, new Vector3(0.11f, 0.36f, 0.11f), SilverEdge, GhostWhite, 0.28f);
        b.PyramidCap(new Vector3(0.12f, 0.54f, -0.84f), 0.09f, 0.09f, 0.15f, MoonCap, GhostWhite, 1.0f);
        b.FlatBox(new Vector3(0.30f, 0.18f, -0.90f), Quaternion.identity, new Vector3(0.10f, 0.24f, 0.10f), SilverEdge, GhostWhite, 0.28f);
        b.PyramidCap(new Vector3(0.30f, 0.42f, -0.90f), 0.08f, 0.08f, 0.13f, MoonCap, GhostWhite, 1.0f);
    }

    // =========================================================================
    // 5) CHISELED CLASSICAL GOTHIC STONE MAUSOLEUM VAULT (sharp flat architectural facets — ZERO toy-box!)
    // =========================================================================
    private static void ChiseledStoneMausoleum(Builder b)
    {
        // Wide stepped chiseled granite foundation & entrance stairs
        b.FlatBox(new Vector3(0f, -0.06f,  0.04f), Quaternion.identity, new Vector3(3.16f, 0.24f, 3.46f), PitchBlack, GraniteLo);
        b.FlatBox(new Vector3(0f,  0.18f, -1.74f), Quaternion.identity, new Vector3(1.74f, 0.16f, 0.48f), GraniteMid, SilverEdge);
        b.FlatBox(new Vector3(0f,  0.02f, -2.02f), Quaternion.identity, new Vector3(2.04f, 0.16f, 0.42f), StoneDark, GraniteHi);

        // Main sharp-faceted dark ashlar mausoleum chamber + crisp stone cornice
        b.FlatBox(new Vector3(0f, 0.18f, 0.10f), Quaternion.identity, new Vector3(2.58f, 2.48f, 2.86f), IronBlack, GraniteMid);
        b.FlatBox(new Vector3(0f, 2.66f, 0.10f), Quaternion.identity, new Vector3(2.86f, 0.18f, 3.16f), GraniteMid, MoonCap);

        // 4 Tall sharp-faceted corner piers with chiseled stone pyramid pinnacles
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                Vector3 bp = new Vector3(sx * 1.32f, 0.18f, 0.10f + sz * 1.40f);
                b.FlatBox(bp, Quaternion.identity, new Vector3(0.46f, 2.52f, 0.46f), StoneDark, GraniteHi);
                b.FlatBox(bp + Vector3.up * 2.52f, Quaternion.identity, new Vector3(0.54f, 0.14f, 0.54f), GraniteMid, MoonCap);
                b.PyramidCap(bp + Vector3.up * 2.66f, 0.42f, 0.42f, 0.82f, GraniteMid, MoonCap);
            }

        // Sharp 45-degree chiseled classical stone gable pediment roof (razor-crisp triangle gable — ZERO messy blocks!)
        b.WedgeGable(new Vector3(0f, 2.84f, 0.10f), Quaternion.identity, 2.74f, 1.38f, 3.06f, IronBlack, GraniteHi);
        // Crisp overhanging silver-trimmed roof fascia slabs on left & right roof slopes
        b.FlatBox(new Vector3(-0.78f, 3.50f, 0.10f), Quaternion.Euler(0f, 0f, 45f),  new Vector3(2.14f, 0.14f, 3.24f), StoneDark, SilverEdge);
        b.FlatBox(new Vector3( 0.78f, 3.50f, 0.10f), Quaternion.Euler(0f, 0f, -45f), new Vector3(2.14f, 0.14f, 3.24f), StoneDark, SilverEdge);
        b.FlatBox(new Vector3(0f, 4.18f, 0.10f), Quaternion.identity, new Vector3(0.22f, 0.22f, 3.28f), GraniteMid, MoonCap);
        // Sharp iron gable cross at front ridge
        b.FlatBox(new Vector3(0f, 4.38f, -1.42f), Quaternion.identity, new Vector3(0.09f, 0.72f, 0.09f), IronBlack, MoonCap);
        b.FlatBox(new Vector3(0f, 4.78f, -1.42f), Quaternion.identity, new Vector3(0.44f, 0.085f, 0.085f), IronBlack, MoonCap);

        // Twin flanking classical square entrance pilasters + recessed cold-lit iron-barred crypt doorway!
        float rz0 = -1.46f;
        for (int s = -1; s <= 1; s += 2)
            b.FlatBox(new Vector3(s * 0.78f, 0.34f, rz0 + 0.04f), Quaternion.identity, new Vector3(0.32f, 2.18f, 0.32f), GraniteLo, SilverEdge);
        b.FlatBox(new Vector3(0f, 2.38f, rz0 + 0.04f), Quaternion.identity, new Vector3(1.92f, 0.24f, 0.36f), GraniteMid, MoonCap);

        // Subtle eerie cold moonlight vault interior behind crisp vertical wrought-iron bars
        b.FlatBox(new Vector3(0f, 0.34f, rz0 + 0.24f), Quaternion.identity, new Vector3(1.24f, 2.02f, 0.10f), SilverEdge, GhostWhite, 0.88f);
        for (int bar = -2; bar <= 2; bar++)
            b.FlatBox(new Vector3(bar * 0.24f, 0.34f, rz0 + 0.06f), Quaternion.identity, new Vector3(0.055f, 2.02f, 0.055f), PitchBlack, GraniteLo);
        b.FlatBox(new Vector3(0f, 1.12f, rz0 + 0.05f), Quaternion.identity, new Vector3(1.26f, 0.08f, 0.06f), PitchBlack, GraniteLo);
        b.FlatBox(new Vector3(0f, 1.74f, rz0 + 0.05f), Quaternion.identity, new Vector3(1.26f, 0.07f, 0.06f), PitchBlack, GraniteLo);
    }

    // =========================================================================
    // 6) HAUNTED CROSSROADS WROUGHT-IRON LAMP-SHRINE & CROOKED SIGNPOST (NO Play-Doh scarecrow!)
    // =========================================================================
    private static void CrossroadsSignpostShrine(Builder b)
    {
        // Crisp stepped chiseled square granite pedestal base
        Vector3 baseP = new Vector3(-0.34f, 0f, 0f);
        b.FlatBox(baseP + Vector3.down * 0.06f, Quaternion.identity, new Vector3(1.24f, 0.26f, 1.24f), PitchBlack, GraniteLo);
        b.FlatBox(baseP + Vector3.up * 0.20f,   Quaternion.identity, new Vector3(0.92f, 0.68f, 0.92f), StoneDark, GraniteMid);
        b.FlatBox(baseP + Vector3.up * 0.88f,   Quaternion.identity, new Vector3(1.06f, 0.14f, 1.06f), GraniteMid, MoonCap);

        // Tall sleek forged-black wrought-iron crossroads post with curved Gothic scroll bracket & spire finial!
        b.FlatBox(baseP + Vector3.up * 1.02f, Quaternion.identity, new Vector3(0.14f, 3.16f, 0.14f), PitchBlack, GraniteHi);
        b.PyramidCap(baseP + Vector3.up * 4.18f, 0.20f, 0.20f, 0.42f, GraniteMid, MoonCap);
        // Horizontal iron crane arm + delicate scrolled under-bracket supporting the swaying lantern at (0.86, 3.16, 0)!
        b.FlatBox(new Vector3(0.34f, 3.58f, 0f), Quaternion.identity, new Vector3(1.36f, 0.09f, 0.09f), PitchBlack, SilverEdge);
        b.Tube(5, 0.042f, 0.028f, PitchBlack, SilverEdge, new[]
        {
            new Vector3(-0.28f, 2.74f, 0f), new Vector3(0.16f, 3.06f, 0f),
            new Vector3( 0.56f, 3.54f, 0f), new Vector3(0.92f, 3.58f, 0f),
        });

        // Two crooked weathered dark-slate haunted cemetery directional signboards nailed at ominous angles!
        b.FlatBox(new Vector3(-0.26f, 2.32f, -0.09f), Quaternion.Euler(0f,  12f,  7f), new Vector3(1.28f, 0.28f, 0.06f), IronBlack, SilverEdge);
        b.FlatBox(new Vector3(-0.38f, 1.88f,  0.09f), Quaternion.Euler(0f, -14f, -8f), new Vector3(1.16f, 0.26f, 0.06f), StoneDark, GraniteHi);
    }

    // =========================================================================
    // 7) CHISELED LOW ASHLAR CEMETERY BOUNDARY WALL & SPIKED WROUGHT-IRON FENCE!
    // =========================================================================
    private static void CemeteryBoundaryWall(Builder b)
    {
        // Crisp chiseled low dark ashlar stone dwarf-wall + silver coping cap
        b.FlatBox(new Vector3(0f, -0.06f, 0f), Quaternion.identity, new Vector3(3.48f, 0.62f, 0.54f), PitchBlack, GraniteMid);
        b.FlatBox(new Vector3(0f,  0.56f, 0f), Quaternion.identity, new Vector3(3.60f, 0.14f, 0.64f), GraniteMid, MoonCap);

        // Twin flanking stepped chiseled stone piers with sharp Gothic pyramid caps
        for (int s = -1; s <= 1; s += 2)
        {
            float px = s * 1.66f;
            b.FlatBox(new Vector3(px, -0.06f, 0f), Quaternion.identity, new Vector3(0.86f, 2.22f, 0.86f), StoneDark, GraniteHi);
            b.FlatBox(new Vector3(px,  2.16f, 0f), Quaternion.identity, new Vector3(1.02f, 0.16f, 1.02f), GraniteMid, MoonCap);
            b.PyramidCap(new Vector3(px, 2.32f, 0f), 0.76f, 0.76f, 0.62f, GraniteMid, MoonCap);
        }

        // 8 Razor-sharp black wrought-iron spearhead cemetery fence pickets + horizontal bars
        for (int i = 0; i < 8; i++)
        {
            float fx = -1.08f + i * 0.308f;
            float fh = 1.68f + (i % 2 == 0 ? 0.18f : 0f);
            b.FlatBox(new Vector3(fx, 0.70f, 0f), Quaternion.identity, new Vector3(0.055f, fh, 0.055f), PitchBlack, GraniteHi);
            b.PyramidCap(new Vector3(fx, 0.70f + fh, 0f), 0.14f, 0.14f, 0.32f, GraniteMid, MoonCap);
        }
        b.FlatBox(new Vector3(0f, 1.04f, 0f), Quaternion.identity, new Vector3(2.58f, 0.08f, 0.08f), PitchBlack, GraniteMid);
        b.FlatBox(new Vector3(0f, 2.18f, 0f), Quaternion.identity, new Vector3(2.58f, 0.09f, 0.08f), PitchBlack, SilverEdge);
    }

    // =========================================================================
    // SHARED HELPER: CRISP FLAT-FACETED HANGING GOTHIC WROUGHT-IRON CAGE LANTERN
    // =========================================================================
    private static void BuildLanternAt(Builder b, Vector3 hook, float chainLen, float scale)
    {
        Vector3 top = hook - new Vector3(0f, chainLen, 0f);
        if (chainLen > 0.05f)
            b.FlatBox(top, Quaternion.identity, new Vector3(0.045f * scale, chainLen, 0.045f * scale), PitchBlack, SilverEdge);

        b.PyramidCap(top - new Vector3(0f, 0.10f * scale, 0f), 0.56f * scale, 0.56f * scale, 0.30f * scale, PitchBlack, SilverEdge);
        b.TaperBlock(top - new Vector3(0f, 0.56f * scale, 0f), Quaternion.identity, 0.28f * scale, 0.28f * scale, 0.38f * scale, 0.38f * scale, 0.46f * scale, MoonCap, GhostWhite, 1.0f);
        b.PyramidCap(top - new Vector3(0f, 0.56f * scale, 0f), 0.38f * scale, 0.38f * scale, -0.22f * scale, PitchBlack, SilverEdge);
        for (int sx = -1; sx <= 1; sx += 2)
            for (int sz = -1; sz <= 1; sz += 2)
                b.FlatBox(top + new Vector3(sx * 0.17f * scale, -0.56f * scale, sz * 0.17f * scale), Quaternion.identity,
                    new Vector3(0.04f * scale, 0.48f * scale, 0.04f * scale), PitchBlack, GraniteHi);
    }

    public static Mesh BuildHangingLantern()
    {
        var b = new Builder(PitchBlack, GhostWhite);
        BuildLanternAt(b, new Vector3(0f, 0.42f, 0f), 0.34f, 1.02f);
        return b.Build("hangingLantern");
    }

    private static void NoirKnoll(Builder b, float seed)
    {
        b.SoftMound(Vector3.zero, 2.90f, 0.78f, 2.60f, PitchBlack, GraniteLo, seed);
    }

    // =========================================================================
    // 5 RAZOR-CRISP CHISELED ROADSIDE MICRO-PROPS (fringe0..4)
    // =========================================================================
    private static void NoirFringe(Builder b, int variant, float seed)
    {
        switch (variant)
        {
            case 0:
                // Chiseled leaning Gothic tombstone + glowing white taper candle
                {
                    Quaternion tilt = Quaternion.Euler(0f, 0f, -8f);
                    b.FlatBox(new Vector3(0f, -0.04f, 0f), Quaternion.identity, new Vector3(0.90f, 0.16f, 0.50f), PitchBlack, GraniteLo);
                    b.FlatBox(new Vector3(0f,  0.10f, 0f), tilt, new Vector3(0.64f, 0.98f, 0.20f), StoneDark, SilverEdge);
                    b.WedgeGable(new Vector3(0.14f, 1.06f, 0f), tilt, 0.68f, 0.28f, 0.22f, GraniteMid, MoonCap);
                    b.FlatBox(new Vector3(0.06f, 0.38f, -0.11f), tilt, new Vector3(0.065f, 0.46f, 0.04f), PitchBlack, StoneDark);
                    b.FlatBox(new Vector3(0.10f, 0.68f, -0.11f), tilt, new Vector3(0.30f, 0.065f, 0.04f), PitchBlack, StoneDark);
                    b.FlatBox(new Vector3(-0.32f, 0.08f, -0.22f), Quaternion.identity, new Vector3(0.09f, 0.28f, 0.09f), SilverEdge, GhostWhite, 0.26f);
                    b.PyramidCap(new Vector3(-0.32f, 0.36f, -0.22f), 0.08f, 0.08f, 0.14f, MoonCap, GhostWhite, 1.0f);
                }
                break;

            case 1:
                // Twin spiked forged-iron graveyard bollards linked by sagging chain
                for (int s = -1; s <= 1; s += 2)
                {
                    b.FlatBox(new Vector3(s * 0.64f, -0.04f, 0f), Quaternion.identity, new Vector3(0.24f, 0.16f, 0.24f), PitchBlack, GraniteMid);
                    b.FlatBox(new Vector3(s * 0.64f,  0.12f, 0f), Quaternion.identity, new Vector3(0.14f, 0.80f, 0.14f), IronBlack, SilverEdge);
                    b.PyramidCap(new Vector3(s * 0.64f, 0.92f, 0f), 0.20f, 0.20f, 0.26f, GraniteMid, MoonCap);
                }
                b.Tube(5, 0.036f, 0.036f, PitchBlack, SilverEdge, new[]
                {
                    new Vector3(-0.60f, 0.78f, 0f), new Vector3(-0.28f, 0.54f, 0f),
                    new Vector3( 0.00f, 0.46f, 0f), new Vector3( 0.28f, 0.54f, 0f), new Vector3( 0.60f, 0.78f, 0f),
                });
                break;

            case 2:
                // Crisp cluster of 5 white votive candles on chiseled stone slab
                b.FlatBox(new Vector3(0f, -0.04f, 0f), Quaternion.identity, new Vector3(0.88f, 0.12f, 0.58f), PitchBlack, GraniteMid);
                float[] cx = { -0.24f, -0.09f, 0.06f, 0.22f, 0.02f };
                float[] cz = { -0.08f,  0.10f, -0.06f, 0.06f, 0.14f };
                float[] ch = {  0.34f,  0.52f,  0.40f, 0.26f, 0.22f };
                for (int i = 0; i < 5; i++)
                {
                    b.FlatBox(new Vector3(cx[i], 0.08f, cz[i]), Quaternion.identity, new Vector3(0.10f, ch[i], 0.10f), SilverEdge, GhostWhite, 0.26f);
                    b.PyramidCap(new Vector3(cx[i], 0.08f + ch[i], cz[i]), 0.085f, 0.085f, 0.14f, MoonCap, GhostWhite, 1.0f);
                }
                break;

            case 3:
                // Crooked wrought-iron grave stake holding a small glowing white iron lantern
                b.Tube(5, 0.052f, 0.030f, PitchBlack, SilverEdge, new[]
                {
                    new Vector3(0f, -0.04f, 0f), new Vector3(-0.04f, 0.84f, 0f),
                    new Vector3(0.06f, 1.32f, 0f), new Vector3(0.32f, 1.36f, 0f), new Vector3(0.32f, 1.24f, 0f)
                });
                BuildLanternAt(b, new Vector3(0.32f, 1.24f, 0f), 0.06f, 0.66f);
                break;

            default:
                // Crisp chiseled stone Gothic Cross on stepped plinth
                {
                    Quaternion tilt = Quaternion.Euler(0f, 0f, 7f);
                    b.FlatBox(new Vector3(0f, -0.04f, 0f), Quaternion.identity, new Vector3(0.84f, 0.20f, 0.62f), PitchBlack, GraniteLo);
                    b.FlatBox(new Vector3(0f,  0.14f, 0f), tilt, new Vector3(0.22f, 1.36f, 0.18f), StoneDark, MoonCap);
                    b.FlatBox(new Vector3(-0.12f, 0.98f, 0f), tilt, new Vector3(0.84f, 0.18f, 0.16f), StoneDark, MoonCap);
                }
                break;
        }
    }

    // =========================================================================
    // CRISP FLAT-FACETED ARCHITECTURAL + SMOOTH ORGANIC MESH BUILDER
    // (Every flat architectural quad uses UNSHARED vertices so RecalculateNormals() keeps razor-crisp 90° edges!)
    // =========================================================================
    internal sealed class Builder
    {
        private readonly List<Vector3> v = new List<Vector3>(256);
        private readonly List<Color?> fixedColor = new List<Color?>(256);
        private readonly List<float> glows = new List<float>(256);
        private readonly List<int> t = new List<int>(512);
        private readonly Color low, high;

        public Builder(Color low, Color high) { this.low = low; this.high = high; }

        public int Add(Vector3 p, Color? col = null, float glow = 0f)
        {
            v.Add(p); fixedColor.Add(col); glows.Add(glow);
            return v.Count - 1;
        }

        public void Tri(int a, int b, int c) { t.Add(a); t.Add(b); t.Add(c); }
        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        /// <summary>Unshared-vertex outward-facing flat quad (preserves razor-sharp chiseled architectural edges!).</summary>
        public void FlatQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color cBot, Color cTop, float glow = 0f)
        {
            int ia = Add(a, cBot, glow), ib = Add(b, cTop, glow), ic = Add(c, cTop, glow), id = Add(d, cBot, glow);
            Quad(ia, ib, ic, id);
        }

        public void FlatTri(Vector3 a, Vector3 b, Vector3 c, Color c0, Color c1, Color c2, float glow = 0f)
        {
            Tri(Add(a, c0, glow), Add(b, c1, glow), Add(c, c2, glow));
        }

        /// <summary>Chiseled flat-faceted oriented box (20 unshared vertices -> crisp 90-degree Gothic stonework!).</summary>
        public void FlatBox(Vector3 baseCenter, Quaternion rot, Vector3 size, Color cLo, Color cHi, float glow = 0f)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => baseCenter + rot * new Vector3(x * h.x, y * size.y, z * h.z);
            Vector3 b0 = P(-1, 0, -1), b1 = P( 1, 0, -1), b2 = P( 1, 0,  1), b3 = P(-1, 0,  1);
            Vector3 t0 = P(-1, 1, -1), t1 = P( 1, 1, -1), t2 = P( 1, 1,  1), t3 = P(-1, 1,  1);
            FlatQuad(b0, t0, t1, b1, cLo, cHi, glow); // front (-Z)
            FlatQuad(b1, t1, t2, b2, cLo, cHi, glow); // right (+X)
            FlatQuad(b2, t2, t3, b3, cLo, cHi, glow); // back  (+Z)
            FlatQuad(b3, t3, t0, b0, cLo, cHi, glow); // left  (-X)
            FlatQuad(t0, t3, t2, t1, cHi, cHi, glow); // top   (+Y)
        }

        /// <summary>Chiseled flat-faceted tapering stone shaft / bevel cap (obelisk shafts, chamfered lids!).</summary>
        public void TaperBlock(Vector3 baseCenter, Quaternion rot, float wBot, float dBot, float wTop, float dTop, float h, Color cLo, Color cHi, float glow = 0f)
        {
            Vector3 P(float x, float y, float z, float w, float d) => baseCenter + rot * new Vector3(x * w * 0.5f, y, z * d * 0.5f);
            Vector3 b0 = P(-1, 0, -1, wBot, dBot), b1 = P( 1, 0, -1, wBot, dBot), b2 = P( 1, 0,  1, wBot, dBot), b3 = P(-1, 0,  1, wBot, dBot);
            Vector3 t0 = P(-1, h, -1, wTop, dTop), t1 = P( 1, h, -1, wTop, dTop), t2 = P( 1, h,  1, wTop, dTop), t3 = P(-1, h,  1, wTop, dTop);
            FlatQuad(b0, t0, t1, b1, cLo, cHi, glow);
            FlatQuad(b1, t1, t2, b2, cLo, cHi, glow);
            FlatQuad(b2, t2, t3, b3, cLo, cHi, glow);
            FlatQuad(b3, t3, t0, b0, cLo, cHi, glow);
            FlatQuad(t0, t3, t2, t1, cHi, cHi, glow);
        }

        /// <summary>Razor-sharp 4-sided chiseled stone pyramid finial / obelisk tip / iron spearhead!</summary>
        public void PyramidCap(Vector3 baseCenter, float w, float d, float h, Color cLo, Color cHi, float glow = 0f)
        {
            float hw = w * 0.5f, hd = d * 0.5f;
            Vector3 b0 = baseCenter + new Vector3(-hw, 0, -hd);
            Vector3 b1 = baseCenter + new Vector3( hw, 0, -hd);
            Vector3 b2 = baseCenter + new Vector3( hw, 0,  hd);
            Vector3 b3 = baseCenter + new Vector3(-hw, 0,  hd);
            Vector3 apex = baseCenter + new Vector3(0, h, 0);
            if (h >= 0f)
            {
                FlatTri(b0, apex, b1, cLo, cHi, cLo, glow);
                FlatTri(b1, apex, b2, cLo, cHi, cLo, glow);
                FlatTri(b2, apex, b3, cLo, cHi, cLo, glow);
                FlatTri(b3, apex, b0, cLo, cHi, cLo, glow);
            }
            else
            {
                FlatTri(b1, apex, b0, cLo, cHi, cLo, glow);
                FlatTri(b2, apex, b1, cLo, cHi, cLo, glow);
                FlatTri(b3, apex, b2, cLo, cHi, cLo, glow);
                FlatTri(b0, apex, b3, cLo, cHi, cLo, glow);
            }
        }

        /// <summary>Razor-sharp triangular Gothic roof pediment / gable prism (ridge along Z!).</summary>
        public void WedgeGable(Vector3 baseCenter, Quaternion rot, float w, float h, float d, Color cLo, Color cHi, float glow = 0f)
        {
            float hw = w * 0.5f, hd = d * 0.5f;
            Vector3 P(float x, float y, float z) => baseCenter + rot * new Vector3(x, y, z);
            Vector3 fl = P(-hw, 0, -hd), fr = P(hw, 0, -hd), ft = P(0, h, -hd);
            Vector3 bl = P(-hw, 0,  hd), br = P(hw, 0,  hd), bt = P(0, h,  hd);
            FlatTri(fl, ft, fr, cLo, cHi, cLo, glow); // front triangle (-Z)
            FlatTri(br, bt, bl, cLo, cHi, cLo, glow); // back  triangle (+Z)
            FlatQuad(bl, bt, ft, fl, cLo, cHi, glow); // left  slope
            FlatQuad(fr, ft, bt, br, cLo, cHi, glow); // right slope
        }

        public void ConnectRings(int[] r0, int[] r1)
        {
            int n = r0.Length;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Quad(r0[i], r1[i], r1[j], r0[j]);
            }
        }

        public void MossVeil(Vector3 top, float length, float halfW, Color cTop, Color cBot)
        {
            int a = Add(top + new Vector3(-halfW, 0f, 0f), cTop, 0.04f);
            int b = Add(top + new Vector3( halfW, 0f, 0f), cTop, 0.04f);
            int c = Add(top + new Vector3( halfW * 0.40f, -length * 0.58f, -0.04f), cBot, 0.01f);
            int d = Add(top + new Vector3(-halfW * 0.40f, -length * 0.58f,  0.04f), cBot, 0.01f);
            int tip = Add(top + new Vector3(0f, -length, 0f), cBot, 0.0f);
            Quad(a, b, c, d); Quad(d, c, b, a);
            Tri(d, c, tip); Tri(c, d, tip);
        }

        public void SoftMound(Vector3 center, float rx, float ry, float rz, Color cLo, Color cHi, float seed)
        {
            const int sides = 14, stacks = 4;
            var rings = new int[stacks][];
            for (int st = 0; st < stacks; st++)
            {
                float k = st / (float)stacks;
                float rScale = Mathf.Cos(k * Mathf.PI * 0.48f);
                float y = center.y + Mathf.Sin(k * Mathf.PI * 0.5f) * ry;
                rings[st] = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    float wob = 1f + 0.10f * Mathf.Sin(a * 3f + seed) + 0.06f * Mathf.Cos(a * 5f - seed);
                    Vector3 p = new Vector3(center.x + Mathf.Cos(a) * rx * rScale * wob, y, center.z + Mathf.Sin(a) * rz * rScale * wob);
                    rings[st][s] = Add(p, Color.Lerp(cLo, cHi, k), 0f);
                }
            }
            int top = Add(new Vector3(center.x, center.y + ry, center.z), cHi, 0f);
            for (int st = 0; st < stacks - 1; st++) ConnectRings(rings[st], rings[st + 1]);
            for (int s = 0; s < sides; s++) Tri(rings[stacks - 1][s], top, rings[stacks - 1][(s + 1) % sides]);
        }

        public void Tube(int sides, float r0, float r1, Color c0, Color c1, Vector3[] pts, float glow = 0f)
        {
            var rings = new int[pts.Length][];
            for (int i = 0; i < pts.Length; i++)
            {
                float k = i / (float)Mathf.Max(1, pts.Length - 1);
                float rad = Mathf.Lerp(r0, r1, k);
                Color col = Color.Lerp(c0, c1, k);
                Vector3 fwd = i == 0 ? (pts[1] - pts[0]) : (i == pts.Length - 1 ? (pts[i] - pts[i - 1]) : (pts[i + 1] - pts[i - 1]));
                if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.up;
                fwd.Normalize();
                Vector3 up = Mathf.Abs(Vector3.Dot(fwd, Vector3.up)) > 0.92f ? Vector3.forward : Vector3.up;
                Vector3 right = Vector3.Cross(up, fwd).normalized;
                up = Vector3.Cross(fwd, right).normalized;
                rings[i] = new int[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides;
                    rings[i][s] = Add(pts[i] + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * rad, col, glow);
                }
            }
            for (int i = 0; i < pts.Length - 1; i++)
                ConnectRings(rings[i + 1], rings[i]);
        }

        public Mesh Build(string name)
        {
            float minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < v.Count; i++) { if (v[i].y < minY) minY = v[i].y; if (v[i].y > maxY) maxY = v[i].y; }
            var colors = new Color[v.Count];
            for (int i = 0; i < v.Count; i++)
            {
                float k = Mathf.Clamp01((v[i].y - minY) / Mathf.Max(0.01f, maxY - minY));
                Color c = fixedColor[i] ?? Color.Lerp(low, high, Mathf.SmoothStep(0f, 1f, k));
                c.a = glows[i];
                colors[i] = c;
            }
            var mesh = new Mesh { name = "Noir " + name, vertices = v.ToArray(), colors = colors, triangles = t.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
