using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class ColorButtonManager : MonoBehaviour
{
    private RectTransform buttonRect, canvasRect;
    private bool isDragging;
    private Vector2 dragOffset;
    public static bool IsDragging { get; private set; }

    public Image fourthButtonImage; // Result color image
    public Image[] colorButtons;    // All buttons in the scene

    void Start()
    {
        buttonRect = GetComponent<RectTransform>();
        canvasRect = GetComponentInParent<Canvas>().GetComponent<RectTransform>();
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0) && RectTransformUtility.RectangleContainsScreenPoint(buttonRect, Input.mousePosition))
        {
            isDragging = IsDragging = true;
            StopAllCoroutines();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, Input.mousePosition, null, out Vector2 localPointerPos);
            dragOffset = buttonRect.anchoredPosition - localPointerPos;
        }

        if (Input.GetMouseButtonUp(0) && isDragging)
        {
            isDragging = IsDragging = false;
            Image nearestButton = GetNearestButton();
            string buttonName = gameObject.name;

            Color newColor = nearestButton ? GetMixedColor(buttonName, nearestButton.gameObject.name) : GetButtonColor(buttonName);

            fourthButtonImage.color = newColor;
            ApplyColorToPlayer(newColor); // ✅ Change Player color

            StartCoroutine(SnapBack());
        }

        if (isDragging && RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, Input.mousePosition, null, out Vector2 pointerPos))
        {
            buttonRect.anchoredPosition = pointerPos + dragOffset;
        }
    }

    private IEnumerator SnapBack()
    {
        Vector2 startPos = buttonRect.anchoredPosition;
        for (float t = 0; t < 1; t += Time.deltaTime / 0.2f)
        {
            buttonRect.anchoredPosition = Vector2.Lerp(startPos, Vector2.zero, t);
            yield return null;
        }
        buttonRect.anchoredPosition = Vector2.zero;
    }

    private Image GetNearestButton()
    {
        float minDistance = 150f;
        Image nearestButton = null;
        foreach (var button in colorButtons)
        {
            float distance = Vector2.Distance(buttonRect.position, button.rectTransform.position);
            if (distance < minDistance)
            {
                minDistance = distance;
                nearestButton = button;
            }
        }
        return nearestButton;
    }

    private Color GetMixedColor(string button1, string button2)
    {
        if ((button1 == "RedColorButton" && button2 == "BlueColorButton") ||
            (button1 == "BlueColorButton" && button2 == "RedColorButton"))
            return new Color(0.5f, 0f, 0.5f); // Purple

        if ((button1 == "RedColorButton" && button2 == "YellowColorButton") ||
            (button1 == "YellowColorButton" && button2 == "RedColorButton"))
            return new Color(1f, 0.5f, 0f); // Orange

        if ((button1 == "BlueColorButton" && button2 == "YellowColorButton") ||
            (button1 == "YellowColorButton" && button2 == "BlueColorButton"))
            return new Color(0f, 1f, 0f); // Green

        return GetButtonColor(button1); // Default to button's own color
    }

    private Color GetButtonColor(string buttonName)
    {
        if (buttonName == "RedColorButton") return Color.red;
        if (buttonName == "YellowColorButton") return Color.yellow;
        if (buttonName == "BlueColorButton") return Color.blue;
        return Color.white; // Default color if name is not recognized
    }

    private void ApplyColorToPlayer(Color newColor)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            Renderer playerRenderer = player.GetComponent<Renderer>();
            if (playerRenderer) playerRenderer.material.color = newColor;
        }
    }
}
