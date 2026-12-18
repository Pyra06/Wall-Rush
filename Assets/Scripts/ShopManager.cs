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
    [Tooltip("TODO(balance): diamonds needed to unlock a theme. Placeholder value.")]
    [SerializeField] private int themeCost = 1000; // balance: a RUSH pays up to 28 diamonds, walls ~1 per 5

    private ThemeManager themeManager;
    private string selectedThemeID;
    string currentClickedID = "";

    // themeID -> ThemeItem, built once (was a full-scene FindObjectsOfType per theme per click)
    private readonly Dictionary<string, ThemeItem> themeItems = new Dictionary<string, ThemeItem>();

    /*    public Image mainBackground;
        public Sprite[] backgroundImages;*/

    public Image[] tileBorders;
    public Sprite[] tileBorderImages;

    public ScrollRect scrollRect;

    void OnEnable()
    {
        themeManager = ThemeManager.Instance;
        themeManager.LoadThemeUnlockStates();
        selectedThemeID = themeManager.activeThemeID;
        diamondText.text = PlayerPrefs.GetInt("StarCount", 0).ToString();

        ApplyPreviewImages();

        Theme activeTheme = themeManager.themes.Find(t => t.themeID == selectedThemeID);
        ThemeItem activeThemeItem = activeTheme != null ? FindThemeItem(activeTheme.themeID) : null;

        UpdatePreviewAndButtons(activeThemeItem);
        StartCoroutine(ForceRefreshLayout());
    }

    private bool previewsApplied;

    /// <summary>Tiles in the scene share one blank picture. Use Resources/ShopPreviews/&lt;themeID&gt; where it exists; locked tiles show it darkened.</summary>
    private void ApplyPreviewImages()
    {
        if (previewsApplied) return;
        previewsApplied = true;

        FindThemeItem(null); // ensure cache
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
        yield return null; // Wait one frame

        LayoutRebuilder.ForceRebuildLayoutImmediate(diamondText.rectTransform.parent.GetComponent<RectTransform>());
    }


    private ThemeItem FindThemeItem(string themeID)
    {
        if (themeItems.Count == 0)
        {
            foreach (ThemeItem item in GetComponentsInChildren<ThemeItem>(true))
            {
                // ThemeItem.Awake sets themeID = GameObject name (the serialized themeID values are stale)
                item.themeID = item.transform.name;
                themeItems[item.themeID] = item;
            }
        }

        return themeID != null && themeItems.TryGetValue(themeID, out ThemeItem found) ? found : null;
    }

    private void UpdateButtons()
    {
        Theme selectedTheme = themeManager.themes.Find(t => t.themeID == selectedThemeID);

        if (selectedTheme != null)
        {
            bool isUnlocked = selectedTheme.isUnlocked;
            bool isActive = (themeManager.activeThemeID == selectedThemeID);

            Debug.Log(isUnlocked + "and" + isActive);

            buyButton.gameObject.SetActive(!isUnlocked);
            selectButton.gameObject.SetActive(isUnlocked && !isActive); 
            selectedButton.gameObject.SetActive(isUnlocked && isActive);

            int index = 0;
            if (buyButton.gameObject.activeSelf == true)
            {
                index = 0;
            }
            else if (selectButton.gameObject.activeSelf == true)
            {
                index = 1;
            }
            else
            {
                index = 2;
            }

            //mainBackground.sprite = backgroundImages[index];
            // tileBorders in the scene only lists Theme 1-7 + Random, so also update every ThemeItem's
            // "Selected" image (covers Theme (8) and Theme (9)).
            Sprite border = tileBorderImages[index];
            foreach (Image img in tileBorders)
            {
                if (img != null) img.sprite = border;
            }
            FindThemeItem(null); // ensure cache
            foreach (ThemeItem item in themeItems.Values)
            {
                if (item.selectedImage != null) item.selectedImage.sprite = border;
            }
        }
    }

    public void UpdatePreviewAndButtons(ThemeItem themeItem)
    {
        if (themeItem == null) return;

        SnapToSelectedItem(themeItem.transform);

        currentClickedID = themeItem.themeID;

        if (themeItem.visibleImage != null)
        {
            previewImage.sprite = themeItem.visibleImage.sprite;
        }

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

        if (selectedItem != null)
        {
            if (isUnlocked && isActive)
            {
                selectedItem.visibleImage.gameObject.SetActive(true);
                selectedItem.transImage.gameObject.SetActive(false);
            }
            else if (isUnlocked && !isActive)
            {
                selectedItem.visibleImage.gameObject.SetActive(true);
                selectedItem.transImage.gameObject.SetActive(false);
            }
            else
            {
                selectedItem.visibleImage.gameObject.SetActive(false);
                selectedItem.transImage.gameObject.SetActive(true);
            }

            if (currentClickedID == themeID)
            {
                selectedItem.selectedImage.gameObject.SetActive(true);
            }
            else
            {
                selectedItem.selectedImage.gameObject.SetActive(false);
            }
        }
    }

    public void BuyTheme()
    {
        if (selectedThemeID == null) return;

        int StarCount = PlayerPrefs.GetInt("StarCount", 0);
        int buyCost = themeCost;
        if (StarCount >= buyCost)
        {
            themeManager.UnlockTheme(selectedThemeID);
            PlayerPrefs.SetInt("StarCount", StarCount - buyCost);
            PlayerPrefs.Save();
            UpdateButtons();

            Debug.Log("Theme " + selectedThemeID + " unlocked! Remaining stars: " + (StarCount - buyCost));

            SelectTheme();
            diamondText.text = PlayerPrefs.GetInt("StarCount", 0).ToString();
        }
        else
        {
            Debug.LogWarning($"Not enough stars to purchase theme. {StarCount}");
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
        RectTransform itemRect = selectedItem.GetComponent<RectTransform>();
        RectTransform contentPanel = scrollRect.content;

        float contentWidth = contentPanel.rect.width;
        float scrollViewWidth = scrollRect.GetComponent<RectTransform>().rect.width;
        float itemPosX = itemRect.anchoredPosition.x;
        float normalizedPosition = Mathf.InverseLerp(0, contentWidth - scrollViewWidth, itemPosX);

        StartCoroutine(SmoothScrollTo(normalizedPosition));
    }

    private IEnumerator SmoothScrollTo(float targetPosition)
    {
        float elapsedTime = 0f;
        float duration = 0.3f;
        float startPosition = scrollRect.horizontalNormalizedPosition;

        while (elapsedTime < duration)
        {
            scrollRect.horizontalNormalizedPosition = Mathf.Lerp(startPosition, targetPosition, elapsedTime / duration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        scrollRect.horizontalNormalizedPosition = targetPosition;
    }
}
