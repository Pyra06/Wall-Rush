using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One tile in the shop's theme scroll list. The GameObject NAME must equal the Theme.themeID
/// in ThemeManager.themes (e.g. "Theme (3)", "RandomTheme").
/// </summary>
public class ThemeItem : MonoBehaviour
{
    [HideInInspector]
    public string themeID;
    public Image visibleImage;   // shown when unlocked
    public Image selectedImage;  // highlight border when this tile is the clicked one
    public Image transImage;     // "locked" overlay

    private ShopManager shopManager;

    void Awake()
    {
        themeID = transform.name;
        shopManager = GetComponentInParent<ShopManager>(true);
        if (shopManager == null) shopManager = FindAnyObjectByType<ShopManager>(FindObjectsInactive.Include);
    }

    public void OnThemeItemClicked()
    {
        if (shopManager != null) shopManager.UpdatePreviewAndButtons(this);
    }
}
