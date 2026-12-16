using LeTai.Asset.TranslucentImage;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public GameObject MainMenuUI;
    public GameObject GameUI;

    private Vector2 initialPositionLogo;
    private Vector2 initialPositionBtnHolder;
    private TranslucentImage mainMenuBackground;
    private Transform gameLogo;
    private GameObject playButton;
    private GameObject buttonHolder;

    //AskPlayAgainUIValues
    public TextMeshProUGUI timerCount;
    public Image radialImage;
    public GameObject noThanksObject;
    public GameObject WatchAdObject;
    public GameObject UseStarsObject;
    public float duration = 5f;
    public int previousTimerCount = 6;

    private Coroutine fillImageRoutine;
    private Coroutine throbButtonRoutine;

    private void Start()
    {
        mainMenuBackground = MainMenuUI.GetComponent<TranslucentImage>();
        gameLogo = MainMenuUI.transform.GetChild(0);
        playButton = MainMenuUI.transform.GetChild(1).gameObject;
        buttonHolder = MainMenuUI.transform.GetChild(2).gameObject;

        initialPositionLogo = gameLogo.GetComponent<RectTransform>().anchoredPosition;
        initialPositionBtnHolder = buttonHolder.GetComponent<RectTransform>().anchoredPosition;

        // Capture once. Previously captured inside ThrobButtonCoroutine, so if StopCoroutine() ran before
        // the continue popup was ever shown, the "Watch Ad" button got scaled to (0,0,0) permanently.
        originalScale = WatchAdObject.transform.localScale;
    }

    public void PlayGame()
    {
        StartCoroutine(AnimateMainMenuExit());
    }

    private IEnumerator AnimateMainMenuExit()
    {
        playButton.SetActive(false);

        Vector2 targetPositionLogo = new Vector2(initialPositionLogo.x, initialPositionLogo.y + 1500);
        Vector2 targetPositionBtnHolder = new Vector2(initialPositionBtnHolder.x, initialPositionBtnHolder.y + 500);

        StartCoroutine(UIAnimator.Instance.MoveUI(gameLogo.GetComponent<RectTransform>(), initialPositionLogo, targetPositionLogo, 1.0f));
        StartCoroutine(UIAnimator.Instance.MoveUI(buttonHolder.GetComponent<RectTransform>(), initialPositionBtnHolder, targetPositionBtnHolder, 1.0f));
        StartCoroutine(UIAnimator.Instance.FadeOut(mainMenuBackground, 1.0f));

        yield return new WaitForSeconds(0.3f);

        GetComponent<GameManager>().ResetGame();

        yield return new WaitForSeconds(0.7f);

        buttonHolder.SetActive(false);
        gameLogo.gameObject.SetActive(false);
        MainMenuUI.SetActive(false);
        GameUI.SetActive(true);
    }

    public void StopGame()
    {
        StartCoroutine(AnimateGameExit());
    }

    private IEnumerator AnimateGameExit()
    {
        buttonHolder.SetActive(true);
        gameLogo.gameObject.SetActive(true); 
        MainMenuUI.SetActive(true);
        GameUI.SetActive(false);

        Vector2 targetPositionLogo = new Vector2(initialPositionLogo.x, initialPositionLogo.y + 1500);
        Vector2 targetPositionBtnHolder = new Vector2(initialPositionBtnHolder.x, initialPositionBtnHolder.y + 500);

        StartCoroutine(UIAnimator.Instance.FadeIn(mainMenuBackground, 0.5f));
        StartCoroutine(UIAnimator.Instance.MoveUI(gameLogo.GetComponent<RectTransform>(), targetPositionLogo, initialPositionLogo, 0.5f));
        yield return StartCoroutine(UIAnimator.Instance.MoveUI(buttonHolder.GetComponent<RectTransform>(), targetPositionBtnHolder, initialPositionBtnHolder, 0.5f));

        _ = ThemeManager.Instance.SetActiveTheme();

        playButton.SetActive(true);
    }

    public void DecisionTime()
    {
        noThanksObject.SetActive(false);

        fillImageRoutine = StartCoroutine(FillImageCoroutine());
        throbButtonRoutine = StartCoroutine(ThrobButtonCoroutine());
    }

    private IEnumerator FillImageCoroutine()
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            radialImage.fillAmount = Mathf.Clamp01(elapsed / duration);

            int remainingTime = Mathf.CeilToInt(duration - elapsed);
            timerCount.text = remainingTime.ToString();

            if (previousTimerCount != remainingTime)
            {
                AudioManager.instance.AssignAndPlaySFX(5);
            }

            previousTimerCount = remainingTime;

            if (remainingTime == 3)
            {
                noThanksObject.SetActive(true);
            }

            yield return null;
        }

        radialImage.fillAmount = 1f;
        timerCount.text = "0";

        GameManager.Instance.StopGame();
    }

    Vector3 originalScale = Vector3.one;
    private IEnumerator ThrobButtonCoroutine()
    {
        float throbDuration = 0.5f;
        Vector3 enlargedScale = originalScale * 1.2f;

        while (radialImage.fillAmount < 1f)
        {
            // Scale Up
            yield return ScaleButton(WatchAdObject.transform, originalScale, enlargedScale, throbDuration / 2);
            // Scale Down
            yield return ScaleButton(WatchAdObject.transform, enlargedScale, originalScale, throbDuration / 2);
        }

        WatchAdObject.transform.localScale = originalScale;
    }

    private IEnumerator ScaleButton(Transform buttonTransform, Vector3 startScale, Vector3 endScale, float time)
    {
        float elapsed = 0f;
        while (elapsed < time)
        {
            elapsed += Time.unscaledDeltaTime;
            buttonTransform.localScale = Vector3.Lerp(startScale, endScale, elapsed / time);
            yield return null;
        }
        buttonTransform.localScale = endScale;
    }

    public void StopCoroutine()
    {
        if (fillImageRoutine != null)
        {
            StopCoroutine(fillImageRoutine);
            fillImageRoutine = null;
        }

        if (throbButtonRoutine != null)
        {
            StopCoroutine(throbButtonRoutine);
            throbButtonRoutine = null;
        }

        radialImage.fillAmount = 1f;
        timerCount.text = "0";
        WatchAdObject.transform.localScale = originalScale;
    }
}
