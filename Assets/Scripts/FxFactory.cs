using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Builds the small textures, sprites and meshes used by GameJuice / GameHud in code, so the
/// effects need no extra art, no scene wiring and add almost nothing to the APK.
/// </summary>
public static class FxFactory
{
    // ---------- Easing ----------
    public static float OutCubic(float t) { t = 1f - Mathf.Clamp01(t); return 1f - t * t * t; }
    public static float InCubic(float t) { t = Mathf.Clamp01(t); return t * t * t; }
    public static float OutBack(float t, float overshoot = 1.5f)
    {
        t = Mathf.Clamp01(t) - 1f;
        return 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
    }

    // ---------- Textures / sprites ----------
    public static Texture2D SoftDot(int size = 64)
    {
        return Paint(size, r => { float a = Mathf.Clamp01(1f - r); return a * a; });
    }

    public static Texture2D Ring(int size = 128)
    {
        return Paint(size, r => Mathf.Clamp01(1f - Mathf.Abs(r - 0.92f) / 0.06f));
    }

    private static Texture2D Paint(int size, System.Func<float, float> alphaByRadius)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[size * size];
        float half = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = new Vector2((x - half) / half, (y - half) / half).magnitude;
                px[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alphaByRadius(r)) * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }

    /// <summary>White 9-sliced pill/rounded rectangle.</summary>
    public static Sprite RoundedSprite()
    {
        const int size = 64;
        const float radius = 31f;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[size * size];
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float a = Mathf.Clamp01(radius + 0.5f - new Vector2(x - c, y - c).magnitude);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, Vector4.one * 31f);
    }

    public static Sprite ToSprite(Texture2D tex)
    {
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f, 100f);
    }

    // ---------- Meshes ----------
    public static Mesh Boxes(string name, params Bounds[] boxes)
    {
        var verts = new Vector3[boxes.Length * 8];
        var tris = new int[boxes.Length * 36];
        int[] cube = { 0,2,1, 1,2,3, 4,5,6, 5,7,6, 0,1,4, 1,5,4, 2,6,3, 3,6,7, 0,4,2, 2,4,6, 1,3,5, 3,7,5 };
        for (int b = 0; b < boxes.Length; b++)
        {
            Vector3 min = boxes[b].min, max = boxes[b].max;
            for (int i = 0; i < 8; i++)
                verts[b * 8 + i] = new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
            for (int i = 0; i < 36; i++) tris[b * 36 + i] = cube[i] + b * 8;
        }
        var mesh = new Mesh { name = name, vertices = verts, triangles = tris };
        mesh.RecalculateBounds();
        return mesh;
    }

    // ---------- UI ----------
    public static RectTransform UiRect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.gameObject.layer = parent.gameObject.layer;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static Image UiImage(RectTransform rt, Sprite sprite, Color color, float cornerRadius = 0f)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        if (cornerRadius > 0f)
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 31f / cornerRadius; // RoundedSprite has a 31 px border
        }
        return img;
    }

    public static TextMeshProUGUI UiText(RectTransform rt, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align)
    {
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        return t;
    }
}
