using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using LeTai.Asset.TranslucentImage;

public class UIAnimator : MonoBehaviour
{
    public TranslucentImage background;
    public GameObject clickDisabler;
    private Coroutine animationCoroutine; 
    public static UIAnimator Instance;

    private void Awake()
    {
        Instance = this;
    }

    //OtherUI
    public void AnimatePopup(GameObject popup)
    {
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }

        animationCoroutine = StartCoroutine(AnimatePopupCoroutine(popup, true, 0.3f));
    }

    public void DeanimatePopup(GameObject popup)
    {
        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }

        animationCoroutine = StartCoroutine(AnimatePopupCoroutine(popup, false, 0.3f));
    }

    private IEnumerator AnimatePopupCoroutine(GameObject popup, bool fadeIn, float durationMain)
    {
        clickDisabler.SetActive(true);
        float duration = durationMain;
        float elapsedTime = 0f;

        Color bgColor = background.color;

        bgColor.a = 0f;
        background.color = bgColor;

        Vector3 popupStartScale = fadeIn ? Vector3.zero : Vector3.one;
        Vector3 popupEndScale = fadeIn ? Vector3.one : Vector3.zero;

        popup.transform.localScale = popupStartScale;

        if (fadeIn)
        {
            popup.SetActive(true);
            background.gameObject.SetActive(true);
        }

        while (elapsedTime < duration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float t = elapsedTime / duration;

            bgColor.a = fadeIn ? Mathf.Lerp(0f, 0.9f, t) : Mathf.Lerp(0.9f, 0f, t);
            background.color = bgColor;

            // Open with a small overshoot, close with a quick accelerating shrink
            float eased = fadeIn ? FxFactory.OutBack(t) : FxFactory.InCubic(t);
            popup.transform.localScale = Vector3.LerpUnclamped(popupStartScale, popupEndScale, eased);

            yield return null;
        }

        bgColor.a = fadeIn ? 1f : 0f;
        background.color = bgColor;
        popup.transform.localScale = popupEndScale;

        if (!fadeIn)
        {
            popup.SetActive(false);
            background.gameObject.SetActive(false);
        }

        yield return new WaitForSecondsRealtime(0.15f); // was 0.5s, which swallowed quick taps
        clickDisabler.SetActive(false);
    }


    //MainMenu
    public IEnumerator FadeOut(Image image, float duration)
    {
        clickDisabler.SetActive(true);

        float elapsedTime = 0;
        Color initialColor = image.color;
        Color finalColor = initialColor;
        finalColor.a = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float t = elapsedTime / duration;
            image.color = Color.Lerp(initialColor, finalColor, t);
            yield return null;
        }

        clickDisabler.SetActive(false);
    }

    public IEnumerator FadeIn(Image image, float duration, float targetAlpha = 1f)
    {
        clickDisabler.SetActive(true);

        float elapsedTime = 0;
        Color initialColor = image.color;
        initialColor.a = 0f;
        Color finalColor = image.color;
        finalColor.a = targetAlpha;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float t = elapsedTime / duration;
            image.color = Color.Lerp(initialColor, finalColor, t);
            yield return null;
        }

        yield return new WaitForSecondsRealtime(0.5f);
        clickDisabler.SetActive(false);
    }

    public IEnumerator MoveUI(RectTransform rectTransform, Vector2 from, Vector2 to, float duration)
    {
        float elapsedTime = 0;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float t = elapsedTime / duration;
            rectTransform.anchoredPosition = Vector2.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
    }
}
