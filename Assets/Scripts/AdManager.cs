using UnityEngine;
using System;
using GoogleMobileAds.Api;
using System.Threading.Tasks;

/// <summary>
/// Google Mobile Ads (AdMob) wrapper: bottom banner, rewarded-interstitial (shown between runs)
/// and rewarded ads (continue run / double diamonds).
/// </summary>
public class AdManager : MonoBehaviour
{
    public GameObject adBackground;

    public string appId = "ca-app-pub-7261344524192151~1932124225"; // informational only; the real App ID lives in GoogleMobileAdsSettings

    [Tooltip("Use Google's public test ad units. Turn ON while developing/testing on devices to avoid AdMob policy strikes.")]
    [SerializeField] private bool useTestAdUnits = false;

#if UNITY_ANDROID
    private const string ProdRewardedInterId = "ca-app-pub-7261344524192151/4830616273";
    private const string ProdBannerId = "ca-app-pub-7261344524192151/2530890020";
    private const string ProdRewardedId = "ca-app-pub-7261344524192151/7482365195";

    private const string TestRewardedInterId = "ca-app-pub-3940256099942544/5354046379";
    private const string TestBannerId = "ca-app-pub-3940256099942544/6300978111";
    private const string TestRewardedId = "ca-app-pub-3940256099942544/5224354917";
#elif UNITY_IPHONE
    // TODO(iOS): create an iOS app + ad units in AdMob. The previous values here were the ANDROID unit IDs
    // (and the rewarded-interstitial ID was missing, which broke iOS compilation). Test units for now.
    private const string ProdRewardedInterId = "ca-app-pub-3940256099942544/6978759866";
    private const string ProdBannerId = "ca-app-pub-3940256099942544/2934735716";
    private const string ProdRewardedId = "ca-app-pub-3940256099942544/1712485313";

    private const string TestRewardedInterId = "ca-app-pub-3940256099942544/6978759866";
    private const string TestBannerId = "ca-app-pub-3940256099942544/2934735716";
    private const string TestRewardedId = "ca-app-pub-3940256099942544/1712485313";
#else
    private const string ProdRewardedInterId = "unused";
    private const string ProdBannerId = "unused";
    private const string ProdRewardedId = "unused";

    private const string TestRewardedInterId = "unused";
    private const string TestBannerId = "unused";
    private const string TestRewardedId = "unused";
#endif

    private string rewardedInterId => useTestAdUnits ? TestRewardedInterId : ProdRewardedInterId;
    private string bannerId => useTestAdUnits ? TestBannerId : ProdBannerId;
    private string rewardedId => useTestAdUnits ? TestRewardedId : ProdRewardedId;

    public const int RewardedInterstitialDiamondBonus = 20;

    public BannerView bannerView;
    public RewardedInterstitialAd rewardedInterAd;
    public RewardedAd rewardedAd;

    /// <summary>True when the most recent ShowRewardedInterstitialAd call actually presented an ad (watched or skipped).</summary>
    public bool LastRewardedInterstitialShown { get; private set; }

    private void Start()
    {
        MobileAds.RaiseAdEventsOnUnityMainThread = true;

        // Load ads only after the SDK has finished initializing (Google's recommended flow).
        // TODO(compliance): run the UMP consent flow (GoogleMobileAds.Ump) BEFORE this for EEA/UK users.
        MobileAds.Initialize(initStatus =>
        {
            LoadBannerAd();
            LoadRewardedInterstitialAd();
            LoadRewardedAd();
        });
    }

    private void OnDestroy()
    {
        DestroyBannerAd();
        rewardedInterAd?.Destroy();
        rewardedAd?.Destroy();
    }

    private static AdRequest BuildRequest()
    {
        var adRequest = new AdRequest();
        adRequest.Keywords.Add("unity-admob");
        adRequest.Keywords.Add("all-ages");
        adRequest.Keywords.Add("gaming");
        adRequest.Keywords.Add("entertainment");
        adRequest.Keywords.Add("educational");
        adRequest.Keywords.Add("non-sexual");
        return adRequest;
    }

    private void PauseMusic()
    {
        if (ThemeManager.Instance != null && ThemeManager.Instance.musicSource != null)
            ThemeManager.Instance.musicSource.Pause();
    }

    private void ResumeMusic()
    {
        if (AudioManager.instance != null)
        {
            AudioManager.instance.ResumeBgmWithFadeIn();
        }
        else if (ThemeManager.Instance != null && ThemeManager.Instance.musicSource != null && ThemeManager.Instance.musicSource.isActiveAndEnabled)
        {
            ThemeManager.Instance.musicSource.Play();
        }
    }

    #region Banner

    public void LoadBannerAd()
    {
        CreateBannerView();
        BannerViewEvents();
        LoadBannerView();
    }

    public void CreateBannerView()
    {
        if (bannerView != null)
        {
            DestroyBannerAd();
        }

        bannerView = new BannerView(bannerId, AdSize.IABBanner, AdPosition.Bottom);
    }

    public void BannerViewEvents()
    {
        bannerView.OnBannerAdLoadFailed += (LoadAdError error) =>
        {
            Debug.LogWarning("Banner view failed to load an ad with error : " + error);
        };
    }

    public void LoadBannerView()
    {
        if (bannerView == null)
        {
            CreateBannerView();
        }

        bannerView.LoadAd(BuildRequest());
    }

    public void DestroyBannerAd()
    {
        if (bannerView != null)
        {
            bannerView.Destroy();
            bannerView = null;
        }
    }

    #endregion

    #region RewardedInterstitial

    public void LoadRewardedInterstitialAd()
    {
        if (rewardedInterAd != null)
        {
            rewardedInterAd.Destroy();
            rewardedInterAd = null;
        }

        RewardedInterstitialAd.Load(rewardedInterId, BuildRequest(), (RewardedInterstitialAd ad, LoadAdError error) =>
        {
            if (error != null || ad == null)
            {
                Debug.LogWarning("Rewarded Interstitial Ad failed to load " + error);
                return;
            }

            rewardedInterAd = ad;
            RewardedInterstitialAdEvents(rewardedInterAd);
        });
    }

    /// <summary>
    /// Shows the rewarded interstitial. Always completes (true = user watched in full and earned
    /// the +20 diamond bonus; false = user skipped early, no ad loaded, or ad failed to open).
    /// </summary>
    public async Task<bool> ShowRewardedInterstitialAd()
    {
        LastRewardedInterstitialShown = false;

        if (rewardedInterAd != null && rewardedInterAd.CanShowAd())
        {
            PauseMusic();
            adBackground.SetActive(true);

            var tcs = new TaskCompletionSource<bool>();
            bool rewardGranted = false;
            bool bonusPaid = false;
            bool closed = false;
            RewardedInterstitialAd ad = rewardedInterAd;

            Action onClosed = null;
            Action<AdError> onFailed = null;
            onClosed = () =>
            {
                ad.OnAdFullScreenContentClosed -= onClosed;
                ad.OnAdFullScreenContentFailed -= onFailed;
                closed = true;
                LastRewardedInterstitialShown = true;
                tcs.TrySetResult(rewardGranted);
                LoadBannerAd();
            };
            onFailed = (AdError e) =>
            {
                ad.OnAdFullScreenContentClosed -= onClosed;
                ad.OnAdFullScreenContentFailed -= onFailed;
                closed = true;
                LastRewardedInterstitialShown = false;
                tcs.TrySetResult(false);
            };
            ad.OnAdFullScreenContentClosed += onClosed;
            ad.OnAdFullScreenContentFailed += onFailed;

            ad.Show((Reward reward) =>
            {
                // Fired ONLY when the user finishes watching the rewarded interstitial (never on skip).
                if (bonusPaid) return;
                bonusPaid = true;
                rewardGranted = true;
                GrantRewardedInterstitialDiamonds(notifyHudNow: closed);
            });

            return await tcs.Task;
        }

        if (rewardedInterAd == null)
        {
            LoadRewardedInterstitialAd();
        }
        return false;
    }

    private static void GrantRewardedInterstitialDiamonds(bool notifyHudNow)
    {
        int updated = PlayerPrefs.GetInt("StarCount", 0) + RewardedInterstitialDiamondBonus;
        PlayerPrefs.SetInt("StarCount", updated);
        PlayerPrefs.Save();

        if (GameManager.Instance != null && GameManager.Instance.totalStarText != null)
            GameManager.Instance.totalStarText.text = updated.ToString();

        if (notifyHudNow && GameHud.Instance != null)
        {
            GameHud.Instance.ShowAdReward(RewardedInterstitialDiamondBonus);
        }
    }

    public void RewardedInterstitialAdEvents(RewardedInterstitialAd ad)
    {
        ad.OnAdFullScreenContentClosed += () =>
        {
            adBackground.SetActive(false);
            LoadRewardedInterstitialAd();
            ResumeMusic();
        };
        ad.OnAdFullScreenContentFailed += (AdError error) =>
        {
            Debug.LogWarning("Rewarded Interstitial ad failed to open full screen content with error : " + error);
            adBackground.SetActive(false);
            LoadRewardedInterstitialAd();
            ResumeMusic();
        };
    }

    #endregion

    #region Rewarded

    public void LoadRewardedAd()
    {
        if (rewardedAd != null)
        {
            rewardedAd.Destroy();
            rewardedAd = null;
        }

        RewardedAd.Load(rewardedId, BuildRequest(), (RewardedAd ad, LoadAdError error) =>
        {
            if (error != null || ad == null)
            {
                Debug.LogWarning("Rewarded Ad failed to load " + error);
                return;
            }

            rewardedAd = ad;
            RewardedAdEvents(rewardedAd);
        });
    }

    /// <param name="type">"DoubleStars" grants the end-of-run diamonds again; anything else = continue run.</param>
    public async Task<bool> ShowRewardedAd(string type)
    {
        if (rewardedAd != null && rewardedAd.CanShowAd())
        {
            PauseMusic();
            adBackground.SetActive(true);

            var tcs = new TaskCompletionSource<bool>();
            bool rewardGranted = false;
            RewardedAd ad = rewardedAd;

            Action onClosed = null;
            Action<AdError> onFailed = null;
            onClosed = () =>
            {
                ad.OnAdFullScreenContentClosed -= onClosed;
                ad.OnAdFullScreenContentFailed -= onFailed;
                tcs.TrySetResult(rewardGranted);
            };
            onFailed = (AdError e) =>
            {
                ad.OnAdFullScreenContentClosed -= onClosed;
                ad.OnAdFullScreenContentFailed -= onFailed;
                tcs.TrySetResult(false);
            };
            ad.OnAdFullScreenContentClosed += onClosed;
            ad.OnAdFullScreenContentFailed += onFailed;

            ad.Show((Reward reward) =>
            {
                if (type == "DoubleStars")
                {
                    GrantReward();
                }
                else
                {
                    RewardExtraLife();
                }

                rewardGranted = true;
            });

            return await tcs.Task;
        }

        if (rewardedAd == null)
        {
            LoadRewardedAd();
        }
        return false;
    }

    /// <summary>Double-diamonds reward: adds this run's diamonds again (they were already added while collecting).</summary>
    public void GrantReward()
    {
        int totalStarCount = PlayerPrefs.GetInt("StarCount", 0);

        if (GameManager.Instance != null && GameManager.Instance.endGameEarnedStarText != null
            && int.TryParse(GameManager.Instance.endGameEarnedStarText.text, out int earned) && earned > 0)
        {
            int updated = totalStarCount + earned;
            PlayerPrefs.SetInt("StarCount", updated);
            PlayerPrefs.Save();

            if (GameManager.Instance.totalStarText != null)
                GameManager.Instance.totalStarText.text = updated.ToString();
            if (GameHud.Instance != null)
                GameHud.Instance.OnDiamond();
        }
    }

    public void RewardExtraLife()
    {
        // Continue is handled by GameManager.ContinuePlayingWithAd once the ad closes.
    }

    public void RewardedAdEvents(RewardedAd ad)
    {
        ad.OnAdFullScreenContentClosed += () =>
        {
            adBackground.SetActive(false);
            LoadRewardedAd();
            ResumeMusic();
        };
        ad.OnAdFullScreenContentFailed += (AdError error) =>
        {
            Debug.LogWarning("Rewarded ad failed to open full screen content with error : " + error);
            adBackground.SetActive(false);
            LoadRewardedAd();
            ResumeMusic();
        };
    }

    #endregion
}
