using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopManager : MonoBehaviour
{
    public Image previewImage;
    public TextMeshProUGUI diamondText;

    [Header("Button Holder")]
    public Button buyButton;
    public Button selectButton;
    public Button selectedButton;

    [Header("Economy")]
    [SerializeField] private int themeCost = 1000;

    private int EffectiveThemeCost => DevTools.EffectiveCost(themeCost);

    /// <summary>Live-refreshes Store UI when WallRush Dev Tools modifies diamonds, unlocks or test pricing.</summary>
    public void RefreshFromDevTools()
    {
        if (diamondText != null) diamondText.text = PlayerPrefs.GetInt("StarCount", 0).ToString();
        if (themeManager != null) themeManager.LoadThemeUnlockStates();
        UpdateButtons();
        InitializeShop();
        StartCoroutine(ForceRefreshLayout());
    }

    private ThemeManager themeManager;
    private string selectedThemeID;
    private string currentClickedID = "";

    private readonly Dictionary<string, ThemeItem> themeItems = new Dictionary<string, ThemeItem>();

    public Image[] tileBorders;
    public Sprite[] tileBorderImages;

    public ScrollRect scrollRect;

    private bool storeSized;
    private bool previewsApplied;
    private Coroutine smoothScrollRoutine;

    void OnEnable()
    {
        themeManager = ThemeManager.Instance;
        themeManager.LoadThemeUnlockStates();
        selectedThemeID = themeManager.activeThemeID;
        diamondText.text = PlayerPrefs.GetInt("StarCount", 0).ToString();

        EnsureStoreLayout();
        ApplyPreviewImages();

        ThemeItem activeThemeItem = FindThemeItem(themeManager.activeThemeID);
        UpdatePreviewAndButtons(activeThemeItem);
        StartCoroutine(ForceRefreshLayout());
    }

    void OnDisable()
    {
        if (smoothScrollRoutine != null)
        {
            StopCoroutine(smoothScrollRoutine);
            smoothScrollRoutine = null;
        }
    }

    /// <summary>Expands the native Themes Store card slightly so previews &amp; tiles breathe comfortably.</summary>
    private void EnsureStoreLayout()
    {
        if (storeSized) return;
        storeSized = true;

        Transform mainBg = transform.Find("MainBackground");
        Transform innerBg = mainBg != null ? mainBg.Find("Background") : null;
        Transform shopTitleTr = innerBg != null ? innerBg.Find("ShopTitle") : null;
        Transform holderTr = innerBg != null ? innerBg.Find("Holder") : null;
        Transform closeTr = innerBg != null ? innerBg.Find("Close") : null;

        if (mainBg != null && mainBg.TryGetComponent<RectTransform>(out var mainRt))
        {
            mainRt.sizeDelta = new Vector2(1100f, 1920f);
            mainRt.anchoredPosition = new Vector2(0f, 16f);
        }
        if (innerBg != null && innerBg.TryGetComponent<RectTransform>(out var innerRt))
        {
            innerRt.sizeDelta = new Vector2(990f, 1550f);
            innerRt.anchoredPosition = new Vector2(0f, 38f);
        }
        if (shopTitleTr != null && shopTitleTr.TryGetComponent<RectTransform>(out var titleRt))
        {
            titleRt.anchoredPosition = new Vector2(495f, 148f);
        }
        if (closeTr != null && closeTr.TryGetComponent<RectTransform>(out var closeRt))
        {
            closeRt.sizeDelta = new Vector2(148f, 148f);
            closeRt.anchoredPosition = new Vector2(0f, -32f);
        }

        if (holderTr != null && holderTr.TryGetComponent<RectTransform>(out var holderRt))
        {
            holderRt.sizeDelta = new Vector2(890f, 1515f);
            if (holderTr.TryGetComponent<VerticalLayoutGroup>(out var vlg))
            {
                vlg.padding = new RectOffset(0, 0, 28, 28);
                vlg.spacing = 26f;
            }
            if (holderTr.TryGetComponent<ContentSizeFitter>(out var csf))
            {
                csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            }
        }

        if (previewImage != null)
            previewImage.rectTransform.sizeDelta = new Vector2(872f, 514f);

        if (buyButton != null && buyButton.transform.parent != null && buyButton.transform.parent.TryGetComponent<RectTransform>(out var btnHolderRt))
        {
            btnHolderRt.sizeDelta = new Vector2(582f, 178f);
            buyButton.GetComponent<RectTransform>().sizeDelta = new Vector2(582f, 178f);
            if (selectButton != null) selectButton.GetComponent<RectTransform>().sizeDelta = new Vector2(496f, 178f);
            if (selectedButton != null) selectedButton.GetComponent<RectTransform>().sizeDelta = new Vector2(496f, 178f);
        }

        Transform itemsTr = holderTr != null ? holderTr.Find("Items") : null;
        if (itemsTr != null && itemsTr.TryGetComponent<RectTransform>(out var itemsRt))
            itemsRt.sizeDelta = new Vector2(872f, 520f);

        if (scrollRect != null && scrollRect.content != null)
        {
            if (scrollRect.content.TryGetComponent<GridLayoutGroup>(out var glg))
            {
                glg.cellSize = new Vector2(414f, 242f);
                glg.spacing = new Vector2(26f, 26f);
            }
            FindThemeItem(null);
            foreach (ThemeItem ti in themeItems.Values)
                if (ti.selectedImage != null)
                    ti.selectedImage.rectTransform.sizeDelta = new Vector2(414f, 243f);
        }
    }

    /// <summary>Tiles in the scene share one blank picture. Use Resources/ShopPreviews/&lt;themeID&gt; where it exists; locked tiles show it darkened.</summary>
    private void ApplyPreviewImages()
    {
        if (previewsApplied) return;
        previewsApplied = true;

        FindThemeItem(null);
        foreach (ThemeItem item in themeItems.Values)
        {
            Sprite preview = Resources.Load<Sprite>("ShopPreviews/" + item.themeID);
            if (preview == null) continue;
            if (item.visibleImage != null) item.visibleImage.sprite = preview;
            if (item.transImage != null)
            {
                item.transImage.sprite = preview;
                item.transImage.color = new Color(0.3f, 0.3f, 0.38f, 1f);
            }
        }
    }

    private IEnumerator ForceRefreshLayout()
    {
        yield return null;
        if (diamondText != null && diamondText.rectTransform.parent != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(diamondText.rectTransform.parent.GetComponent<RectTransform>());
        if (previewImage != null && previewImage.transform.parent != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(previewImage.transform.parent.GetComponent<RectTransform>());
    }

    private ThemeItem FindThemeItem(string themeID)
    {
        if (themeItems.Count == 0)
        {
            foreach (ThemeItem item in GetComponentsInChildren<ThemeItem>(true))
            {
                item.themeID = item.transform.name;
                themeItems[item.themeID] = item;
            }
        }
        return themeID != null && themeItems.TryGetValue(themeID, out ThemeItem found) ? found : null;
    }

    private void UpdateButtons()
    {
        Theme selectedTheme = themeManager.themes.Find(t => t.themeID == selectedThemeID);
        if (selectedTheme == null) return;

        bool isUnlocked = selectedTheme.isUnlocked;
        bool isActive = (themeManager.activeThemeID == selectedThemeID);
        int stars = PlayerPrefs.GetInt("StarCount", 0);

        buyButton.gameObject.SetActive(!isUnlocked);
        buyButton.interactable = stars >= EffectiveThemeCost;
        selectButton.gameObject.SetActive(isUnlocked && !isActive);
        selectedButton.gameObject.SetActive(isUnlocked && isActive);

        int index = !isUnlocked ? 0 : !isActive ? 1 : 2;
        Sprite border = tileBorderImages[index];

        foreach (Image img in tileBorders)
            if (img != null) img.sprite = border;

        FindThemeItem(null);
        foreach (ThemeItem item in themeItems.Values)
            if (item.selectedImage != null) item.selectedImage.sprite = border;
    }

    public void UpdatePreviewAndButtons(ThemeItem themeItem)
    {
        if (themeItem == null) return;

        SnapToSelectedItem(themeItem.transform);

        currentClickedID = themeItem.themeID;
        if (themeItem.visibleImage != null)
            previewImage.sprite = themeItem.visibleImage.sprite;

        selectedThemeID = themeItem.themeID;

        UpdateButtons();
        InitializeShop();
    }

    private void InitializeShop()
    {
        foreach (Theme theme in themeManager.themes)
        {
            bool isUnlocked = theme.isUnlocked;
            bool isActive = (themeManager.activeThemeID == theme.themeID);
            UpdateThemeItemVisuals(theme.themeID, isUnlocked, isActive);
        }
    }

    private void UpdateThemeItemVisuals(string themeID, bool isUnlocked, bool isActive)
    {
        ThemeItem selectedItem = FindThemeItem(themeID);
        if (selectedItem == null) return;

        selectedItem.visibleImage.gameObject.SetActive(isUnlocked);
        selectedItem.transImage.gameObject.SetActive(!isUnlocked);
        selectedItem.selectedImage.gameObject.SetActive(currentClickedID == themeID);
    }

    public void BuyTheme()
    {
        if (selectedThemeID == null) return;

        int stars = PlayerPrefs.GetInt("StarCount", 0);
        int cost = EffectiveThemeCost;
        if (stars >= cost)
        {
            themeManager.UnlockTheme(selectedThemeID);
            PlayerPrefs.SetInt("StarCount", stars - cost);
            PlayerPrefs.Save();
            diamondText.text = PlayerPrefs.GetInt("StarCount", 0).ToString();
            SelectTheme();
        }
    }

    public void SelectTheme()
    {
        if (selectedThemeID == null) return;

        themeManager.activeThemeID = selectedThemeID;
        _ = themeManager.SetActiveTheme(true);

        ThemeItem activeThemeItem = FindThemeItem(selectedThemeID);
        UpdatePreviewAndButtons(activeThemeItem);
    }

    public void SnapToSelectedItem(Transform selectedItem)
    {
        if (scrollRect == null || scrollRect.content == null || selectedItem == null) return;
        RectTransform itemRect = selectedItem.GetComponent<RectTransform>();
        RectTransform contentPanel = scrollRect.content;
        RectTransform vpRect = scrollRect.viewport != null ? scrollRect.viewport : scrollRect.GetComponent<RectTransform>();

        LayoutRebuilder.ForceRebuildLayoutImmediate(contentPanel);
        float scrollable = contentPanel.rect.width - vpRect.rect.width;
        if (scrollable <= 1f) return;

        float itemCenter = itemRect.anchoredPosition.x + itemRect.rect.width * (0.5f - itemRect.pivot.x);
        float targetOffset = Mathf.Clamp(itemCenter - vpRect.rect.width * 0.5f, 0f, scrollable);
        float normalizedPosition = targetOffset / scrollable;

        if (smoothScrollRoutine != null) StopCoroutine(smoothScrollRoutine);
        smoothScrollRoutine = StartCoroutine(SmoothScrollTo(normalizedPosition));
    }

    private IEnumerator SmoothScrollTo(float targetPosition)
    {
        float elapsedTime = 0f;
        const float duration = 0.28f;
        float startPosition = scrollRect.horizontalNormalizedPosition;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            scrollRect.horizontalNormalizedPosition = Mathf.Lerp(startPosition, targetPosition, FxFactory.OutCubic(elapsedTime / duration));
            yield return null;
        }

        scrollRect.horizontalNormalizedPosition = targetPosition;
        smoothScrollRoutine = null;
    }
}
